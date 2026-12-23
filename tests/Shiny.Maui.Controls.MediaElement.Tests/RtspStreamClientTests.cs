using System.Net;
using System.Net.Sockets;
using System.Text;
using Shiny.Controls.Media.Rtsp;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Media.Tests;

/// <summary>The RTSP client against a scripted camera on loopback: handshake, Digest login, interleaved RTP, teardown.</summary>
public class RtspStreamClientTests
{
    [Fact]
    public async Task Plays_a_camera_that_needs_digest_login()
    {
        await using var camera = new FakeCamera(requireDigest: true);
        await using var client = new RtspStreamClient(new RtspStreamOptions
        {
            Uri = new Uri($"rtsp://admin:s%40cret@127.0.0.1:{camera.Port}/live"),
            Timeout = TimeSpan.FromSeconds(5)
        });

        var video = new TaskCompletionSource<VideoAccessUnit>(TaskCreationOptions.RunContinuationsAsynchronously);
        var audio = new TaskCompletionSource<AudioAccessUnit>(TaskCreationOptions.RunContinuationsAsynchronously);

        await client.StartAsync(c =>
        {
            c.Video!.AccessUnitReady += u => video.TrySetResult(u);
            c.Audio!.AccessUnitReady += u => audio.TrySetResult(u);
        }, CancellationToken.None);

        var picture = await video.Task.WaitAsync(TimeSpan.FromSeconds(5));
        picture.IsKeyframe.ShouldBeTrue();
        RtspEngineTests.ReadLengthPrefixed(picture.Data).Single().ShouldBe(FakeCamera.Idr);

        (await audio.Task.WaitAsync(TimeSpan.FromSeconds(5))).Data.ShouldBe(FakeCamera.AacFrame);

        client.Video!.Codec.ShouldBe(RtspVideoCodec.H264);
        client.Audio!.Codec.ShouldBe(RtspAudioCodec.Aac);

        // the password went into the Digest response, never onto the wire as text
        camera.Requests.ShouldAllBe(r => !r.Contains("s@cret") && !r.Contains("s%40cret"));
        camera.Requests.First(r => r.StartsWith("DESCRIBE")).ShouldStartWith($"DESCRIBE rtsp://127.0.0.1:{camera.Port}/live RTSP/1.0");
        camera.Requests.Last(r => r.StartsWith("DESCRIBE")).ShouldContain("Authorization: Digest");
        camera.Requests.Where(r => r.StartsWith("SETUP")).Select(FakeCamera.RequestUrl)
            .ShouldBe([$"rtsp://127.0.0.1:{camera.Port}/live/trackID=1", $"rtsp://127.0.0.1:{camera.Port}/live/trackID=2"]);
        camera.Requests.Last(r => r.StartsWith("PLAY")).ShouldContain("Session: 5150");

        await client.DisposeAsync();
        await camera.WaitForAsync("TEARDOWN");
    }

    [Fact]
    public async Task Wrong_credentials_fail_with_a_clear_message()
    {
        await using var camera = new FakeCamera(requireDigest: true);
        await using var client = new RtspStreamClient(new RtspStreamOptions
        {
            Uri = new Uri($"rtsp://127.0.0.1:{camera.Port}/live"),
            UserName = "admin",
            Password = "wrong",
            Timeout = TimeSpan.FromSeconds(5)
        });

        var ex = await Should.ThrowAsync<UnauthorizedAccessException>(() => client.StartAsync(null, CancellationToken.None));
        ex.Message.ShouldContain("refused");
    }

    [Fact]
    public async Task No_credentials_for_a_camera_that_wants_them()
    {
        await using var camera = new FakeCamera(requireDigest: true);
        await using var client = new RtspStreamClient(new RtspStreamOptions { Uri = new Uri($"rtsp://127.0.0.1:{camera.Port}/live") });

        var ex = await Should.ThrowAsync<UnauthorizedAccessException>(() => client.StartAsync(null, CancellationToken.None));
        ex.Message.ShouldContain("needs a user name");
    }

    [Fact]
    public async Task A_stream_that_goes_silent_fails()
    {
        await using var camera = new FakeCamera(requireDigest: false, sendMedia: false);
        await using var client = new RtspStreamClient(new RtspStreamOptions
        {
            Uri = new Uri($"rtsp://127.0.0.1:{camera.Port}/live"),
            Timeout = TimeSpan.FromSeconds(1)
        });

        var failed = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Failed += ex => failed.TrySetResult(ex);
        await client.StartAsync(null, CancellationToken.None);

        (await failed.Task.WaitAsync(TimeSpan.FromSeconds(5))).ShouldBeOfType<TimeoutException>();
    }

    [Fact]
    public async Task A_camera_that_hangs_up_fails()
    {
        await using var camera = new FakeCamera(requireDigest: false, sendMedia: false);
        await using var client = new RtspStreamClient(new RtspStreamOptions { Uri = new Uri($"rtsp://127.0.0.1:{camera.Port}/live") });

        var failed = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.Failed += ex => failed.TrySetResult(ex);
        await client.StartAsync(null, CancellationToken.None);

        camera.HangUp();
        (await failed.Task.WaitAsync(TimeSpan.FromSeconds(5))).ShouldBeOfType<EndOfStreamException>();
    }


    /// <summary>One-connection RTSP server that answers the way an IP camera does.</summary>
    sealed class FakeCamera : IAsyncDisposable
    {
        public static readonly byte[] Idr = [0x65, .. Enumerable.Range(0, 4000).Select(i => (byte)(i % 199))];
        public static readonly byte[] AacFrame = [0x21, 0x10, 0x04, 0x60, 0x8C, 0x1C];

        const string Realm = "IP Camera";
        const string Nonce = "4d2a0f8e";

        readonly TcpListener listener = new(IPAddress.Loopback, 0);
        readonly bool requireDigest;
        readonly bool sendMedia;
        readonly CancellationTokenSource cts = new();
        readonly Task serving;
        TcpClient? connection;

        public FakeCamera(bool requireDigest, bool sendMedia = true)
        {
            this.requireDigest = requireDigest;
            this.sendMedia = sendMedia;
            this.listener.Start();
            this.serving = Task.Run(this.ServeAsync);
        }

        public int Port => ((IPEndPoint)this.listener.LocalEndpoint).Port;

        public List<string> Requests { get; } = [];

        public static string RequestUrl(string request) => request.Split(' ')[1];

        public async Task WaitForAsync(string method)
        {
            for (var i = 0; i < 50; i++)
            {
                lock (this.Requests)
                {
                    if (this.Requests.Any(r => r.StartsWith(method)))
                        return;
                }
                await Task.Delay(50);
            }
            throw new TimeoutException($"No {method} arrived");
        }

        public void HangUp() => this.connection?.Close();

        async Task ServeAsync()
        {
            try
            {
                using var tcp = await this.listener.AcceptTcpClientAsync(this.cts.Token);
                this.connection = tcp;
                var stream = tcp.GetStream();
                var reader = new StreamReader(stream, Encoding.ASCII);

                while (!this.cts.IsCancellationRequested)
                {
                    var request = await ReadRequestAsync(reader, this.cts.Token);
                    if (request is null)
                        return;

                    lock (this.Requests)
                        this.Requests.Add(request);

                    var reply = this.Answer(request);
                    await stream.WriteAsync(Encoding.ASCII.GetBytes(reply), this.cts.Token);

                    if (request.StartsWith("PLAY") && this.sendMedia)
                        await this.SendMediaAsync(stream);
                }
            }
            catch (Exception)
            {
                // closed
            }
        }

        static async Task<string?> ReadRequestAsync(StreamReader reader, CancellationToken ct)
        {
            var builder = new StringBuilder();
            while (true)
            {
                var line = await reader.ReadLineAsync(ct);
                if (line is null)
                    return null;

                if (line.Length == 0)
                    return builder.ToString();

                builder.Append(line).Append("\r\n");
            }
        }

        string Answer(string request)
        {
            var method = request.Split(' ')[0];
            var url = RequestUrl(request);
            var cseq = Header(request, "CSeq");

            if (method == "DESCRIBE" && this.requireDigest && !this.IsAuthorized(request, method, url))
            {
                return $"RTSP/1.0 401 Unauthorized\r\nCSeq: {cseq}\r\n" +
                    $"WWW-Authenticate: Basic realm=\"{Realm}\"\r\n" +
                    $"WWW-Authenticate: Digest realm=\"{Realm}\", nonce=\"{Nonce}\"\r\n\r\n";
            }

            switch (method)
            {
                case "OPTIONS":
                    return $"RTSP/1.0 200 OK\r\nCSeq: {cseq}\r\nPublic: OPTIONS, DESCRIBE, SETUP, PLAY, GET_PARAMETER, TEARDOWN\r\n\r\n";

                case "DESCRIBE":
                    var sdp = RtspEngineTests.CameraSdp.Replace("\n", "\r\n") + "\r\n";
                    return $"RTSP/1.0 200 OK\r\nCSeq: {cseq}\r\nContent-Base: {url}/\r\nContent-Type: application/sdp\r\n" +
                        $"Content-Length: {Encoding.ASCII.GetByteCount(sdp)}\r\n\r\n{sdp}";

                case "SETUP":
                    var transport = Header(request, "Transport");
                    return $"RTSP/1.0 200 OK\r\nCSeq: {cseq}\r\nSession: 5150;timeout=60\r\nTransport: {transport};ssrc=00001234\r\n\r\n";

                default:
                    return $"RTSP/1.0 200 OK\r\nCSeq: {cseq}\r\nSession: 5150\r\n\r\n";
            }
        }

        bool IsAuthorized(string request, string method, string url)
        {
            var header = Header(request, "Authorization");
            if (header is null || !header.StartsWith("Digest "))
                return false;

            var values = RtspAuthenticator.ParseParameters(header["Digest ".Length..]);
            var ha1 = RtspAuthenticator.Md5Hex($"{values["username"]}:{Realm}:s@cret");
            var ha2 = RtspAuthenticator.Md5Hex($"{method}:{url}");
            return values["response"] == RtspAuthenticator.Md5Hex($"{ha1}:{Nonce}:{ha2}");
        }

        async Task SendMediaAsync(NetworkStream stream)
        {
            var seq = 100;
            foreach (var packet in Rtp.FuA(Idr, 1400, seq, timestamp: 3000))
            {
                await stream.WriteAsync(Interleave(0, packet), this.cts.Token);
                seq++;
            }

            // some RTCP on the odd channel, which the client ignores
            await stream.WriteAsync(Interleave(1, [0x80, 200, 0, 6, 0, 0, 0x12, 0x34]), this.cts.Token);

            var aac = Rtp.Packet(Rtp.Aac(AacFrame), seq: 7, timestamp: 48000, marker: true, payloadType: 97);
            await stream.WriteAsync(Interleave(2, aac), this.cts.Token);
        }

        static byte[] Interleave(int channel, byte[] packet)
            => [(byte)'$', (byte)channel, (byte)(packet.Length >> 8), (byte)packet.Length, .. packet];

        static string? Header(string request, string name)
            => request.Split("\r\n")
                .Where(l => l.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase))
                .Select(l => l[(name.Length + 1)..].Trim())
                .FirstOrDefault();

        public async ValueTask DisposeAsync()
        {
            this.cts.Cancel();
            this.listener.Stop();
            this.connection?.Dispose();

            try
            {
                await this.serving;
            }
            catch (Exception)
            {
                // cancelled
            }
        }
    }
}

using System.Diagnostics;
using System.Globalization;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>What to connect to, and how.</summary>
sealed class RtspStreamOptions
{
    /// <summary>The <c>rtsp://</c> or <c>rtsps://</c> URL. User info in it is used for authentication and never sent in a request line.</summary>
    public required Uri Uri { get; init; }

    /// <summary>Overrides the user name in <see cref="Uri"/>.</summary>
    public string? UserName { get; init; }

    /// <summary>Overrides the password in <see cref="Uri"/>.</summary>
    public string? Password { get; init; }

    /// <summary>How long a request may go unanswered, and how long the stream may go without a packet, before it counts as failed.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Whether to set up the audio track as well as the video.</summary>
    public bool IncludeAudio { get; init; } = true;

    public string UserAgent { get; init; } = "Shiny.MediaElement";
}


/// <summary>
/// A playing RTSP session: <c>OPTIONS</c> → <c>DESCRIBE</c> → <c>SETUP</c> per track → <c>PLAY</c>, RTP interleaved on
/// the RTSP connection (RTP over TCP, which gets through NAT and VPNs where UDP doesn't), keep-alives at half the
/// session timeout, and <c>TEARDOWN</c> on stop. Picks the first H.264/H.265 video track and the first AAC/G.711
/// audio track; anything else in the SDP is left out.
/// </summary>
/// <remarks>Events are raised on the connection's read loop, one at a time, in arrival order.</remarks>
sealed class RtspStreamClient : IAsyncDisposable
{
    readonly RtspStreamOptions options;
    readonly string requestUrl;
    readonly string? userName;
    readonly string? password;
    readonly Dictionary<int, Action<RtpPacket>> channels = [];
    RtspConnection? connection;
    CancellationTokenSource? lifetime;
    Task? keepAliveLoop;
    long lastPacketTicks;
    string playUrl = String.Empty;
    bool supportsGetParameter;
    TimeSpan sessionTimeout = TimeSpan.FromSeconds(60);
    int failed;
    int disposed;

    public RtspStreamClient(RtspStreamOptions options)
    {
        this.options = options;

        // the request line carries the URL without credentials; they go in Authorization instead
        var builder = new UriBuilder(options.Uri) { UserName = String.Empty, Password = String.Empty };
        this.requestUrl = builder.Uri.GetComponents(UriComponents.AbsoluteUri & ~UriComponents.UserInfo, UriFormat.UriEscaped);

        var info = options.Uri.UserInfo.Split(':', 2);
        this.userName = options.UserName ?? (info[0].Length > 0 ? Uri.UnescapeDataString(info[0]) : null);
        this.password = options.Password ?? (info.Length > 1 ? Uri.UnescapeDataString(info[1]) : null);
    }

    /// <summary>The video track, once <see cref="StartAsync"/> has returned, or <c>null</c> when the stream has none we can play.</summary>
    public VideoDepacketizer? Video { get; private set; }

    /// <summary>The audio track, or <c>null</c> when there is none we can play (or <see cref="RtspStreamOptions.IncludeAudio"/> is off).</summary>
    public AudioDepacketizer? Audio { get; private set; }

    /// <summary>The video track's RTP clock rate (90 kHz in practice).</summary>
    public int VideoClockRate { get; private set; } = 90000;

    /// <summary>Raised once, on any thread, when the session ends on its own: the connection dropped or the stream went silent.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Connect and run the handshake through <c>PLAY</c>. Subscribe to the tracks' events before packets can arrive: they start straight after.</summary>
    /// <param name="beforePlay">Called after the tracks are known and before <c>PLAY</c>, to subscribe to their events.</param>
    public async Task StartAsync(Action<RtspStreamClient>? beforePlay, CancellationToken ct)
    {
        this.lifetime = new CancellationTokenSource();
        var timeout = this.options.Timeout;

        this.connection = await RtspConnection.ConnectAsync(this.options.Uri, this.options.UserAgent, timeout, ct).ConfigureAwait(false);
        this.connection.Interleaved = this.OnInterleaved;
        this.connection.Closed += this.RaiseFailed;

        var optionsResponse = await this.SendAsync("OPTIONS", this.requestUrl, null, ct).ConfigureAwait(false);
        this.supportsGetParameter = optionsResponse["Public"]?.Contains("GET_PARAMETER", StringComparison.OrdinalIgnoreCase) == true;

        var describe = await this.SendAsync("DESCRIBE", this.requestUrl, [new("Accept", "application/sdp")], ct).ConfigureAwait(false);
        var baseUrl = describe["Content-Base"] ?? describe["Content-Location"] ?? this.requestUrl;
        var sdp = SdpDescription.Parse(describe.BodyText);
        this.playUrl = SdpDescription.ResolveControl(baseUrl, sdp.Control);

        var videoMedia = sdp.Media.FirstOrDefault(m => m.Kind == "video" && VideoDepacketizer.Create(m) is not null);
        var audioMedia = this.options.IncludeAudio
            ? sdp.Media.FirstOrDefault(m => m.Kind == "audio" && AudioDepacketizer.Create(m) is not null)
            : null;

        if (videoMedia is null && audioMedia is null)
        {
            var offered = String.Join(", ", sdp.Media.Select(m => $"{m.Kind} {m.Encoding ?? m.PayloadType.ToString(CultureInfo.InvariantCulture)}"));
            throw new NotSupportedException($"The RTSP stream has no track this player can decode (offered: {offered}). Supported: H.264, H.265, AAC, G.711.");
        }

        var nextChannel = 0;
        if (videoMedia is not null)
        {
            var video = VideoDepacketizer.Create(videoMedia)!;
            var channel = await this.SetupAsync(SdpDescription.ResolveControl(baseUrl, videoMedia.Control), nextChannel, ct).ConfigureAwait(false);
            this.channels[channel] = p => video.Push(p);
            this.Video = video;
            this.VideoClockRate = videoMedia.ClockRate > 0 ? videoMedia.ClockRate : 90000;
            nextChannel = channel + 2;
        }

        if (audioMedia is not null)
        {
            var audio = AudioDepacketizer.Create(audioMedia)!;
            var channel = await this.SetupAsync(SdpDescription.ResolveControl(baseUrl, audioMedia.Control), nextChannel, ct).ConfigureAwait(false);
            this.channels[channel] = p => audio.Push(p);
            this.Audio = audio;
        }

        beforePlay?.Invoke(this);

        Interlocked.Exchange(ref this.lastPacketTicks, Stopwatch.GetTimestamp());
        await this.SendAsync("PLAY", this.playUrl, [new("Range", "npt=0.000-")], ct).ConfigureAwait(false);

        this.keepAliveLoop = Task.Run(() => this.KeepAliveAsync(this.lifetime.Token), CancellationToken.None);
    }

    async Task<int> SetupAsync(string trackUrl, int channel, CancellationToken ct)
    {
        var transport = $"RTP/AVP/TCP;unicast;interleaved={channel}-{channel + 1}";
        var response = await this.SendAsync("SETUP", trackUrl, [new("Transport", transport)], ct).ConfigureAwait(false);

        if (response["Session"] is { Length: > 0 } session)
        {
            var parts = session.Split(';', StringSplitOptions.TrimEntries);
            this.connection!.Session = parts[0];

            var timeoutPart = parts.Skip(1).FirstOrDefault(p => p.StartsWith("timeout=", StringComparison.OrdinalIgnoreCase));
            if (timeoutPart is not null && Int32.TryParse(timeoutPart[8..], NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds > 0)
                this.sessionTimeout = TimeSpan.FromSeconds(seconds);
        }

        // the server may pick other channels than the ones asked for
        var answered = response["Transport"]?
            .Split(';', StringSplitOptions.TrimEntries)
            .FirstOrDefault(p => p.StartsWith("interleaved=", StringComparison.OrdinalIgnoreCase));

        if (answered is not null)
        {
            var first = answered[12..].Split('-')[0];
            if (Int32.TryParse(first, NumberStyles.Integer, CultureInfo.InvariantCulture, out var picked))
                return picked;
        }

        return channel;
    }

    /// <summary>Send a request, answering one authentication challenge on the way.</summary>
    async Task<RtspMessage> SendAsync(string method, string url, KeyValuePair<string, string>[]? headers, CancellationToken ct)
    {
        var connection = this.connection!;
        var response = await connection.SendAsync(method, url, headers, this.options.Timeout, ct).ConfigureAwait(false);

        if (response.StatusCode == 401 && this.userName is not null)
        {
            // a stale Digest nonce gets a fresh challenge too, so answer the newest one
            connection.Authenticator = RtspAuthenticator.FromChallenges(response.GetAll("WWW-Authenticate"), this.userName, this.password ?? String.Empty);
            if (connection.Authenticator is not null)
                response = await connection.SendAsync(method, url, headers, this.options.Timeout, ct).ConfigureAwait(false);
        }

        if (response.StatusCode == 401)
        {
            throw new UnauthorizedAccessException(this.userName is null
                ? "The RTSP server needs a user name and password."
                : "The RTSP server refused the user name and password.");
        }

        if (response.StatusCode is < 200 or >= 300)
            throw new RtspException(method, response.StatusCode, response.Reason);

        return response;
    }

    void OnInterleaved(int channel, ReadOnlySpan<byte> data)
    {
        Interlocked.Exchange(ref this.lastPacketTicks, Stopwatch.GetTimestamp());

        // odd channels carry RTCP, which this player has no use for
        if (!this.channels.TryGetValue(channel, out var handler) || !RtpPacket.TryParse(data, out var packet))
            return;

        handler(packet);
    }

    async Task KeepAliveAsync(CancellationToken ct)
    {
        var keepAliveEvery = TimeSpan.FromSeconds(Math.Max(5, this.sessionTimeout.TotalSeconds / 2));
        var nextKeepAlive = Stopwatch.GetTimestamp() + (long)(keepAliveEvery.TotalSeconds * Stopwatch.Frequency);

        try
        {
            while (!ct.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500), ct).ConfigureAwait(false);

                var silent = Stopwatch.GetElapsedTime(Interlocked.Read(ref this.lastPacketTicks));
                if (silent > this.options.Timeout)
                {
                    this.RaiseFailed(new TimeoutException($"The RTSP stream sent nothing for {this.options.Timeout.TotalSeconds:0} seconds."));
                    return;
                }

                if (Stopwatch.GetTimestamp() >= nextKeepAlive)
                {
                    nextKeepAlive = Stopwatch.GetTimestamp() + (long)(keepAliveEvery.TotalSeconds * Stopwatch.Frequency);
                    await this.SendKeepAliveAsync(ct).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // stopped
        }
    }

    async Task SendKeepAliveAsync(CancellationToken ct)
    {
        try
        {
            var method = this.supportsGetParameter ? "GET_PARAMETER" : "OPTIONS";
            await this.connection!.SendAsync(method, this.playUrl, null, this.options.Timeout, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // An unanswered keep-alive isn't fatal by itself; a dead connection raises Closed, a silent stream the timeout.
        }
    }

    void RaiseFailed(Exception ex)
    {
        if (Interlocked.Exchange(ref this.failed, 1) == 0 && this.lifetime is { IsCancellationRequested: false })
            this.Failed?.Invoke(ex);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref this.disposed, 1) == 1)
            return;

        Interlocked.Exchange(ref this.failed, 1);
        this.lifetime?.Cancel();

        if (this.connection is { } connection)
        {
            connection.Closed -= this.RaiseFailed;
            connection.Interleaved = null;

            if (connection.Session is not null)
            {
                try
                {
                    using var teardownCts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                    await connection.SendAsync("TEARDOWN", this.playUrl, null, TimeSpan.FromSeconds(2), teardownCts.Token).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    // best effort: the server drops the session when the connection closes anyway
                }
            }

            await connection.DisposeAsync().ConfigureAwait(false);
        }

        if (this.keepAliveLoop is not null)
        {
            try
            {
                await this.keepAliveLoop.ConfigureAwait(false);
            }
            catch (Exception)
            {
                // cancelled
            }
        }

        this.lifetime?.Dispose();
    }
}


/// <summary>An RTSP request the server answered with an error status.</summary>
sealed class RtspException(string method, int statusCode, string reason)
    : Exception($"The RTSP server answered {method} with {statusCode} {reason}".TrimEnd() + ".")
{
    public int StatusCode { get; } = statusCode;
}

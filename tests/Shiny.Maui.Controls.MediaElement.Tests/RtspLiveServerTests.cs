using Shiny.Controls.Media.Rtsp;
using Shouldly;
using Xunit;
using Xunit.Abstractions;

namespace Shiny.Maui.Controls.Media.Tests;

/// <summary>
/// The RTSP client against a real server, when one is given: set <c>SHINY_RTSP_URL</c> (comma-separated for several),
/// for example to MediaMTX in Docker fed by ffmpeg (see <c>docs/controls/mediaelement.md</c>). Skipped otherwise.
/// <c>SHINY_RTSP_DUMP</c> names a folder to write each stream's video as Annex B, so ffmpeg can check it decodes.
/// </summary>
public class RtspLiveServerTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Receives_pictures_and_sound_from_a_real_server()
    {
        var urls = Environment.GetEnvironmentVariable("SHINY_RTSP_URL");
        if (String.IsNullOrWhiteSpace(urls))
            return;

        var dump = Environment.GetEnvironmentVariable("SHINY_RTSP_DUMP");

        foreach (var url in urls.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            await this.ProbeAsync(new Uri(url), dump);
    }

    async Task ProbeAsync(Uri uri, string? dump)
    {
        var pictures = 0;
        var keyframes = 0;
        var sounds = 0;
        var annexB = new MemoryStream();

        await using var client = new RtspStreamClient(new RtspStreamOptions { Uri = uri, Timeout = TimeSpan.FromSeconds(5) });
        await client.StartAsync(c =>
        {
            if (c.Video is { } video)
            {
                video.AccessUnitReady += unit =>
                {
                    pictures++;
                    if (unit.IsKeyframe)
                    {
                        keyframes++;
                        foreach (var set in new[] { video.Vps, video.Sps, video.Pps }.Where(s => s is not null))
                            WriteAnnexB(annexB, set!);
                    }

                    foreach (var nal in RtspEngineTests.ReadLengthPrefixed(unit.Data))
                        WriteAnnexB(annexB, nal);
                };
            }

            if (c.Audio is { } audio)
                audio.AccessUnitReady += _ => sounds++;
        }, CancellationToken.None);

        await Task.Delay(TimeSpan.FromSeconds(3));

        output.WriteLine($"{uri}: video {client.Video?.Codec} {pictures} pictures ({keyframes} keyframes), audio {client.Audio?.Codec} {client.Audio?.SampleRate} Hz x{client.Audio?.Channels}, {sounds} packets");

        pictures.ShouldBeGreaterThan(30);
        keyframes.ShouldBeGreaterThan(0);

        if (client.Audio is not null)
            sounds.ShouldBeGreaterThan(5);

        if (dump is not null)
        {
            var extension = client.Video?.Codec == RtspVideoCodec.H265 ? "h265" : "h264";
            var path = Path.Combine(dump, uri.AbsolutePath.Trim('/').Replace('/', '_') + "." + extension);
            await File.WriteAllBytesAsync(path, annexB.ToArray());
            output.WriteLine($"  wrote {path}");
        }
    }

    static void WriteAnnexB(Stream stream, byte[] nal)
    {
        stream.Write([0, 0, 0, 1]);
        stream.Write(nal);
    }
}

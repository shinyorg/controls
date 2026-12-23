namespace Shiny.Maui.Controls.Media;

/// <summary>
/// A live RTSP stream: an IP camera, an NVR channel, a drone or an encoder. Assigning an <c>rtsp://</c> or
/// <c>rtsps://</c> string to <see cref="MediaElement.Source"/> makes one of these, so the properties here are only
/// needed to change how the stream is opened.
/// </summary>
/// <remarks>
/// <para>
/// Android plays it with ExoPlayer's RTSP module, Windows with Media Foundation, Linux with GStreamer's
/// <c>rtspsrc</c>, and iOS, Mac Catalyst and macOS with Shiny's own RTSP client (AVFoundation has none), which decodes
/// H.264 or H.265 video and AAC or G.711 audio with VideoToolbox. A live stream has no duration, so the scrubber and
/// the speed button hide themselves.
/// </para>
/// <para>
/// The player for this source type can be replaced with <see cref="MediaPlayerBackends.Register{TSource}"/>, for
/// example with one built on a library the app already uses.
/// </para>
/// </remarks>
/// <example>
/// <code language="xaml">
/// &lt;media:MediaElement AutoPlay="True"&gt;
///     &lt;media:MediaElement.Source&gt;
///         &lt;media:RtspMediaSource Uri="rtsp://192.168.1.20/stream1" Transport="Tcp" UserName="viewer" Password="{Binding CameraPassword}" /&gt;
///     &lt;/media:MediaElement.Source&gt;
/// &lt;/media:MediaElement&gt;
/// </code>
/// </example>
public sealed class RtspMediaSource : MediaSource
{
    /// <summary>The <c>rtsp://</c> or <c>rtsps://</c> URL. User info in it (<c>rtsp://user:pass@host/…</c>) is used to log in.</summary>
    public Uri? Uri { get; set; }

    /// <summary>
    /// How the RTP packets travel. Default <see cref="RtspTransport.Auto"/>. Use <see cref="RtspTransport.Tcp"/> through
    /// NAT, VPNs and firewalls, where UDP packets don't arrive.
    /// </summary>
    /// <remarks>
    /// Apple always uses TCP. Windows chooses for itself (Media Foundation has no switch) and falls back to TCP when UDP
    /// fails. Android and Linux honour it.
    /// </remarks>
    public RtspTransport Transport { get; set; } = RtspTransport.Auto;

    /// <summary>The user name, for a camera that won't take credentials in the URL. Overrides the URL's user info.</summary>
    public string? UserName { get; set; }

    /// <summary>The password. Never logged and never included in <see cref="ToString"/>.</summary>
    public string? Password { get; set; }

    /// <summary>How long the stream may go without sending anything before playback fails. Default 10 seconds.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Keep the delay behind live as small as the player allows (around a quarter of a second) rather than buffering
    /// for smoothness. Default <c>true</c>, which suits watching a camera. Turn it off for a stream over a jittery network.
    /// </summary>
    public bool LowLatency { get; set; } = true;

    /// <summary>Whether to play the stream's audio track, when it has one. Default <c>true</c>.</summary>
    public bool IncludeAudio { get; set; } = true;

    /// <summary>Whether <paramref name="uri"/> uses the <c>rtsp</c>, <c>rtsps</c>, <c>rtspt</c> or <c>rtspu</c> scheme.</summary>
    public static bool IsRtspUri(Uri? uri) => uri is { IsAbsoluteUri: true } && uri.Scheme.ToLowerInvariant() is "rtsp" or "rtsps" or "rtspt" or "rtspu";

    /// <summary>
    /// The URL to connect to with <see cref="UserName"/> and <see cref="Password"/> folded into its user info, for players
    /// (ExoPlayer, Media Foundation, GStreamer) that only read credentials from the URL.
    /// </summary>
    public Uri? GetUriWithCredentials()
    {
        if (this.Uri is null || (this.UserName is null && this.Password is null))
            return this.Uri;

        var builder = new UriBuilder(this.Uri);
        if (this.UserName is not null)
            builder.UserName = System.Uri.EscapeDataString(this.UserName);

        if (this.Password is not null)
            builder.Password = System.Uri.EscapeDataString(this.Password);

        return builder.Uri;
    }

    /// <summary>The URL without credentials, so it can be shown in an error message or logged.</summary>
    public override string ToString()
    {
        if (this.Uri is null)
            return String.Empty;

        return String.IsNullOrEmpty(this.Uri.UserInfo)
            ? this.Uri.ToString()
            : new UriBuilder(this.Uri) { UserName = String.Empty, Password = String.Empty }.Uri.ToString();
    }

    /// <summary>Treat a <see cref="UriMediaSource"/> made by hand with an RTSP URL as an <see cref="RtspMediaSource"/>.</summary>
    internal static MediaSource? Normalize(MediaSource? source)
        => source is UriMediaSource { Uri: { } uri } && IsRtspUri(uri) ? new RtspMediaSource { Uri = uri } : source;
}


/// <summary>How an <see cref="RtspMediaSource"/>'s RTP packets travel.</summary>
public enum RtspTransport
{
    /// <summary>The player's default: UDP where it works, falling back to TCP where it doesn't.</summary>
    Auto,

    /// <summary>RTP interleaved on the RTSP TCP connection. Gets through NAT, VPNs and firewalls.</summary>
    Tcp,

    /// <summary>RTP over UDP. The lowest latency on a local network, and blocked by most NAT.</summary>
    Udp
}

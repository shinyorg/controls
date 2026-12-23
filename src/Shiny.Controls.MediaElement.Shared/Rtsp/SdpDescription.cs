using System.Globalization;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>The parts of an RTSP <c>DESCRIBE</c> answer (SDP, RFC 8866) a player needs: one entry per <c>m=</c> line.</summary>
sealed class SdpDescription
{
    /// <summary>The session-level <c>a=control</c>, or <c>null</c>.</summary>
    public string? Control { get; private set; }

    public List<SdpMedia> Media { get; } = [];

    public static SdpDescription Parse(string text)
    {
        var sdp = new SdpDescription();
        SdpMedia? current = null;

        var lines = text
            .Split('\n')
            .Select(l => l.TrimEnd('\r').Trim())
            .Where(l => l.Length > 2 && l[1] == '=');

        foreach (var line in lines)
        {
            var type = line[0];
            var value = line[2..];

            if (type == 'm')
            {
                current = SdpMedia.FromMediaLine(value);
                sdp.Media.Add(current);
            }
            else if (type == 'a')
            {
                ApplyAttribute(sdp, current, value);
            }
        }

        foreach (var media in sdp.Media)
            media.ApplyStaticPayloadDefaults();

        return sdp;
    }

    static void ApplyAttribute(SdpDescription sdp, SdpMedia? media, string attribute)
    {
        var colon = attribute.IndexOf(':');
        var name = colon < 0 ? attribute : attribute[..colon];
        var value = colon < 0 ? String.Empty : attribute[(colon + 1)..].Trim();

        if (name == "control")
        {
            if (media is null)
                sdp.Control = value;
            else
                media.Control = value;

            return;
        }

        if (media is null)
            return;

        switch (name)
        {
            case "rtpmap":
                media.ApplyRtpMap(value);
                break;

            case "fmtp":
                media.ApplyFmtp(value);
                break;
        }
    }

    /// <summary>
    /// Resolve a track's (or the session's) <c>a=control</c> against the base URL, the way RFC 2326 C.1.1 says:
    /// absolute as is, <c>*</c> or empty is the base itself, anything else is relative to the base.
    /// </summary>
    public static string ResolveControl(string baseUrl, string? control)
    {
        if (String.IsNullOrEmpty(control) || control == "*")
            return baseUrl;

        if (control.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase)
            || control.StartsWith("rtsps://", StringComparison.OrdinalIgnoreCase))
        {
            return control;
        }

        return baseUrl.EndsWith('/') ? baseUrl + control : baseUrl + "/" + control;
    }
}


/// <summary>One <c>m=</c> section of an SDP.</summary>
sealed class SdpMedia
{
    /// <summary><c>video</c>, <c>audio</c>, <c>application</c>…</summary>
    public required string Kind { get; init; }

    /// <summary>The first payload type the section offers.</summary>
    public int PayloadType { get; init; }

    /// <summary>The encoding name from <c>a=rtpmap</c>, upper-cased: <c>H264</c>, <c>H265</c>, <c>MPEG4-GENERIC</c>, <c>PCMU</c>…</summary>
    public string? Encoding { get; private set; }

    public int ClockRate { get; private set; }

    /// <summary>Audio channels from <c>a=rtpmap</c>; 1 when not given.</summary>
    public int Channels { get; private set; } = 1;

    public string? Control { get; set; }

    /// <summary>The <c>a=fmtp</c> parameters, keys case ignored.</summary>
    public Dictionary<string, string> Format { get; } = new(StringComparer.OrdinalIgnoreCase);

    internal static SdpMedia FromMediaLine(string value)
    {
        // m=<media> <port> <proto> <fmt> ...
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var payload = parts.Length > 3 && Int32.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pt) ? pt : -1;
        return new SdpMedia { Kind = parts.Length > 0 ? parts[0] : String.Empty, PayloadType = payload };
    }

    internal void ApplyRtpMap(string value)
    {
        // a=rtpmap:<pt> <encoding>/<clock>[/<channels>]
        var space = value.IndexOf(' ');
        if (space < 0 || !Int32.TryParse(value[..space], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pt) || pt != this.PayloadType)
            return;

        var parts = value[(space + 1)..].Trim().Split('/');
        this.Encoding = parts[0].ToUpperInvariant();

        if (parts.Length > 1 && Int32.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var clock))
            this.ClockRate = clock;

        if (parts.Length > 2 && Int32.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var channels) && channels > 0)
            this.Channels = channels;
    }

    internal void ApplyFmtp(string value)
    {
        // a=fmtp:<pt> key=value;key=value
        var space = value.IndexOf(' ');
        if (space < 0 || !Int32.TryParse(value[..space], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pt) || pt != this.PayloadType)
            return;

        var pairs = value[(space + 1)..]
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(p => p.Contains('='));

        foreach (var pair in pairs)
        {
            var eq = pair.IndexOf('=');
            this.Format[pair[..eq].Trim()] = pair[(eq + 1)..].Trim();
        }
    }

    // RFC 3551's static payload types need no rtpmap; cameras that send G.711 often leave it out.
    internal void ApplyStaticPayloadDefaults()
    {
        if (this.Encoding is not null)
            return;

        switch (this.PayloadType)
        {
            case 0:
                this.Encoding = "PCMU";
                this.ClockRate = 8000;
                break;

            case 8:
                this.Encoding = "PCMA";
                this.ClockRate = 8000;
                break;
        }
    }
}

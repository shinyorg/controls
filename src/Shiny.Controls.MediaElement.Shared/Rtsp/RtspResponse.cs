using System.Globalization;
using System.Text;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>An RTSP message read off the connection: a response, or (rarely) a request the server sends us.</summary>
sealed class RtspMessage
{
    readonly List<KeyValuePair<string, string>> headers = [];

    /// <summary>The first line, e.g. <c>RTSP/1.0 200 OK</c> or <c>GET_PARAMETER rtsp://… RTSP/1.0</c>.</summary>
    public required string StartLine { get; init; }

    public byte[] Body { get; set; } = [];

    /// <summary>Whether this is a response (starts with <c>RTSP/</c>) rather than a request from the server.</summary>
    public bool IsResponse => this.StartLine.StartsWith("RTSP/", StringComparison.Ordinal);

    /// <summary>The status code of a response, or 0 for a request.</summary>
    public int StatusCode
    {
        get
        {
            if (!this.IsResponse)
                return 0;

            var parts = this.StartLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 1 && Int32.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var code)
                ? code
                : 0;
        }
    }

    /// <summary>The reason phrase of a response (<c>OK</c>, <c>Unauthorized</c>…).</summary>
    public string Reason
    {
        get
        {
            var parts = this.StartLine.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 2 ? parts[2] : String.Empty;
        }
    }

    public int CSeq => Int32.TryParse(this["CSeq"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var cseq) ? cseq : -1;

    /// <summary>The first header of that name (case ignored), or <c>null</c>.</summary>
    public string? this[string name]
        => this.headers.FirstOrDefault(h => String.Equals(h.Key, name, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>Every header of that name: a camera can send <c>WWW-Authenticate</c> twice, Basic and Digest.</summary>
    public IEnumerable<string> GetAll(string name)
        => this.headers.Where(h => String.Equals(h.Key, name, StringComparison.OrdinalIgnoreCase)).Select(h => h.Value);

    public void Add(string name, string value) => this.headers.Add(new(name, value));

    public string BodyText => Encoding.UTF8.GetString(this.Body);

    /// <summary>Parse the header block (everything before the blank line), without the body.</summary>
    public static RtspMessage ParseHead(string head)
    {
        var lines = head.Split("\r\n");
        var message = new RtspMessage { StartLine = lines[0].Trim() };

        foreach (var line in lines.Skip(1).Where(l => l.Contains(':')))
        {
            var colon = line.IndexOf(':');
            message.Add(line[..colon].Trim(), line[(colon + 1)..].Trim());
        }

        return message;
    }
}

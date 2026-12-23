using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Shiny.Controls.Media.Rtsp;

/// <summary>
/// Answers an RTSP <c>401</c> challenge with Basic or Digest (RFC 2617, MD5, with or without <c>qop=auth</c>), the two
/// schemes IP cameras use. Digest is preferred when a camera offers both.
/// </summary>
sealed class RtspAuthenticator
{
    readonly string userName;
    readonly string password;
    readonly string scheme;
    readonly Dictionary<string, string> challenge;
    int nonceCount;

    RtspAuthenticator(string userName, string password, string scheme, Dictionary<string, string> challenge)
    {
        this.userName = userName;
        this.password = password;
        this.scheme = scheme;
        this.challenge = challenge;
    }

    public bool IsDigest => this.scheme == "Digest";

    /// <summary>Build an authenticator from a response's <c>WWW-Authenticate</c> headers, or <c>null</c> when none is usable.</summary>
    public static RtspAuthenticator? FromChallenges(IEnumerable<string> headers, string userName, string password)
    {
        var parsed = headers
            .Select(h => h.Trim())
            .Where(h => h.Length > 0)
            .Select(h =>
            {
                var space = h.IndexOf(' ');
                var name = space < 0 ? h : h[..space];
                var rest = space < 0 ? String.Empty : h[(space + 1)..];
                return (Scheme: name, Parameters: ParseParameters(rest));
            })
            .ToList();

        var digest = parsed.FirstOrDefault(p => String.Equals(p.Scheme, "Digest", StringComparison.OrdinalIgnoreCase));
        if (digest.Scheme is not null)
            return new RtspAuthenticator(userName, password, "Digest", digest.Parameters);

        var basic = parsed.FirstOrDefault(p => String.Equals(p.Scheme, "Basic", StringComparison.OrdinalIgnoreCase));
        return basic.Scheme is null ? null : new RtspAuthenticator(userName, password, "Basic", basic.Parameters);
    }

    /// <summary>The <c>Authorization</c> header value for one request.</summary>
    public string GetAuthorization(string method, string uri)
    {
        if (!this.IsDigest)
            return "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(this.userName + ":" + this.password));

        var realm = this.challenge.GetValueOrDefault("realm") ?? String.Empty;
        var nonce = this.challenge.GetValueOrDefault("nonce") ?? String.Empty;
        var opaque = this.challenge.GetValueOrDefault("opaque");
        var algorithm = this.challenge.GetValueOrDefault("algorithm");
        var qopOffered = this.challenge.GetValueOrDefault("qop");
        var useQop = qopOffered?.Split(',').Any(q => String.Equals(q.Trim(), "auth", StringComparison.OrdinalIgnoreCase)) == true;

        var ha1 = Md5Hex($"{this.userName}:{realm}:{this.password}");
        var ha2 = Md5Hex($"{method}:{uri}");

        var builder = new StringBuilder("Digest ");
        builder.Append(CultureInfo.InvariantCulture, $"username=\"{this.userName}\", realm=\"{realm}\", nonce=\"{nonce}\", uri=\"{uri}\"");

        if (useQop)
        {
            var nc = (++this.nonceCount).ToString("x8", CultureInfo.InvariantCulture);
            var cnonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
            var response = Md5Hex($"{ha1}:{nonce}:{nc}:{cnonce}:auth:{ha2}");
            builder.Append(CultureInfo.InvariantCulture, $", response=\"{response}\", qop=auth, nc={nc}, cnonce=\"{cnonce}\"");
        }
        else
        {
            builder.Append(CultureInfo.InvariantCulture, $", response=\"{Md5Hex($"{ha1}:{nonce}:{ha2}")}\"");
        }

        if (opaque is not null)
            builder.Append(CultureInfo.InvariantCulture, $", opaque=\"{opaque}\"");

        if (algorithm is not null)
            builder.Append(CultureInfo.InvariantCulture, $", algorithm={algorithm}");

        return builder.ToString();
    }

    internal static string Md5Hex(string value)
        => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    /// <summary>Parse <c>key="value", key=value, …</c>, where a quoted value may hold commas.</summary>
    internal static Dictionary<string, string> ParseParameters(string text)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var i = 0;

        while (i < text.Length)
        {
            while (i < text.Length && (text[i] == ',' || Char.IsWhiteSpace(text[i])))
                i++;

            var keyStart = i;
            while (i < text.Length && text[i] != '=' && text[i] != ',')
                i++;

            var key = text[keyStart..i].Trim();
            var value = String.Empty;

            if (i < text.Length && text[i] == '=')
            {
                i++;
                if (i < text.Length && text[i] == '"')
                {
                    i++;
                    var valueStart = i;
                    while (i < text.Length && text[i] != '"')
                        i++;

                    value = text[valueStart..i];
                    i++; // closing quote
                }
                else
                {
                    var valueStart = i;
                    while (i < text.Length && text[i] != ',')
                        i++;

                    value = text[valueStart..i].Trim();
                }
            }

            if (key.Length > 0)
                result[key] = value;
        }

        return result;
    }
}

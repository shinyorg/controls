using System.Globalization;

namespace Shiny.Controls.Media;

/// <summary>The speeds the transport bar's speed button steps through, and how it labels them. Shared by both hosts.</summary>
public static class MediaPlaybackRates
{
    /// <summary>The default speeds: 0.5×, 0.75×, 1×, 1.25×, 1.5× and 2×.</summary>
    public static IReadOnlyList<double> Default { get; } = [0.5, 0.75, 1, 1.25, 1.5, 2];

    /// <summary>
    /// The speed after <paramref name="current"/>: the next one up in <paramref name="rates"/>, wrapping around to the
    /// slowest after the fastest. A current speed that isn't in the list moves to the next one above it. Returns
    /// <paramref name="current"/> for an empty list.
    /// </summary>
    public static double Next(IEnumerable<double>? rates, double current)
    {
        var sorted = (rates ?? Default).Where(r => r > 0).Distinct().Order().ToArray();
        if (sorted.Length == 0)
            return current;

        // 1e-6: a rate that came back from a player as 1.2500001 still counts as 1.25
        var higher = sorted.Where(r => r > current + 1e-6).ToArray();
        return higher.Length > 0 ? higher[0] : sorted[0];
    }

    /// <summary>The button label for <paramref name="rate"/>: "1×", "1.5×", "0.75×" (in <paramref name="culture"/>'s digits and separator).</summary>
    public static string Format(double rate, CultureInfo? culture = null)
        => rate.ToString("0.##", culture ?? CultureInfo.CurrentCulture) + "×";
}

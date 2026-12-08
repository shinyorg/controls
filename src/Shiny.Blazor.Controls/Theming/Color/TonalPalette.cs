using System.Collections.Concurrent;

namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// Every tone of one hue at one chroma: tone 0 is black, 100 is white, and each tone in between
/// keeps the hue and as much of the chroma as sRGB allows.
/// </summary>
public sealed class TonalPalette
{
    readonly ConcurrentDictionary<int, Hct> cache = new();

    TonalPalette(double hue, double chroma)
    {
        this.Hue = ColorMath.SanitizeDegrees(hue);
        this.Chroma = chroma;
    }

    public double Hue { get; }

    /// <summary>The chroma asked for; individual tones may fall short of it where sRGB runs out.</summary>
    public double Chroma { get; }


    public static TonalPalette FromHueAndChroma(double hue, double chroma) => new(hue, chroma);

    public static TonalPalette FromHct(Hct hct) => new(hct.Hue, hct.Chroma);


    /// <summary>The colour at this tone (fractional tones are kept to two decimals).</summary>
    public Hct GetHct(double tone)
    {
        var key = (int)Math.Round(tone * 100.0);
        return this.cache.GetOrAdd(key, k => Hct.From(this.Hue, this.Chroma, k / 100.0));
    }

    /// <summary>The colour at this tone as 0xAARRGGBB.</summary>
    public int Tone(double tone) => this.GetHct(tone).Argb;
}

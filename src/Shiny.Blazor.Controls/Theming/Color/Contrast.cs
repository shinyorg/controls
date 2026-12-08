namespace Shiny.Blazor.Controls.Theming;

/// <summary>WCAG contrast, expressed over tones (L*) rather than colours.</summary>
static class Contrast
{
    public static double RatioOfYs(double y1, double y2)
    {
        var lighter = Math.Max(y1, y2);
        var darker = lighter == y2 ? y1 : y2;
        return (lighter + 5.0) / (darker + 5.0);
    }

    public static double RatioOfTones(double toneA, double toneB)
        => RatioOfYs(ColorMath.YFromLstar(Math.Clamp(toneA, 0, 100)), ColorMath.YFromLstar(Math.Clamp(toneB, 0, 100)));

    /// <summary>WCAG ratio of two sRGB colours.</summary>
    public static double RatioOfArgb(int a, int b)
        => RatioOfYs(ColorMath.XyzFromArgb(a).Y, ColorMath.XyzFromArgb(b).Y);


    /// <summary>A tone at least <paramref name="ratio"/> lighter than <paramref name="tone"/>, or -1 when none exists.</summary>
    public static double Lighter(double tone, double ratio)
    {
        if (tone < 0.0 || tone > 100.0)
            return -1.0;

        var darkY = ColorMath.YFromLstar(tone);
        var lightY = ratio * (darkY + 5.0) - 5.0;
        var realContrast = RatioOfYs(lightY, darkY);
        var delta = Math.Abs(realContrast - ratio);

        if (realContrast < ratio && delta > 0.04)
            return -1.0;

        var value = ColorMath.LstarFromY(lightY) + 0.4;
        return value < 0 || value > 100 ? -1.0 : value;
    }

    /// <summary>A tone at least <paramref name="ratio"/> darker than <paramref name="tone"/>, or -1 when none exists.</summary>
    public static double Darker(double tone, double ratio)
    {
        if (tone < 0.0 || tone > 100.0)
            return -1.0;

        var lightY = ColorMath.YFromLstar(tone);
        var darkY = (lightY + 5.0) / ratio - 5.0;
        var realContrast = RatioOfYs(lightY, darkY);
        var delta = Math.Abs(realContrast - ratio);

        if (realContrast < ratio && delta > 0.04)
            return -1.0;

        var value = ColorMath.LstarFromY(darkY) - 0.4;
        return value < 0 || value > 100 ? -1.0 : value;
    }

    public static double LighterUnsafe(double tone, double ratio)
    {
        var safe = Lighter(tone, ratio);
        return safe < 0.0 ? 100.0 : safe;
    }

    public static double DarkerUnsafe(double tone, double ratio)
    {
        var safe = Darker(tone, ratio);
        return safe < 0.0 ? 0.0 : safe;
    }
}


/// <summary>The contrast a role must reach against its background at contrast -1, 0, 0.5 and 1.</summary>
sealed record ContrastCurve(double Low, double Normal, double Medium, double High)
{
    public double Get(double contrastLevel) => contrastLevel switch
    {
        <= -1.0 => this.Low,
        < 0.0 => ColorMath.Lerp(this.Low, this.Normal, contrastLevel + 1.0),
        < 0.5 => ColorMath.Lerp(this.Normal, this.Medium, contrastLevel / 0.5),
        < 1.0 => ColorMath.Lerp(this.Medium, this.High, (contrastLevel - 0.5) / 0.5),
        _ => this.High
    };
}


enum TonePolarity { Darker, Lighter, Nearer, Farther }


/// <summary>Two roles that must stay at least <see cref="Delta"/> tones apart (a container and its accent).</summary>
sealed record ToneDeltaPair(DynamicColor RoleA, DynamicColor RoleB, double Delta, TonePolarity Polarity, bool StayTogether);


/// <summary>Hues people reliably dislike (the bilious yellow-greens), nudged to a lighter tone.</summary>
static class DislikeAnalyzer
{
    public static bool IsDisliked(Hct hct)
    {
        var huePasses = Math.Round(hct.Hue) >= 90.0 && Math.Round(hct.Hue) <= 111.0;
        var chromaPasses = Math.Round(hct.Chroma) > 16.0;
        var tonePasses = Math.Round(hct.Tone) < 65.0;
        return huePasses && chromaPasses && tonePasses;
    }

    public static Hct FixIfDisliked(Hct hct) => IsDisliked(hct) ? Hct.From(hct.Hue, hct.Chroma, 70.0) : hct;
}

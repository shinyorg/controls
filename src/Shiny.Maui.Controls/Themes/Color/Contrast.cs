namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// WCAG contrast ratios, computed from tones (L*) rather than from colours.
/// </summary>
/// <remarks>
/// A port of material-color-utilities' <c>Contrast</c>. Because tone is L*, the ratio between two
/// colours is a function of their tones alone, which lets a scheme solve for "the tone that clears
/// 4.5:1 against this background" without knowing either colour's hue.
/// </remarks>
public static class Contrast
{
    /// <summary>The WCAG ratio between two relative luminances (0–100).</summary>
    public static double RatioOfYs(double y1, double y2)
    {
        var lighter = Math.Max(y1, y2);
        var darker = lighter == y2 ? y1 : y2;
        return (lighter + 5.0) / (darker + 5.0);
    }

    /// <summary>The WCAG ratio between two tones.</summary>
    public static double RatioOfTones(double toneA, double toneB)
    {
        toneA = Math.Clamp(toneA, 0.0, 100.0);
        toneB = Math.Clamp(toneB, 0.0, 100.0);
        return RatioOfYs(ColorMath.YFromLstar(toneA), ColorMath.YFromLstar(toneB));
    }

    /// <summary>The WCAG ratio between two colours (alpha ignored).</summary>
    public static double Ratio(Microsoft.Maui.Graphics.Color a, Microsoft.Maui.Graphics.Color b)
        => RatioOfTones(ColorMath.LstarFromArgb(a.ToArgb()), ColorMath.LstarFromArgb(b.ToArgb()));

    /// <summary>A tone at or above <paramref name="tone"/> with at least <paramref name="ratio"/>, or -1 if none exists.</summary>
    public static double Lighter(double tone, double ratio)
    {
        if (tone < 0.0 || tone > 100.0)
            return -1.0;

        var darkY = ColorMath.YFromLstar(tone);
        var lightY = (ratio * (darkY + 5.0)) - 5.0;
        var realContrast = RatioOfYs(lightY, darkY);
        var delta = Math.Abs(realContrast - ratio);
        if (realContrast < ratio && delta > 0.04)
            return -1.0;

        // Nudged past the exact answer: the tone round-trips through 8-bit sRGB, and landing on the
        // boundary would fail the ratio by a rounding error about half the time.
        var value = ColorMath.LstarFromY(lightY) + 0.4;
        return value < 0 || value > 100 ? -1.0 : value;
    }

    /// <summary>A tone at or below <paramref name="tone"/> with at least <paramref name="ratio"/>, or -1 if none exists.</summary>
    public static double Darker(double tone, double ratio)
    {
        if (tone < 0.0 || tone > 100.0)
            return -1.0;

        var lightY = ColorMath.YFromLstar(tone);
        var darkY = ((lightY + 5.0) / ratio) - 5.0;
        var realContrast = RatioOfYs(lightY, darkY);
        var delta = Math.Abs(realContrast - ratio);
        if (realContrast < ratio && delta > 0.04)
            return -1.0;

        var value = ColorMath.LstarFromY(darkY) - 0.4;
        return value < 0 || value > 100 ? -1.0 : value;
    }

    /// <summary><see cref="Lighter"/>, or 100 when nothing lighter is enough.</summary>
    public static double LighterUnsafe(double tone, double ratio)
    {
        var safe = Lighter(tone, ratio);
        return safe < 0.0 ? 100.0 : safe;
    }

    /// <summary><see cref="Darker"/>, or 0 when nothing darker is enough.</summary>
    public static double DarkerUnsafe(double tone, double ratio)
    {
        var safe = Darker(tone, ratio);
        return safe < 0.0 ? 0.0 : safe;
    }
}


/// <summary>
/// The contrast ratio a role must meet, as a function of the scheme's contrast level.
/// </summary>
/// <remarks>
/// Four anchor ratios — at contrast -1 (reduced), 0 (standard), 0.5 (medium) and 1 (high) — linearly
/// interpolated between. This is how one scheme definition serves all contrast levels: the role
/// keeps its preferred tone while that tone clears the curve, and moves away from its background
/// only as far as it has to when it does not.
/// </remarks>
readonly record struct ContrastCurve(double Low, double Normal, double Medium, double High)
{
    public double Get(double contrastLevel)
    {
        if (contrastLevel <= -1.0)
            return this.Low;
        if (contrastLevel < 0.0)
            return ColorMath.Lerp(this.Low, this.Normal, (contrastLevel + 1) / 1);
        if (contrastLevel < 0.5)
            return ColorMath.Lerp(this.Normal, this.Medium, contrastLevel / 0.5);
        if (contrastLevel < 1.0)
            return ColorMath.Lerp(this.Medium, this.High, (contrastLevel - 0.5) / 0.5);
        return this.High;
    }
}


/// <summary>
/// Hues people reliably find unpleasant — the dark yellow-greens of bile and mould — and the fix.
/// </summary>
/// <remarks>A port of material-color-utilities' <c>DislikeAnalyzer</c>, used by the Fidelity and Content variants.</remarks>
static class DislikeAnalyzer
{
    public static bool IsDisliked(Hct hct)
    {
        var huePasses = Math.Round(hct.Hue) >= 90.0 && Math.Round(hct.Hue) <= 111.0;
        var chromaPasses = Math.Round(hct.Chroma) > 16.0;
        var tonePasses = Math.Round(hct.Tone) < 65.0;
        return huePasses && chromaPasses && tonePasses;
    }

    /// <summary>Lightens a disliked colour to tone 70, where the same hue reads as a pleasant yellow-green.</summary>
    public static Hct FixIfDisliked(Hct hct) => IsDisliked(hct) ? Hct.From(hct.Hue, hct.Chroma, 70.0) : hct;
}


/// <summary>
/// Colour temperature: orders hues from cold (blue) to warm (orange) so a scheme can pick an
/// analogous accent that keeps the source colour's character.
/// </summary>
/// <remarks>A port of material-color-utilities' <c>TemperatureCache</c> (analogous colours only), used by the Fidelity and Content variants.</remarks>
sealed class TemperatureCache
{
    readonly Hct input;
    readonly Hct[] hctsByHue;
    readonly Dictionary<Hct, double> tempsByHct = new();
    readonly Hct coldest;
    readonly Hct warmest;

    public TemperatureCache(Hct input)
    {
        this.input = input;
        this.hctsByHue = new Hct[361];
        for (var hue = 0; hue <= 360; hue++)
            this.hctsByHue[hue] = Hct.From(hue, input.Chroma, input.Tone);

        var all = this.hctsByHue.Append(input).ToList();
        foreach (var hct in all)
            this.tempsByHct[hct] = RawTemperature(hct);

        var byTemp = all.OrderBy(h => this.tempsByHct[h]).ToList();
        this.coldest = byTemp[0];
        this.warmest = byTemp[^1];
    }

    static double RawTemperature(Hct color)
    {
        var lab = ColorMath.LabFromArgb(color.ToArgb());
        var hue = ColorMath.SanitizeDegrees(Math.Atan2(lab[2], lab[1]) * 180.0 / Math.PI);
        var chroma = Math.Sqrt((lab[1] * lab[1]) + (lab[2] * lab[2]));
        return -0.5 + (0.02 * Math.Pow(chroma, 1.07) * Math.Cos(ColorMath.SanitizeDegrees(hue - 50.0) * Math.PI / 180.0));
    }

    double RelativeTemperature(Hct hct)
    {
        var range = this.tempsByHct[this.warmest] - this.tempsByHct[this.coldest];
        var differenceFromColdest = this.tempsByHct[hct] - this.tempsByHct[this.coldest];
        return range == 0.0 ? 0.5 : differenceFromColdest / range;
    }

    public IReadOnlyList<Hct> GetAnalogousColors(int count, int divisions)
    {
        var startHue = (int)Math.Round(this.input.Hue) % 361;
        var startHct = this.hctsByHue[startHue];
        var lastTemp = this.RelativeTemperature(startHct);

        var allColors = new List<Hct> { startHct };

        var absoluteTotalTempDelta = 0.0;
        for (var i = 0; i < 360; i++)
        {
            var hue = (int)ColorMath.SanitizeDegrees(startHue + i);
            var temp = this.RelativeTemperature(this.hctsByHue[hue]);
            absoluteTotalTempDelta += Math.Abs(temp - lastTemp);
            lastTemp = temp;
        }

        var hueAddend = 1;
        var tempStep = absoluteTotalTempDelta / divisions;
        var totalTempDelta = 0.0;
        lastTemp = this.RelativeTemperature(startHct);

        while (allColors.Count < divisions)
        {
            var hue = (int)ColorMath.SanitizeDegrees(startHue + hueAddend);
            var hct = this.hctsByHue[hue];
            var temp = this.RelativeTemperature(hct);
            totalTempDelta += Math.Abs(temp - lastTemp);

            var desired = allColors.Count * tempStep;
            var indexSatisfied = totalTempDelta >= desired;
            var indexAddend = 1;
            while (indexSatisfied && allColors.Count < divisions)
            {
                allColors.Add(hct);
                desired = (allColors.Count + indexAddend) * tempStep;
                indexSatisfied = totalTempDelta >= desired;
                indexAddend++;
            }

            lastTemp = temp;
            hueAddend++;

            if (hueAddend > 360)
            {
                while (allColors.Count < divisions)
                    allColors.Add(hct);
            }
        }

        var answers = new List<Hct> { this.input };

        var ccwCount = (int)Math.Floor((count - 1) / 2.0);
        for (var i = 1; i < ccwCount + 1; i++)
        {
            var index = 0 - i;
            while (index < 0)
                index = allColors.Count + index;
            if (index >= allColors.Count)
                index %= allColors.Count;
            answers.Insert(0, allColors[index]);
        }

        var cwCount = count - ccwCount - 1;
        for (var i = 1; i < cwCount + 1; i++)
        {
            var index = i;
            if (index >= allColors.Count)
                index %= allColors.Count;
            answers.Add(allColors[index]);
        }

        return answers;
    }
}

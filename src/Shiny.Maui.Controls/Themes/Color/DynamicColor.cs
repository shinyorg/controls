namespace Shiny.Maui.Controls.Themes;

/// <summary>Which of a tone-delta pair sits nearer the background.</summary>
enum TonePolarity { Darker, Lighter, Nearer, Farther }

/// <summary>
/// Two roles that must stay at least <see cref="Delta"/> tones apart — an accent and its container,
/// or a fixed colour and its dim twin — so that raising contrast cannot collapse them into one colour.
/// </summary>
sealed record ToneDeltaPair(DynamicColor RoleA, DynamicColor RoleB, double Delta, TonePolarity Polarity, bool StayTogether);


/// <summary>
/// One colour role, defined by rules rather than by a value.
/// </summary>
/// <remarks>
/// A port of material-color-utilities' <c>DynamicColor</c>. <see cref="GetTone"/> is the whole
/// algorithm: start from the preferred tone; if it does not clear the contrast curve against the
/// background, move to the nearest tone that does (lighter or darker, whichever the background
/// favours); keep a tone-delta pair apart; and keep "background" roles out of the 50–59 band, where
/// neither black nor white text reaches 4.5:1 on them.
/// </remarks>
sealed class DynamicColor
{
    public required string Name { get; init; }
    public required Func<DynamicScheme, TonalPalette> Palette { get; init; }
    public required Func<DynamicScheme, double> Tone { get; init; }
    public bool IsBackground { get; init; }
    public Func<DynamicScheme, DynamicColor>? Background { get; init; }
    public Func<DynamicScheme, DynamicColor>? SecondBackground { get; init; }
    public ContrastCurve? Curve { get; init; }
    public Func<DynamicScheme, ToneDeltaPair>? ToneDeltaPair { get; init; }

    public Hct GetHct(DynamicScheme scheme) => this.Palette(scheme).GetHct(this.GetTone(scheme));

    public double GetTone(DynamicScheme scheme)
    {
        if (!scheme.TryGetCachedTone(this.Name, out var tone))
        {
            tone = this.ComputeTone(scheme);
            scheme.CacheTone(this.Name, tone);
        }

        return tone;
    }

    double ComputeTone(DynamicScheme scheme)
    {
        var decreasingContrast = scheme.ContrastLevel < 0;

        if (this.ToneDeltaPair is not null)
            return this.ComputePairedTone(scheme, decreasingContrast);

        var answer = this.Tone(scheme);
        if (this.Background is null || this.Curve is not { } curve)
            return answer;

        var bgTone = this.Background(scheme).GetTone(scheme);
        var desiredRatio = curve.Get(scheme.ContrastLevel);

        if (Contrast.RatioOfTones(bgTone, answer) < desiredRatio)
            answer = ForegroundTone(bgTone, desiredRatio);

        if (decreasingContrast)
            answer = ForegroundTone(bgTone, desiredRatio);

        if (this.IsBackground && answer >= 50 && answer < 60)
            answer = Contrast.RatioOfTones(49, bgTone) >= desiredRatio ? 49 : 60;

        if (this.SecondBackground is null)
            return answer;

        // Two backgrounds (an on-fixed ink sits on both fixed and fixed-dim): the tone has to clear
        // both, so solve against the lighter one going up and the darker one going down.
        var bgTone1 = this.Background(scheme).GetTone(scheme);
        var bgTone2 = this.SecondBackground(scheme).GetTone(scheme);
        var upper = Math.Max(bgTone1, bgTone2);
        var lower = Math.Min(bgTone1, bgTone2);

        if (Contrast.RatioOfTones(upper, answer) >= desiredRatio && Contrast.RatioOfTones(lower, answer) >= desiredRatio)
            return answer;

        var lightOption = Contrast.Lighter(upper, desiredRatio);
        var darkOption = Contrast.Darker(lower, desiredRatio);
        var available = new List<double>();
        if (lightOption != -1)
            available.Add(lightOption);
        if (darkOption != -1)
            available.Add(darkOption);

        var prefersLight = TonePrefersLightForeground(bgTone1) || TonePrefersLightForeground(bgTone2);
        if (prefersLight)
            return lightOption < 0 ? 100 : lightOption;
        if (available.Count == 1)
            return available[0];
        return darkOption < 0 ? 0 : darkOption;
    }

    double ComputePairedTone(DynamicScheme scheme, bool decreasingContrast)
    {
        var pair = this.ToneDeltaPair!(scheme);
        var bgTone = this.Background!(scheme).GetTone(scheme);

        var aIsNearer = pair.Polarity == TonePolarity.Nearer
            || (pair.Polarity == TonePolarity.Lighter && !scheme.IsDark)
            || (pair.Polarity == TonePolarity.Darker && scheme.IsDark);
        var nearer = aIsNearer ? pair.RoleA : pair.RoleB;
        var farther = aIsNearer ? pair.RoleB : pair.RoleA;
        var amNearer = this.Name == nearer.Name;
        var expansionDir = scheme.IsDark ? 1 : -1;
        var delta = pair.Delta;

        var nContrast = nearer.Curve!.Value.Get(scheme.ContrastLevel);
        var fContrast = farther.Curve!.Value.Get(scheme.ContrastLevel);

        var nInitialTone = nearer.Tone(scheme);
        var nTone = Contrast.RatioOfTones(bgTone, nInitialTone) >= nContrast ? nInitialTone : ForegroundTone(bgTone, nContrast);
        var fInitialTone = farther.Tone(scheme);
        var fTone = Contrast.RatioOfTones(bgTone, fInitialTone) >= fContrast ? fInitialTone : ForegroundTone(bgTone, fContrast);

        if (decreasingContrast)
        {
            nTone = ForegroundTone(bgTone, nContrast);
            fTone = ForegroundTone(bgTone, fContrast);
        }

        if ((fTone - nTone) * expansionDir < delta)
        {
            fTone = Math.Clamp(nTone + (delta * expansionDir), 0, 100);
            if ((fTone - nTone) * expansionDir < delta)
                nTone = Math.Clamp(fTone - (delta * expansionDir), 0, 100);
        }

        // Neither of the pair may land in the 50-59 dead band.
        if (nTone >= 50 && nTone < 60)
        {
            if (expansionDir > 0)
            {
                nTone = 60;
                fTone = Math.Max(fTone, nTone + (delta * expansionDir));
            }
            else
            {
                nTone = 49;
                fTone = Math.Min(fTone, nTone + (delta * expansionDir));
            }
        }
        else if (fTone >= 50 && fTone < 60)
        {
            if (pair.StayTogether)
            {
                if (expansionDir > 0)
                {
                    nTone = 60;
                    fTone = Math.Max(fTone, nTone + (delta * expansionDir));
                }
                else
                {
                    nTone = 49;
                    fTone = Math.Min(fTone, nTone + (delta * expansionDir));
                }
            }
            else
            {
                fTone = expansionDir > 0 ? 60 : 49;
            }
        }

        return amNearer ? nTone : fTone;
    }

    /// <summary>Tones below 60 read best with light text; 60 and up with dark.</summary>
    public static bool TonePrefersLightForeground(double tone) => Math.Round(tone) < 60;

    /// <summary>The tone, lighter or darker, that reaches <paramref name="ratio"/> against <paramref name="bgTone"/>.</summary>
    public static double ForegroundTone(double bgTone, double ratio)
    {
        var lighterTone = Contrast.LighterUnsafe(bgTone, ratio);
        var darkerTone = Contrast.DarkerUnsafe(bgTone, ratio);
        var lighterRatio = Contrast.RatioOfTones(lighterTone, bgTone);
        var darkerRatio = Contrast.RatioOfTones(darkerTone, bgTone);

        if (TonePrefersLightForeground(bgTone))
        {
            var negligibleDifference = Math.Abs(lighterRatio - darkerRatio) < 0.1 && lighterRatio < ratio && darkerRatio < ratio;
            return lighterRatio >= ratio || lighterRatio >= darkerRatio || negligibleDifference ? lighterTone : darkerTone;
        }

        return darkerRatio >= ratio || darkerRatio >= lighterRatio ? darkerTone : lighterTone;
    }
}

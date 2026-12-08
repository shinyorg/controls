namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// One colour role: which palette it comes from, the tone it would like, what it sits on and how
/// much contrast it needs against that at each contrast level. Resolving it against a scheme
/// yields a concrete tone that meets the contrast.
/// </summary>
sealed class DynamicColor
{
    public required string Name { get; init; }
    public required Func<DynamicScheme, TonalPalette> Palette { get; init; }
    public required Func<DynamicScheme, double> Tone { get; init; }
    public bool IsBackground { get; init; }
    public Func<DynamicScheme, DynamicColor?>? Background { get; init; }
    public Func<DynamicScheme, DynamicColor?>? SecondBackground { get; init; }
    public ContrastCurve? Curve { get; init; }
    public Func<DynamicScheme, ToneDeltaPair?>? Pair { get; init; }


    public Hct GetHct(DynamicScheme scheme) => this.Palette(scheme).GetHct(this.GetTone(scheme));

    public double GetTone(DynamicScheme scheme) => scheme.ResolveTone(this, () => this.ComputeTone(scheme));


    double ComputeTone(DynamicScheme scheme)
    {
        var decreasingContrast = scheme.ContrastLevel < 0;
        var pair = this.Pair?.Invoke(scheme);

        if (pair is not null)
            return this.ComputePairTone(scheme, pair, decreasingContrast);

        var answer = this.Tone(scheme);
        var background = this.Background?.Invoke(scheme);
        if (background is null || this.Curve is null)
            return answer;

        var bgTone = background.GetTone(scheme);
        var desiredRatio = this.Curve.Get(scheme.ContrastLevel);

        if (Contrast.RatioOfTones(bgTone, answer) < desiredRatio)
            answer = ForegroundTone(bgTone, desiredRatio);

        if (decreasingContrast)
            answer = ForegroundTone(bgTone, desiredRatio);

        // Tones 50..59 are the "awkward middle": too light for white text, too dark for black.
        if (this.IsBackground && answer >= 50 && answer < 60)
            answer = Contrast.RatioOfTones(49, bgTone) >= desiredRatio ? 49 : 60;

        var second = this.SecondBackground?.Invoke(scheme);
        if (second is null)
            return answer;

        var bgTone1 = background.GetTone(scheme);
        var bgTone2 = second.GetTone(scheme);
        var upper = Math.Max(bgTone1, bgTone2);
        var lower = Math.Min(bgTone1, bgTone2);

        if (Contrast.RatioOfTones(upper, answer) >= desiredRatio && Contrast.RatioOfTones(lower, answer) >= desiredRatio)
            return answer;

        var lightOption = Contrast.Lighter(upper, desiredRatio);
        var darkOption = Contrast.Darker(lower, desiredRatio);
        var availables = new List<double>();
        if (lightOption != -1)
            availables.Add(lightOption);

        if (darkOption != -1)
            availables.Add(darkOption);

        var prefersLight = TonePrefersLightForeground(bgTone1) || TonePrefersLightForeground(bgTone2);
        if (prefersLight)
            return lightOption < 0 ? 100 : lightOption;

        if (availables.Count == 1)
            return availables[0];

        return darkOption < 0 ? 0 : darkOption;
    }


    double ComputePairTone(DynamicScheme scheme, ToneDeltaPair pair, bool decreasingContrast)
    {
        var background = this.Background?.Invoke(scheme);
        var bgTone = background?.GetTone(scheme) ?? (scheme.IsDark ? 0 : 100);

        var aIsNearer =
            pair.Polarity == TonePolarity.Nearer ||
            (pair.Polarity == TonePolarity.Lighter && !scheme.IsDark) ||
            (pair.Polarity == TonePolarity.Darker && scheme.IsDark);

        var nearer = aIsNearer ? pair.RoleA : pair.RoleB;
        var farther = aIsNearer ? pair.RoleB : pair.RoleA;
        var amNearer = this.Name == nearer.Name;
        var expansionDir = scheme.IsDark ? 1.0 : -1.0;
        var delta = pair.Delta;

        var nContrast = nearer.Curve?.Get(scheme.ContrastLevel) ?? 1;
        var fContrast = farther.Curve?.Get(scheme.ContrastLevel) ?? 1;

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
            fTone = Math.Clamp(nTone + delta * expansionDir, 0, 100);
            if ((fTone - nTone) * expansionDir < delta)
                nTone = Math.Clamp(fTone - delta * expansionDir, 0, 100);
        }

        if (nTone >= 50 && nTone < 60)
        {
            if (expansionDir > 0)
            {
                nTone = 60;
                fTone = Math.Max(fTone, nTone + delta * expansionDir);
            }
            else
            {
                nTone = 49;
                fTone = Math.Min(fTone, nTone + delta * expansionDir);
            }
        }
        else if (fTone >= 50 && fTone < 60)
        {
            if (pair.StayTogether)
            {
                if (expansionDir > 0)
                {
                    nTone = 60;
                    fTone = Math.Max(fTone, nTone + delta * expansionDir);
                }
                else
                {
                    nTone = 49;
                    fTone = Math.Min(fTone, nTone + delta * expansionDir);
                }
            }
            else
            {
                fTone = expansionDir > 0 ? 60 : 49;
            }
        }

        return amNearer ? nTone : fTone;
    }


    /// <summary>The tone, lighter or darker, that best reaches <paramref name="ratio"/> against <paramref name="bgTone"/>.</summary>
    public static double ForegroundTone(double bgTone, double ratio)
    {
        var lighterTone = Contrast.LighterUnsafe(bgTone, ratio);
        var darkerTone = Contrast.DarkerUnsafe(bgTone, ratio);
        var lighterRatio = Contrast.RatioOfTones(lighterTone, bgTone);
        var darkerRatio = Contrast.RatioOfTones(darkerTone, bgTone);

        if (TonePrefersLightForeground(bgTone))
        {
            var negligibleDifference =
                Math.Abs(lighterRatio - darkerRatio) < 0.1 && lighterRatio < ratio && darkerRatio < ratio;

            return lighterRatio >= ratio || lighterRatio >= darkerRatio || negligibleDifference
                ? lighterTone
                : darkerTone;
        }

        return darkerRatio >= ratio || darkerRatio >= lighterRatio ? darkerTone : lighterTone;
    }

    public static bool TonePrefersLightForeground(double tone) => Math.Round(tone) < 60.0;
}

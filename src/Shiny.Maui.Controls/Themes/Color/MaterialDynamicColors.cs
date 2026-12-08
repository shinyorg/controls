namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// The rules for every colour role: M3's full set plus Shiny's five status families.
/// </summary>
/// <remarks>
/// A port of material-color-utilities' <c>MaterialDynamicColors</c>. Names match the
/// <c>ShinyThemeKeys.Color</c> constants, so a resolved scheme drops straight into a theme dictionary.
/// The definitions are built once and are stateless; each <see cref="DynamicScheme"/> caches its own
/// resolved tones.
/// </remarks>
static class MaterialDynamicColors
{
    static readonly Dictionary<string, DynamicColor> All = new(StringComparer.Ordinal);
    static readonly List<string> Order = [];

    public static IReadOnlyList<string> Names => Order;

    public static DynamicColor Get(string name) => All.TryGetValue(name, out var color)
        ? color
        : throw new ArgumentException($"'{name}' is not a colour role.", nameof(name));

    static bool IsMonochrome(DynamicScheme s) => s.Variant == SchemeVariant.Monochrome;

    static bool IsFidelity(DynamicScheme s) => s.Variant is SchemeVariant.Fidelity or SchemeVariant.Content;

    static DynamicColor HighestSurface(DynamicScheme s) => s.IsDark ? All["SurfaceBright"] : All["SurfaceDim"];

    static DynamicColor Add(DynamicColor color)
    {
        All[color.Name] = color;
        Order.Add(color.Name);
        return color;
    }

    static DynamicColor Ref(string name) => All[name];

    static MaterialDynamicColors()
    {
        // ---------------------------------------------------------------- surfaces
        Add(new DynamicColor { Name = "Background", Palette = s => s.Neutral, Tone = s => s.IsDark ? 6 : 98, IsBackground = true });
        Add(new DynamicColor
        {
            Name = "OnBackground", Palette = s => s.Neutral, Tone = s => s.IsDark ? 90 : 10,
            Background = _ => Ref("Background"), Curve = new(3, 3, 4.5, 7)
        });
        Add(new DynamicColor { Name = "Surface", Palette = s => s.Neutral, Tone = s => s.IsDark ? 6 : 98, IsBackground = true });
        Add(new DynamicColor
        {
            Name = "SurfaceDim", Palette = s => s.Neutral, IsBackground = true,
            Tone = s => s.IsDark ? 6 : new ContrastCurve(87, 87, 80, 75).Get(s.ContrastLevel)
        });
        Add(new DynamicColor
        {
            Name = "SurfaceBright", Palette = s => s.Neutral, IsBackground = true,
            Tone = s => s.IsDark ? new ContrastCurve(24, 24, 29, 34).Get(s.ContrastLevel) : 98
        });
        Add(new DynamicColor
        {
            Name = "SurfaceContainerLowest", Palette = s => s.Neutral, IsBackground = true,
            Tone = s => s.IsDark ? new ContrastCurve(4, 4, 2, 0).Get(s.ContrastLevel) : 100
        });
        Add(new DynamicColor
        {
            Name = "SurfaceContainerLow", Palette = s => s.Neutral, IsBackground = true,
            Tone = s => s.IsDark ? new ContrastCurve(10, 10, 11, 12).Get(s.ContrastLevel) : new ContrastCurve(96, 96, 96, 95).Get(s.ContrastLevel)
        });
        Add(new DynamicColor
        {
            Name = "SurfaceContainer", Palette = s => s.Neutral, IsBackground = true,
            Tone = s => s.IsDark ? new ContrastCurve(12, 12, 16, 20).Get(s.ContrastLevel) : new ContrastCurve(94, 94, 92, 90).Get(s.ContrastLevel)
        });
        Add(new DynamicColor
        {
            Name = "SurfaceContainerHigh", Palette = s => s.Neutral, IsBackground = true,
            Tone = s => s.IsDark ? new ContrastCurve(17, 17, 21, 25).Get(s.ContrastLevel) : new ContrastCurve(92, 92, 88, 85).Get(s.ContrastLevel)
        });
        Add(new DynamicColor
        {
            Name = "SurfaceContainerHighest", Palette = s => s.Neutral, IsBackground = true,
            Tone = s => s.IsDark ? new ContrastCurve(22, 22, 26, 30).Get(s.ContrastLevel) : new ContrastCurve(90, 90, 84, 80).Get(s.ContrastLevel)
        });
        Add(new DynamicColor
        {
            Name = "OnSurface", Palette = s => s.Neutral, Tone = s => s.IsDark ? 90 : 10,
            Background = HighestSurface, Curve = new(4.5, 7, 11, 21)
        });
        Add(new DynamicColor { Name = "SurfaceVariant", Palette = s => s.NeutralVariant, Tone = s => s.IsDark ? 30 : 90, IsBackground = true });
        Add(new DynamicColor
        {
            Name = "OnSurfaceVariant", Palette = s => s.NeutralVariant, Tone = s => s.IsDark ? 80 : 30,
            Background = HighestSurface, Curve = new(3, 4.5, 7, 11)
        });
        Add(new DynamicColor { Name = "InverseSurface", Palette = s => s.Neutral, Tone = s => s.IsDark ? 90 : 20 });
        Add(new DynamicColor
        {
            Name = "InverseOnSurface", Palette = s => s.Neutral, Tone = s => s.IsDark ? 20 : 95,
            Background = _ => Ref("InverseSurface"), Curve = new(4.5, 7, 11, 21)
        });
        Add(new DynamicColor
        {
            Name = "Outline", Palette = s => s.NeutralVariant, Tone = s => s.IsDark ? 60 : 50,
            Background = HighestSurface, Curve = new(1.5, 3, 4.5, 7)
        });
        Add(new DynamicColor
        {
            Name = "OutlineVariant", Palette = s => s.NeutralVariant, Tone = s => s.IsDark ? 30 : 80,
            Background = HighestSurface, Curve = new(1, 1, 3, 4.5)
        });
        Add(new DynamicColor { Name = "Shadow", Palette = s => s.Neutral, Tone = _ => 0 });
        Add(new DynamicColor { Name = "Scrim", Palette = s => s.Neutral, Tone = _ => 0 });
        Add(new DynamicColor { Name = "SurfaceTint", Palette = s => s.Primary, Tone = s => s.IsDark ? 80 : 40, IsBackground = true });

        // ---------------------------------------------------------------- primary
        Add(new DynamicColor
        {
            Name = "Primary", Palette = s => s.Primary, IsBackground = true,
            Tone = s => IsMonochrome(s) ? (s.IsDark ? 100 : 0) : (s.IsDark ? 80 : 40),
            Background = HighestSurface, Curve = new(3, 4.5, 7, 7),
            ToneDeltaPair = _ => new(Ref("PrimaryContainer"), Ref("Primary"), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "OnPrimary", Palette = s => s.Primary,
            Tone = s => IsMonochrome(s) ? (s.IsDark ? 10 : 90) : (s.IsDark ? 20 : 100),
            Background = _ => Ref("Primary"), Curve = new(4.5, 7, 11, 21)
        });
        Add(new DynamicColor
        {
            Name = "PrimaryContainer", Palette = s => s.Primary, IsBackground = true,
            Tone = s => IsFidelity(s) ? s.SourceColor.Tone : IsMonochrome(s) ? (s.IsDark ? 85 : 25) : (s.IsDark ? 30 : 90),
            Background = HighestSurface, Curve = new(1, 1, 3, 4.5),
            ToneDeltaPair = _ => new(Ref("PrimaryContainer"), Ref("Primary"), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "OnPrimaryContainer", Palette = s => s.Primary,
            Tone = s => IsFidelity(s)
                ? DynamicColor.ForegroundTone(Ref("PrimaryContainer").Tone(s), 4.5)
                : IsMonochrome(s) ? (s.IsDark ? 0 : 100) : (s.IsDark ? 90 : 30),
            Background = _ => Ref("PrimaryContainer"), Curve = new(3, 4.5, 7, 11)
        });
        Add(new DynamicColor
        {
            Name = "InversePrimary", Palette = s => s.Primary, Tone = s => s.IsDark ? 40 : 80,
            Background = _ => Ref("InverseSurface"), Curve = new(3, 4.5, 7, 7)
        });

        // ---------------------------------------------------------------- secondary
        Add(new DynamicColor
        {
            Name = "Secondary", Palette = s => s.Secondary, IsBackground = true, Tone = s => s.IsDark ? 80 : 40,
            Background = HighestSurface, Curve = new(3, 4.5, 7, 7),
            ToneDeltaPair = _ => new(Ref("SecondaryContainer"), Ref("Secondary"), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "OnSecondary", Palette = s => s.Secondary,
            Tone = s => IsMonochrome(s) ? (s.IsDark ? 10 : 100) : (s.IsDark ? 20 : 100),
            Background = _ => Ref("Secondary"), Curve = new(4.5, 7, 11, 21)
        });
        Add(new DynamicColor
        {
            Name = "SecondaryContainer", Palette = s => s.Secondary, IsBackground = true,
            Tone = s =>
            {
                var initialTone = s.IsDark ? 30.0 : 90.0;
                if (IsMonochrome(s))
                    return s.IsDark ? 30 : 85;
                if (!IsFidelity(s))
                    return initialTone;
                return FindDesiredChromaByTone(s.Secondary.Hue, s.Secondary.Chroma, initialTone, !s.IsDark);
            },
            Background = HighestSurface, Curve = new(1, 1, 3, 4.5),
            ToneDeltaPair = _ => new(Ref("SecondaryContainer"), Ref("Secondary"), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "OnSecondaryContainer", Palette = s => s.Secondary,
            Tone = s => IsMonochrome(s)
                ? (s.IsDark ? 90 : 10)
                : !IsFidelity(s) ? (s.IsDark ? 90 : 30) : DynamicColor.ForegroundTone(Ref("SecondaryContainer").Tone(s), 4.5),
            Background = _ => Ref("SecondaryContainer"), Curve = new(3, 4.5, 7, 11)
        });

        // ---------------------------------------------------------------- tertiary
        Add(new DynamicColor
        {
            Name = "Tertiary", Palette = s => s.Tertiary, IsBackground = true,
            Tone = s => IsMonochrome(s) ? (s.IsDark ? 90 : 25) : (s.IsDark ? 80 : 40),
            Background = HighestSurface, Curve = new(3, 4.5, 7, 7),
            ToneDeltaPair = _ => new(Ref("TertiaryContainer"), Ref("Tertiary"), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "OnTertiary", Palette = s => s.Tertiary,
            Tone = s => IsMonochrome(s) ? (s.IsDark ? 10 : 90) : (s.IsDark ? 20 : 100),
            Background = _ => Ref("Tertiary"), Curve = new(4.5, 7, 11, 21)
        });
        Add(new DynamicColor
        {
            Name = "TertiaryContainer", Palette = s => s.Tertiary, IsBackground = true,
            Tone = s =>
            {
                if (IsMonochrome(s))
                    return s.IsDark ? 60 : 49;
                if (!IsFidelity(s))
                    return s.IsDark ? 30 : 90;
                return DislikeAnalyzer.FixIfDisliked(s.Tertiary.GetHct(s.SourceColor.Tone)).Tone;
            },
            Background = HighestSurface, Curve = new(1, 1, 3, 4.5),
            ToneDeltaPair = _ => new(Ref("TertiaryContainer"), Ref("Tertiary"), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "OnTertiaryContainer", Palette = s => s.Tertiary,
            Tone = s => IsMonochrome(s)
                ? (s.IsDark ? 0 : 100)
                : !IsFidelity(s) ? (s.IsDark ? 90 : 30) : DynamicColor.ForegroundTone(Ref("TertiaryContainer").Tone(s), 4.5),
            Background = _ => Ref("TertiaryContainer"), Curve = new(3, 4.5, 7, 11)
        });

        // ---------------------------------------------------------------- error + Shiny status
        Family("Error", s => s.Error);
        Family("Success", s => s.Success);
        Family("Info", s => s.Info);
        Family("Warning", s => s.Warning);
        Family("Caution", s => s.Caution);
        Family("Critical", s => s.Critical);

        // ---------------------------------------------------------------- fixed
        Fixed("Primary", s => s.Primary, mono: (40, 30, 100, 90));
        Fixed("Secondary", s => s.Secondary, mono: (80, 70, 10, 25));
        Fixed("Tertiary", s => s.Tertiary, mono: (40, 30, 100, 90));
    }

    /// <summary>An accent family resolved like M3's error: role, on-role, container, on-container.</summary>
    static void Family(string name, Func<DynamicScheme, TonalPalette> palette)
    {
        var container = name + "Container";
        Add(new DynamicColor
        {
            Name = name, Palette = palette, IsBackground = true, Tone = s => s.IsDark ? 80 : 40,
            Background = HighestSurface, Curve = new(3, 4.5, 7, 7),
            ToneDeltaPair = _ => new(Ref(container), Ref(name), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "On" + name, Palette = palette, Tone = s => s.IsDark ? 20 : 100,
            Background = _ => Ref(name), Curve = new(4.5, 7, 11, 21)
        });
        Add(new DynamicColor
        {
            Name = container, Palette = palette, IsBackground = true, Tone = s => s.IsDark ? 30 : 90,
            Background = HighestSurface, Curve = new(1, 1, 3, 4.5),
            ToneDeltaPair = _ => new(Ref(container), Ref(name), 10, TonePolarity.Nearer, false)
        });
        Add(new DynamicColor
        {
            Name = "On" + container, Palette = palette,
            Tone = s => IsMonochrome(s) ? (s.IsDark ? 90 : 10) : (s.IsDark ? 90 : 30),
            Background = _ => Ref(container), Curve = new(3, 4.5, 7, 11)
        });
    }

    /// <summary>
    /// The fixed family: the same tones in light and dark, for surfaces that must not flip with the
    /// scheme (a brand strip, a media control over artwork).
    /// </summary>
    static void Fixed(string name, Func<DynamicScheme, TonalPalette> palette, (double Fixed, double Dim, double On, double OnVariant) mono)
    {
        var fixedName = name + "Fixed";
        var dimName = name + "FixedDim";

        Add(new DynamicColor
        {
            Name = fixedName, Palette = palette, IsBackground = true,
            Tone = s => IsMonochrome(s) ? mono.Fixed : 90,
            Background = HighestSurface, Curve = new(1, 1, 3, 4.5),
            ToneDeltaPair = _ => new(Ref(fixedName), Ref(dimName), 10, TonePolarity.Lighter, true)
        });
        Add(new DynamicColor
        {
            Name = dimName, Palette = palette, IsBackground = true,
            Tone = s => IsMonochrome(s) ? mono.Dim : 80,
            Background = HighestSurface, Curve = new(1, 1, 3, 4.5),
            ToneDeltaPair = _ => new(Ref(fixedName), Ref(dimName), 10, TonePolarity.Lighter, true)
        });
        Add(new DynamicColor
        {
            Name = "On" + fixedName, Palette = palette,
            Tone = s => IsMonochrome(s) ? mono.On : 10,
            Background = _ => Ref(dimName), SecondBackground = _ => Ref(fixedName), Curve = new(4.5, 7, 11, 21)
        });
        Add(new DynamicColor
        {
            Name = "On" + fixedName + "Variant", Palette = palette,
            Tone = s => IsMonochrome(s) ? mono.OnVariant : 30,
            Background = _ => Ref(dimName), SecondBackground = _ => Ref(fixedName), Curve = new(3, 4.5, 7, 11)
        });
    }

    /// <summary>
    /// The tone nearest <paramref name="tone"/> at which the palette holds its chroma — so a Fidelity
    /// secondary container keeps the seed's colourfulness instead of washing out at tone 90.
    /// </summary>
    static double FindDesiredChromaByTone(double hue, double chroma, double tone, bool byDecreasingTone)
    {
        var answer = tone;
        var closestToChroma = Hct.From(hue, chroma, tone);
        if (closestToChroma.Chroma < chroma)
        {
            var chromaPeak = closestToChroma.Chroma;
            var searching = true;
            while (searching && closestToChroma.Chroma < chroma)
            {
                answer += byDecreasingTone ? -1.0 : 1.0;
                var potential = Hct.From(hue, chroma, answer);
                if (chromaPeak > potential.Chroma || Math.Abs(potential.Chroma - chroma) < 0.4)
                {
                    searching = false;
                }
                else
                {
                    if (Math.Abs(potential.Chroma - chroma) < Math.Abs(closestToChroma.Chroma - chroma))
                        closestToChroma = potential;
                    chromaPeak = Math.Max(chromaPeak, potential.Chroma);
                }
            }
        }

        return answer;
    }
}

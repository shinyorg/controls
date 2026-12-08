namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// The Material 3 colour roles (2021 spec, with the 2024 on-container tones) plus Shiny's status
/// families, as <see cref="DynamicColor"/>s. Names are the CSS token suffixes:
/// <c>primary-container</c> is <c>--shiny-color-primary-container</c>.
/// </summary>
static class MaterialRoles
{
    static DynamicColor HighestSurface(DynamicScheme s) => s.IsDark ? SurfaceBright : SurfaceDim;

    static DynamicColor Neutral(string name, Func<DynamicScheme, double> tone, bool isBackground = true) => new()
    {
        Name = name,
        Palette = s => s.Neutral,
        Tone = tone,
        IsBackground = isBackground
    };


    // ---- surfaces ----------------------------------------------------------------------------

    public static readonly DynamicColor Background = Neutral("background", s => s.IsDark ? 6 : 98);

    public static readonly DynamicColor OnBackground = new()
    {
        Name = "on-background",
        Palette = s => s.Neutral,
        Tone = s => s.IsDark ? 90 : 10,
        Background = _ => Background,
        Curve = new(3, 3, 4.5, 7)
    };

    public static readonly DynamicColor Surface = Neutral("surface", s => s.IsDark ? 6 : 98);

    public static readonly DynamicColor SurfaceDim = Neutral(
        "surface-dim",
        s => s.IsDark ? 6 : new ContrastCurve(87, 87, 80, 75).Get(s.ContrastLevel));

    public static readonly DynamicColor SurfaceBright = Neutral(
        "surface-bright",
        s => s.IsDark ? new ContrastCurve(24, 24, 29, 34).Get(s.ContrastLevel) : 98);

    public static readonly DynamicColor SurfaceContainerLowest = Neutral(
        "surface-container-lowest",
        s => s.IsDark ? new ContrastCurve(4, 4, 2, 0).Get(s.ContrastLevel) : 100);

    public static readonly DynamicColor SurfaceContainerLow = Neutral(
        "surface-container-low",
        s => s.IsDark ? new ContrastCurve(10, 10, 11, 12).Get(s.ContrastLevel) : new ContrastCurve(96, 96, 96, 95).Get(s.ContrastLevel));

    public static readonly DynamicColor SurfaceContainer = Neutral(
        "surface-container",
        s => s.IsDark ? new ContrastCurve(12, 12, 16, 20).Get(s.ContrastLevel) : new ContrastCurve(94, 94, 92, 90).Get(s.ContrastLevel));

    public static readonly DynamicColor SurfaceContainerHigh = Neutral(
        "surface-container-high",
        s => s.IsDark ? new ContrastCurve(17, 17, 21, 25).Get(s.ContrastLevel) : new ContrastCurve(92, 92, 88, 85).Get(s.ContrastLevel));

    public static readonly DynamicColor SurfaceContainerHighest = Neutral(
        "surface-container-highest",
        s => s.IsDark ? new ContrastCurve(22, 22, 26, 30).Get(s.ContrastLevel) : new ContrastCurve(90, 90, 84, 80).Get(s.ContrastLevel));

    public static readonly DynamicColor OnSurface = new()
    {
        Name = "on-surface",
        Palette = s => s.Neutral,
        Tone = s => s.IsDark ? 90 : 10,
        Background = HighestSurface,
        Curve = new(4.5, 7, 11, 21)
    };

    public static readonly DynamicColor SurfaceVariant = new()
    {
        Name = "surface-variant",
        Palette = s => s.NeutralVariant,
        Tone = s => s.IsDark ? 30 : 90,
        IsBackground = true
    };

    public static readonly DynamicColor OnSurfaceVariant = new()
    {
        Name = "on-surface-variant",
        Palette = s => s.NeutralVariant,
        Tone = s => s.IsDark ? 80 : 30,
        Background = HighestSurface,
        Curve = new(3, 4.5, 7, 11)
    };

    public static readonly DynamicColor InverseSurface = Neutral("inverse-surface", s => s.IsDark ? 90 : 20);

    public static readonly DynamicColor InverseOnSurface = new()
    {
        Name = "inverse-on-surface",
        Palette = s => s.Neutral,
        Tone = s => s.IsDark ? 20 : 95,
        Background = _ => InverseSurface,
        Curve = new(4.5, 7, 11, 21)
    };

    public static readonly DynamicColor Outline = new()
    {
        Name = "outline",
        Palette = s => s.NeutralVariant,
        Tone = s => s.IsDark ? 60 : 50,
        Background = HighestSurface,
        Curve = new(1.5, 3, 4.5, 7)
    };

    public static readonly DynamicColor OutlineVariant = new()
    {
        Name = "outline-variant",
        Palette = s => s.NeutralVariant,
        Tone = s => s.IsDark ? 30 : 80,
        Background = HighestSurface,
        Curve = new(1, 1, 3, 4.5)
    };

    public static readonly DynamicColor Shadow = Neutral("shadow", _ => 0, false);
    public static readonly DynamicColor Scrim = Neutral("scrim", _ => 0, false);

    public static readonly DynamicColor SurfaceTint = new()
    {
        Name = "surface-tint",
        Palette = s => s.Primary,
        Tone = s => s.IsDark ? 80 : 40,
        IsBackground = true
    };


    // ---- primary -----------------------------------------------------------------------------

    public static readonly DynamicColor Primary = new()
    {
        Name = "primary",
        Palette = s => s.Primary,
        Tone = s => s.IsMonochrome ? (s.IsDark ? 100 : 0) : (s.IsDark ? 80 : 40),
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(3, 4.5, 7, 7),
        Pair = _ => new ToneDeltaPair(PrimaryContainer, Primary, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnPrimary = new()
    {
        Name = "on-primary",
        Palette = s => s.Primary,
        Tone = s => s.IsMonochrome ? (s.IsDark ? 10 : 90) : (s.IsDark ? 20 : 100),
        Background = _ => Primary,
        Curve = new(4.5, 7, 11, 21)
    };

    public static readonly DynamicColor PrimaryContainer = new()
    {
        Name = "primary-container",
        Palette = s => s.Primary,
        Tone = s => s.IsFidelity ? s.Source.Tone : s.IsMonochrome ? (s.IsDark ? 85 : 25) : (s.IsDark ? 30 : 90),
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(1, 1, 3, 4.5),
        Pair = _ => new ToneDeltaPair(PrimaryContainer, Primary, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnPrimaryContainer = new()
    {
        Name = "on-primary-container",
        Palette = s => s.Primary,
        Tone = s => s.IsFidelity
            ? DynamicColor.ForegroundTone(PrimaryContainer.GetTone(s), 4.5)
            : s.IsMonochrome ? (s.IsDark ? 0 : 100) : (s.IsDark ? 90 : 30),
        Background = _ => PrimaryContainer,
        Curve = new(3, 4.5, 7, 11)
    };

    public static readonly DynamicColor InversePrimary = new()
    {
        Name = "inverse-primary",
        Palette = s => s.Primary,
        Tone = s => s.IsDark ? 40 : 80,
        Background = _ => InverseSurface,
        Curve = new(3, 4.5, 7, 7)
    };


    // ---- secondary ---------------------------------------------------------------------------

    public static readonly DynamicColor Secondary = new()
    {
        Name = "secondary",
        Palette = s => s.Secondary,
        Tone = s => s.IsDark ? 80 : 40,
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(3, 4.5, 7, 7),
        Pair = _ => new ToneDeltaPair(SecondaryContainer, Secondary, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnSecondary = new()
    {
        Name = "on-secondary",
        Palette = s => s.Secondary,
        Tone = s => s.IsMonochrome ? (s.IsDark ? 10 : 100) : (s.IsDark ? 20 : 100),
        Background = _ => Secondary,
        Curve = new(4.5, 7, 11, 21)
    };

    public static readonly DynamicColor SecondaryContainer = new()
    {
        Name = "secondary-container",
        Palette = s => s.Secondary,
        Tone = s =>
        {
            var initialTone = s.IsDark ? 30.0 : 90.0;
            if (s.IsMonochrome)
                return s.IsDark ? 30 : 85;

            return s.IsFidelity
                ? FindDesiredChromaByTone(s.Secondary.Hue, s.Secondary.Chroma, initialTone, !s.IsDark)
                : initialTone;
        },
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(1, 1, 3, 4.5),
        Pair = _ => new ToneDeltaPair(SecondaryContainer, Secondary, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnSecondaryContainer = new()
    {
        Name = "on-secondary-container",
        Palette = s => s.Secondary,
        Tone = s => s.IsMonochrome
            ? (s.IsDark ? 90 : 10)
            : s.IsFidelity ? DynamicColor.ForegroundTone(SecondaryContainer.GetTone(s), 4.5) : (s.IsDark ? 90 : 30),
        Background = _ => SecondaryContainer,
        Curve = new(3, 4.5, 7, 11)
    };


    // ---- tertiary ----------------------------------------------------------------------------

    public static readonly DynamicColor Tertiary = new()
    {
        Name = "tertiary",
        Palette = s => s.Tertiary,
        Tone = s => s.IsMonochrome ? (s.IsDark ? 90 : 25) : (s.IsDark ? 80 : 40),
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(3, 4.5, 7, 7),
        Pair = _ => new ToneDeltaPair(TertiaryContainer, Tertiary, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnTertiary = new()
    {
        Name = "on-tertiary",
        Palette = s => s.Tertiary,
        Tone = s => s.IsMonochrome ? (s.IsDark ? 10 : 90) : (s.IsDark ? 20 : 100),
        Background = _ => Tertiary,
        Curve = new(4.5, 7, 11, 21)
    };

    public static readonly DynamicColor TertiaryContainer = new()
    {
        Name = "tertiary-container",
        Palette = s => s.Tertiary,
        Tone = s => s.IsMonochrome
            ? (s.IsDark ? 60 : 49)
            : s.IsFidelity
                ? DislikeAnalyzer.FixIfDisliked(s.Tertiary.GetHct(s.Source.Tone)).Tone
                : (s.IsDark ? 30 : 90),
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(1, 1, 3, 4.5),
        Pair = _ => new ToneDeltaPair(TertiaryContainer, Tertiary, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnTertiaryContainer = new()
    {
        Name = "on-tertiary-container",
        Palette = s => s.Tertiary,
        Tone = s => s.IsMonochrome
            ? (s.IsDark ? 0 : 100)
            : s.IsFidelity ? DynamicColor.ForegroundTone(TertiaryContainer.GetTone(s), 4.5) : (s.IsDark ? 90 : 30),
        Background = _ => TertiaryContainer,
        Curve = new(3, 4.5, 7, 11)
    };


    // ---- error -------------------------------------------------------------------------------

    public static readonly DynamicColor Error = new()
    {
        Name = "error",
        Palette = s => s.Error,
        Tone = s => s.IsDark ? 80 : 40,
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(3, 4.5, 7, 7),
        Pair = _ => new ToneDeltaPair(ErrorContainer, Error, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnError = new()
    {
        Name = "on-error",
        Palette = s => s.Error,
        Tone = s => s.IsDark ? 20 : 100,
        Background = _ => Error,
        Curve = new(4.5, 7, 11, 21)
    };

    public static readonly DynamicColor ErrorContainer = new()
    {
        Name = "error-container",
        Palette = s => s.Error,
        Tone = s => s.IsDark ? 30 : 90,
        IsBackground = true,
        Background = HighestSurface,
        Curve = new(1, 1, 3, 4.5),
        Pair = _ => new ToneDeltaPair(ErrorContainer, Error, 10, TonePolarity.Nearer, false)
    };

    public static readonly DynamicColor OnErrorContainer = new()
    {
        Name = "on-error-container",
        Palette = s => s.Error,
        Tone = s => s.IsMonochrome ? (s.IsDark ? 90 : 10) : (s.IsDark ? 90 : 30),
        Background = _ => ErrorContainer,
        Curve = new(3, 4.5, 7, 11)
    };


    // ---- fixed -------------------------------------------------------------------------------

    static (DynamicColor Fixed, DynamicColor Dim, DynamicColor On, DynamicColor OnVariant) FixedFamily(
        string name,
        Func<DynamicScheme, TonalPalette> palette,
        (double Fixed, double Dim, double On, double OnVariant) mono)
    {
        DynamicColor? fixedColor = null;
        DynamicColor? dim = null;

        fixedColor = new DynamicColor
        {
            Name = $"{name}-fixed",
            Palette = palette,
            Tone = s => s.IsMonochrome ? mono.Fixed : 90,
            IsBackground = true,
            Background = HighestSurface,
            Curve = new(1, 1, 3, 4.5),
            Pair = _ => new ToneDeltaPair(fixedColor!, dim!, 10, TonePolarity.Lighter, true)
        };

        dim = new DynamicColor
        {
            Name = $"{name}-fixed-dim",
            Palette = palette,
            Tone = s => s.IsMonochrome ? mono.Dim : 80,
            IsBackground = true,
            Background = HighestSurface,
            Curve = new(1, 1, 3, 4.5),
            Pair = _ => new ToneDeltaPair(fixedColor, dim!, 10, TonePolarity.Lighter, true)
        };

        var on = new DynamicColor
        {
            Name = $"on-{name}-fixed",
            Palette = palette,
            Tone = s => s.IsMonochrome ? mono.On : 10,
            Background = _ => dim,
            SecondBackground = _ => fixedColor,
            Curve = new(4.5, 7, 11, 21)
        };

        var onVariant = new DynamicColor
        {
            Name = $"on-{name}-fixed-variant",
            Palette = palette,
            Tone = s => s.IsMonochrome ? mono.OnVariant : 30,
            Background = _ => dim,
            SecondBackground = _ => fixedColor,
            Curve = new(3, 4.5, 7, 11)
        };

        return (fixedColor, dim, on, onVariant);
    }

    static readonly (DynamicColor Fixed, DynamicColor Dim, DynamicColor On, DynamicColor OnVariant) PrimaryFixed =
        FixedFamily("primary", s => s.Primary, (40, 30, 100, 90));

    static readonly (DynamicColor Fixed, DynamicColor Dim, DynamicColor On, DynamicColor OnVariant) SecondaryFixed =
        FixedFamily("secondary", s => s.Secondary, (80, 70, 10, 25));

    static readonly (DynamicColor Fixed, DynamicColor Dim, DynamicColor On, DynamicColor OnVariant) TertiaryFixed =
        FixedFamily("tertiary", s => s.Tertiary, (40, 30, 100, 90));


    // ---- Shiny status families ---------------------------------------------------------------

    /// <summary>
    /// The status colours keep their meaning whatever the seed: green is success in a purple app too.
    /// Each is an error-shaped family (accent 40/80, container 90/30) over a fixed hue.
    /// </summary>
    static DynamicColor[] StatusFamily(string name, string sourceHex)
    {
        var source = Hct.FromHex(sourceHex);
        var palette = TonalPalette.FromHueAndChroma(source.Hue, Math.Max(source.Chroma, 48));
        DynamicColor? accent = null;
        DynamicColor? container = null;

        accent = new DynamicColor
        {
            Name = name,
            Palette = _ => palette,
            Tone = s => s.IsDark ? 80 : 40,
            IsBackground = true,
            Background = HighestSurface,
            Curve = new(3, 4.5, 7, 7),
            Pair = _ => new ToneDeltaPair(container!, accent!, 10, TonePolarity.Nearer, false)
        };

        container = new DynamicColor
        {
            Name = $"{name}-container",
            Palette = _ => palette,
            Tone = s => s.IsDark ? 30 : 90,
            IsBackground = true,
            Background = HighestSurface,
            Curve = new(1, 1, 3, 4.5),
            Pair = _ => new ToneDeltaPair(container!, accent, 10, TonePolarity.Nearer, false)
        };

        var on = new DynamicColor
        {
            Name = $"on-{name}",
            Palette = _ => palette,
            Tone = s => s.IsDark ? 20 : 100,
            Background = _ => accent,
            Curve = new(4.5, 7, 11, 21)
        };

        var onContainer = new DynamicColor
        {
            Name = $"on-{name}-container",
            Palette = _ => palette,
            Tone = s => s.IsDark ? 90 : 30,
            Background = _ => container,
            Curve = new(3, 4.5, 7, 11)
        };

        return [accent, on, container, onContainer];
    }


    /// <summary>Every role a scheme resolves, in output order.</summary>
    public static readonly DynamicColor[] All =
    [
        Primary, OnPrimary, PrimaryContainer, OnPrimaryContainer, InversePrimary,
        Secondary, OnSecondary, SecondaryContainer, OnSecondaryContainer,
        Tertiary, OnTertiary, TertiaryContainer, OnTertiaryContainer,
        Error, OnError, ErrorContainer, OnErrorContainer,
        Background, OnBackground, Surface, OnSurface, SurfaceVariant, OnSurfaceVariant,
        SurfaceDim, SurfaceBright,
        SurfaceContainerLowest, SurfaceContainerLow, SurfaceContainer, SurfaceContainerHigh, SurfaceContainerHighest,
        SurfaceTint, Outline, OutlineVariant, Shadow, Scrim, InverseSurface, InverseOnSurface,
        PrimaryFixed.Fixed, PrimaryFixed.Dim, PrimaryFixed.On, PrimaryFixed.OnVariant,
        SecondaryFixed.Fixed, SecondaryFixed.Dim, SecondaryFixed.On, SecondaryFixed.OnVariant,
        TertiaryFixed.Fixed, TertiaryFixed.Dim, TertiaryFixed.On, TertiaryFixed.OnVariant,
        .. StatusFamily("success", "#00711C"),
        .. StatusFamily("info", "#0055D9"),
        .. StatusFamily("warning", "#9C4500"),
        .. StatusFamily("caution", "#B42800"),
        .. StatusFamily("critical", "#C20014")
    ];


    /// <summary>
    /// For Fidelity/Content secondary containers: walks the tone until the palette can actually show
    /// the chroma it asks for, so a vivid seed does not get a washed-out container.
    /// </summary>
    static double FindDesiredChromaByTone(double hue, double chroma, double tone, bool byDecreasingTone)
    {
        var answer = tone;
        var closest = Hct.From(hue, chroma, tone);

        if (closest.Chroma >= chroma)
            return answer;

        var chromaPeak = closest.Chroma;
        var searching = true;

        while (searching && closest.Chroma < chroma)
        {
            answer += byDecreasingTone ? -1.0 : 1.0;
            var potential = Hct.From(hue, chroma, answer);

            if (chromaPeak > potential.Chroma || Math.Abs(potential.Chroma - chroma) < 0.4 || answer <= 0 || answer >= 100)
            {
                searching = false;
            }
            else
            {
                if (Math.Abs(potential.Chroma - chroma) < Math.Abs(closest.Chroma - chroma))
                    closest = potential;

                chromaPeak = Math.Max(chromaPeak, potential.Chroma);
            }
        }

        return answer;
    }
}

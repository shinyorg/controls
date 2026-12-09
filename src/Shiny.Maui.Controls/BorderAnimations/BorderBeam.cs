using System.ComponentModel;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls;

/// <summary>
/// A card with a beam of light that travels endlessly around its border, in the style of Magic UI's
/// border beam - with optional multi-colour palettes, a glow, a breathing pulse and press/focus feedback.
/// </summary>
/// <example>
/// <code>
/// &lt;shiny:BorderBeam CornerRadius="16" BorderWidth="2" Padding="20"&gt;
///     &lt;Label Text="Upgrade to Pro" /&gt;
/// &lt;/shiny:BorderBeam&gt;
///
/// &lt;shiny:BorderBeam Palette="Spectrum" LengthRatio="0.45" InnerGlowSize="16" InnerGlowOpacity="0.5"
///                   OuterGlowSize="12" OuterGlowOpacity="0.35" PulseAmount="0.4"&gt;
///     &lt;Entry Placeholder="Ask anything" /&gt;
/// &lt;/shiny:BorderBeam&gt;
/// </code>
/// </example>
/// <remarks>
/// <para>
/// The beam is <see cref="Size"/> long (or <see cref="LengthRatio"/> of the lap), brightest at its head
/// in the first of its colours, shading through the rest and fading out at its tail. The colours are
/// <see cref="Colors"/> when set, else the <see cref="Palette"/>, else <see cref="ColorFrom"/> →
/// <see cref="ColorTo"/>.
/// </para>
/// <para>
/// With no content it is a plain overlay: lay a second one (<see cref="AnimatedBorder.TrackColor"/>
/// Transparent, <c>InputTransparent</c> True, <see cref="Reverse"/>d or with an
/// <see cref="InitialOffset"/>) over the first in a Grid for the double-beam look.
/// </para>
/// <para>
/// The outer glow is a halo around the whole card in the beam's head colour, drawn as the control's
/// <see cref="VisualElement.Shadow"/> - so it reaches outside the card. Once an outer glow has been
/// asked for, it takes over the control's shadow.
/// </para>
/// </remarks>
public class BorderBeam : AnimatedBorder
{
    /// <summary>How much brighter the glow gets while a button inside is pressed.</summary>
    internal const double PressBoost = 1.6;

    /// <summary>How much brighter the glow gets while something inside has focus.</summary>
    internal const double FocusBoost = 1.25;

    readonly HashSet<VisualElement> focused = [];
    readonly HashSet<VisualElement> pressed = [];
    Shadow? halo;

    public BorderBeam()
    {
        // Drawn, not bound, like the track: resolved through this element so a theme switch repaints.
        this.SetDynamicResource(ThemePrimaryProperty, ShinyThemeKeys.Color.Primary);
        this.SetDynamicResource(ThemeTertiaryProperty, ShinyThemeKeys.Color.Tertiary);

        this.DescendantAdded += (_, e) => this.Watch(e.Element);
        this.DescendantRemoved += (_, e) => this.Unwatch(e.Element);

        Infrastructure.StyleGuard.MarkReady(this, typeof(BorderBeam));
    }


    // ---------------------------------------------------------------------------------------------
    // Shape & motion
    // ---------------------------------------------------------------------------------------------

    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(BorderBeam), 50d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>How long the beam is, measured along the border. Default 50. Ignored while <see cref="LengthRatio"/> is above 0.</summary>
    public double Size
    {
        get => (double)this.GetValue(SizeProperty);
        set => this.SetValue(SizeProperty, value);
    }

    public static readonly BindableProperty LengthRatioProperty = BindableProperty.Create(
        nameof(LengthRatio), typeof(double), typeof(BorderBeam), 0d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>
    /// How much of the lap the beam covers, from 0 to 1 - it then grows and shrinks with the card. 0 (the
    /// default) uses the fixed <see cref="Size"/> instead.
    /// </summary>
    public double LengthRatio
    {
        get => (double)this.GetValue(LengthRatioProperty);
        set => this.SetValue(LengthRatioProperty, value);
    }

    public static readonly BindableProperty DurationProperty = BindableProperty.Create(
        nameof(Duration), typeof(TimeSpan), typeof(BorderBeam), TimeSpan.FromSeconds(6),
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>How long one lap takes. Default 6 seconds.</summary>
    public TimeSpan Duration
    {
        get => (TimeSpan)this.GetValue(DurationProperty);
        set => this.SetValue(DurationProperty, value);
    }

    public static readonly BindableProperty DelayProperty = BindableProperty.Create(
        nameof(Delay), typeof(TimeSpan), typeof(BorderBeam), TimeSpan.Zero,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>
    /// How far into its lap the beam already is when it appears - as in Magic UI, this is a head start
    /// rather than a wait, so the beam is never missing.
    /// </summary>
    public TimeSpan Delay
    {
        get => (TimeSpan)this.GetValue(DelayProperty);
        set => this.SetValue(DelayProperty, value);
    }

    public static readonly BindableProperty ReverseProperty = BindableProperty.Create(
        nameof(Reverse), typeof(bool), typeof(BorderBeam), false,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>Travels anticlockwise instead of clockwise.</summary>
    public bool Reverse
    {
        get => (bool)this.GetValue(ReverseProperty);
        set => this.SetValue(ReverseProperty, value);
    }

    public static readonly BindableProperty InitialOffsetProperty = BindableProperty.Create(
        nameof(InitialOffset), typeof(double), typeof(BorderBeam), 0d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>Where on the lap the beam starts, as a percentage (0-100) of the way round from the top-left.</summary>
    public double InitialOffset
    {
        get => (double)this.GetValue(InitialOffsetProperty);
        set => this.SetValue(InitialOffsetProperty, value);
    }

    public static readonly BindableProperty IsActiveProperty = BindableProperty.Create(
        nameof(IsActive), typeof(bool), typeof(BorderBeam), true,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>
    /// Whether the beam and its glow show at all. False leaves only the track - bind it to a busy or
    /// "thinking" state. Unlike <see cref="AnimatedBorder.IsRunning"/>, which freezes the beam in place.
    /// </summary>
    public bool IsActive
    {
        get => (bool)this.GetValue(IsActiveProperty);
        set => this.SetValue(IsActiveProperty, value);
    }


    // ---------------------------------------------------------------------------------------------
    // Colour
    // ---------------------------------------------------------------------------------------------

    public static readonly BindableProperty ColorFromProperty = BindableProperty.Create(
        nameof(ColorFrom), typeof(Color), typeof(BorderBeam), Color.FromArgb("#FFAA40"),
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>The colour at the head of the beam when no <see cref="Colors"/> or <see cref="Palette"/> is set. Default #FFAA40.</summary>
    public Color ColorFrom
    {
        get => (Color)this.GetValue(ColorFromProperty);
        set => this.SetValue(ColorFromProperty, value);
    }

    public static readonly BindableProperty ColorToProperty = BindableProperty.Create(
        nameof(ColorTo), typeof(Color), typeof(BorderBeam), Color.FromArgb("#9C40FF"),
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>The colour the beam shades into before its tail fades out. Default #9C40FF.</summary>
    public Color ColorTo
    {
        get => (Color)this.GetValue(ColorToProperty);
        set => this.SetValue(ColorToProperty, value);
    }

    public static readonly BindableProperty ColorsProperty = BindableProperty.Create(
        nameof(Colors), typeof(IReadOnlyList<Color>), typeof(BorderBeam), null,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>
    /// The beam's colours from head to tail, any number of them - when set (and not empty) they win over
    /// <see cref="Palette"/> and <see cref="ColorFrom"/>/<see cref="ColorTo"/>. In XAML a comma-separated
    /// list: <c>Colors="#60E6FF,#7E5CFF,#FF60A3"</c>.
    /// </summary>
    [TypeConverter(typeof(ColorListTypeConverter))]
    public IReadOnlyList<Color>? Colors
    {
        get => (IReadOnlyList<Color>?)this.GetValue(ColorsProperty);
        set => this.SetValue(ColorsProperty, value);
    }

    public static readonly BindableProperty PaletteProperty = BindableProperty.Create(
        nameof(Palette), typeof(BorderBeamPalette), typeof(BorderBeam), BorderBeamPalette.Default,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>
    /// A ready-made set of colours. <see cref="BorderBeamPalette.Default"/> uses
    /// <see cref="ColorFrom"/>/<see cref="ColorTo"/>; <see cref="BorderBeamPalette.Theme"/> follows the
    /// theme's primary and tertiary colours.
    /// </summary>
    public BorderBeamPalette Palette
    {
        get => (BorderBeamPalette)this.GetValue(PaletteProperty);
        set => this.SetValue(PaletteProperty, value);
    }

    internal static readonly BindableProperty ThemePrimaryProperty = BindableProperty.Create(
        "ThemePrimary", typeof(Color), typeof(BorderBeam), Color.FromArgb("#6750A4"),
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    internal static readonly BindableProperty ThemeTertiaryProperty = BindableProperty.Create(
        "ThemeTertiary", typeof(Color), typeof(BorderBeam), Color.FromArgb("#7D5260"),
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());


    // ---------------------------------------------------------------------------------------------
    // Glow & pulse
    // ---------------------------------------------------------------------------------------------

    public static readonly BindableProperty InnerGlowSizeProperty = BindableProperty.Create(
        nameof(InnerGlowSize), typeof(double), typeof(BorderBeam), 0d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>How far the beam's glow reaches in from the border, over the content. 0 (the default) turns it off.</summary>
    public double InnerGlowSize
    {
        get => (double)this.GetValue(InnerGlowSizeProperty);
        set => this.SetValue(InnerGlowSizeProperty, value);
    }

    public static readonly BindableProperty InnerGlowOpacityProperty = BindableProperty.Create(
        nameof(InnerGlowOpacity), typeof(double), typeof(BorderBeam), 0.5d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>How strong the inner glow is at the border, from 0 to 1. Default 0.5.</summary>
    public double InnerGlowOpacity
    {
        get => (double)this.GetValue(InnerGlowOpacityProperty);
        set => this.SetValue(InnerGlowOpacityProperty, value);
    }

    public static readonly BindableProperty OuterGlowSizeProperty = BindableProperty.Create(
        nameof(OuterGlowSize), typeof(double), typeof(BorderBeam), 0d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>
    /// The blur radius of the halo around the outside of the card, in the beam's head colour. 0 (the
    /// default) turns it off. Leave that much room around the control.
    /// </summary>
    public double OuterGlowSize
    {
        get => (double)this.GetValue(OuterGlowSizeProperty);
        set => this.SetValue(OuterGlowSizeProperty, value);
    }

    public static readonly BindableProperty OuterGlowOpacityProperty = BindableProperty.Create(
        nameof(OuterGlowOpacity), typeof(double), typeof(BorderBeam), 0.35d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>How strong the outer halo is, from 0 to 1. Default 0.35.</summary>
    public double OuterGlowOpacity
    {
        get => (double)this.GetValue(OuterGlowOpacityProperty);
        set => this.SetValue(OuterGlowOpacityProperty, value);
    }

    public static readonly BindableProperty PulseAmountProperty = BindableProperty.Create(
        nameof(PulseAmount), typeof(double), typeof(BorderBeam), 0d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>
    /// How deeply the beam and its glow breathe, from 0 to 1: at the bottom of each breath they are
    /// this much dimmer. 0 (the default) keeps them steady.
    /// </summary>
    public double PulseAmount
    {
        get => (double)this.GetValue(PulseAmountProperty);
        set => this.SetValue(PulseAmountProperty, value);
    }

    public static readonly BindableProperty PulseDurationProperty = BindableProperty.Create(
        nameof(PulseDuration), typeof(TimeSpan), typeof(BorderBeam), TimeSpan.FromSeconds(4),
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>How long one breath takes. Default 4 seconds.</summary>
    public TimeSpan PulseDuration
    {
        get => (TimeSpan)this.GetValue(PulseDurationProperty);
        set => this.SetValue(PulseDurationProperty, value);
    }


    // ---------------------------------------------------------------------------------------------
    // Feedback
    // ---------------------------------------------------------------------------------------------

    public static readonly BindableProperty PressFeedbackProperty = BindableProperty.Create(
        nameof(PressFeedback), typeof(bool), typeof(BorderBeam), true,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>
    /// While a <see cref="Button"/> or <see cref="ImageButton"/> inside is held down, the glow brightens
    /// and the pulse holds at full. On by default; it shows only when a glow is on.
    /// </summary>
    public bool PressFeedback
    {
        get => (bool)this.GetValue(PressFeedbackProperty);
        set => this.SetValue(PressFeedbackProperty, value);
    }

    public static readonly BindableProperty FocusFeedbackProperty = BindableProperty.Create(
        nameof(FocusFeedback), typeof(bool), typeof(BorderBeam), true,
        propertyChanged: (b, _, _) => ((BorderBeam)b).OnAppearanceChanged());

    /// <summary>
    /// While anything inside has focus (an <see cref="Entry"/> being typed in), the border is drawn at
    /// least <see cref="FocusBorderWidth"/> thick and the glow brightens. On by default.
    /// </summary>
    public bool FocusFeedback
    {
        get => (bool)this.GetValue(FocusFeedbackProperty);
        set => this.SetValue(FocusFeedbackProperty, value);
    }

    public static readonly BindableProperty FocusBorderWidthProperty = BindableProperty.Create(
        nameof(FocusBorderWidth), typeof(double), typeof(BorderBeam), 2d,
        propertyChanged: (b, _, _) => ((BorderBeam)b).Invalidate());

    /// <summary>The least the border is drawn at while something inside has focus. Default 2. The content does not move.</summary>
    public double FocusBorderWidth
    {
        get => (double)this.GetValue(FocusBorderWidthProperty);
        set => this.SetValue(FocusBorderWidthProperty, value);
    }


    // ---------------------------------------------------------------------------------------------
    // State
    // ---------------------------------------------------------------------------------------------

    /// <summary>Whether a watched button inside is being held down.</summary>
    internal bool IsPressed => this.pressed.Count > 0;

    /// <summary>Whether something inside has focus.</summary>
    internal bool HasFocusWithin => this.focused.Count > 0;

    /// <summary>The halo shadow, once an outer glow has been asked for - a test seam.</summary>
    internal Shadow? Halo => this.halo;

    internal override double DrawnBorderWidth
        => this.FocusFeedback && this.HasFocusWithin
            ? Math.Max(this.BorderWidth, this.FocusBorderWidth)
            : this.BorderWidth;


    /// <summary>The beam's colours, head first: <see cref="Colors"/>, else the palette, else from → to.</summary>
    internal IReadOnlyList<Color> ResolvedColors
    {
        get
        {
            if (this.Colors is { Count: > 0 } custom)
                return custom;

            if (this.Palette == BorderBeamPalette.Theme)
                return new List<Color> { (Color)this.GetValue(ThemePrimaryProperty), (Color)this.GetValue(ThemeTertiaryProperty) };

            return BorderBeamPalettes.Get(this.Palette) ?? new List<Color> { this.ColorFrom, this.ColorTo };
        }
    }


    /// <summary>Where the centre of the beam is, as a fraction (0 to 1) of the lap clockwise from the top-left.</summary>
    internal double Position
    {
        get
        {
            var p = this.LoopProgress(this.Duration, this.Delay) + (this.InitialOffset / 100);
            p -= Math.Floor(p);
            return this.Reverse ? (1 - p) % 1 : p;
        }
    }


    /// <summary>How long the beam is on a lap of <paramref name="lapLength"/>.</summary>
    internal double BeamLength(double lapLength)
    {
        var length = this.LengthRatio > 0
            ? Math.Min(this.LengthRatio, 1) * lapLength
            : this.Size;
        return Math.Clamp(length, 0, Math.Max(lapLength, 0));
    }


    /// <summary>
    /// How bright the beam and glow are at this point of the breath, from 1 - <see cref="PulseAmount"/>
    /// up to 1. Starts at full; a press holds it there.
    /// </summary>
    internal double PulseFactor
    {
        get
        {
            var amount = Math.Clamp(this.PulseAmount, 0, 1);
            if (amount <= 0 || this.PulseDuration <= TimeSpan.Zero || (this.PressFeedback && this.IsPressed))
                return 1;

            var phase = this.LoopProgress(this.PulseDuration, TimeSpan.Zero);
            var breath = 0.5 - (0.5 * Math.Cos(2 * Math.PI * phase));
            return 1 - (amount * breath);
        }
    }


    /// <summary>How much the glow is turned up by a press or focus inside.</summary>
    internal double GlowBoost
    {
        get
        {
            if (this.PressFeedback && this.IsPressed)
                return PressBoost;

            if (this.FocusFeedback && this.HasFocusWithin)
                return FocusBoost;

            return 1;
        }
    }


    /// <summary>
    /// The beam's colour <paramref name="fromHead"/> of the way back from its head: the colours spread
    /// evenly over the front half, then the last one fading out to the tail - Magic UI's
    /// <c>linear-gradient(to left, from, to, transparent)</c> generalised to any number of colours.
    /// </summary>
    internal Color ColorAlong(double fromHead) => GradientAlong(this.ResolvedColors, fromHead);


    internal static Color GradientAlong(IReadOnlyList<Color> colors, double fromHead)
    {
        if (colors.Count == 0)
            return Microsoft.Maui.Graphics.Colors.Transparent;

        fromHead = Math.Clamp(fromHead, 0, 1);
        var last = colors[^1];

        if (fromHead > 0.5)
            // Out to the tail colour's own zero-alpha variant, not Transparent (#00000000), so the fade
            // does not drag the hue through black on the way.
            return Lerp(last, last.WithAlpha(0), (fromHead - 0.5) * 2);

        if (colors.Count == 1)
            return last;

        var position = fromHead * 2 * (colors.Count - 1);
        var index = Math.Min((int)Math.Floor(position), colors.Count - 2);
        return Lerp(colors[index], colors[index + 1], position - index);
    }


    // ---------------------------------------------------------------------------------------------
    // Drawing
    // ---------------------------------------------------------------------------------------------

    internal override void DrawEffect(ICanvas canvas, BorderPath path, float width, float height)
    {
        if (!this.IsActive)
            return;

        var length = path.Length;
        var size = this.BeamLength(length);
        if (size <= 0)
            return;

        var center = this.Position * length;
        var direction = this.Reverse ? -1 : 1;
        var head = center + (direction * size / 2);
        var pulse = (float)this.PulseFactor;
        var colors = this.ResolvedColors;

        var glowSize = Math.Max(this.InnerGlowSize, 0);
        var glowOpacity = Math.Clamp(this.InnerGlowOpacity * this.GlowBoost, 0, 1) * pulse;
        if (glowSize > 0 && glowOpacity > 0)
            DrawGlow(canvas, path, colors, head, direction, size, glowSize, (float)glowOpacity);

        // Short segments, each in its own colour: the beam bends round the corners with the border,
        // which a gradient across a rectangle (Magic UI's square) cannot do outside a mask.
        canvas.StrokeSize = (float)this.DrawnBorderWidth;
        canvas.StrokeLineCap = LineCap.Butt;

        var count = Math.Max(2, (int)Math.Ceiling(size / 1.5));
        var step = size / count;

        for (var i = 0; i < count; i++)
        {
            var from = head - (direction * step * i);
            var to = from - (direction * step);
            var color = GradientAlong(colors, (i + 0.5) / count);

            canvas.StrokeColor = color.WithAlpha(color.Alpha * pulse);
            var a = path.PointAt(from);
            var b = path.PointAt(to);
            canvas.DrawLine(a.X, a.Y, b.X, b.Y);
        }
    }


    /// <summary>
    /// The inner glow: wide, faint strokes along the beam, each narrower than the last - one per 2 units of
    /// glow, up to 10 - so the light builds up toward the border and fades evenly inward. The half of each stroke past the edge falls outside
    /// the card's clip; what is left lies over the content.
    /// </summary>
    static void DrawGlow(ICanvas canvas, BorderPath path, IReadOnlyList<Color> colors, double head, int direction, double size, double glow, float opacity)
    {
        var passes = Math.Clamp((int)Math.Ceiling(glow / 2), 3, 10);

        // Longer pieces than the line's: each is one colour, drawn as a polyline with round joins so the
        // wide stroke turns corners without faceting.
        var pieces = Math.Max(2, (int)Math.Ceiling(size / 6));
        var step = size / pieces;

        canvas.StrokeLineCap = LineCap.Butt;
        canvas.StrokeLineJoin = LineJoin.Round;

        for (var pass = 1; pass <= passes; pass++)
        {
            canvas.StrokeSize = (float)(glow * 2 * pass / passes);

            for (var i = 0; i < pieces; i++)
            {
                var color = GradientAlong(colors, (i + 0.5) / pieces);
                canvas.StrokeColor = color.WithAlpha(color.Alpha * opacity / passes);
                canvas.DrawPath(Piece(path, head - (direction * step * i), head - (direction * step * (i + 1))));
            }
        }
    }


    static PathF Piece(BorderPath path, double from, double to)
    {
        var piece = new PathF(path.PointAt(from));
        var samples = Math.Max(1, (int)Math.Ceiling(Math.Abs(to - from) / 2));
        for (var s = 1; s <= samples; s++)
            piece.LineTo(path.PointAt(from + ((to - from) * s / samples)));
        return piece;
    }


    internal static Color Lerp(Color a, Color b, double t)
    {
        var f = (float)Math.Clamp(t, 0, 1);
        return new Color(
            a.Red + ((b.Red - a.Red) * f),
            a.Green + ((b.Green - a.Green) * f),
            a.Blue + ((b.Blue - a.Blue) * f),
            a.Alpha + ((b.Alpha - a.Alpha) * f)
        );
    }


    // ---------------------------------------------------------------------------------------------
    // Outer halo
    // ---------------------------------------------------------------------------------------------

    void OnAppearanceChanged()
    {
        this.UpdateHalo();
        this.Invalidate();
    }


    private protected override void OnAdvanced()
    {
        // Only the breath changes the halo from frame to frame.
        if (this.halo is not null && this.PulseAmount > 0 && this.OuterGlowSize > 0)
            this.UpdateHalo();
    }


    /// <summary>
    /// Installs or updates the halo shadow. It is built once, the first time an outer glow is asked for,
    /// and from then on only mutated - off is Opacity 0 - because assigning a fresh Shadow tears the
    /// native layer down on Android and drops focus from an Entry typing inside the card. Opacity is
    /// rounded to 1/50ths so a breathing halo only re-renders the native shadow when the change would show.
    /// </summary>
    internal void UpdateHalo()
    {
        var size = Math.Max(this.OuterGlowSize, 0);
        var on = this.IsActive && size > 0;
        var opacity = on ? Math.Clamp(this.OuterGlowOpacity * this.GlowBoost * this.PulseFactor, 0, 1) : 0;

        if (this.halo is null)
        {
            if (opacity <= 0)
                return;

            this.halo = new Shadow { Offset = Point.Zero };
            this.Shadow = this.halo;
        }

        var rounded = (float)(Math.Round(opacity * 50) / 50);
        if (this.halo.Opacity != rounded)
            this.halo.Opacity = rounded;

        if (!on)
            return;

        var color = this.ResolvedColors is { Count: > 0 } colors ? colors[0] : this.ColorFrom;
        if (this.halo.Brush is not SolidColorBrush { Color: var current } || current != color)
            this.halo.Brush = new SolidColorBrush(color);
        if (this.halo.Radius != (float)size)
            this.halo.Radius = (float)size;
    }


    // ---------------------------------------------------------------------------------------------
    // Press & focus inside
    // ---------------------------------------------------------------------------------------------

    void Watch(Element element)
    {
        if (element is Button button)
        {
            button.Pressed += this.OnPressed;
            button.Released += this.OnReleased;
        }
        else if (element is ImageButton imageButton)
        {
            imageButton.Pressed += this.OnPressed;
            imageButton.Released += this.OnReleased;
        }

        if (element is VisualElement visual)
        {
            visual.Focused += this.OnFocused;
            visual.Unfocused += this.OnUnfocused;
        }
    }


    void Unwatch(Element element)
    {
        if (element is Button button)
        {
            button.Pressed -= this.OnPressed;
            button.Released -= this.OnReleased;
        }
        else if (element is ImageButton imageButton)
        {
            imageButton.Pressed -= this.OnPressed;
            imageButton.Released -= this.OnReleased;
        }

        if (element is VisualElement visual)
        {
            visual.Focused -= this.OnFocused;
            visual.Unfocused -= this.OnUnfocused;

            var changed = this.pressed.Remove(visual) | this.focused.Remove(visual);
            if (changed)
                this.OnAppearanceChanged();
        }
    }


    void OnPressed(object? sender, EventArgs e) => this.SetState(this.pressed, sender, true);
    void OnReleased(object? sender, EventArgs e) => this.SetState(this.pressed, sender, false);
    void OnFocused(object? sender, FocusEventArgs e) => this.SetState(this.focused, sender, true);
    void OnUnfocused(object? sender, FocusEventArgs e) => this.SetState(this.focused, sender, false);


    void SetState(HashSet<VisualElement> set, object? sender, bool on)
    {
        if (sender is not VisualElement element)
            return;

        var changed = on ? set.Add(element) : set.Remove(element);
        if (changed)
            this.OnAppearanceChanged();
    }
}

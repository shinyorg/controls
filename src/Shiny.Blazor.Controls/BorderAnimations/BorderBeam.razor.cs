using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace Shiny.Blazor.Controls;

/// <summary>
/// A card with a beam of light that travels endlessly around its border, in the style of Magic UI's
/// border beam - with optional multi-colour palettes, a glow, a breathing pulse and press/focus feedback.
/// </summary>
/// <example>
/// <code>
/// &lt;BorderBeam CornerRadius="16" BorderWidth="2" Style="padding:20px"&gt;
///     Upgrade to Pro
/// &lt;/BorderBeam&gt;
///
/// &lt;BorderBeam Palette="BorderBeamPalette.Spectrum" LengthRatio="0.45" InnerGlowSize="16"
///             OuterGlowSize="12" PulseAmount="0.4" Style="padding:8px"&gt;
///     &lt;input placeholder="Ask anything" /&gt;
/// &lt;/BorderBeam&gt;
/// </code>
/// </example>
/// <remarks>
/// <para>
/// A fixed-<see cref="Size"/> beam rides a CSS <c>offset-path: rect()</c> (Chrome 116, Safari 17.2,
/// Firefox 122 and later); older browsers show the track without the beam. A <see cref="LengthRatio"/>
/// beam is a rotating conic gradient instead, so its share of the lap is measured by angle around the
/// card's centre.
/// </para>
/// <para>No script runs: the glow is a blurred copy of the ring, the outer glow a <c>box-shadow</c>, press
/// and focus feedback are <c>:active</c> and <c>:focus-within</c>.</para>
/// </remarks>
public partial class BorderBeam
{
    const double PressBoost = 1.6;
    const double FocusBoost = 1.25;

    /// <summary>How long the beam is, in CSS pixels. Default 50. Ignored while <see cref="LengthRatio"/> is above 0.</summary>
    [Parameter] public double Size { get; set; } = 50;

    /// <summary>
    /// How much of the lap the beam covers, from 0 to 1, measured by angle around the card's centre. 0 (the
    /// default) uses the fixed <see cref="Size"/> instead.
    /// </summary>
    [Parameter] public double LengthRatio { get; set; }

    /// <summary>How long one lap takes. Default 6 seconds.</summary>
    [Parameter] public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(6);

    /// <summary>
    /// How far into its lap the beam already is when it appears - as in Magic UI, this is a head start
    /// rather than a wait, so the beam is never missing.
    /// </summary>
    [Parameter] public TimeSpan Delay { get; set; }

    /// <summary>The colour at the head of the beam when no <see cref="Colors"/> or <see cref="Palette"/> is set, as any CSS colour. Default #ffaa40.</summary>
    [Parameter] public string ColorFrom { get; set; } = "#ffaa40";

    /// <summary>The colour the beam shades into before its tail fades out. Default #9c40ff.</summary>
    [Parameter] public string ColorTo { get; set; } = "#9c40ff";

    /// <summary>
    /// The beam's colours from head to tail, any number of them, as CSS colours - when set (and not empty)
    /// they win over <see cref="Palette"/> and <see cref="ColorFrom"/>/<see cref="ColorTo"/>.
    /// </summary>
    [Parameter] public IReadOnlyList<string>? Colors { get; set; }

    /// <summary>A ready-made set of colours. <see cref="BorderBeamPalette.Default"/> uses <see cref="ColorFrom"/>/<see cref="ColorTo"/>.</summary>
    [Parameter] public BorderBeamPalette Palette { get; set; }

    /// <summary>Travels anticlockwise instead of clockwise.</summary>
    [Parameter] public bool Reverse { get; set; }

    /// <summary>Where on the lap the beam starts, as a percentage (0-100) of the way round from the top-left.</summary>
    [Parameter] public double InitialOffset { get; set; }

    /// <summary>
    /// Whether the beam and its glow show at all. False leaves only the track - bind it to a busy or
    /// "thinking" state. Unlike <see cref="AnimatedBorder.IsRunning"/>, which freezes the beam in place.
    /// </summary>
    [Parameter] public bool IsActive { get; set; } = true;

    /// <summary>How far the beam's glow reaches in from the border, over the content, in CSS pixels. 0 (the default) turns it off.</summary>
    [Parameter] public double InnerGlowSize { get; set; }

    /// <summary>How strong the inner glow is, from 0 to 1. Default 0.5.</summary>
    [Parameter] public double InnerGlowOpacity { get; set; } = 0.5;

    /// <summary>
    /// The blur radius of the halo around the outside of the card, in the beam's head colour, in CSS
    /// pixels. 0 (the default) turns it off. It is a <c>box-shadow</c>, so it replaces the card's own.
    /// </summary>
    [Parameter] public double OuterGlowSize { get; set; }

    /// <summary>How strong the outer halo is, from 0 to 1. Default 0.35.</summary>
    [Parameter] public double OuterGlowOpacity { get; set; } = 0.35;

    /// <summary>
    /// How deeply the beam and its glow breathe, from 0 to 1: at the bottom of each breath they are this
    /// much dimmer. 0 (the default) keeps them steady.
    /// </summary>
    [Parameter] public double PulseAmount { get; set; }

    /// <summary>How long one breath takes. Default 4 seconds.</summary>
    [Parameter] public TimeSpan PulseDuration { get; set; } = TimeSpan.FromSeconds(4);

    /// <summary>While the card is pressed (<c>:active</c>) the glow brightens and the pulse holds at full. On by default.</summary>
    [Parameter] public bool PressFeedback { get; set; } = true;

    /// <summary>
    /// While anything inside has focus (<c>:focus-within</c>) the border is drawn at least
    /// <see cref="FocusBorderWidth"/> thick and the glow brightens. On by default.
    /// </summary>
    [Parameter] public bool FocusFeedback { get; set; } = true;

    /// <summary>The least the border is drawn at while something inside has focus, in CSS pixels. Default 2. The content does not move.</summary>
    [Parameter] public double FocusBorderWidth { get; set; } = 2;


    private protected override string Block => "shiny-border-beam";

    internal bool HasInnerGlow => this.InnerGlowSize > 0 && this.InnerGlowOpacity > 0;

    internal bool HasHalo => this.OuterGlowSize > 0 && this.OuterGlowOpacity > 0;

    internal bool UsesRatio => this.LengthRatio > 0;

    /// <summary>The beam's colours, head first: <see cref="Colors"/>, else the palette, else from → to.</summary>
    internal IReadOnlyList<string> ResolvedColors
        => this.Colors is { Count: > 0 } custom
            ? custom
            : BorderBeamPalettes.Get(this.Palette) ?? [this.ColorFrom, this.ColorTo];

    /// <summary>The offset-distance the lap runs from and to: Magic UI's keyframes, reversed by swapping ends.</summary>
    internal (string Start, string End) Lap
        => this.Reverse
            ? (Percent(100 - this.InitialOffset), Percent(-this.InitialOffset))
            : (Percent(this.InitialOffset), Percent(100 + this.InitialOffset));

    /// <summary>
    /// The rotation a <see cref="LengthRatio"/> beam's head runs from and to. Angles are clockwise from
    /// 12 o'clock, so the top-left corner of the lap is roughly -45°.
    /// </summary>
    internal (double Start, double End) Spin
    {
        get
        {
            var span = this.Span;
            var centre = this.Reverse ? -45 - (this.InitialOffset * 3.6) : -45 + (this.InitialOffset * 3.6);
            var head = this.Reverse ? centre - (span / 2) : centre + (span / 2);
            return this.Reverse ? (head, head - 360) : (head, head + 360);
        }
    }

    /// <summary>The angle a <see cref="LengthRatio"/> beam covers.</summary>
    double Span => Math.Clamp(this.LengthRatio, 0, 1) * 360;


    /// <summary>
    /// The fixed beam's gradient, head on the right: the colours spread over the front half, then the
    /// last one fading out - Magic UI's <c>linear-gradient(to left, from, to, transparent)</c> for any
    /// number of colours.
    /// </summary>
    internal string LinearGradient
    {
        get
        {
            var colors = this.ResolvedColors;
            var stops = colors.Count == 1
                ? $"{colors[0]} 0%,{colors[0]} 50%"
                : string.Join(",", colors.Select((c, i) => $"{c} {Number(i * 50d / (colors.Count - 1))}%"));
            return $"linear-gradient(to left,{stops},transparent 100%)";
        }
    }


    /// <summary>
    /// A <see cref="LengthRatio"/> beam's conic gradient, with its head at 0°: the tail trails behind it
    /// (anticlockwise, or clockwise when <see cref="Reverse"/>d), fading out.
    /// </summary>
    internal string ConicGradient
    {
        get
        {
            var colors = this.ResolvedColors;
            var span = this.Span;
            var n = colors.Count;

            // Each colour's distance back from the head, as a fraction of the beam: spread over the front half.
            var placed = n == 1
                ? new List<(string Color, double Back)> { (colors[0], 0), (colors[0], 0.5) }
                : colors.Select((c, i) => (Color: c, Back: i * 0.5 / (n - 1))).ToList();

            if (this.Reverse)
            {
                var stops = string.Join(",", placed.Select(p => $"{p.Color} {Number(p.Back * span)}deg"));
                return $"conic-gradient(from 0deg,{stops},transparent {Number(span)}deg)";
            }

            var forward = string.Join(",", placed.AsEnumerable().Reverse().Select(p => $"{p.Color} {Number((1 - p.Back) * span)}deg"));
            return $"conic-gradient(from {Number(-span)}deg,transparent 0deg,{forward},transparent {Number(span)}deg)";
        }
    }


    /// <summary>The halo colour at <paramref name="opacity"/>: the head colour mixed with transparent.</summary>
    internal string Halo(double opacity)
        => $"color-mix(in srgb,{this.ResolvedColors[0]} {Number(Math.Clamp(opacity, 0, 1) * 100)}%,transparent)";


    internal string BeamClasses
    {
        get
        {
            var classes = new List<string>(6);
            if (!this.IsActive) classes.Add("shiny-border-beam--inactive");
            if (this.UsesRatio) classes.Add("shiny-border-beam--ratio");
            if (this.PulseAmount > 0 && this.PulseDuration > TimeSpan.Zero) classes.Add("shiny-border-beam--pulse");
            if (this.HasHalo) classes.Add("shiny-border-beam--halo");
            if (this.PressFeedback) classes.Add("shiny-border-beam--press-feedback");
            if (this.FocusFeedback) classes.Add("shiny-border-beam--focus-feedback");
            return string.Join(' ', classes);
        }
    }


    private protected override string EffectStyle
    {
        get
        {
            var (start, end) = this.Lap;
            var size = Number(Math.Max(0, this.Size));
            var style =
                $"--shiny-border-beam-size:{size}px;" +
                $"--shiny-border-beam-duration:{Seconds(this.Duration > TimeSpan.Zero ? this.Duration : TimeSpan.FromMilliseconds(10))};" +
                $"--shiny-border-beam-delay:{Seconds(this.Delay)};" +
                $"--shiny-border-beam-from:{this.ColorFrom};" +
                $"--shiny-border-beam-to:{this.ColorTo};" +
                $"--shiny-border-beam-gradient:{this.LinearGradient};" +
                $"--shiny-border-beam-start:{start};" +
                $"--shiny-border-beam-end:{end};" +
                $"--shiny-border-beam-focus-width:{Number(Math.Max(0, this.FocusBorderWidth))}px;";

            if (this.UsesRatio)
            {
                var (from, to) = this.Spin;
                style +=
                    $"--shiny-border-beam-conic:{this.ConicGradient};" +
                    $"--shiny-border-beam-spin-start:{Number(from)}deg;" +
                    $"--shiny-border-beam-spin-end:{Number(to)}deg;";
            }

            if (this.PulseAmount > 0 && this.PulseDuration > TimeSpan.Zero)
            {
                style +=
                    $"--shiny-border-beam-pulse-duration:{Seconds(this.PulseDuration)};" +
                    $"--shiny-border-beam-pulse-min:{Number(1 - Math.Clamp(this.PulseAmount, 0, 1))};";
            }

            if (this.HasInnerGlow)
            {
                var opacity = Math.Clamp(this.InnerGlowOpacity, 0, 1);
                style +=
                    $"--shiny-border-beam-glow-size:{Number(this.InnerGlowSize)}px;" +
                    $"--shiny-border-beam-glow-opacity:{Number(opacity)};" +
                    $"--shiny-border-beam-glow-focus:{Number(Math.Min(1, opacity * FocusBoost))};" +
                    $"--shiny-border-beam-glow-press:{Number(Math.Min(1, opacity * PressBoost))};";
            }

            if (this.HasHalo)
            {
                var opacity = Math.Clamp(this.OuterGlowOpacity, 0, 1);
                style +=
                    $"--shiny-border-beam-halo-size:{Number(this.OuterGlowSize)}px;" +
                    $"--shiny-border-beam-halo:{this.Halo(opacity)};" +
                    $"--shiny-border-beam-halo-dim:{this.Halo(opacity * (1 - Math.Clamp(this.PulseAmount, 0, 1)))};" +
                    $"--shiny-border-beam-halo-focus:{this.Halo(opacity * FocusBoost)};" +
                    $"--shiny-border-beam-halo-press:{this.Halo(opacity * PressBoost)};";
            }

            return style;
        }
    }


    static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}

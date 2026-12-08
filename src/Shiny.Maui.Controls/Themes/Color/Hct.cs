namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// A colour as hue, chroma and tone: CAM16's perceptual hue and chroma, with CIELAB L* as the tone.
/// </summary>
/// <remarks>
/// <para>This is the colour space Material 3 schemes are defined in, and the reason they work. Tone is
/// L*, and the WCAG contrast ratio between two colours depends only on their luminance — so two
/// colours whose tones differ by 40 or more clear 3:1, and by 50 or more clear 4.5:1, <em>whatever
/// their hues</em>. A scheme can therefore promise contrast by choosing tones alone and let the hue
/// and chroma be anything.</para>
/// <para>Constructing one with <see cref="From(double, double, double)"/> solves for the sRGB colour
/// (see <see cref="HctSolver"/>); the stored hue, chroma and tone are then re-read from that colour,
/// so they describe what can actually be displayed. Chroma in particular comes back lower than asked
/// when the requested chroma is outside sRGB at that tone.</para>
/// </remarks>
public readonly struct Hct : IEquatable<Hct>
{
    readonly int argb;

    Hct(int argb)
    {
        this.argb = argb;
        var cam = Cam16.FromArgb(argb);
        this.Hue = cam.Hue;
        this.Chroma = cam.Chroma;
        this.Tone = ColorMath.LstarFromArgb(argb);
    }

    /// <summary>CAM16 hue, 0 ≤ hue &lt; 360.</summary>
    public double Hue { get; }

    /// <summary>CAM16 chroma. 0 is grey; the reachable maximum depends on hue and tone.</summary>
    public double Chroma { get; }

    /// <summary>CIELAB L*, 0 (black) to 100 (white).</summary>
    public double Tone { get; }

    /// <summary>The colour as packed, opaque ARGB.</summary>
    public int ToArgb() => this.argb;

    /// <summary>The colour as a MAUI <see cref="Microsoft.Maui.Graphics.Color"/>.</summary>
    public Microsoft.Maui.Graphics.Color ToColor() => ColorMath.ToMauiColor(this.argb);

    /// <summary>
    /// The displayable colour closest to the given hue, chroma and tone. Tone is honoured exactly and
    /// hue to within the 8-bit grid; chroma is reduced to the gamut limit when it is unreachable.
    /// </summary>
    public static Hct From(double hue, double chroma, double tone) => new(HctSolver.SolveToArgb(hue, chroma, tone));

    /// <summary>Reads hue, chroma and tone out of a packed ARGB colour.</summary>
    public static Hct FromArgb(int argb) => new(argb);

    /// <summary>Reads hue, chroma and tone out of a MAUI colour (alpha is ignored).</summary>
    public static Hct FromColor(Microsoft.Maui.Graphics.Color color) => new(color.ToArgb());

    /// <summary>The same hue and chroma at another tone.</summary>
    public Hct WithTone(double tone) => From(this.Hue, this.Chroma, tone);

    /// <summary>The same hue and tone at another chroma.</summary>
    public Hct WithChroma(double chroma) => From(this.Hue, chroma, this.Tone);

    /// <summary>The same chroma and tone at another hue.</summary>
    public Hct WithHue(double hue) => From(hue, this.Chroma, this.Tone);

    public bool Equals(Hct other) => this.argb == other.argb;

    public override bool Equals(object? obj) => obj is Hct other && this.Equals(other);

    public override int GetHashCode() => this.argb;

    public static bool operator ==(Hct left, Hct right) => left.Equals(right);

    public static bool operator !=(Hct left, Hct right) => !left.Equals(right);

    public override string ToString() => $"HCT({this.Hue:0.#}, {this.Chroma:0.#}, {this.Tone:0.#}) #{this.argb & 0xFFFFFF:X6}";
}


/// <summary>
/// Every tone of one hue at one chroma — the ramp a scheme picks its colours from.
/// </summary>
/// <remarks>
/// A port of material-color-utilities' <c>TonalPalette</c>. Tones are solved on demand and cached,
/// since a scheme asks for the same handful repeatedly. A palette's chroma is a request: at tones
/// near 0 and 100 sRGB cannot hold much chroma, and the solver gives back what fits.
/// </remarks>
public sealed class TonalPalette
{
    readonly Dictionary<int, int> cache = new();
    readonly object gate = new();

    TonalPalette(double hue, double chroma, Hct keyColor)
    {
        this.Hue = hue;
        this.Chroma = chroma;
        this.KeyColor = keyColor;
    }

    /// <summary>The palette's CAM16 hue.</summary>
    public double Hue { get; }

    /// <summary>The palette's requested CAM16 chroma.</summary>
    public double Chroma { get; }

    /// <summary>A representative colour: the palette's hue and chroma at the tone that holds that chroma best.</summary>
    public Hct KeyColor { get; }

    /// <summary>A palette with the hue and chroma of <paramref name="hct"/>.</summary>
    public static TonalPalette FromHct(Hct hct) => new(hct.Hue, hct.Chroma, hct);

    /// <summary>A palette with the hue and chroma of a colour.</summary>
    public static TonalPalette FromColor(Microsoft.Maui.Graphics.Color color) => FromHct(Hct.FromColor(color));

    /// <summary>A palette of the given hue and chroma.</summary>
    public static TonalPalette FromHueAndChroma(double hue, double chroma) => new(hue, chroma, KeyColorFor(hue, chroma));

    /// <summary>
    /// The tone at which this hue holds the requested chroma, searched from tone 50 outwards by
    /// bisection. A simplification of the reference's <c>KeyColor</c> search, which only matters for
    /// display; no role is computed from it.
    /// </summary>
    static Hct KeyColorFor(double hue, double chroma)
    {
        const double pivotTone = 50;
        var smallest = Hct.From(hue, chroma, pivotTone);
        if (smallest.Chroma >= chroma - 0.01)
            return smallest;

        var lower = 0.0;
        var upper = 100.0;
        var best = smallest;
        for (var i = 0; i < 12; i++)
        {
            var mid = (lower + upper) / 2;
            var up = Hct.From(hue, chroma, mid + 0.5);
            var down = Hct.From(hue, chroma, mid - 0.5);
            var candidate = Hct.From(hue, chroma, mid);
            if (candidate.Chroma > best.Chroma)
                best = candidate;

            if (up.Chroma > down.Chroma)
                lower = mid;
            else
                upper = mid;
        }

        return best;
    }

    /// <summary>The colour at <paramref name="tone"/> (0–100), as packed ARGB.</summary>
    public int Tone(int tone)
    {
        lock (this.gate)
        {
            if (!this.cache.TryGetValue(tone, out var argb))
            {
                argb = Hct.From(this.Hue, this.Chroma, tone).ToArgb();
                this.cache[tone] = argb;
            }

            return argb;
        }
    }

    /// <summary>The colour at a fractional tone. Not cached: dynamic roles land between integers.</summary>
    public Hct GetHct(double tone) => Hct.From(this.Hue, this.Chroma, tone);

    /// <summary>The colour at <paramref name="tone"/> as a MAUI colour.</summary>
    public Microsoft.Maui.Graphics.Color ToneColor(double tone) => this.GetHct(tone).ToColor();
}

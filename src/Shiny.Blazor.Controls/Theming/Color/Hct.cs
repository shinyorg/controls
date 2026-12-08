namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// A colour as hue, chroma and tone: CAM16 hue and chroma, CIE L* tone. The space Material 3 builds
/// its schemes in, because tone alone decides contrast - two colours 50 tones apart always pass
/// WCAG AA, whatever their hues.
/// </summary>
/// <remarks>
/// <see cref="From"/> solves for the sRGB colour with exactly the requested hue and tone and the
/// requested chroma when sRGB can show it, otherwise the most chroma sRGB can show at that hue and
/// tone. It is an iterative solver (Newton on CAM16 J for the tone, bisection on chroma for the
/// gamut), not Material Color Utilities' closed-form one; results agree to within a rounding step.
/// </remarks>
public readonly struct Hct : IEquatable<Hct>
{
    Hct(int argb)
    {
        this.Argb = argb;
        var cam = Cam16.FromArgb(argb);
        this.Hue = cam.Hue;
        this.Chroma = cam.Chroma;
        this.Tone = ColorMath.LstarFromArgb(argb);
    }

    /// <summary>CAM16 hue, 0..360.</summary>
    public double Hue { get; }

    /// <summary>CAM16 chroma. Unbounded in theory; sRGB tops out a little above 110.</summary>
    public double Chroma { get; }

    /// <summary>CIE L*, 0 (black) .. 100 (white).</summary>
    public double Tone { get; }

    /// <summary>The colour as 0xAARRGGBB, alpha always opaque.</summary>
    public int Argb { get; }

    /// <summary><c>#RRGGBB</c>.</summary>
    public string Hex => ColorMath.ToHex(this.Argb);


    public static Hct FromArgb(int argb) => new(argb);

    public static Hct FromHex(string hex) => new(ColorMath.ParseHex(hex));

    /// <summary>The closest sRGB colour to this hue, chroma and tone (see remarks on the type).</summary>
    public static Hct From(double hue, double chroma, double tone) => new(Solve(hue, chroma, tone));


    static int Solve(double hue, double chroma, double tone)
    {
        hue = ColorMath.SanitizeDegrees(hue);

        if (chroma < 0.0001 || tone < 0.0001 || tone > 99.9999)
            return ColorMath.ArgbFromLstar(tone);

        var targetY = ColorMath.YFromLstar(tone);
        var exact = SolveAtChroma(hue, chroma, targetY);
        if (exact is { } inGamut)
            return inGamut;

        // Out of gamut at the requested chroma: the most chroma sRGB can show at this hue and tone.
        var low = 0.0;
        var high = chroma;
        var best = ColorMath.ArgbFromLstar(tone);

        for (var i = 0; i < 18; i++)
        {
            var mid = (low + high) / 2.0;
            var candidate = SolveAtChroma(hue, mid, targetY);

            if (candidate is { } fits)
            {
                best = fits;
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        return best;
    }


    /// <summary>The sRGB colour with this hue and chroma whose luminance is <paramref name="targetY"/>, or null when it is outside sRGB.</summary>
    static int? SolveAtChroma(double hue, double chroma, double targetY)
    {
        var j = FindJ(hue, chroma, targetY);
        var (x, y, z) = Cam16.ToXyz(j, chroma, hue);

        if (Math.Abs(y - targetY) > 0.01)
            return null;

        var (r, g, b) = ColorMath.LinrgbFromXyz(x, y, z);
        const double tolerance = 0.02;
        var inGamut =
            r >= -tolerance && r <= 100.0 + tolerance &&
            g >= -tolerance && g <= 100.0 + tolerance &&
            b >= -tolerance && b <= 100.0 + tolerance;

        return inGamut ? ColorMath.ArgbFromLinrgb(r, g, b) : null;
    }


    /// <summary>CAM16 J giving luminance <paramref name="targetY"/> at this hue and chroma.</summary>
    static double FindJ(double hue, double chroma, double targetY)
    {
        // Newton first: Y grows roughly with J squared, which is the step Material's own solver
        // takes. It converges in a handful of rounds almost everywhere.
        var j = Math.Sqrt(targetY) * 11.0;

        for (var round = 0; round < 8; round++)
        {
            var y = Cam16.ToXyz(j, chroma, hue).Y;
            if (Math.Abs(y - targetY) < 0.002)
                return j;

            if (y <= 0 || Double.IsNaN(y))
                break;

            j -= (y - targetY) * j / (2.0 * y);

            if (j <= 0 || Double.IsNaN(j))
                break;
        }

        // Bisection fallback for the corners Newton overshoots in.
        var low = 0.0;
        var high = 100.0;

        for (var i = 0; i < 50; i++)
        {
            var mid = (low + high) / 2.0;
            var y = Cam16.ToXyz(mid, chroma, hue).Y;

            if (y < targetY)
                low = mid;
            else
                high = mid;
        }

        return (low + high) / 2.0;
    }


    public bool Equals(Hct other) => this.Argb == other.Argb;
    public override bool Equals(object? obj) => obj is Hct other && this.Equals(other);
    public override int GetHashCode() => this.Argb;
    public static bool operator ==(Hct left, Hct right) => left.Equals(right);
    public static bool operator !=(Hct left, Hct right) => !left.Equals(right);
    public override string ToString() => $"{this.Hex} (H{this.Hue:0.#} C{this.Chroma:0.#} T{this.Tone:0.#})";
}

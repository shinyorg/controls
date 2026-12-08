namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// The environment a colour is seen in, which CAM16 needs before it can say what the colour looks like.
/// </summary>
/// <remarks>
/// A port of material-color-utilities' <c>ViewingConditions</c>. Only <see cref="Default"/> is used:
/// the sRGB standard environment (D65 white, a mid-grey L* 50 background, average surround), which
/// is what every M3 scheme is defined against. The derived fields are precomputed once because the
/// HCT solver reads them inside its innermost loop.
/// </remarks>
sealed class ViewingConditions
{
    public static readonly ViewingConditions Default = Make(
        ColorMath.WhitePointD65,
        200.0 / Math.PI * ColorMath.YFromLstar(50.0) / 100.0,
        50.0,
        2.0,
        false);

    public double N { get; }
    public double Aw { get; }
    public double Nbb { get; }
    public double Ncb { get; }
    public double C { get; }
    public double Nc { get; }
    public double[] RgbD { get; }
    public double Fl { get; }
    public double FlRoot { get; }
    public double Z { get; }

    ViewingConditions(double n, double aw, double nbb, double ncb, double c, double nc, double[] rgbD, double fl, double flRoot, double z)
    {
        this.N = n;
        this.Aw = aw;
        this.Nbb = nbb;
        this.Ncb = ncb;
        this.C = c;
        this.Nc = nc;
        this.RgbD = rgbD;
        this.Fl = fl;
        this.FlRoot = flRoot;
        this.Z = z;
    }

    public static ViewingConditions Make(double[] whitePoint, double adaptingLuminance, double backgroundLstar, double surround, bool discountingIlluminant)
    {
        backgroundLstar = Math.Max(0.1, backgroundLstar);

        var m = ColorMath.XyzToCam16Rgb;
        var rW = (whitePoint[0] * m[0][0]) + (whitePoint[1] * m[0][1]) + (whitePoint[2] * m[0][2]);
        var gW = (whitePoint[0] * m[1][0]) + (whitePoint[1] * m[1][1]) + (whitePoint[2] * m[1][2]);
        var bW = (whitePoint[0] * m[2][0]) + (whitePoint[1] * m[2][1]) + (whitePoint[2] * m[2][2]);

        var f = 0.8 + (surround / 10.0);
        var c = f >= 0.9
            ? ColorMath.Lerp(0.59, 0.69, (f - 0.9) * 10.0)
            : ColorMath.Lerp(0.525, 0.59, (f - 0.8) * 10.0);

        var d = discountingIlluminant
            ? 1.0
            : f * (1.0 - (1.0 / 3.6 * Math.Exp((-adaptingLuminance - 42.0) / 92.0)));
        d = Math.Clamp(d, 0.0, 1.0);

        var nc = f;
        double[] rgbD =
        [
            (d * (100.0 / rW)) + 1.0 - d,
            (d * (100.0 / gW)) + 1.0 - d,
            (d * (100.0 / bW)) + 1.0 - d,
        ];

        var k = 1.0 / ((5.0 * adaptingLuminance) + 1.0);
        var k4 = k * k * k * k;
        var k4F = 1.0 - k4;
        var fl = (k4 * adaptingLuminance) + (0.1 * k4F * k4F * Math.Cbrt(5.0 * adaptingLuminance));
        var n = ColorMath.YFromLstar(backgroundLstar) / whitePoint[1];
        var z = 1.48 + Math.Sqrt(n);
        var nbb = 0.725 / Math.Pow(n, 0.2);
        var ncb = nbb;

        double[] rgbAFactors =
        [
            Math.Pow(fl * rgbD[0] * rW / 100.0, 0.42),
            Math.Pow(fl * rgbD[1] * gW / 100.0, 0.42),
            Math.Pow(fl * rgbD[2] * bW / 100.0, 0.42),
        ];
        double[] rgbA =
        [
            400.0 * rgbAFactors[0] / (rgbAFactors[0] + 27.13),
            400.0 * rgbAFactors[1] / (rgbAFactors[1] + 27.13),
            400.0 * rgbAFactors[2] / (rgbAFactors[2] + 27.13),
        ];

        var aw = ((2.0 * rgbA[0]) + rgbA[1] + (0.05 * rgbA[2])) * nbb;
        return new ViewingConditions(n, aw, nbb, ncb, c, nc, rgbD, fl, Math.Pow(fl, 0.25), z);
    }
}


/// <summary>
/// CAM16: a colour appearance model — hue, chroma and lightness as a person perceives them, rather
/// than as a screen encodes them.
/// </summary>
/// <remarks>
/// A port of material-color-utilities' <c>Cam16</c>, forward direction only. The reverse (appearance
/// back to sRGB) is what <see cref="HctSolver"/> exists for: it needs to also hold L* fixed, which a
/// plain CAM16 inverse does not.
/// </remarks>
sealed class Cam16
{
    public double Hue { get; }
    public double Chroma { get; }
    public double J { get; }
    public double Q { get; }
    public double M { get; }
    public double S { get; }
    public double JStar { get; }
    public double AStar { get; }
    public double BStar { get; }

    Cam16(double hue, double chroma, double j, double q, double m, double s, double jstar, double astar, double bstar)
    {
        this.Hue = hue;
        this.Chroma = chroma;
        this.J = j;
        this.Q = q;
        this.M = m;
        this.S = s;
        this.JStar = jstar;
        this.AStar = astar;
        this.BStar = bstar;
    }

    /// <summary>Distance in CAM16-UCS, the space colour differences are measured in.</summary>
    public double Distance(Cam16 other)
    {
        var dJ = this.JStar - other.JStar;
        var dA = this.AStar - other.AStar;
        var dB = this.BStar - other.BStar;
        var dEPrime = Math.Sqrt((dJ * dJ) + (dA * dA) + (dB * dB));
        return 1.41 * Math.Pow(dEPrime, 0.63);
    }

    public static Cam16 FromArgb(int argb) => FromArgb(argb, ViewingConditions.Default);

    public static Cam16 FromArgb(int argb, ViewingConditions vc)
    {
        var redL = ColorMath.Linearized(ColorMath.RedFromArgb(argb));
        var greenL = ColorMath.Linearized(ColorMath.GreenFromArgb(argb));
        var blueL = ColorMath.Linearized(ColorMath.BlueFromArgb(argb));

        var x = (0.41233895 * redL) + (0.35762064 * greenL) + (0.18051042 * blueL);
        var y = (0.2126 * redL) + (0.7152 * greenL) + (0.0722 * blueL);
        var z = (0.01932141 * redL) + (0.11916382 * greenL) + (0.95034478 * blueL);

        var m = ColorMath.XyzToCam16Rgb;
        var rC = (m[0][0] * x) + (m[0][1] * y) + (m[0][2] * z);
        var gC = (m[1][0] * x) + (m[1][1] * y) + (m[1][2] * z);
        var bC = (m[2][0] * x) + (m[2][1] * y) + (m[2][2] * z);

        var rD = vc.RgbD[0] * rC;
        var gD = vc.RgbD[1] * gC;
        var bD = vc.RgbD[2] * bC;

        var rAF = Math.Pow(vc.Fl * Math.Abs(rD) / 100.0, 0.42);
        var gAF = Math.Pow(vc.Fl * Math.Abs(gD) / 100.0, 0.42);
        var bAF = Math.Pow(vc.Fl * Math.Abs(bD) / 100.0, 0.42);
        var rA = ColorMath.Signum(rD) * 400.0 * rAF / (rAF + 27.13);
        var gA = ColorMath.Signum(gD) * 400.0 * gAF / (gAF + 27.13);
        var bA = ColorMath.Signum(bD) * 400.0 * bAF / (bAF + 27.13);

        var a = ((11.0 * rA) + (-12.0 * gA) + bA) / 11.0;
        var b = (rA + gA - (2.0 * bA)) / 9.0;
        var u = ((20.0 * rA) + (20.0 * gA) + (21.0 * bA)) / 20.0;
        var p2 = ((40.0 * rA) + (20.0 * gA) + bA) / 20.0;

        var atanDegrees = Math.Atan2(b, a) * 180.0 / Math.PI;
        var hue = atanDegrees < 0 ? atanDegrees + 360.0 : atanDegrees >= 360 ? atanDegrees - 360.0 : atanDegrees;
        var hueRadians = hue * Math.PI / 180.0;

        var ac = p2 * vc.Nbb;
        var j = 100.0 * Math.Pow(ac / vc.Aw, vc.C * vc.Z);
        var q = 4.0 / vc.C * Math.Sqrt(j / 100.0) * (vc.Aw + 4.0) * vc.FlRoot;

        var huePrime = hue < 20.14 ? hue + 360 : hue;
        var eHue = 0.25 * (Math.Cos((huePrime * Math.PI / 180.0) + 2.0) + 3.8);
        var p1 = 50000.0 / 13.0 * eHue * vc.Nc * vc.Ncb;
        var t = p1 * Math.Sqrt((a * a) + (b * b)) / (u + 0.305);
        var alpha = Math.Pow(1.64 - Math.Pow(0.29, vc.N), 0.73) * Math.Pow(t, 0.9);

        var c = alpha * Math.Sqrt(j / 100.0);
        var mm = c * vc.FlRoot;
        var s = 50.0 * Math.Sqrt(alpha * vc.C / (vc.Aw + 4.0));

        var jstar = (1.0 + (100.0 * 0.007)) * j / (1.0 + (0.007 * j));
        var mstar = 1.0 / 0.0228 * Math.Log(1.0 + (0.0228 * mm));
        var astar = mstar * Math.Cos(hueRadians);
        var bstar = mstar * Math.Sin(hueRadians);

        return new Cam16(hue, c, j, q, mm, s, jstar, astar, bstar);
    }
}

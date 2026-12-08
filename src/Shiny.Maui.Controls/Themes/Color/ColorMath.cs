namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// The colour-science primitives the HCT engine is built on: sRGB transfer functions, XYZ, CIELAB
/// L*, and the handful of angle and matrix helpers the solver needs.
/// </summary>
/// <remarks>
/// <para>A port of the <c>ColorUtils</c> and <c>MathUtils</c> classes in Google's
/// material-color-utilities. Colours travel as packed ARGB <see cref="int"/>s, as they do there,
/// because the solver is a tight numeric loop and allocating a MAUI <c>Color</c> per step would cost
/// more than the maths.</para>
/// <para>Linear RGB components are on a 0–100 scale (not 0–1) throughout, matching the reference
/// implementation, so constants copied from it keep their meaning.</para>
/// </remarks>
static class ColorMath
{
    static readonly double[][] SrgbToXyz =
    [
        [0.41233895, 0.35762064, 0.18051042],
        [0.2126, 0.7152, 0.0722],
        [0.01932141, 0.11916382, 0.95034478],
    ];

    static readonly double[][] XyzToSrgb =
    [
        [3.2413774792388685, -1.5376652402851851, -0.49885366846268053],
        [-0.9691452513005321, 1.8758853451067872, 0.04156585616912061],
        [0.05562093689691305, -0.20395524564742123, 1.0571799111220335],
    ];

    /// <summary>The D65 white point, in XYZ with Y = 100.</summary>
    public static readonly double[] WhitePointD65 = [95.047, 100.0, 108.883];

    public static int ArgbFromRgb(int red, int green, int blue)
        => (255 << 24) | ((red & 255) << 16) | ((green & 255) << 8) | (blue & 255);

    public static int ArgbFromLinrgb(double[] linrgb)
        => ArgbFromRgb(Delinearized(linrgb[0]), Delinearized(linrgb[1]), Delinearized(linrgb[2]));

    public static int AlphaFromArgb(int argb) => (argb >> 24) & 255;

    public static int RedFromArgb(int argb) => (argb >> 16) & 255;

    public static int GreenFromArgb(int argb) => (argb >> 8) & 255;

    public static int BlueFromArgb(int argb) => argb & 255;

    public static int ArgbFromXyz(double x, double y, double z)
    {
        var m = XyzToSrgb;
        var linearR = (m[0][0] * x) + (m[0][1] * y) + (m[0][2] * z);
        var linearG = (m[1][0] * x) + (m[1][1] * y) + (m[1][2] * z);
        var linearB = (m[2][0] * x) + (m[2][1] * y) + (m[2][2] * z);
        return ArgbFromRgb(Delinearized(linearR), Delinearized(linearG), Delinearized(linearB));
    }

    public static double[] XyzFromArgb(int argb)
    {
        var r = Linearized(RedFromArgb(argb));
        var g = Linearized(GreenFromArgb(argb));
        var b = Linearized(BlueFromArgb(argb));
        return MatrixMultiply([r, g, b], SrgbToXyz);
    }

    public static double[] LabFromArgb(int argb)
    {
        var xyz = XyzFromArgb(argb);
        var fx = LabF(xyz[0] / WhitePointD65[0]);
        var fy = LabF(xyz[1] / WhitePointD65[1]);
        var fz = LabF(xyz[2] / WhitePointD65[2]);
        return [(116.0 * fy) - 16, 500.0 * (fx - fy), 200.0 * (fy - fz)];
    }

    public static int ArgbFromLstar(double lstar)
    {
        var component = Delinearized(YFromLstar(lstar));
        return ArgbFromRgb(component, component, component);
    }

    public static double LstarFromArgb(int argb) => (116.0 * LabF(XyzFromArgb(argb)[1] / 100.0)) - 16.0;

    /// <summary>Relative luminance (0–100) of a given L*.</summary>
    public static double YFromLstar(double lstar) => 100.0 * LabInvf((lstar + 16.0) / 116.0);

    /// <summary>L* of a given relative luminance (0–100).</summary>
    public static double LstarFromY(double y) => (LabF(y / 100.0) * 116.0) - 16.0;

    /// <summary>An 8-bit sRGB channel to linear, on 0–100.</summary>
    public static double Linearized(int rgbComponent)
    {
        var normalized = rgbComponent / 255.0;
        return normalized <= 0.040449936
            ? normalized / 12.92 * 100.0
            : Math.Pow((normalized + 0.055) / 1.055, 2.4) * 100.0;
    }

    /// <summary>A linear channel on 0–100 to 8-bit sRGB, rounded and clamped.</summary>
    public static int Delinearized(double rgbComponent)
    {
        var normalized = rgbComponent / 100.0;
        var delinearized = normalized <= 0.0031308
            ? normalized * 12.92
            : (1.055 * Math.Pow(normalized, 1.0 / 2.4)) - 0.055;
        return Math.Clamp((int)Math.Round(delinearized * 255.0, MidpointRounding.AwayFromZero), 0, 255);
    }

    static double LabF(double t)
    {
        const double e = 216.0 / 24389.0;
        const double kappa = 24389.0 / 27.0;
        return t > e ? Math.Cbrt(t) : ((kappa * t) + 16) / 116;
    }

    static double LabInvf(double ft)
    {
        const double e = 216.0 / 24389.0;
        const double kappa = 24389.0 / 27.0;
        var ft3 = ft * ft * ft;
        return ft3 > e ? ft3 : ((116 * ft) - 16) / kappa;
    }

    // ------------------------------------------------------------------------------- MathUtils

    public static int Signum(double num) => num < 0 ? -1 : num == 0 ? 0 : 1;

    public static double Lerp(double start, double stop, double amount) => ((1.0 - amount) * start) + (amount * stop);

    public static double SanitizeDegrees(double degrees)
    {
        degrees %= 360.0;
        if (degrees < 0)
            degrees += 360.0;
        return degrees;
    }

    public static double DifferenceDegrees(double a, double b) => 180.0 - Math.Abs(Math.Abs(a - b) - 180.0);

    public static double[] MatrixMultiply(double[] row, double[][] matrix) =>
    [
        (row[0] * matrix[0][0]) + (row[1] * matrix[0][1]) + (row[2] * matrix[0][2]),
        (row[0] * matrix[1][0]) + (row[1] * matrix[1][1]) + (row[2] * matrix[1][2]),
        (row[0] * matrix[2][0]) + (row[1] * matrix[2][1]) + (row[2] * matrix[2][2]),
    ];

    public static double[][] Multiply(double[][] a, double[][] b)
    {
        var result = new double[3][];
        for (var i = 0; i < 3; i++)
        {
            result[i] = new double[3];
            for (var j = 0; j < 3; j++)
                result[i][j] = (a[i][0] * b[0][j]) + (a[i][1] * b[1][j]) + (a[i][2] * b[2][j]);
        }
        return result;
    }

    public static double[][] Invert(double[][] m)
    {
        var a = m[0][0]; var b = m[0][1]; var c = m[0][2];
        var d = m[1][0]; var e = m[1][1]; var f = m[1][2];
        var g = m[2][0]; var h = m[2][1]; var i = m[2][2];

        var det = (a * ((e * i) - (f * h))) - (b * ((d * i) - (f * g))) + (c * ((d * h) - (e * g)));
        var inv = 1.0 / det;

        return
        [
            [((e * i) - (f * h)) * inv, ((c * h) - (b * i)) * inv, ((b * f) - (c * e)) * inv],
            [((f * g) - (d * i)) * inv, ((a * i) - (c * g)) * inv, ((c * d) - (a * f)) * inv],
            [((d * h) - (e * g)) * inv, ((b * g) - (a * h)) * inv, ((a * e) - (b * d)) * inv],
        ];
    }

    /// <summary>The CAM16 cone-response matrix (XYZ to "RGB" in CAM16's sense).</summary>
    public static readonly double[][] XyzToCam16Rgb =
    [
        [0.401288, 0.650173, -0.051461],
        [-0.250268, 1.204414, 0.045854],
        [-0.002079, 0.048952, 0.953127],
    ];

    public static readonly double[][] SrgbToXyzMatrix = SrgbToXyz;

    /// <summary>A MAUI colour to packed ARGB, dropping alpha to opaque (schemes are built from opaque seeds).</summary>
    public static int ToArgb(this Microsoft.Maui.Graphics.Color color)
    {
        color.ToRgb(out var r, out var g, out var b);
        return ArgbFromRgb(r, g, b);
    }

    public static Microsoft.Maui.Graphics.Color ToMauiColor(int argb)
        => Microsoft.Maui.Graphics.Color.FromRgba(RedFromArgb(argb), GreenFromArgb(argb), BlueFromArgb(argb), AlphaFromArgb(argb));
}

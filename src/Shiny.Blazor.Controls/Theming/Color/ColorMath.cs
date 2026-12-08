namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// sRGB, CIE XYZ and L* conversions the colour engine is built on.
/// </summary>
/// <remarks>
/// Blazor's own copy. The MAUI host has a separate engine on purpose: the two hosts share token
/// names, not code. Linear RGB and XYZ here are on a 0..100 scale, as in Material Color Utilities.
/// </remarks>
static class ColorMath
{
    static readonly double[][] SrgbToXyz =
    [
        [0.41233895, 0.35762064, 0.18051042],
        [0.2126, 0.7152, 0.0722],
        [0.01932141, 0.11916382, 0.95034478]
    ];

    static readonly double[][] XyzToSrgb =
    [
        [3.2413774792388685, -1.5376652402851851, -0.49885366846268053],
        [-0.9691452513005321, 1.8758853451067872, 0.04156585616912061],
        [0.05562093689691305, -0.20395524564742123, 1.0571799111220335]
    ];

    /// <summary>D65, the white point the default viewing conditions assume.</summary>
    public static readonly double[] WhitePointD65 = [95.047, 100.0, 108.883];


    public static int ArgbFromRgb(int r, int g, int b)
        => unchecked((int)(0xFF000000u | ((uint)(r & 255) << 16) | ((uint)(g & 255) << 8) | (uint)(b & 255)));

    public static int Red(int argb) => (argb >> 16) & 255;
    public static int Green(int argb) => (argb >> 8) & 255;
    public static int Blue(int argb) => argb & 255;


    /// <summary>0..255 channel to 0..100 linear.</summary>
    public static double Linearized(int component)
    {
        var normalized = component / 255.0;
        return normalized <= 0.040449936
            ? normalized / 12.92 * 100.0
            : Math.Pow((normalized + 0.055) / 1.055, 2.4) * 100.0;
    }

    /// <summary>0..100 linear to a 0..255 channel, clamped.</summary>
    public static int Delinearized(double rgbComponent)
    {
        var normalized = rgbComponent / 100.0;
        var delinearized = normalized <= 0.0031308
            ? normalized * 12.92
            : 1.055 * Math.Pow(normalized, 1.0 / 2.4) - 0.055;

        return Math.Clamp((int)Math.Round(delinearized * 255.0), 0, 255);
    }


    public static int ArgbFromLinrgb(double r, double g, double b)
        => ArgbFromRgb(Delinearized(r), Delinearized(g), Delinearized(b));


    public static (double X, double Y, double Z) XyzFromArgb(int argb)
    {
        var r = Linearized(Red(argb));
        var g = Linearized(Green(argb));
        var b = Linearized(Blue(argb));

        return (
            SrgbToXyz[0][0] * r + SrgbToXyz[0][1] * g + SrgbToXyz[0][2] * b,
            SrgbToXyz[1][0] * r + SrgbToXyz[1][1] * g + SrgbToXyz[1][2] * b,
            SrgbToXyz[2][0] * r + SrgbToXyz[2][1] * g + SrgbToXyz[2][2] * b
        );
    }


    public static (double R, double G, double B) LinrgbFromXyz(double x, double y, double z) => (
        XyzToSrgb[0][0] * x + XyzToSrgb[0][1] * y + XyzToSrgb[0][2] * z,
        XyzToSrgb[1][0] * x + XyzToSrgb[1][1] * y + XyzToSrgb[1][2] * z,
        XyzToSrgb[2][0] * x + XyzToSrgb[2][1] * y + XyzToSrgb[2][2] * z
    );


    /// <summary>CIE L* (perceptual lightness, 0..100) of a colour. This is what HCT calls tone.</summary>
    public static double LstarFromArgb(int argb) => LstarFromY(XyzFromArgb(argb).Y);

    public static double LstarFromY(double y) => 116.0 * LabF(y / 100.0) - 16.0;

    public static double YFromLstar(double lstar) => 100.0 * LabInvF((lstar + 16.0) / 116.0);

    /// <summary>The grey with this L*.</summary>
    public static int ArgbFromLstar(double lstar)
    {
        var component = Delinearized(YFromLstar(lstar));
        return ArgbFromRgb(component, component, component);
    }


    /// <summary>CIELAB, used only by the temperature model (which is defined in LAB).</summary>
    public static (double L, double A, double B) LabFromArgb(int argb)
    {
        var (x, y, z) = XyzFromArgb(argb);
        var fx = LabF(x / WhitePointD65[0]);
        var fy = LabF(y / WhitePointD65[1]);
        var fz = LabF(z / WhitePointD65[2]);
        return (116.0 * fy - 16.0, 500.0 * (fx - fy), 200.0 * (fy - fz));
    }


    static double LabF(double t)
    {
        const double e = 216.0 / 24389.0;
        const double kappa = 24389.0 / 27.0;
        return t > e ? Math.Cbrt(t) : (kappa * t + 16.0) / 116.0;
    }

    static double LabInvF(double ft)
    {
        const double e = 216.0 / 24389.0;
        const double kappa = 24389.0 / 27.0;
        var ft3 = ft * ft * ft;
        return ft3 > e ? ft3 : (116.0 * ft - 16.0) / kappa;
    }


    public static double SanitizeDegrees(double degrees)
    {
        var d = degrees % 360.0;
        return d < 0 ? d + 360.0 : d;
    }

    public static double DifferenceDegrees(double a, double b) => 180.0 - Math.Abs(Math.Abs(a - b) - 180.0);

    public static double Lerp(double start, double stop, double amount) => (1.0 - amount) * start + amount * stop;


    public static string ToHex(int argb) => $"#{Red(argb):X2}{Green(argb):X2}{Blue(argb):X2}";

    /// <summary>Parses <c>#RGB</c>, <c>#RRGGBB</c> or <c>#AARRGGBB</c> (alpha ignored), with or without the hash.</summary>
    public static int ParseHex(string hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hex);

        var value = hex.Trim().TrimStart('#');
        if (value.Length == 3)
            value = String.Concat(value.Select(c => new string(c, 2)));

        if (value.Length == 8)
            value = value[2..];

        if (value.Length != 6 || !Int32.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out var rgb))
            throw new FormatException($"'{hex}' is not a #RRGGBB colour.");

        return unchecked((int)(0xFF000000u | (uint)rgb));
    }
}

namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// The CAM16 colour appearance model under Material's default viewing conditions (D65, a 200 lux
/// surround, an L* 50 background). Hue and chroma in HCT are CAM16's.
/// </summary>
static class Cam16
{
    // Default viewing conditions, computed once.
    static readonly double N, Aw, Nbb, Ncb, C, Nc, Fl, FlRoot, Z;
    static readonly double[] RgbD;

    static Cam16()
    {
        var white = ColorMath.WhitePointD65;
        var adaptingLuminance = 200.0 / Math.PI * ColorMath.YFromLstar(50.0) / 100.0;
        const double backgroundLstar = 50.0;
        const double surround = 2.0;

        var rW = white[0] * 0.401288 + white[1] * 0.650173 + white[2] * -0.051461;
        var gW = white[0] * -0.250268 + white[1] * 1.204414 + white[2] * 0.045854;
        var bW = white[0] * -0.002079 + white[1] * 0.048952 + white[2] * 0.953127;

        var f = 0.8 + surround / 10.0;
        C = f >= 0.9 ? ColorMath.Lerp(0.59, 0.69, (f - 0.9) * 10.0) : ColorMath.Lerp(0.525, 0.59, (f - 0.8) * 10.0);
        var d = Math.Clamp(f * (1.0 - 1.0 / 3.6 * Math.Exp((-adaptingLuminance - 42.0) / 92.0)), 0.0, 1.0);
        Nc = f;
        RgbD =
        [
            d * (100.0 / rW) + 1.0 - d,
            d * (100.0 / gW) + 1.0 - d,
            d * (100.0 / bW) + 1.0 - d
        ];

        var k = 1.0 / (5.0 * adaptingLuminance + 1.0);
        var k4 = k * k * k * k;
        var k4F = 1.0 - k4;
        Fl = k4 * adaptingLuminance + 0.1 * k4F * k4F * Math.Cbrt(5.0 * adaptingLuminance);
        FlRoot = Math.Pow(Fl, 0.25);
        N = ColorMath.YFromLstar(backgroundLstar) / white[1];
        Z = 1.48 + Math.Sqrt(N);
        Nbb = 0.725 / Math.Pow(N, 0.2);
        Ncb = Nbb;

        var rAF = Math.Pow(Fl * RgbD[0] * rW / 100.0, 0.42);
        var gAF = Math.Pow(Fl * RgbD[1] * gW / 100.0, 0.42);
        var bAF = Math.Pow(Fl * RgbD[2] * bW / 100.0, 0.42);
        var rA = 400.0 * rAF / (rAF + 27.13);
        var gA = 400.0 * gAF / (gAF + 27.13);
        var bA = 400.0 * bAF / (bAF + 27.13);
        Aw = (2.0 * rA + gA + 0.05 * bA) * Nbb;
    }


    /// <summary>CAM16 hue (degrees), chroma and lightness J of an sRGB colour.</summary>
    public static (double Hue, double Chroma, double J) FromArgb(int argb)
    {
        var (x, y, z) = ColorMath.XyzFromArgb(argb);

        var rC = 0.401288 * x + 0.650173 * y - 0.051461 * z;
        var gC = -0.250268 * x + 1.204414 * y + 0.045854 * z;
        var bC = -0.002079 * x + 0.048952 * y + 0.953127 * z;

        var rD = RgbD[0] * rC;
        var gD = RgbD[1] * gC;
        var bD = RgbD[2] * bC;

        var rAF = Math.Pow(Fl * Math.Abs(rD) / 100.0, 0.42);
        var gAF = Math.Pow(Fl * Math.Abs(gD) / 100.0, 0.42);
        var bAF = Math.Pow(Fl * Math.Abs(bD) / 100.0, 0.42);
        var rA = Math.Sign(rD) * 400.0 * rAF / (rAF + 27.13);
        var gA = Math.Sign(gD) * 400.0 * gAF / (gAF + 27.13);
        var bA = Math.Sign(bD) * 400.0 * bAF / (bAF + 27.13);

        var a = (11.0 * rA + -12.0 * gA + bA) / 11.0;
        var b = (rA + gA - 2.0 * bA) / 9.0;
        var u = (20.0 * rA + 20.0 * gA + 21.0 * bA) / 20.0;
        var p2 = (40.0 * rA + 20.0 * gA + bA) / 20.0;

        var hue = ColorMath.SanitizeDegrees(Math.Atan2(b, a) * 180.0 / Math.PI);
        var ac = p2 * Nbb;
        var j = 100.0 * Math.Pow(ac / Aw, C * Z);

        var huePrime = hue < 20.14 ? hue + 360 : hue;
        var eHue = 0.25 * (Math.Cos(huePrime * Math.PI / 180.0 + 2.0) + 3.8);
        var p1 = 50000.0 / 13.0 * eHue * Nc * Ncb;
        var t = p1 * Math.Sqrt(a * a + b * b) / (u + 0.305);
        var alpha = Math.Pow(t, 0.9) * Math.Pow(1.64 - Math.Pow(0.29, N), 0.73);
        var chroma = alpha * Math.Sqrt(j / 100.0);

        return (hue, chroma, j);
    }


    /// <summary>CIE XYZ (0..100) of the CAM16 colour with lightness J, chroma and hue.</summary>
    public static (double X, double Y, double Z) ToXyz(double j, double chroma, double hue)
    {
        var alpha = chroma == 0.0 || j == 0.0 ? 0.0 : chroma / Math.Sqrt(j / 100.0);
        var t = Math.Pow(alpha / Math.Pow(1.64 - Math.Pow(0.29, N), 0.73), 1.0 / 0.9);
        var hRad = hue * Math.PI / 180.0;

        var eHue = 0.25 * (Math.Cos(hRad + 2.0) + 3.8);
        var ac = Aw * Math.Pow(j / 100.0, 1.0 / C / Z);
        var p1 = eHue * (50000.0 / 13.0) * Nc * Ncb;
        var p2 = ac / Nbb;

        var hSin = Math.Sin(hRad);
        var hCos = Math.Cos(hRad);

        var gamma = 23.0 * (p2 + 0.305) * t / (23.0 * p1 + 11.0 * t * hCos + 108.0 * t * hSin);
        var a = gamma * hCos;
        var b = gamma * hSin;
        var rA = (460.0 * p2 + 451.0 * a + 288.0 * b) / 1403.0;
        var gA = (460.0 * p2 - 891.0 * a - 261.0 * b) / 1403.0;
        var bA = (460.0 * p2 - 220.0 * a - 6300.0 * b) / 1403.0;

        var rF = Unadapt(rA) / RgbD[0];
        var gF = Unadapt(gA) / RgbD[1];
        var bF = Unadapt(bA) / RgbD[2];

        return (
            1.86206786 * rF - 1.01125463 * gF + 0.14918677 * bF,
            0.38752654 * rF + 0.62144744 * gF - 0.00897398 * bF,
            -0.01584150 * rF - 0.03412294 * gF + 1.04996444 * bF
        );
    }


    static double Unadapt(double adapted)
    {
        var abs = Math.Abs(adapted);
        var baseValue = Math.Max(0, 27.13 * abs / (400.0 - abs));
        return Math.Sign(adapted) * (100.0 / Fl) * Math.Pow(baseValue, 1.0 / 0.42);
    }
}

namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// Finds the sRGB colour with a given CAM16 hue and chroma at a given L* — or, when that chroma
/// cannot be reached at that lightness, the most chromatic colour that can.
/// </summary>
/// <remarks>
/// <para>A port of material-color-utilities' <c>HctSolver</c>. It is the reason HCT is usable for
/// palettes at all: "tone 40 of this hue" has to come out at exactly L* 40, or the contrast between
/// two tones stops being a property of the tones and becomes a property of the hue.</para>
/// <para>Two stages. <see cref="FindResultByJ"/> runs Newton's method on CAM16 J until the luminance
/// matches; it succeeds whenever the requested colour is inside the sRGB gamut. When it is not, the
/// answer lies on the gamut's surface, and <see cref="BisectToLimit"/> walks that surface — the
/// intersection of the constant-luminance plane with the RGB cube is a polygon, so the colour is
/// bracketed between two of its vertices by hue and then bisected across the sRGB "critical planes"
/// (the linear values where an 8-bit channel ticks over) until it is exact to the 8-bit grid.</para>
/// <para>The reference ships its matrices and the 255 critical planes as literal tables. Here they
/// are derived at type initialisation from the same definitions — the scaled-discount matrix is the
/// CAM16 cone matrix with the default viewing conditions' adaptation folded in — so there is no
/// 300-line table to get one digit wrong in.</para>
/// </remarks>
static class HctSolver
{
    static readonly double[][] ScaledDiscountFromLinrgb;
    static readonly double[][] LinrgbFromScaledDiscount;
    static readonly double[] YFromLinrgb = [0.2126, 0.7152, 0.0722];
    static readonly double[] CriticalPlanes;

    static HctSolver()
    {
        var vc = ViewingConditions.Default;
        var cam = ColorMath.Multiply(ColorMath.XyzToCam16Rgb, ColorMath.SrgbToXyzMatrix);

        ScaledDiscountFromLinrgb = new double[3][];
        for (var i = 0; i < 3; i++)
        {
            var factor = vc.RgbD[i] * vc.Fl / 100.0;
            ScaledDiscountFromLinrgb[i] = [cam[i][0] * factor, cam[i][1] * factor, cam[i][2] * factor];
        }

        LinrgbFromScaledDiscount = ColorMath.Invert(ScaledDiscountFromLinrgb);

        // The linear value (0-100) at which delinearising lands exactly on i + 0.5 - the boundary
        // between two adjacent 8-bit channel values.
        CriticalPlanes = new double[255];
        for (var i = 0; i < 255; i++)
        {
            var normalized = (i + 0.5) / 255.0;
            CriticalPlanes[i] = normalized <= 0.040449936
                ? normalized / 12.92 * 100.0
                : Math.Pow((normalized + 0.055) / 1.055, 2.4) * 100.0;
        }
    }

    static double SanitizeRadians(double angle) => (angle + (Math.PI * 8)) % (Math.PI * 2);

    static double TrueDelinearized(double rgbComponent)
    {
        var normalized = rgbComponent / 100.0;
        var delinearized = normalized <= 0.0031308
            ? normalized * 12.92
            : (1.055 * Math.Pow(normalized, 1.0 / 2.4)) - 0.055;
        return delinearized * 255.0;
    }

    static double ChromaticAdaptation(double component)
    {
        var af = Math.Pow(Math.Abs(component), 0.42);
        return ColorMath.Signum(component) * 400.0 * af / (af + 27.13);
    }

    /// <summary>The CAM16 hue, in radians, of a linear RGB colour.</summary>
    static double HueOf(double[] linrgb)
    {
        var sd = ColorMath.MatrixMultiply(linrgb, ScaledDiscountFromLinrgb);
        var rA = ChromaticAdaptation(sd[0]);
        var gA = ChromaticAdaptation(sd[1]);
        var bA = ChromaticAdaptation(sd[2]);
        var a = ((11.0 * rA) + (-12.0 * gA) + bA) / 11.0;
        var b = (rA + gA - (2.0 * bA)) / 9.0;
        return Math.Atan2(b, a);
    }

    static bool AreInCyclicOrder(double a, double b, double c)
    {
        var deltaAB = SanitizeRadians(b - a);
        var deltaAC = SanitizeRadians(c - a);
        return deltaAB < deltaAC;
    }

    static double Intercept(double source, double mid, double target) => (mid - source) / (target - source);

    static double[] LerpPoint(double[] source, double t, double[] target) =>
    [
        source[0] + ((target[0] - source[0]) * t),
        source[1] + ((target[1] - source[1]) * t),
        source[2] + ((target[2] - source[2]) * t),
    ];

    static double[] SetCoordinate(double[] source, double coordinate, double[] target, int axis)
        => LerpPoint(source, Intercept(source[axis], coordinate, target[axis]), target);

    static bool IsBounded(double x) => x >= 0.0 && x <= 100.0;

    /// <summary>
    /// The nth possible vertex of the polygon where the plane of constant luminance <paramref name="y"/>
    /// cuts the RGB cube: two channels pinned to 0 or 100, the third solved for. Null when the third
    /// falls outside the cube, which means that edge does not cross the plane.
    /// </summary>
    static double[]? NthVertex(double y, int n)
    {
        var kR = YFromLinrgb[0];
        var kG = YFromLinrgb[1];
        var kB = YFromLinrgb[2];
        var coordA = n % 4 <= 1 ? 0.0 : 100.0;
        var coordB = n % 2 == 0 ? 0.0 : 100.0;

        if (n < 4)
        {
            var r = (y - (coordA * kG) - (coordB * kB)) / kR;
            return IsBounded(r) ? [r, coordA, coordB] : null;
        }

        if (n < 8)
        {
            var g = (y - (coordB * kR) - (coordA * kB)) / kG;
            return IsBounded(g) ? [coordB, g, coordA] : null;
        }

        var bb = (y - (coordA * kR) - (coordB * kG)) / kB;
        return IsBounded(bb) ? [coordA, coordB, bb] : null;
    }

    /// <summary>The two polygon vertices whose hues bracket <paramref name="targetHue"/>.</summary>
    static (double[] Left, double[] Right) BisectToSegment(double y, double targetHue)
    {
        double[] left = [-1.0, -1.0, -1.0];
        var right = left;
        var leftHue = 0.0;
        var rightHue = 0.0;
        var initialized = false;
        var uncut = true;

        var vertices = Enumerable.Range(0, 12)
            .Select(n => NthVertex(y, n))
            .Where(v => v is not null)
            .Select(v => v!);

        foreach (var mid in vertices)
        {
            var midHue = HueOf(mid);
            if (!initialized)
            {
                left = mid;
                right = mid;
                leftHue = midHue;
                rightHue = midHue;
                initialized = true;
            }
            else if (uncut || AreInCyclicOrder(leftHue, midHue, rightHue))
            {
                uncut = false;
                if (AreInCyclicOrder(leftHue, targetHue, midHue))
                {
                    right = mid;
                    rightHue = midHue;
                }
                else
                {
                    left = mid;
                    leftHue = midHue;
                }
            }
        }

        return (left, right);
    }

    static double[] Midpoint(double[] a, double[] b) => [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2];

    static int CriticalPlaneBelow(double x) => (int)Math.Floor(x - 0.5);

    static int CriticalPlaneAbove(double x) => (int)Math.Ceiling(x - 0.5);

    /// <summary>The most chromatic in-gamut colour at luminance <paramref name="y"/> and hue <paramref name="targetHue"/>.</summary>
    static double[] BisectToLimit(double y, double targetHue)
    {
        var (left, right) = BisectToSegment(y, targetHue);
        var leftHue = HueOf(left);

        for (var axis = 0; axis < 3; axis++)
        {
            if (left[axis] != right[axis])
            {
                int lPlane;
                int rPlane;
                if (left[axis] < right[axis])
                {
                    lPlane = CriticalPlaneBelow(TrueDelinearized(left[axis]));
                    rPlane = CriticalPlaneAbove(TrueDelinearized(right[axis]));
                }
                else
                {
                    lPlane = CriticalPlaneAbove(TrueDelinearized(left[axis]));
                    rPlane = CriticalPlaneBelow(TrueDelinearized(right[axis]));
                }

                for (var i = 0; i < 8 && Math.Abs(rPlane - lPlane) > 1; i++)
                {
                    var mPlane = (int)Math.Floor((lPlane + rPlane) / 2.0);
                    var mid = SetCoordinate(left, CriticalPlanes[mPlane], right, axis);
                    var midHue = HueOf(mid);
                    if (AreInCyclicOrder(leftHue, targetHue, midHue))
                    {
                        right = mid;
                        rPlane = mPlane;
                    }
                    else
                    {
                        left = mid;
                        leftHue = midHue;
                        lPlane = mPlane;
                    }
                }
            }
        }

        return Midpoint(left, right);
    }

    static double InverseChromaticAdaptation(double adapted)
    {
        var adaptedAbs = Math.Abs(adapted);
        var b = Math.Max(0, 27.13 * adaptedAbs / (400.0 - adaptedAbs));
        return ColorMath.Signum(adapted) * Math.Pow(b, 1.0 / 0.42);
    }

    /// <summary>
    /// Newton's method on J. Returns the colour when it is in gamut, or zero (never a valid opaque
    /// ARGB) when it is not.
    /// </summary>
    static int FindResultByJ(double hueRadians, double chroma, double y)
    {
        var vc = ViewingConditions.Default;

        // An initial estimate of J from Y; the iteration converges in two or three steps from here.
        var j = Math.Sqrt(y) * 11.0;
        var tInnerCoeff = 1 / Math.Pow(1.64 - Math.Pow(0.29, vc.N), 0.73);
        var eHue = 0.25 * (Math.Cos(hueRadians + 2.0) + 3.8);
        var p1 = eHue * (50000.0 / 13.0) * vc.Nc * vc.Ncb;
        var hSin = Math.Sin(hueRadians);
        var hCos = Math.Cos(hueRadians);

        for (var round = 0; round < 5; round++)
        {
            var jNormalized = j / 100.0;
            var alpha = chroma == 0.0 || j == 0.0 ? 0.0 : chroma / Math.Sqrt(jNormalized);
            var t = Math.Pow(alpha * tInnerCoeff, 1.0 / 0.9);
            var ac = vc.Aw * Math.Pow(jNormalized, 1.0 / vc.C / vc.Z);
            var p2 = ac / vc.Nbb;
            var gamma = 23.0 * (p2 + 0.305) * t / ((23.0 * p1) + (11 * t * hCos) + (108.0 * t * hSin));
            var a = gamma * hCos;
            var b = gamma * hSin;
            var rA = ((460.0 * p2) + (451.0 * a) + (288.0 * b)) / 1403.0;
            var gA = ((460.0 * p2) - (891.0 * a) - (261.0 * b)) / 1403.0;
            var bA = ((460.0 * p2) - (220.0 * a) - (6300.0 * b)) / 1403.0;

            double[] scaled = [InverseChromaticAdaptation(rA), InverseChromaticAdaptation(gA), InverseChromaticAdaptation(bA)];
            var linrgb = ColorMath.MatrixMultiply(scaled, LinrgbFromScaledDiscount);

            if (linrgb[0] < 0 || linrgb[1] < 0 || linrgb[2] < 0)
                return 0;

            var fnj = (YFromLinrgb[0] * linrgb[0]) + (YFromLinrgb[1] * linrgb[1]) + (YFromLinrgb[2] * linrgb[2]);
            if (fnj <= 0)
                return 0;

            if (round == 4 || Math.Abs(fnj - y) < 0.002)
            {
                if (linrgb[0] > 100.01 || linrgb[1] > 100.01 || linrgb[2] > 100.01)
                    return 0;

                return ColorMath.ArgbFromLinrgb(linrgb);
            }

            // Newton's step, using the fact that Y is roughly proportional to J squared.
            j -= (fnj - y) * j / (2 * fnj);
        }

        return 0;
    }

    /// <summary>
    /// The sRGB colour with the given hue and tone, and the given chroma or as close below it as sRGB
    /// allows at that tone.
    /// </summary>
    /// <param name="hueDegrees">CAM16 hue, 0–360.</param>
    /// <param name="chroma">CAM16 chroma. Reduced to the gamut limit when unreachable.</param>
    /// <param name="lstar">L*, 0–100. The result's L* matches this exactly (to 8-bit precision).</param>
    public static int SolveToArgb(double hueDegrees, double chroma, double lstar)
    {
        if (chroma < 0.0001 || lstar < 0.0001 || lstar > 99.9999)
            return ColorMath.ArgbFromLstar(lstar);

        hueDegrees = ColorMath.SanitizeDegrees(hueDegrees);
        var hueRadians = hueDegrees / 180 * Math.PI;
        var y = ColorMath.YFromLstar(lstar);

        var exact = FindResultByJ(hueRadians, chroma, y);
        if (exact != 0)
            return exact;

        return ColorMath.ArgbFromLinrgb(BisectToLimit(y, hueRadians));
    }
}

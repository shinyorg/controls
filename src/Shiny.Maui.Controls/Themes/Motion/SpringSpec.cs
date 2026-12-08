namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// A damped spring, as M3 Expressive specifies motion: a stiffness and a damping ratio rather than a
/// duration and a curve.
/// </summary>
/// <remarks>
/// <para>MAUI animates with a duration and an <see cref="Easing"/>, so a spring has to be turned into
/// both: <see cref="Duration"/> is the time the spring takes to settle within 0.1% of its target, and
/// <see cref="ToEasing"/> is the spring's displacement over that time, normalised to 0..1. Feeding the
/// pair to <c>Animation.Commit</c> or <c>TranslateTo</c> reproduces the spring exactly — including the
/// overshoot of an under-damped one, which a cubic-bezier easing cannot express.</para>
/// <para>The spring starts at rest and has unit mass, which is how the M3 tokens are defined. That
/// makes it a <em>shape</em>, not a physics simulation: it does not carry a fling's velocity in. A
/// gesture that hands off velocity (a sheet thrown open) still wants a real integrator.</para>
/// </remarks>
public sealed record SpringSpec
{
    /// <summary>Settle threshold: the spring is "done" once it stays within this fraction of its target.</summary>
    const double SettleThreshold = 0.001;

    /// <summary>The longest a spring is allowed to run, so a nearly undamped one cannot animate forever.</summary>
    static readonly TimeSpan MaxDuration = TimeSpan.FromSeconds(5);

    double? settleMs;

    /// <param name="stiffness">Spring constant k (unit mass). Higher is faster.</param>
    /// <param name="dampingRatio">ζ: 1 is critically damped (no overshoot), below 1 bounces, above 1 is sluggish.</param>
    public SpringSpec(double stiffness, double dampingRatio)
    {
        if (stiffness <= 0)
            throw new ArgumentOutOfRangeException(nameof(stiffness), "Stiffness must be positive.");
        if (dampingRatio <= 0)
            throw new ArgumentOutOfRangeException(nameof(dampingRatio), "Damping ratio must be positive.");

        this.Stiffness = stiffness;
        this.DampingRatio = dampingRatio;
    }

    /// <summary>Spring constant k, with unit mass.</summary>
    public double Stiffness { get; }

    /// <summary>Damping ratio ζ.</summary>
    public double DampingRatio { get; }

    /// <summary>How long the spring takes to settle within 0.1% of its target.</summary>
    public TimeSpan Duration => TimeSpan.FromMilliseconds(this.settleMs ??= this.ComputeSettleMilliseconds());

    /// <summary><see cref="Duration"/> in whole milliseconds, for <c>Animation.Commit(length:)</c>.</summary>
    public uint DurationMilliseconds => (uint)Math.Max(1, Math.Round(this.Duration.TotalMilliseconds));

    /// <summary>
    /// The spring's displacement from 0 to 1 at a time in seconds since release. Overshoots past 1 for
    /// an under-damped spring.
    /// </summary>
    public double Position(double seconds)
    {
        if (seconds <= 0)
            return 0;

        var w0 = Math.Sqrt(this.Stiffness);
        var z = this.DampingRatio;

        if (z < 1)
        {
            var wd = w0 * Math.Sqrt(1 - (z * z));
            var envelope = Math.Exp(-z * w0 * seconds);
            return 1 - (envelope * (Math.Cos(wd * seconds) + (z * w0 / wd * Math.Sin(wd * seconds))));
        }

        if (z == 1)
            return 1 - (Math.Exp(-w0 * seconds) * (1 + (w0 * seconds)));

        var root = Math.Sqrt((z * z) - 1);
        var r1 = -w0 * (z - root);
        var r2 = -w0 * (z + root);
        return 1 - (((r2 * Math.Exp(r1 * seconds)) - (r1 * Math.Exp(r2 * seconds))) / (r2 - r1));
    }

    /// <summary>
    /// The spring as an <see cref="Easing"/> over <see cref="Duration"/>. Pair the two: the easing is
    /// normalised to that duration, so using it with any other length plays the spring faster or slower.
    /// </summary>
    public Easing ToEasing()
    {
        var seconds = this.Duration.TotalSeconds;
        return new Easing(t => t >= 1 ? 1 : this.Position(t * seconds));
    }

    double ComputeSettleMilliseconds()
    {
        // Scan for the last moment the spring is outside the threshold. One millisecond is finer than
        // any frame, and the scan runs once per spring (the result is cached).
        var lastOutside = 0.0;
        var limit = MaxDuration.TotalMilliseconds;
        for (var ms = 1.0; ms <= limit; ms += 1.0)
        {
            if (Math.Abs(1 - this.Position(ms / 1000.0)) > SettleThreshold)
                lastOutside = ms;
        }

        return Math.Max(1, lastOutside);
    }

    public override string ToString() => $"Spring(k={this.Stiffness}, ζ={this.DampingRatio}, {this.DurationMilliseconds}ms)";
}


/// <summary>Easing factories for the M3 motion tokens.</summary>
public static class ShinyEasing
{
    /// <summary>
    /// A CSS-style <c>cubic-bezier(x1, y1, x2, y2)</c> easing.
    /// </summary>
    /// <remarks>
    /// MAUI's built-in easings are fixed curves; the M3 tokens are stated as bezier control points, so
    /// this evaluates the curve the way a browser does — solve x(s) = t for the curve parameter s by
    /// Newton's method (falling back to bisection where the slope is flat), then return y(s). That
    /// keeps a MAUI animation on the same curve as the Blazor host's <c>cubic-bezier()</c>.
    /// </remarks>
    public static Easing CubicBezier(double x1, double y1, double x2, double y2)
    {
        if (x1 < 0 || x1 > 1 || x2 < 0 || x2 > 1)
            throw new ArgumentOutOfRangeException(nameof(x1), "Bezier x control points must be within 0..1.");

        return new Easing(t => Evaluate(t, x1, y1, x2, y2));
    }

    static double Bezier(double s, double p1, double p2)
    {
        var inv = 1 - s;
        return (3 * inv * inv * s * p1) + (3 * inv * s * s * p2) + (s * s * s);
    }

    static double BezierSlope(double s, double p1, double p2)
    {
        var inv = 1 - s;
        return (3 * inv * inv * p1) + (6 * inv * s * (p2 - p1)) + (3 * s * s * (1 - p2));
    }

    static double Evaluate(double t, double x1, double y1, double x2, double y2)
    {
        if (t <= 0)
            return 0;
        if (t >= 1)
            return 1;

        var s = t;
        var converged = false;
        var stalled = false;
        for (var i = 0; i < 8 && !converged && !stalled; i++)
        {
            var x = Bezier(s, x1, x2) - t;
            var slope = BezierSlope(s, x1, x2);
            if (Math.Abs(x) < 1e-6)
                converged = true;
            else if (Math.Abs(slope) < 1e-6)
                stalled = true;
            else
                s -= x / slope;
        }

        // Newton can also wander outside the curve's parameter range; bisection is the safe fallback.
        converged = converged && s >= 0 && s <= 1;

        if (!converged)
        {
            var lo = 0.0;
            var hi = 1.0;
            s = t;
            for (var i = 0; i < 30; i++)
            {
                var x = Bezier(s, x1, x2);
                if (x < t)
                    lo = s;
                else
                    hi = s;
                s = (lo + hi) / 2;
            }
        }

        return Bezier(s, y1, y2);
    }

    /// <summary>M3 standard: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static Easing Standard { get; } = CubicBezier(0.2, 0, 0, 1);

    /// <summary>M3 standard accelerate: <c>cubic-bezier(0.3, 0, 1, 1)</c>.</summary>
    public static Easing StandardAccelerate { get; } = CubicBezier(0.3, 0, 1, 1);

    /// <summary>M3 standard decelerate: <c>cubic-bezier(0, 0, 0, 1)</c>.</summary>
    public static Easing StandardDecelerate { get; } = CubicBezier(0, 0, 0, 1);

    /// <summary>M3 emphasized: <c>cubic-bezier(0.2, 0, 0, 1)</c> (the single-curve approximation the token contract states).</summary>
    public static Easing Emphasized { get; } = CubicBezier(0.2, 0, 0, 1);

    /// <summary>M3 emphasized accelerate: <c>cubic-bezier(0.3, 0, 0.8, 0.15)</c>.</summary>
    public static Easing EmphasizedAccelerate { get; } = CubicBezier(0.3, 0, 0.8, 0.15);

    /// <summary>M3 emphasized decelerate: <c>cubic-bezier(0.05, 0.7, 0.1, 1)</c>.</summary>
    public static Easing EmphasizedDecelerate { get; } = CubicBezier(0.05, 0.7, 0.1, 1);
}


/// <summary>Which M3 motion scheme a theme's springs follow.</summary>
public enum MotionScheme
{
    /// <summary>Critically-ish damped springs (ζ 0.9) — functional, no visible bounce.</summary>
    Standard,

    /// <summary>M3 Expressive: softer, bouncier spatial springs (ζ 0.6–0.8) for hero moments.</summary>
    Expressive,
}

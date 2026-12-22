namespace Shiny.Controls.Analysis;

/// <summary>
/// One Web Audio node in the browser's version of a built-in filter. The Blazor hosts send a list of these to their
/// script, which builds BiquadFilterNode / GainNode / DynamicsCompressorNode / a noise gate worklet to match.
/// </summary>
/// <param name="Type"><c>biquad</c>, <c>gain</c>, <c>compressor</c> or <c>gate</c>.</param>
/// <param name="Kind">The Web Audio biquad type (<c>lowpass</c>, <c>peaking</c>, …) for a biquad.</param>
/// <param name="Frequency">A biquad's frequency in Hz.</param>
/// <param name="Q">A biquad's Q, in Web Audio's terms (dB for low/high-pass, linear otherwise).</param>
/// <param name="Gain">dB: a biquad's or gain node's gain, a compressor's makeup gain.</param>
/// <param name="Threshold">dBFS threshold of a compressor or gate.</param>
/// <param name="Ratio">A compressor's ratio.</param>
/// <param name="Knee">A compressor's knee in dB.</param>
/// <param name="Attack">Attack time in seconds.</param>
/// <param name="Release">Release time in seconds.</param>
/// <param name="Hold">A gate's hold time in seconds.</param>
/// <param name="Range">How far a closed gate turns the signal down, in dB.</param>
public sealed record AudioFilterNode(
    string Type,
    string? Kind = null,
    double Frequency = 0,
    double Q = 0,
    double Gain = 0,
    double Threshold = 0,
    double Ratio = 0,
    double Knee = 0,
    double Attack = 0,
    double Release = 0,
    double Hold = 0,
    double Range = 0);


/// <summary>Flattens a built-in filter (and the chains and equalizers inside it) into the nodes the browser builds.</summary>
public static class AudioFilterGraph
{
    /// <summary>
    /// The browser node list for <paramref name="filter"/>: empty for none (or nothing enabled), <c>null</c> when it
    /// contains a custom <see cref="IAudioFilter"/>, which a browser cannot run.
    /// </summary>
    public static IReadOnlyList<AudioFilterNode>? Describe(IAudioFilter? filter)
    {
        var nodes = new List<AudioFilterNode>();
        return filter is null || Append(filter, nodes) ? nodes : null;
    }

    static bool Append(IAudioFilter filter, List<AudioFilterNode> nodes)
    {
        if (filter is AudioFilter { IsEnabled: false })
            return true;

        switch (filter)
        {
            case AudioFilterChain chain:
                return chain.Filters.All(f => Append(f, nodes));

            case EqualizerFilter eq:
                nodes.AddRange(eq.Bands.Where(b => !b.IsFlat).Select(b => Biquad(b.Kind, b.Frequency, b.Q, b.GainDb)));
                return true;

            case BiquadFilter biquad:
                nodes.Add(Biquad(biquad.Kind, biquad.Frequency, biquad.Q, biquad.GainDb));
                return true;

            case GainFilter gain:
                nodes.Add(new AudioFilterNode("gain", Gain: gain.GainDb));
                return true;

            case CompressorFilter c:
                nodes.Add(new AudioFilterNode("compressor",
                    Threshold: c.ThresholdDb, Ratio: c.Ratio, Knee: c.KneeDb,
                    Attack: c.AttackMs / 1000d, Release: c.ReleaseMs / 1000d, Gain: c.MakeupGainDb));
                return true;

            case NoiseGateFilter g:
                nodes.Add(new AudioFilterNode("gate",
                    Threshold: g.ThresholdDb, Attack: g.AttackMs / 1000d, Hold: g.HoldMs / 1000d,
                    Release: g.ReleaseMs / 1000d, Range: g.RangeDb));
                return true;

            default:
                return false;
        }
    }

    static AudioFilterNode Biquad(BiquadKind kind, double frequency, double q, double gainDb)
    {
        var type = kind switch
        {
            BiquadKind.LowPass => "lowpass",
            BiquadKind.HighPass => "highpass",
            BiquadKind.BandPass => "bandpass",
            BiquadKind.LowShelf => "lowshelf",
            BiquadKind.HighShelf => "highshelf",
            BiquadKind.Notch => "notch",
            BiquadKind.AllPass => "allpass",
            _ => "peaking"
        };

        // Web Audio reads Q in dB for its low/high-pass (the resonance peak), and linearly for the rest
        var webQ = kind is BiquadKind.LowPass or BiquadKind.HighPass ? 20 * Math.Log10(Math.Max(q, 1e-4)) : q;
        return new AudioFilterNode("biquad", type, frequency, webQ, gainDb);
    }

    /// <summary>
    /// Call <paramref name="onChanged"/> whenever any setting inside <paramref name="filter"/> changes. Dispose the
    /// result to stop.
    /// </summary>
    public static IDisposable Watch(IAudioFilter? filter, Action onChanged)
    {
        if (filter is not AudioFilter observable)
            return Nothing.Instance;

        EventHandler handler = (_, _) => onChanged();
        observable.Changed += handler;
        return new Subscription(() => observable.Changed -= handler);
    }

    sealed class Subscription(Action dispose) : IDisposable
    {
        Action? dispose = dispose;
        public void Dispose() => Interlocked.Exchange(ref this.dispose, null)?.Invoke();
    }

    sealed class Nothing : IDisposable
    {
        public static readonly Nothing Instance = new();
        public void Dispose() { }
    }
}

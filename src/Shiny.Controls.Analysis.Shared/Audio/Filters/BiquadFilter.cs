namespace Shiny.Controls.Analysis;

/// <summary>
/// A single second-order filter: low-pass, high-pass, band-pass, shelf, peaking, notch or all-pass, chosen by
/// <see cref="Kind"/>. For several bands at once use <see cref="EqualizerFilter"/>.
/// </summary>
public class BiquadFilter : AudioFilter
{
    Biquad biquad;
    BiquadKind kind;
    double frequency = 1000;
    double q = 0.7071;
    double gainDb;

    /// <summary>A peaking filter at 1 kHz with no gain (a pass-through until a setting changes).</summary>
    public BiquadFilter() : this(BiquadKind.Peaking) { }

    /// <summary>A filter of <paramref name="kind"/>.</summary>
    public BiquadFilter(BiquadKind kind) => this.kind = kind;

    /// <summary>The response. Default <see cref="BiquadKind.Peaking"/>.</summary>
    public BiquadKind Kind
    {
        get => this.kind;
        set => this.Set(ref this.kind, value);
    }

    /// <summary>The corner, centre or shelf frequency in Hz. Clamped to just under half the sample rate. Default 1000.</summary>
    public double Frequency
    {
        get => this.frequency;
        set => this.Set(ref this.frequency, value);
    }

    /// <summary>
    /// The quality factor: how sharp the corner (low/high-pass) or how narrow the band (band-pass, peaking, notch).
    /// Default 0.7071, a flat Butterworth corner. Shelves ignore it.
    /// </summary>
    public double Q
    {
        get => this.q;
        set => this.Set(ref this.q, value);
    }

    /// <summary>Boost (positive) or cut (negative) in dB for <see cref="BiquadKind.Peaking"/> and the shelves; ignored by the rest. Default 0.</summary>
    public double GainDb
    {
        get => this.gainDb;
        set => this.Set(ref this.gainDb, value);
    }

    /// <inheritdoc />
    protected override void OnFormatChanged(int sampleRate, int channels) => this.biquad.Clear();

    /// <inheritdoc />
    protected override void OnSettingsChanged(int sampleRate, int channels)
        => this.biquad.Configure(this.kind, this.frequency, this.q, this.gainDb, sampleRate, channels);

    /// <inheritdoc />
    protected override void OnReset() => this.biquad.Clear();

    /// <inheritdoc />
    protected override void OnProcess(Span<float> interleaved, int sampleRate, int channels)
        => this.biquad.Process(interleaved, channels);
}


/// <summary>Removes what is below <see cref="BiquadFilter.Frequency"/> (default 100 Hz): rumble, wind, handling and desk noise.</summary>
public class HighPassFilter : BiquadFilter
{
    /// <summary>A 12 dB/octave high-pass at 100 Hz.</summary>
    public HighPassFilter() : base(BiquadKind.HighPass) => this.Frequency = 100;
}


/// <summary>Removes what is above <see cref="BiquadFilter.Frequency"/> (default 8 kHz): hiss and harshness.</summary>
public class LowPassFilter : BiquadFilter
{
    /// <summary>A 12 dB/octave low-pass at 8 kHz.</summary>
    public LowPassFilter() : base(BiquadKind.LowPass) => this.Frequency = 8000;
}

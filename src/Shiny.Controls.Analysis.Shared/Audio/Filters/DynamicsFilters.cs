namespace Shiny.Controls.Analysis;

/// <summary>Turns the level up or down by <see cref="GainDb"/>. Changes are ramped across one buffer, so they don't click.</summary>
public class GainFilter : AudioFilter
{
    double gainDb;
    float current = 1f;

    /// <summary>A gain of 0 dB (unchanged).</summary>
    public GainFilter() { }

    /// <summary>A gain of <paramref name="gainDb"/> dB.</summary>
    public GainFilter(double gainDb) => this.gainDb = gainDb;

    /// <summary>The gain in dB: +6 is about twice as loud, −6 half, −∞ silent. Default 0.</summary>
    public double GainDb
    {
        get => this.gainDb;
        set => this.Set(ref this.gainDb, value);
    }

    /// <inheritdoc />
    protected override void OnFormatChanged(int sampleRate, int channels) => this.current = DbToGain(this.gainDb);

    /// <inheritdoc />
    protected override void OnReset() => this.current = DbToGain(this.gainDb);

    /// <inheritdoc />
    protected override void OnProcess(Span<float> interleaved, int sampleRate, int channels)
    {
        var target = DbToGain(this.gainDb);
        var frames = interleaved.Length / channels;
        var step = (target - this.current) / frames;
        var gain = this.current;
        for (var f = 0; f < frames; f++)
        {
            gain += step;
            var row = interleaved.Slice(f * channels, channels);
            for (var c = 0; c < row.Length; c++)
                row[c] *= gain;
        }
        this.current = target;
    }
}


/// <summary>
/// Evens out loudness: anything above <see cref="ThresholdDb"/> is turned down by <see cref="Ratio"/>, so quiet speech
/// and loud passages end up closer together. Add <see cref="MakeupGainDb"/> to bring the result back up.
/// </summary>
/// <remarks>
/// A feed-forward peak compressor with a soft knee, linked across channels so the stereo image doesn't wander. The
/// browser uses its own DynamicsCompressorNode with the same settings, which reacts a little differently.
/// </remarks>
public class CompressorFilter : AudioFilter
{
    double thresholdDb = -24;
    double ratio = 4;
    double kneeDb = 6;
    double attackMs = 5;
    double releaseMs = 200;
    double makeupGainDb;

    float attackCoefficient;
    float releaseCoefficient;
    float envelopeDb;

    /// <summary>The level (dBFS) above which the compressor starts turning the signal down. Default −24.</summary>
    public double ThresholdDb { get => this.thresholdDb; set => this.Set(ref this.thresholdDb, value); }

    /// <summary>How hard: 4 means 4 dB over the threshold comes out as 1 dB over. 1 does nothing; 20+ is a limiter. Default 4.</summary>
    public double Ratio { get => this.ratio; set => this.Set(ref this.ratio, value); }

    /// <summary>The width in dB of the soft corner around the threshold. 0 is a hard knee. Default 6.</summary>
    public double KneeDb { get => this.kneeDb; set => this.Set(ref this.kneeDb, value); }

    /// <summary>How quickly it reacts to a peak, in milliseconds. Default 5.</summary>
    public double AttackMs { get => this.attackMs; set => this.Set(ref this.attackMs, value); }

    /// <summary>How quickly it lets go after a peak, in milliseconds. Default 200.</summary>
    public double ReleaseMs { get => this.releaseMs; set => this.Set(ref this.releaseMs, value); }

    /// <summary>Gain added after compression, in dB, to make up for the level taken away. Default 0.</summary>
    public double MakeupGainDb { get => this.makeupGainDb; set => this.Set(ref this.makeupGainDb, value); }

    /// <inheritdoc />
    protected override void OnFormatChanged(int sampleRate, int channels) => this.envelopeDb = 0;

    /// <inheritdoc />
    protected override void OnSettingsChanged(int sampleRate, int channels)
    {
        this.attackCoefficient = TimeCoefficient(this.attackMs, sampleRate);
        this.releaseCoefficient = TimeCoefficient(this.releaseMs, sampleRate);
    }

    /// <inheritdoc />
    protected override void OnReset() => this.envelopeDb = 0;

    /// <inheritdoc />
    protected override void OnProcess(Span<float> interleaved, int sampleRate, int channels)
    {
        var threshold = (float)this.thresholdDb;
        var slope = 1f / (float)Math.Max(1, this.ratio) - 1f;
        var knee = (float)Math.Max(0, this.kneeDb);
        var makeup = (float)this.makeupGainDb;
        var envelope = this.envelopeDb;

        for (var f = 0; f < interleaved.Length; f += channels)
        {
            var row = interleaved.Slice(f, channels);
            var peak = 0f;
            for (var c = 0; c < row.Length; c++)
                peak = Math.Max(peak, Math.Abs(row[c]));

            var levelDb = peak <= 1e-9f ? -180f : 20f * MathF.Log10(peak);
            var over = levelDb - threshold;
            float reductionDb;
            if (2 * over < -knee)
                reductionDb = 0;
            else if (knee > 0 && 2 * Math.Abs(over) <= knee)
                reductionDb = slope * (over + knee / 2) * (over + knee / 2) / (2 * knee);
            else
                reductionDb = slope * over;

            // the envelope is the gain reduction (≤ 0): falling is attack, recovering toward 0 is release
            var coefficient = reductionDb < envelope ? this.attackCoefficient : this.releaseCoefficient;
            envelope = coefficient * envelope + (1 - coefficient) * reductionDb;

            var gain = MathF.Pow(10, (envelope + makeup) / 20f);
            for (var c = 0; c < row.Length; c++)
                row[c] *= gain;
        }

        this.envelopeDb = envelope;
    }
}


/// <summary>
/// Silences the signal while it is below <see cref="ThresholdDb"/> — room hiss, fan noise and breathing between
/// sentences — and opens as soon as someone speaks.
/// </summary>
public class NoiseGateFilter : AudioFilter
{
    double thresholdDb = -50;
    double attackMs = 2;
    double holdMs = 100;
    double releaseMs = 150;
    double rangeDb = -60;

    float detectorRelease;
    float openCoefficient;
    float closeCoefficient;
    int holdSamples;

    float level;
    float gain;
    int holdRemaining;

    /// <summary>The level (dBFS) the signal must reach to open the gate. Default −50.</summary>
    public double ThresholdDb { get => this.thresholdDb; set => this.Set(ref this.thresholdDb, value); }

    /// <summary>How long the gate takes to open fully, in milliseconds. Default 2.</summary>
    public double AttackMs { get => this.attackMs; set => this.Set(ref this.attackMs, value); }

    /// <summary>How long the gate stays open after the signal drops below the threshold, in milliseconds. Default 100.</summary>
    public double HoldMs { get => this.holdMs; set => this.Set(ref this.holdMs, value); }

    /// <summary>How long the gate takes to close fully (to <see cref="RangeDb"/>) once the hold is over, in milliseconds. Default 150.</summary>
    public double ReleaseMs { get => this.releaseMs; set => this.Set(ref this.releaseMs, value); }

    /// <summary>How far a closed gate turns the signal down, in dB. −60 is near silence; −12 just dips the noise. Default −60.</summary>
    public double RangeDb { get => this.rangeDb; set => this.Set(ref this.rangeDb, value); }

    /// <inheritdoc />
    protected override void OnFormatChanged(int sampleRate, int channels) => this.OnReset();

    /// <inheritdoc />
    protected override void OnSettingsChanged(int sampleRate, int channels)
    {
        this.detectorRelease = TimeCoefficient(20, sampleRate);
        // the times are to open and close fully (60 dB), not one time constant: ln(1000) ≈ 6.9 time constants
        this.openCoefficient = TimeCoefficient(this.attackMs / 6.9, sampleRate);
        this.closeCoefficient = TimeCoefficient(this.releaseMs / 6.9, sampleRate);
        this.holdSamples = (int)(this.holdMs / 1000d * sampleRate);
    }

    /// <inheritdoc />
    protected override void OnReset()
    {
        // start closed: the first syllable opens it within the attack time, while noise at the start is never let through
        this.level = 0;
        this.gain = DbToGain(Math.Min(0, this.rangeDb));
        this.holdRemaining = 0;
    }

    /// <inheritdoc />
    protected override void OnProcess(Span<float> interleaved, int sampleRate, int channels)
    {
        var threshold = DbToGain(this.thresholdDb);
        var floor = DbToGain(Math.Min(0, this.rangeDb));
        var level = this.level;
        var gain = this.gain;
        var hold = this.holdRemaining;

        for (var f = 0; f < interleaved.Length; f += channels)
        {
            var row = interleaved.Slice(f, channels);
            var peak = 0f;
            for (var c = 0; c < row.Length; c++)
                peak = Math.Max(peak, Math.Abs(row[c]));

            // peak detector: instant rise, 20 ms fall, so the gate follows syllables rather than single samples
            level = peak > level ? peak : this.detectorRelease * level + (1 - this.detectorRelease) * peak;

            float target;
            if (level >= threshold)
            {
                hold = this.holdSamples;
                target = 1f;
            }
            else if (hold > 0)
            {
                hold--;
                target = 1f;
            }
            else
            {
                target = floor;
            }

            var coefficient = target > gain ? this.openCoefficient : this.closeCoefficient;
            gain = coefficient * gain + (1 - coefficient) * target;

            for (var c = 0; c < row.Length; c++)
                row[c] *= gain;
        }

        this.level = level;
        this.gain = gain;
        this.holdRemaining = hold;
    }
}

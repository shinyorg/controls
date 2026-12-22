namespace Shiny.Controls.Analysis;

/// <summary>The response of a <see cref="BiquadFilter"/> or an <see cref="EqualizerBand"/>, the same set the browser's Web Audio offers.</summary>
public enum BiquadKind
{
    /// <summary>Passes below <c>Frequency</c>, rolls off above it at 12 dB/octave. <c>Q</c> shapes the corner.</summary>
    LowPass,

    /// <summary>Passes above <c>Frequency</c>, rolls off below it at 12 dB/octave — rumble, wind and handling noise.</summary>
    HighPass,

    /// <summary>Passes a band around <c>Frequency</c>, <c>Q</c> wide, and attenuates the rest.</summary>
    BandPass,

    /// <summary>Boosts or cuts everything below <c>Frequency</c> by <c>GainDb</c> — a bass control.</summary>
    LowShelf,

    /// <summary>Boosts or cuts everything above <c>Frequency</c> by <c>GainDb</c> — a treble control.</summary>
    HighShelf,

    /// <summary>Boosts or cuts a band around <c>Frequency</c> by <c>GainDb</c>, <c>Q</c> wide — one band of an equalizer.</summary>
    Peaking,

    /// <summary>Removes a narrow band around <c>Frequency</c> — mains hum at 50/60 Hz.</summary>
    Notch,

    /// <summary>Passes every frequency at the same level and shifts the phase around <c>Frequency</c>.</summary>
    AllPass
}


/// <summary>
/// One second-order section (the RBJ "Audio EQ Cookbook" filters — the same formulas Web Audio's BiquadFilterNode uses,
/// so a filter sounds alike on MAUI and in the browser), run per channel in transposed direct form II.
/// </summary>
struct Biquad
{
    float b0, b1, b2, a1, a2;
    float[] z1, z2;

    public void Configure(BiquadKind kind, double frequency, double q, double gainDb, int sampleRate, int channels)
    {
        if (this.z1 is null || this.z1.Length != channels)
        {
            this.z1 = new float[channels];
            this.z2 = new float[channels];
        }

        var nyquist = sampleRate / 2d;
        var f = Math.Clamp(frequency, 10d, nyquist * 0.98);
        q = Math.Max(q, 0.0001);
        var w0 = 2 * Math.PI * f / sampleRate;
        var cos = Math.Cos(w0);
        var sin = Math.Sin(w0);
        var alpha = sin / (2 * q);
        var a = Math.Pow(10, gainDb / 40);

        double b0, b1, b2, a0, a1, a2;
        switch (kind)
        {
            case BiquadKind.LowPass:
                b0 = (1 - cos) / 2; b1 = 1 - cos; b2 = b0;
                a0 = 1 + alpha; a1 = -2 * cos; a2 = 1 - alpha;
                break;

            case BiquadKind.HighPass:
                b0 = (1 + cos) / 2; b1 = -(1 + cos); b2 = b0;
                a0 = 1 + alpha; a1 = -2 * cos; a2 = 1 - alpha;
                break;

            case BiquadKind.BandPass:
                b0 = alpha; b1 = 0; b2 = -alpha;
                a0 = 1 + alpha; a1 = -2 * cos; a2 = 1 - alpha;
                break;

            case BiquadKind.Notch:
                b0 = 1; b1 = -2 * cos; b2 = 1;
                a0 = 1 + alpha; a1 = -2 * cos; a2 = 1 - alpha;
                break;

            case BiquadKind.AllPass:
                b0 = 1 - alpha; b1 = -2 * cos; b2 = 1 + alpha;
                a0 = 1 + alpha; a1 = -2 * cos; a2 = 1 - alpha;
                break;

            case BiquadKind.Peaking:
                b0 = 1 + alpha * a; b1 = -2 * cos; b2 = 1 - alpha * a;
                a0 = 1 + alpha / a; a1 = -2 * cos; a2 = 1 - alpha / a;
                break;

            case BiquadKind.LowShelf:
            {
                // shelf slope S = 1, as Web Audio fixes it
                var s = 2 * Math.Sqrt(a) * (sin / 2 * Math.Sqrt(2));
                b0 = a * ((a + 1) - (a - 1) * cos + s);
                b1 = 2 * a * ((a - 1) - (a + 1) * cos);
                b2 = a * ((a + 1) - (a - 1) * cos - s);
                a0 = (a + 1) + (a - 1) * cos + s;
                a1 = -2 * ((a - 1) + (a + 1) * cos);
                a2 = (a + 1) + (a - 1) * cos - s;
                break;
            }

            case BiquadKind.HighShelf:
            {
                var s = 2 * Math.Sqrt(a) * (sin / 2 * Math.Sqrt(2));
                b0 = a * ((a + 1) + (a - 1) * cos + s);
                b1 = -2 * a * ((a - 1) + (a + 1) * cos);
                b2 = a * ((a + 1) + (a - 1) * cos - s);
                a0 = (a + 1) - (a - 1) * cos + s;
                a1 = 2 * ((a - 1) - (a + 1) * cos);
                a2 = (a + 1) - (a - 1) * cos - s;
                break;
            }

            default:
                b0 = 1; b1 = 0; b2 = 0; a0 = 1; a1 = 0; a2 = 0;
                break;
        }

        this.b0 = (float)(b0 / a0);
        this.b1 = (float)(b1 / a0);
        this.b2 = (float)(b2 / a0);
        this.a1 = (float)(a1 / a0);
        this.a2 = (float)(a2 / a0);
    }

    public readonly void Clear()
    {
        if (this.z1 is null)
            return;

        Array.Clear(this.z1);
        Array.Clear(this.z2);
    }

    public readonly void Process(Span<float> interleaved, int channels)
    {
        var z1 = this.z1;
        var z2 = this.z2;
        if (z1 is null || z1.Length != channels)
            return;

        for (var ch = 0; ch < channels; ch++)
        {
            var s1 = z1[ch];
            var s2 = z2[ch];
            for (var i = ch; i < interleaved.Length; i += channels)
            {
                var x = interleaved[i];
                var y = this.b0 * x + s1;
                s1 = this.b1 * x - this.a1 * y + s2;
                s2 = this.b2 * x - this.a2 * y;
                interleaved[i] = y;
            }

            // flush denormals so a silent tail doesn't crawl
            z1[ch] = Math.Abs(s1) < 1e-20f ? 0f : s1;
            z2[ch] = Math.Abs(s2) < 1e-20f ? 0f : s2;
        }
    }
}

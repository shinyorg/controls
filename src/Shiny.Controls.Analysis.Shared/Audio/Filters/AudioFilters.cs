namespace Shiny.Controls.Analysis;

/// <summary>Ready-made filter chains for common jobs. Each returns a new <see cref="AudioFilterChain"/> you can still adjust.</summary>
public static class AudioFilters
{
    /// <summary>
    /// Clearer speech: a high-pass at 90 Hz to remove rumble, a +3 dB presence lift at 3 kHz, and gentle compression
    /// so quiet and loud voices sit closer together.
    /// </summary>
    public static AudioFilterChain VoiceClarity() =>
    [
        new HighPassFilter { Frequency = 90 },
        new BiquadFilter(BiquadKind.Peaking) { Frequency = 3000, Q = 1, GainDb = 3 },
        new CompressorFilter { ThresholdDb = -24, Ratio = 3, MakeupGainDb = 4 }
    ];

    /// <summary>
    /// A cleaner microphone: a high-pass at 100 Hz plus a noise gate that silences the room between phrases.
    /// Raise the gate's threshold in a noisy room.
    /// </summary>
    public static AudioFilterChain SpeechCleanup(double gateThresholdDb = -50) =>
    [
        new HighPassFilter { Frequency = 100 },
        new NoiseGateFilter { ThresholdDb = gateThresholdDb }
    ];

    /// <summary>
    /// Late-night listening: heavy compression with makeup gain, so dialogue is audible without explosions waking
    /// the house.
    /// </summary>
    public static AudioFilterChain NightMode() =>
    [
        new CompressorFilter { ThresholdDb = -30, Ratio = 6, KneeDb = 10, AttackMs = 3, ReleaseMs = 300, MakeupGainDb = 10 }
    ];

    /// <summary>A low shelf below 120 Hz raised by <paramref name="gainDb"/>.</summary>
    public static AudioFilterChain BassBoost(double gainDb = 6) =>
    [
        new BiquadFilter(BiquadKind.LowShelf) { Frequency = 120, GainDb = gainDb }
    ];

    /// <summary>
    /// Mains hum removal: narrow notches at <paramref name="mainsHz"/> (50 in most of the world, 60 in the Americas)
    /// and its next two harmonics.
    /// </summary>
    public static AudioFilterChain HumRemoval(double mainsHz = 50) =>
    [
        new BiquadFilter(BiquadKind.Notch) { Frequency = mainsHz, Q = 30 },
        new BiquadFilter(BiquadKind.Notch) { Frequency = mainsHz * 2, Q = 30 },
        new BiquadFilter(BiquadKind.Notch) { Frequency = mainsHz * 3, Q = 30 }
    ];
}

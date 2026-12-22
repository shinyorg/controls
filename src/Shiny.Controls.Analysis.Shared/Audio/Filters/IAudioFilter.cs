namespace Shiny.Controls.Analysis;

/// <summary>
/// Changes audio as it passes through a <c>MediaElement</c> (what is heard) or a <c>CameraView</c> (the microphone,
/// and what a recording keeps). Assign one to the host's <c>AudioFilter</c> property; chain several with
/// <see cref="AudioFilterChain"/>.
/// </summary>
/// <remarks>
/// <para>
/// The built-in filters (<see cref="EqualizerFilter"/>, <see cref="BiquadFilter"/>, <see cref="HighPassFilter"/>,
/// <see cref="LowPassFilter"/>, <see cref="GainFilter"/>, <see cref="CompressorFilter"/>, <see cref="NoiseGateFilter"/>
/// and the <see cref="AudioFilters"/> presets) work on every host that supports filters. Implement this interface for
/// processing of your own; that runs on MAUI only, because a browser runs its audio on a thread .NET cannot reach.
/// </para>
/// <para>
/// <see cref="Process"/> is called on the platform's real-time audio thread: no allocation, no locks, no I/O, and
/// return quickly — a slow filter is heard as dropouts. It must not throw; the host swallows an exception, logs it
/// once and passes the audio through untouched from then on. One instance belongs to one host at a time, because
/// a filter keeps state (filter memory, envelopes) between buffers.
/// </para>
/// <para>
/// Audio analyzers attached to the same host receive the audio after the filter, so a noise gate or a high-pass in
/// front of a caption analyzer helps it too.
/// </para>
/// </remarks>
public interface IAudioFilter
{
    /// <summary>
    /// Process interleaved float samples (−1..1) in place. <paramref name="sampleRate"/> and
    /// <paramref name="channels"/> describe the buffer; they can change between calls (a new source, a route
    /// change), and a filter that keeps state must reset it when they do.
    /// </summary>
    void Process(Span<float> interleaved, int sampleRate, int channels);

    /// <summary>Playback jumped (a seek, a new source, a recording started): forget the audio before it.</summary>
    void Reset();
}

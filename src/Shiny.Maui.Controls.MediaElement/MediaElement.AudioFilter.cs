namespace Shiny.Maui.Controls.Media;

// Audio filters: EQ, compression, gating and your own processing applied to what this element plays.
public partial class MediaElement
{
    /// <summary>
    /// The filter applied to the audio as it plays (null = none) — an <see cref="EqualizerFilter"/>, a
    /// <see cref="CompressorFilter"/>, a preset from <see cref="AudioFilters"/>, several in an
    /// <see cref="AudioFilterChain"/>, or your own <see cref="IAudioFilter"/>. Assign, swap or adjust it while playing.
    /// </summary>
    /// <remarks>
    /// Needs <see cref="MediaPlaybackCapabilities.AudioFilters"/> (iOS, Mac Catalyst, macOS, Android); elsewhere the
    /// audio plays unfiltered. Apple cannot filter HLS streams. The <see cref="AudioAnalyzer"/> hears the filtered
    /// audio. Volume, mute and <see cref="PlaybackRate"/> apply after the filter.
    /// </remarks>
    public static readonly BindableProperty AudioFilterProperty = BindableProperty.Create(
        nameof(AudioFilter), typeof(IAudioFilter), typeof(MediaElement),
        propertyChanged: (b, _, _) => ((MediaElement)b).ApplyAudioFilter());

    /// <inheritdoc cref="AudioFilterProperty"/>
    public IAudioFilter? AudioFilter
    {
        get => (IAudioFilter?)this.GetValue(AudioFilterProperty);
        set => this.SetValue(AudioFilterProperty, value);
    }

    // the fullscreen mirror shares the owner's player: only the owner says what it filters with
    void ApplyAudioFilter()
    {
        if (this.mirrorOwner is null)
            this.backend?.SetAudioFilter(this.AudioFilter);
    }
}

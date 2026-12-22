namespace Shiny.Maui.Controls.Media;

// The transport bar's words: what a screen reader says for each button, and the note shown while another device
// plays. English unless the app sets its own, so a page in another language says them in it. Same names and
// defaults as the Blazor MediaElement.
public partial class MediaElement
{
    /// <summary>What a screen reader says for the play button.</summary>
    public static readonly BindableProperty PlayTextProperty = TextProperty(nameof(PlayText), "Play");

    /// <summary>What a screen reader says for the pause button.</summary>
    public static readonly BindableProperty PauseTextProperty = TextProperty(nameof(PauseText), "Pause");

    /// <summary>What a screen reader says for the mute button.</summary>
    public static readonly BindableProperty MuteTextProperty = TextProperty(nameof(MuteText), "Mute");

    /// <summary>What a screen reader says for the mute button while muted.</summary>
    public static readonly BindableProperty UnmuteTextProperty = TextProperty(nameof(UnmuteText), "Unmute");

    /// <summary>What a screen reader says for the full screen button.</summary>
    public static readonly BindableProperty FullScreenTextProperty = TextProperty(nameof(FullScreenText), "Enter full screen");

    /// <summary>What a screen reader says for the full screen button while full screen.</summary>
    public static readonly BindableProperty ExitFullScreenTextProperty = TextProperty(nameof(ExitFullScreenText), "Exit full screen");

    /// <summary>What a screen reader says for the seek bar.</summary>
    public static readonly BindableProperty SeekTextProperty = TextProperty(nameof(SeekText), "Seek");

    /// <summary>What a screen reader says for the speed button, before the current speed ("Playback speed, 1.5×").</summary>
    public static readonly BindableProperty PlaybackRateTextProperty = TextProperty(nameof(PlaybackRateText), "Playback speed");

    /// <inheritdoc cref="PlaybackRateTextProperty"/>
    public string PlaybackRateText { get => (string)this.GetValue(PlaybackRateTextProperty); set => this.SetValue(PlaybackRateTextProperty, value); }

    /// <summary>What a screen reader says for the volume slider.</summary>
    public static readonly BindableProperty VolumeTextProperty = TextProperty(nameof(VolumeText), "Volume");

    /// <summary>What a screen reader says for the Picture-in-Picture button.</summary>
    public static readonly BindableProperty PictureInPictureTextProperty = TextProperty(nameof(PictureInPictureText), "Picture in picture");

    /// <summary>What a screen reader says for the cast button (Windows; Apple's route button names itself).</summary>
    public static readonly BindableProperty CastTextProperty = TextProperty(nameof(CastText), "Play on another device");

    /// <summary>What a screen reader says for the cast button while another device plays (Windows).</summary>
    public static readonly BindableProperty StopCastingTextProperty = TextProperty(nameof(StopCastingText), "Stop casting");

    /// <summary>The note over the picture while another device plays, when the device has no name.</summary>
    public static readonly BindableProperty PlayingElsewhereTextProperty = TextProperty(nameof(PlayingElsewhereText), "Playing on another device");

    /// <summary>The note over the picture while a named device plays; {0} is its name.</summary>
    public static readonly BindableProperty PlayingOnFormatProperty = TextProperty(nameof(PlayingOnFormat), "Playing on {0}");

    /// <inheritdoc cref="PlayTextProperty"/>
    public string PlayText { get => (string)this.GetValue(PlayTextProperty); set => this.SetValue(PlayTextProperty, value); }

    /// <inheritdoc cref="PauseTextProperty"/>
    public string PauseText { get => (string)this.GetValue(PauseTextProperty); set => this.SetValue(PauseTextProperty, value); }

    /// <inheritdoc cref="MuteTextProperty"/>
    public string MuteText { get => (string)this.GetValue(MuteTextProperty); set => this.SetValue(MuteTextProperty, value); }

    /// <inheritdoc cref="UnmuteTextProperty"/>
    public string UnmuteText { get => (string)this.GetValue(UnmuteTextProperty); set => this.SetValue(UnmuteTextProperty, value); }

    /// <inheritdoc cref="FullScreenTextProperty"/>
    public string FullScreenText { get => (string)this.GetValue(FullScreenTextProperty); set => this.SetValue(FullScreenTextProperty, value); }

    /// <inheritdoc cref="ExitFullScreenTextProperty"/>
    public string ExitFullScreenText { get => (string)this.GetValue(ExitFullScreenTextProperty); set => this.SetValue(ExitFullScreenTextProperty, value); }

    /// <inheritdoc cref="SeekTextProperty"/>
    public string SeekText { get => (string)this.GetValue(SeekTextProperty); set => this.SetValue(SeekTextProperty, value); }

    /// <inheritdoc cref="VolumeTextProperty"/>
    public string VolumeText { get => (string)this.GetValue(VolumeTextProperty); set => this.SetValue(VolumeTextProperty, value); }

    /// <inheritdoc cref="PictureInPictureTextProperty"/>
    public string PictureInPictureText { get => (string)this.GetValue(PictureInPictureTextProperty); set => this.SetValue(PictureInPictureTextProperty, value); }

    /// <inheritdoc cref="CastTextProperty"/>
    public string CastText { get => (string)this.GetValue(CastTextProperty); set => this.SetValue(CastTextProperty, value); }

    /// <inheritdoc cref="StopCastingTextProperty"/>
    public string StopCastingText { get => (string)this.GetValue(StopCastingTextProperty); set => this.SetValue(StopCastingTextProperty, value); }

    /// <inheritdoc cref="PlayingElsewhereTextProperty"/>
    public string PlayingElsewhereText { get => (string)this.GetValue(PlayingElsewhereTextProperty); set => this.SetValue(PlayingElsewhereTextProperty, value); }

    /// <inheritdoc cref="PlayingOnFormatProperty"/>
    public string PlayingOnFormat { get => (string)this.GetValue(PlayingOnFormatProperty); set => this.SetValue(PlayingOnFormatProperty, value); }

    static BindableProperty TextProperty(string name, string english) => BindableProperty.Create(
        name, typeof(string), typeof(MediaElement), english,
        propertyChanged: (b, _, _) => ((MediaElement)b).ApplyTransportText());

    void ApplyTransportText()
    {
        this.UpdatePlayPauseGlyph();
        this.UpdateMuteGlyph();
        this.UpdateFullScreenGlyph();
        this.UpdatePlaybackRateButton();
        this.pipButton?.SetDescription(this.PictureInPictureText);
        if (this.seekBar is not null)
            SemanticProperties.SetDescription(this.seekBar, this.SeekText);
        if (this.volumeSlider is not null)
            SemanticProperties.SetDescription(this.volumeSlider, this.VolumeText);
        if (this.castButton is not null)
        {
            this.castButton.CastText = this.CastText;
            this.castButton.StopCastingText = this.StopCastingText;
        }
        this.UpdateExternalOverlay();
    }
}

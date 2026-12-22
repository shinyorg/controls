using Shiny.Controls.Analysis;
using Shiny.Controls.Media;
using Shiny.Maui.Controls;

namespace Sample.Features.Media;

public partial class MediaElementPage : ShinyContentPage
{
    public MediaElementPage()
    {
        this.InitializeComponent();
        SampleSourceCode.Attach(this);

        this.AspectPicker.SelectedIndex = 0;
        this.RatePicker.SelectedIndex = 1;
        this.FilterPicker.SelectedIndex = 0;
        this.Player.HandlerChanged += (_, _) => this.ShowFilterSupport();
        this.ShowFilterSupport();

        // Now-playing information for the lock screen / notification / SMTC while the audio player is
        // backgrounded. Assigning a whole new instance is what the control watches for.
        this.AudioPlayer.Metadata = new MediaMetadata
        {
            Title = "SoundHelix Song 1",
            Artist = "T. Schürger",
            Album = "Shiny Controls Sample"
        };
    }

    void OnAspectChanged(object? sender, EventArgs e)
        => this.Player.Aspect = this.AspectPicker.SelectedIndex switch
        {
            1 => MediaAspect.AspectFill,
            2 => MediaAspect.Fill,
            _ => MediaAspect.AspectFit
        };

    void OnRateChanged(object? sender, EventArgs e)
        => this.Player.PlaybackRate = this.RatePicker.SelectedIndex switch
        {
            0 => 0.5,
            2 => 1.5,
            3 => 2.0,
            _ => 1.0
        };

    // one equalizer instance, kept so the sliders adjust it live rather than replacing it
    readonly EqualizerFilter equalizer = EqualizerFilter.ThreeBand();

    void OnFilterChanged(object? sender, EventArgs e)
    {
        this.EqualizerPanel.IsVisible = this.FilterPicker.SelectedIndex == 1;
        this.Player.AudioFilter = this.FilterPicker.SelectedIndex switch
        {
            1 => this.equalizer,
            2 => AudioFilters.VoiceClarity(),
            3 => AudioFilters.NightMode(),
            4 => AudioFilters.BassBoost(8),
            5 => new AudioFilterChain
            {
                new HighPassFilter { Frequency = 300 },
                new LowPassFilter { Frequency = 3400 }
            },
            6 => (IAudioFilter)this.Resources["SpeechCleanup"],
            _ => null
        };
    }

    void OnEqualizerChanged(object? sender, ValueChangedEventArgs e)
    {
        this.equalizer.Bands[0].GainDb = this.BassSlider.Value;
        this.equalizer.Bands[1].GainDb = this.MidSlider.Value;
        this.equalizer.Bands[2].GainDb = this.TrebleSlider.Value;
    }

    void ShowFilterSupport()
        => this.FilterSupportLabel.Text = this.Player.Capabilities.HasFlag(MediaPlaybackCapabilities.AudioFilters)
            ? "Audio filters are applied on this platform."
            : "This platform plays audio unfiltered (Windows and Linux don't support audio filters yet).";
}

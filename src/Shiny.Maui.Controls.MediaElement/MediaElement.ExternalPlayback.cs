using Shiny.Maui.Controls.Media.Internal;

namespace Shiny.Maui.Controls.Media;

// Sending playback to another device: AirPlay on Apple, Cast/Miracast/DLNA on Windows. The picker itself lives in
// CastButton, because Apple only opens its AirPlay picker from the system's own AVRoutePickerView.
public partial class MediaElement
{
    Grid externalOverlay = null!;
    Label externalLabel = null!;
    MediaGlyphButton externalGlyph = null!;


    // ── properties ───────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Allow playback to be sent to another device: AirPlay on iOS, Mac Catalyst and macOS, cast receivers on
    /// Windows. Default <c>true</c>. Turning it off while playback is elsewhere brings it back, and hides the
    /// cast button.
    /// </summary>
    public static readonly BindableProperty AllowsExternalPlaybackProperty = BindableProperty.Create(
        nameof(AllowsExternalPlayback), typeof(bool), typeof(MediaElement), true,
        propertyChanged: (b, _, v) =>
        {
            var self = (MediaElement)b;
            self.backend?.SetAllowsExternalPlayback((bool)v);
            self.ApplyTransportVisibility();
        });

    /// <summary>
    /// Show the cast button (the AirPlay button on Apple) in the transport bar. Default <c>false</c>. Hidden anyway
    /// where <see cref="Capabilities"/> lacks <see cref="MediaPlaybackCapabilities.ExternalPlayback"/> or
    /// <see cref="AllowsExternalPlayback"/> is off. Place a <see cref="CastButton"/> yourself to put it elsewhere.
    /// </summary>
    public static readonly BindableProperty ShowCastButtonProperty = BindableProperty.Create(
        nameof(ShowCastButton), typeof(bool), typeof(MediaElement), false,
        propertyChanged: (b, _, _) => ((MediaElement)b).ApplyTransportVisibility());

    /// <summary>
    /// Whether the media is playing on another device (an Apple TV, a cast receiver) rather than here. Sending only
    /// the sound of a video to a speaker doesn't count, the same as headphones. Read-only.
    /// </summary>
    public static readonly BindableProperty IsExternalPlaybackActiveProperty = BindableProperty.Create(
        nameof(IsExternalPlaybackActive), typeof(bool), typeof(MediaElement), false, BindingMode.OneWayToSource);

    /// <summary>
    /// The name of the device playback was sent to, or <c>null</c>. Known on iOS and Mac Catalyst (from the audio
    /// route) and on Windows (the receiver's name); macOS AppKit doesn't say. Read-only.
    /// </summary>
    public static readonly BindableProperty ExternalPlaybackDeviceNameProperty = BindableProperty.Create(
        nameof(ExternalPlaybackDeviceName), typeof(string), typeof(MediaElement), null, BindingMode.OneWayToSource);

    /// <inheritdoc cref="AllowsExternalPlaybackProperty"/>
    public bool AllowsExternalPlayback
    {
        get => (bool)this.GetValue(AllowsExternalPlaybackProperty);
        set => this.SetValue(AllowsExternalPlaybackProperty, value);
    }

    /// <inheritdoc cref="ShowCastButtonProperty"/>
    public bool ShowCastButton
    {
        get => (bool)this.GetValue(ShowCastButtonProperty);
        set => this.SetValue(ShowCastButtonProperty, value);
    }

    /// <inheritdoc cref="IsExternalPlaybackActiveProperty"/>
    public bool IsExternalPlaybackActive
    {
        get => (bool)this.GetValue(IsExternalPlaybackActiveProperty);
        private set => this.SetValue(IsExternalPlaybackActiveProperty, value);
    }

    /// <inheritdoc cref="ExternalPlaybackDeviceNameProperty"/>
    public string? ExternalPlaybackDeviceName
    {
        get => (string?)this.GetValue(ExternalPlaybackDeviceNameProperty);
        private set => this.SetValue(ExternalPlaybackDeviceNameProperty, value);
    }

    /// <summary>Raised when playback moves to another device or comes back. Carries <see cref="IsExternalPlaybackActive"/>.</summary>
    public event EventHandler<bool>? ExternalPlaybackChanged;

    /// <summary>
    /// The player behind this element, or <c>null</c> until a handler connects. <see cref="CastButton"/> needs it on
    /// macOS, where the AirPlay picker routes one particular <c>AVPlayer</c>.
    /// </summary>
    internal IMediaPlayerBackend? Backend => this.backend;

    /// <summary>Raised when <see cref="Backend"/> is created or released.</summary>
    internal event EventHandler? BackendChanged;

    void RaiseBackendChanged() => this.BackendChanged?.Invoke(this, EventArgs.Empty);


    // ── operations ───────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Open the platform's device picker from code. Returns <c>false</c> where there is no programmatic picker,
    /// AirPlay included: Apple opens it only from the system's own route button, so use <see cref="CastButton"/>
    /// (or <see cref="ShowCastButton"/>) there. On Windows it opens the cast device picker, anchored to
    /// <paramref name="anchor"/> (window coordinates) or to this element when omitted.
    /// </summary>
    public Task<bool> TryShowExternalPlaybackPickerAsync(Rect? anchor = null)
    {
        if (this.backend is null || !this.AllowsExternalPlayback)
            return Task.FromResult(false);

        return this.backend.TryShowExternalPlaybackPickerAsync(anchor ?? WindowBounds.Of(this));
    }

    /// <summary>
    /// Bring playback back from another device. Works on Windows. On Apple AirPlay can't be ended from code, so this
    /// does nothing there: the user ends it from the AirPlay button or Control Center.
    /// </summary>
    public Task StopExternalPlaybackAsync()
        => this.backend?.StopExternalPlaybackAsync() ?? Task.CompletedTask;


    // ── backend wiring ───────────────────────────────────────────────────────────────────────────

    void OnBackendExternalPlaybackChanged(object? sender, EventArgs e) => this.SyncExternalPlayback();

    void SyncExternalPlayback()
    {
        var active = this.backend?.IsExternalPlaybackActive ?? false;
        var name = active ? this.backend?.ExternalPlaybackDeviceName : null;
        var changed = active != this.IsExternalPlaybackActive;

        this.IsExternalPlaybackActive = active;
        this.ExternalPlaybackDeviceName = name;
        this.UpdateExternalOverlay();

        if (changed)
            this.ExternalPlaybackChanged?.Invoke(this, active);
    }


    // ── "playing on …" overlay ───────────────────────────────────────────────────────────────────

    // The local picture goes black while the video plays on a TV, so say where it went instead.
    void BuildExternalPlaybackOverlay()
    {
        this.externalGlyph = new MediaGlyphButton(MediaGlyph.Cast, "MediaExternalPlaybackGlyph", this.PlayingElsewhereText)
        {
            InputTransparent = true,
            WidthRequest = 44,
            HeightRequest = 44,
            HorizontalOptions = LayoutOptions.Center
        };

        this.externalLabel = new Label
        {
            FontSize = 13,
            TextColor = DefaultControlColor,
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation
        };

        this.externalOverlay = new Grid
        {
            IsVisible = false,
            InputTransparent = true,
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 6,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { this.externalGlyph, this.externalLabel }
                }
            }
        };

        this.rootGrid.Add(this.externalOverlay);
    }

    void UpdateExternalOverlay()
    {
        if (this.externalOverlay is null)
            return;

        var name = this.ExternalPlaybackDeviceName;
        this.externalLabel.Text = String.IsNullOrWhiteSpace(name)
            ? this.PlayingElsewhereText
            : String.Format(System.Globalization.CultureInfo.CurrentCulture, this.PlayingOnFormat, name);
        this.externalGlyph.SetDescription(this.PlayingElsewhereText);
        this.externalOverlay.IsVisible = this.IsExternalPlaybackActive;
    }
}

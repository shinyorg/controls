using Shiny.Maui.Controls.Media.Internal;

namespace Shiny.Maui.Controls.Media;

/// <summary>
/// The button that sends a <see cref="MediaElement"/>'s playback to another device: the system AirPlay button on
/// iOS, Mac Catalyst and macOS, and a cast button that opens the Windows cast device picker (Miracast, DLNA and
/// other cast receivers). <see cref="MediaElement.ShowCastButton"/> puts one in the transport bar; place this
/// yourself to put it anywhere else, such as a toolbar or an audio player of your own.
/// </summary>
/// <remarks>
/// <para>
/// On Apple it hosts the system's own <c>AVRoutePickerView</c>, because that is the only way to open the AirPlay
/// picker: there is no public API to open it from a button of our own. That also means the icon is Apple's AirPlay
/// icon, and only its colours can be set.
/// </para>
/// <para>
/// Takes no space and does nothing on Android, Linux and the plain <c>net11.0</c> target, where
/// <see cref="IsSupported"/> is <c>false</c>.
/// </para>
/// </remarks>
/// <example>
/// <code language="xaml">
/// &lt;media:CastButton Player="{x:Reference Player}" Color="White" ActiveColor="DodgerBlue" /&gt;
/// </code>
/// </example>
public class CastButton : ContentView
{
#if IOS || MACCATALYST || MACOS
    readonly CastRouteSurface routeSurface;
#elif WINDOWS
    readonly MediaGlyphButton glyphButton;
#endif

    MediaElement? subscribedPlayer;

    /// <summary>Creates a cast button. Set <see cref="Player"/> to the element it routes.</summary>
    public CastButton()
    {
        this.WidthRequest = 40;
        this.HeightRequest = 40;
        this.VerticalOptions = LayoutOptions.Center;

#if IOS || MACCATALYST || MACOS
        this.routeSurface = new CastRouteSurface();
        this.Content = this.routeSurface;
#elif WINDOWS
        this.glyphButton = new MediaGlyphButton(MediaGlyph.Cast, "MediaCastGlyph", this.CastText);
        this.glyphButton.Tapped += async (_, _) => await this.OnGlyphTappedAsync().ConfigureAwait(true);
        this.Content = this.glyphButton;
#else
        // Nothing to route to on this platform: collapse instead of leaving a dead button in the layout.
        this.WidthRequest = 0;
        this.HeightRequest = 0;
#endif
        this.ApplyColors();
    }

    /// <summary>Whether this platform has a cast button: iOS, Mac Catalyst, macOS and Windows.</summary>
    public static bool IsSupported =>
#if IOS || MACCATALYST || MACOS || WINDOWS
        true;
#else
        false;
#endif


    // ── properties ───────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The player whose playback this button sends. Needed on Windows and macOS. On iOS and Mac Catalyst AirPlay
    /// routes the whole app's audio session, so the button works without it, but set it anyway to follow the
    /// player's <see cref="MediaElement.AllowsExternalPlayback"/> and active state.
    /// </summary>
    public static readonly BindableProperty PlayerProperty = BindableProperty.Create(
        nameof(Player), typeof(MediaElement), typeof(CastButton), null,
        propertyChanged: (b, _, _) => ((CastButton)b).OnPlayerChanged());

    /// <summary>The icon colour while playback is here. Defaults to the platform's own tint.</summary>
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(CastButton), null,
        propertyChanged: (b, _, _) => ((CastButton)b).ApplyColors());

    /// <summary>The icon colour while playback is on another device. Defaults to the platform's own (blue on Apple).</summary>
    public static readonly BindableProperty ActiveColorProperty = BindableProperty.Create(
        nameof(ActiveColor), typeof(Color), typeof(CastButton), null,
        propertyChanged: (b, _, _) => ((CastButton)b).ApplyColors());

    /// <summary>What a screen reader says for the button (Windows; Apple's route button names itself). Default "Play on another device".</summary>
    public static readonly BindableProperty CastTextProperty = BindableProperty.Create(
        nameof(CastText), typeof(string), typeof(CastButton), "Play on another device",
        propertyChanged: (b, _, _) => ((CastButton)b).ApplyColors());

    /// <summary>What a screen reader says for the button while another device plays (Windows). Default "Stop casting".</summary>
    public static readonly BindableProperty StopCastingTextProperty = BindableProperty.Create(
        nameof(StopCastingText), typeof(string), typeof(CastButton), "Stop casting",
        propertyChanged: (b, _, _) => ((CastButton)b).ApplyColors());

    /// <inheritdoc cref="CastTextProperty"/>
    public string CastText
    {
        get => (string)this.GetValue(CastTextProperty);
        set => this.SetValue(CastTextProperty, value);
    }

    /// <inheritdoc cref="StopCastingTextProperty"/>
    public string StopCastingText
    {
        get => (string)this.GetValue(StopCastingTextProperty);
        set => this.SetValue(StopCastingTextProperty, value);
    }

    /// <summary>
    /// List video receivers (Apple TV, smart TVs) ahead of speakers in the Apple picker. Default <c>true</c>; turn it
    /// off for an audio player. Apple only.
    /// </summary>
    public static readonly BindableProperty PrioritizesVideoDevicesProperty = BindableProperty.Create(
        nameof(PrioritizesVideoDevices), typeof(bool), typeof(CastButton), true,
        propertyChanged: (b, _, _) => ((CastButton)b).ApplyPrioritizesVideo());

    /// <inheritdoc cref="PlayerProperty"/>
    public MediaElement? Player
    {
        get => (MediaElement?)this.GetValue(PlayerProperty);
        set => this.SetValue(PlayerProperty, value);
    }

    /// <inheritdoc cref="ColorProperty"/>
    public Color? Color
    {
        get => (Color?)this.GetValue(ColorProperty);
        set => this.SetValue(ColorProperty, value);
    }

    /// <inheritdoc cref="ActiveColorProperty"/>
    public Color? ActiveColor
    {
        get => (Color?)this.GetValue(ActiveColorProperty);
        set => this.SetValue(ActiveColorProperty, value);
    }

    /// <inheritdoc cref="PrioritizesVideoDevicesProperty"/>
    public bool PrioritizesVideoDevices
    {
        get => (bool)this.GetValue(PrioritizesVideoDevicesProperty);
        set => this.SetValue(PrioritizesVideoDevicesProperty, value);
    }


    // ── player tracking ──────────────────────────────────────────────────────────────────────────

    void OnPlayerChanged()
    {
        if (this.subscribedPlayer is not null)
        {
            this.subscribedPlayer.ExternalPlaybackChanged -= this.OnPlayerExternalPlaybackChanged;
            this.subscribedPlayer.BackendChanged -= this.OnPlayerBackendChanged;
        }

        this.subscribedPlayer = this.Player;

        if (this.subscribedPlayer is not null)
        {
            this.subscribedPlayer.ExternalPlaybackChanged += this.OnPlayerExternalPlaybackChanged;
            this.subscribedPlayer.BackendChanged += this.OnPlayerBackendChanged;
        }

        this.OnPlayerBackendChanged(this, EventArgs.Empty);
        this.ApplyColors();
    }

    void OnPlayerExternalPlaybackChanged(object? sender, bool active) => this.ApplyColors();

    void OnPlayerBackendChanged(object? sender, EventArgs e)
    {
#if IOS || MACCATALYST || MACOS
        // macOS routes one particular AVPlayer, which only exists once the player's handler has connected.
        this.routeSurface.Backend = this.Player?.Backend;
#endif
    }


    // ── appearance ───────────────────────────────────────────────────────────────────────────────

    void ApplyColors()
    {
#if IOS || MACCATALYST || MACOS
        this.routeSurface.Color = this.Color;
        this.routeSurface.ActiveColor = this.ActiveColor;
#elif WINDOWS
        var active = this.Player?.IsExternalPlaybackActive == true;
        var fallback = Colors.White;
        this.glyphButton.GlyphColor = (active ? this.ActiveColor ?? this.Color : this.Color) ?? fallback;
        this.glyphButton.SetDescription(active ? this.StopCastingText : this.CastText);
#endif
    }

    void ApplyPrioritizesVideo()
    {
#if IOS || MACCATALYST || MACOS
        this.routeSurface.PrioritizesVideoDevices = this.PrioritizesVideoDevices;
#endif
    }


#if WINDOWS
    // Windows has a programmatic picker, so this is an ordinary button. While casting, a tap ends the cast:
    // the Windows picker has no "disconnect" entry of its own.
    async Task OnGlyphTappedAsync()
    {
        var player = this.Player;
        if (player is null)
            return;

        if (player.IsExternalPlaybackActive)
            await player.StopExternalPlaybackAsync().ConfigureAwait(true);
        else
            await player.TryShowExternalPlaybackPickerAsync(WindowBounds.Of(this.glyphButton)).ConfigureAwait(true);
    }
#endif
}

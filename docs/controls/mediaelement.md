# MediaElement

[← All Shiny Controls](../../README.md)

> Separate packages: `Shiny.Maui.Controls.MediaElement` (+ `.Linux` for GTK4) and `Shiny.Blazor.Controls.MediaElement`.

Plays local and remote **audio and video** on iOS, Android, Windows, macOS AppKit, Linux GTK4 and Blazor, behind one API. Backed by AVPlayer (Apple), Media3/ExoPlayer (Android), `Windows.Media.Playback` (Windows), GtkMediaFile (Linux) and HTML5 media (Blazor).

```xml
<media:MediaElement Source="https://example.com/clip.mp4"
                    AutoPlay="True"
                    Aspect="AspectFit"
                    ShowVolumeControl="False"
                    EnableBackgroundPlayback="True" />
```

**The transport bar is drawn by Shiny, not the platform.** That is the whole reason each piece toggles on its own: native transport UI is all-or-nothing everywhere except Windows (iOS `AVPlayerViewController` has a single `showsPlaybackControls`, HTML5's `controlsList` only subtracts download/fullscreen/cast, and GTK's `GtkMediaControls` has no knobs at all). Drawing it also means one look across all six targets, themed from your Shiny theme pack — the scrubber picks up `Shiny.Color.Primary` unless you set `SeekBarColor`. Toggle `ShowTransportBar`, `ShowPlayPauseButton`, `ShowSeekBar`, `ShowVolumeControl`, `ShowFullScreenButton`, `ShowTimeLabels`, `ShowPictureInPictureButton` and `ShowCastButton` independently; `AutoHideTransportBar` fades the bar after `TransportBarAutoHideDelay` **while playing only**, so a paused frame and an audio-only track keep their controls reachable. A faded bar keeps its place rather than being torn down, and a click on the picture itself toggles playback — so the click you aim at play/pause pauses on the first press whether or not the bar happened to fade out from under the pointer first. On Blazor the bar also adapts to a phone-width player (a container query on the bar): at 420px or less the volume slider is hidden (the mute button stays; iOS ignores page volume anyway) and the buttons tighten to 30px, and below 260px the time labels hide so the seek bar keeps its room.

**Commands on MAUI, methods on Blazor.** `PlayCommand`, `PauseCommand`, `StopCommand`, `TogglePlayPauseCommand`, `SeekCommand`, `MuteCommand`, `ToggleFullScreenCommand`, `PictureInPictureCommand` (whose `CanExecute` is false where the platform can't), plus `Play()`, `Pause()`, `Stop()`, `SeekAsync()`, `ToggleMute()`. `SeekCommand` takes a `TimeSpan`, a number of seconds, or a string of either — `CommandParameter="30"` is thirty *seconds*, and `"00:01:30"` is ninety.

**The player outlives the view.** An `IMediaPlayerBackend` owns the platform player and the view is pushed into it, which is what makes the two hard parts work: entering fullscreen hands the same player to a second surface on a modal page (no re-buffering, and your layout is left alone), and backgrounding detaches the video surface entirely while audio keeps running. It is also the extension point — assign `MediaPlayerBackends.Factory` to substitute a fake in tests or plug in your own player. The player is created when the element's handler connects — never in its constructor — and disposed when the handler disconnects, so a `MediaElement` that is built but never shown (a discarded view, an unrealized template) holds no player, no buffering source and no process-wide subscription, and is collectable like any other view; one that is removed and shown again gets a fresh player and re-opens its `Source`. Everything configured before that (`Source`, volume/mute/rate/looping/aspect, `KeepScreenOn`, background playback, and a `Play()` call) is applied on connect. `Capabilities` reads `None` until then.

**Background playback** (`EnableBackgroundPlayback` + `Metadata`) keeps audio going with the device locked and publishes now-playing information to the OS: `MPNowPlayingInfoCenter` + `MPRemoteCommandCenter` on Apple, a Media3 `MediaSession` behind a `mediaPlayback` foreground service on Android, SMTC on Windows, and `navigator.mediaSession` on Blazor. The library contributes the Android service and permissions to your merged manifest, but two opt-ins are the **app's** to make: iOS/Catalyst need the `audio` entry in `UIBackgroundModes`, and Android 13+ needs the `POST_NOTIFICATIONS` runtime grant for the notification to appear.

**Picture-in-Picture** (`TryEnterPictureInPictureAsync()`) is how video stays visible while backgrounded: `AVPictureInPictureController` on iOS/Catalyst, `EnterPictureInPictureMode` on Android 8+, and `requestPictureInPicture()` on Blazor. Android also needs `SupportsPictureInPicture = true` on your activity, and should forward `OnPictureInPictureModeChanged` to `AndroidMediaIntegration.NotifyPictureInPictureModeChanged` so the control learns when the user collapses the window.

**Ask before you offer.** Support genuinely differs, so `Capabilities` (a `MediaPlaybackCapabilities` flags enum: `BackgroundAudio`, `PictureInPicture`, `PlaybackRate`, `Volume`, `BufferProgress`, `ExternalPlayback`, plus the analysis flags) reports what the current backend will actually honour, and the transport bar hides what it can't. Windows has no per-element PiP API; GTK has no playback-rate control and no buffered-ahead figure; iOS Safari refuses programmatic volume, which the Blazor backend detects by writing a value and reading it back.

| Property | Type | Default | Notes |
| --- | --- | --- | --- |
| Source | MediaSource | null | URI, filesystem path, or a `Resources/Raw` file — a bare string in XAML is classified for you |
| AutoPlay | bool | false | Play as soon as the source opens |
| IsLooping | bool | false | Suppresses `MediaEnded` |
| Volume | double | 1 | Clamped 0..1 |
| IsMuted | bool | false | Independent of `Volume` |
| PlaybackRate | double | 1 | Clamped 0.25..4 |
| Position | TimeSpan | 0 | Two-way; read back every `PositionUpdateInterval`, assigning it seeks |
| Duration | TimeSpan | 0 | Read-only; zero until opened, and for live streams |
| CurrentState | MediaElementState | None | None / Opening / Buffering / Playing / Paused / Stopped / Failed |
| VideoSize | Size | 0 x 0 | Read-only; pixel size of the video track, zero for audio-only — bind it (or handle `VideoSizeChanged`) to size the player to what it's playing |
| BufferedProgress | double | 0 | 0..1, drawn as the scrubber's secondary track |
| Aspect | MediaAspect | AspectFit | AspectFit / AspectFill / Fill |
| KeepScreenOn | bool | false | Inhibits display sleep while playing |
| IsFullScreen | bool | false | Two-way; pushes/pops the fullscreen page |
| EnableBackgroundPlayback | bool | false | See the manifest opt-ins above |
| Metadata | MediaMetadata | null | Title / Artist / Album / ArtworkUri for the OS transport UI |
| Capabilities | MediaPlaybackCapabilities | None | Read-only; what this backend honours |
| ShowCastButton | bool | false | The AirPlay / cast button in the transport bar |
| AllowsExternalPlayback | bool | true | Allow sending playback to another device; turning it off brings playback back |
| IsExternalPlaybackActive | bool | false | Read-only; playing on a TV or receiver rather than here |
| ExternalPlaybackDeviceName | string | null | Read-only; the receiver's name (iOS, Catalyst, Windows) |

**Events:** `StateChanged`, `MediaOpened`, `VideoSizeChanged`, `MediaEnded`, `MediaFailed`, `PositionChanged`, `SeekCompleted`, `FullScreenChanged`, `PictureInPictureChanged`, `ExternalPlaybackChanged`.

> ⚠️ Don't read `VideoSize` once inside `MediaOpened`. Android reports the size from a separate player
> callback that routinely lands *after* the media is open, so that version of the code reports `0 x 0` there
> for real video. Bind the property or handle `VideoSizeChanged`, which fires whenever the size becomes known
> or changes (an adaptive stream switching rendition changes it mid-playback).

Blazor mirrors all of it as `[Parameter]`s with `On*` `EventCallback`s, and adds `Poster`. Its video size is
exposed as the `VideoWidth`/`VideoHeight` ints the browser reports, with `OnVideoSizeChanged`. The transport bar's tooltips and screen-reader names are English unless the page passes its own: `PlayText`, `PauseText`, `MuteText`, `UnmuteText`, `FullScreenText`, `ExitFullScreenText`, `SeekText`, `VolumeText`, `PictureInPictureText`, `CastText` and `PlayingElsewhereText` (also the note shown over the picture while another device plays). MAUI has the same bindable properties with the same defaults (screen-reader names there, since its buttons have no tooltips), plus `StopCastingText` (the Windows cast button while casting; `CastButton` has `CastText`/`StopCastingText` of its own) and `PlayingOnFormat` (`"Playing on {0}"`, the note when the device has a name). **Linux** ships separately as `Shiny.Maui.Controls.MediaElement.Linux` — there is no Linux target framework, so the GTK4 backend can't live in the main package — and is registered with `UseShinyMediaElementGtk()` instead of `UseShinyMediaElement()`; decoding needs `gtk4-media-gstreamer` (Fedora/Arch) or `libgtk-4-media-gstreamer` (Debian/Ubuntu) installed.

## AirPlay and casting

`ShowCastButton="True"` adds a button to the transport bar that sends playback to another device, and
`CastButton` is the same button on its own, for a toolbar or a player UI of your own:

```xml
<media:MediaElement x:Name="Player" Source="clip.mp4" ShowCastButton="True" />
<media:CastButton Player="{x:Reference Player}" Color="White" ActiveColor="DodgerBlue" />
```

| Host | What the button is | Sends to |
| --- | --- | --- |
| iOS, Mac Catalyst | The system `AVRoutePickerView` | AirPlay: Apple TV, AirPlay TVs and speakers |
| macOS (AppKit) | The system `AVRoutePickerView`, routing this player | AirPlay |
| Windows | A Shiny cast button that opens `CastingDevicePicker` | Miracast, DLNA and other cast receivers |
| Blazor | A Shiny cast button | Safari: AirPlay. Chrome, Edge: Chromecast, through the Remote Playback API. Firefox: none |
| Android, Linux | Nothing, and `CastButton` takes no space | Not supported yet |

- **Apple's button is Apple's.** The AirPlay picker opens only from the system's own route button; there is no
  public API to open it from a button of ours, so the icon is the AirPlay icon and only `Color` / `ActiveColor`
  apply. For the same reason `TryShowExternalPlaybackPickerAsync()` returns `false` on Apple. It opens the picker
  from code on Windows and Blazor (on Blazor only from a click).
- **iOS routes the whole app.** AirPlay on iOS and Catalyst changes the app's audio route; any `AVPlayer` that
  allows external playback (every `MediaElement`, unless `AllowsExternalPlayback="False"`) then sends its video to
  an Apple TV. With screen mirroring on, the video itself goes to the TV rather than a mirrored copy. On macOS the
  picker routes the one player it is given, so set `Player`.
- **What counts as "elsewhere".** `IsExternalPlaybackActive` means the media is playing on another device.
  Sending only the sound of a video to a HomePod, with the picture still on screen, doesn't count, any more than
  headphones do. An audio-only source sent to an AirPlay speaker does count. While it is true the control shows
  "Playing on ‹device›" over the empty picture, and the cast button takes its active colour.
- **Stopping.** `StopExternalPlaybackAsync()` ends a cast on Windows (so does a tap on the cast button while
  casting). Apple has no API to end AirPlay from code: the user ends it from the AirPlay button or Control Center.
  On Blazor the user stops from the same picker.
- **Analysis pauses.** While the video plays on another device the frame analyzers get no frames.
- **Blazor** adds `IsCastAvailable` (a device has been found; the button stays hidden until then) and `CanCast`.
  There is no device name, since the browser doesn't give one. Chromecast fetches the media itself, so the source
  has to be a URL the receiver can reach, not a blob or a `MediaSource` stream.
- **Windows** builds compile and the picker uses the documented `InitializeWithWindow` route for desktop apps, but
  casting has not yet been tried on hardware.
- A custom `IMediaPlayerBackend` opts in through `IsExternalPlaybackActive`, `ExternalPlaybackDeviceName`,
  `ExternalPlaybackChanged`, `SetAllowsExternalPlayback`, `TryShowExternalPlaybackPickerAsync` and
  `StopExternalPlaybackAsync`. They have default implementations, so existing backends still compile.

Android (Google Cast) is planned: [docs/mediaelement-cast-android-plan.md](../mediaelement-cast-android-plan.md).

## Analyzers — OCR, barcodes and captions over what plays

`MediaElement` takes the same analyzers a `CameraView` does. `Analyzer` (an `IFrameAnalyzer`, and the content
property) runs over the decoded video — `OcrAnalyzer`, `BarcodeAnalyzer`, `FaceAnalyzer`, `MotionAnalyzer`, the
document analyzers — with its boxes drawn over the picture (`ShowAnalysisOverlay`), mapped for `Aspect` and kept
in fullscreen; `Scan()` / `ScanCommand` arm it. `AudioAnalyzer` (an `IAudioAnalyzer`) hears the audio as it
plays; pair a `SpeechCaptionAnalyzer` with a `CaptionView` for captions, which a decodable local source gets
transcribed **ahead of playback** so they line up with the picture.

```xml
<Grid>
    <media:MediaElement x:Name="Player" Source="talk.mp4">
        <media:OcrAnalyzer />
        <media:MediaElement.AudioAnalyzer>
            <shiny:SpeechCaptionAnalyzer x:Name="Captions" />
        </media:MediaElement.AudioAnalyzer>
    </media:MediaElement>
    <media:CaptionView Source="{x:Reference Captions}"
                       Position="{Binding Source={x:Reference Player}, Path=Position}"
                       VerticalOptions="End" Margin="16,0,16,72" />
</Grid>
```

iOS, Mac Catalyst, macOS, Android and Blazor (barcode/document frames; CORS for remote media). Not Windows or
Linux yet — check `Capabilities` for `FrameAnalysis` / `AudioAnalysis` / `SourceAudioAnalysis`. A custom backend
opts in through `IMediaPlayerBackend.SetAnalysisSink` and `DecodeAudio`. Full details, platform notes and the
migration table: [Media analysis](media-analysis.md).

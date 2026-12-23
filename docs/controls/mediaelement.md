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
| ShowPlaybackRateButton | bool | false | The speed button in the transport bar ("1×"); each tap steps through `PlaybackRates` |
| PlaybackRates | IList&lt;double&gt; | 0.5, 0.75, 1, 1.25, 1.5, 2 | The speeds the speed button steps through |
| AudioFilter | IAudioFilter | null | EQ, compressor, gate, presets or your own filter on what plays — see [Audio filters](#audio-filters) |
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
exposed as the `VideoWidth`/`VideoHeight` ints the browser reports, with `OnVideoSizeChanged`. The transport bar's tooltips and screen-reader names are English unless the page passes its own: `PlayText`, `PauseText`, `MuteText`, `UnmuteText`, `FullScreenText`, `ExitFullScreenText`, `SeekText`, `VolumeText`, `PlaybackRateText`, `PictureInPictureText`, `CastText` and `PlayingElsewhereText` (also the note shown over the picture while another device plays). MAUI has the same bindable properties with the same defaults (screen-reader names there, since its buttons have no tooltips), plus `StopCastingText` (the Windows cast button while casting; `CastButton` has `CastText`/`StopCastingText` of its own) and `PlayingOnFormat` (`"Playing on {0}"`, the note when the device has a name). **Linux** ships separately as `Shiny.Maui.Controls.MediaElement.Linux` — there is no Linux target framework, so the GTK4 backend can't live in the main package — and is registered with `UseShinyMediaElementGtk()` instead of `UseShinyMediaElement()`; decoding needs `gtk4-media-gstreamer` (Fedora/Arch) or `libgtk-4-media-gstreamer` (Debian/Ubuntu) installed.

## RTSP streams (IP cameras)

An `rtsp://` or `rtsps://` source plays like any other: a string in XAML becomes an `RtspMediaSource`, and the
element picks the player that can open it.

```xml
<media:MediaElement Source="rtsp://viewer:secret@192.168.1.20/stream1" AutoPlay="True" />
```

```csharp
player.Source = new RtspMediaSource
{
    Uri = new Uri("rtsp://192.168.1.20/stream1"),
    UserName = "viewer",          // overrides the URL's user info; never logged or shown in ToString()
    Password = cameraPassword,
    Transport = RtspTransport.Tcp, // through NAT and VPNs; Auto (default) tries UDP first
    Timeout = TimeSpan.FromSeconds(10), // no packets for this long fails the stream
    LowLatency = true,             // default: sit right behind live rather than buffer
    IncludeAudio = true
};
```

| Platform | Player | Notes |
| --- | --- | --- |
| Android | ExoPlayer's RTSP module (`Xamarin.AndroidX.Media3.ExoPlayer.Rtsp`) | H.264, H.265, AAC, AC-3, Opus, PCM. `Tcp` forces RTP over TCP; `Auto`/`Udp` start on UDP and fall back. Basic and Digest login from the URL. Analysis and audio filters run through the same ExoPlayer pipeline as any other source. |
| iOS, Mac Catalyst, macOS | Shiny's own RTSP client (AVPlayer has none) | H.264 or H.265 video, AAC or G.711 (µ-law, A-law) audio, decoded by VideoToolbox/AudioToolbox through an `AVSampleBufferDisplayLayer`. Always RTP over TCP. Basic and Digest login. No PiP, AirPlay, background audio, analysis or audio filters on this path. |
| Windows | Media Foundation | Credentials from the URL. `LowLatency` turns on `RealTimePlayback`. `Transport` has no effect: Media Foundation picks UDP and falls back to TCP itself. |
| Linux | GStreamer `rtspsrc` (`gst-plugins-good`, plus `gst-libav` for H.265/AAC) | `Tcp`/`Udp` map to the `rtspt://`/`rtspu://` schemes. `LowLatency` has no effect (rtspsrc keeps its 2 s jitter buffer). |
| Blazor | — | Not supported: a browser can't open RTSP. Repackage the stream on a server (MediaMTX serves LL-HLS or WebRTC) and play that URL. |

A live stream has no duration: the scrubber, the duration label and the speed button hide themselves, `Duration`
stays zero and `Position` counts how long it has been shown. `MediaOpened` fires once the stream is connected.
`Pause` stops showing the stream, and `Play` goes back to live (on Apple at the next keyframe); `Stop` ends the
session and `Play` after it reconnects. Failures (bad password, unreachable camera, a stream that stops sending)
arrive through `MediaFailed` with a readable message.

### A player per source type

Like MAUI's `ImageSource`, the kind of `MediaSource` decides what plays it. `MediaPlayerBackends.Register<TSource>`
gives a source type (and its subclasses) its own `IMediaPlayerBackend`; anything unregistered uses
`MediaPlayerBackends.Factory`. When `Source` changes to a kind registered to a different player, the element swaps
players and keeps its surface, settings, analyzers, audio filter and a fullscreen page.

```csharp
// replace the built-in RTSP player, e.g. with one built on a library the app already ships
MediaPlayerBackends.Register<RtspMediaSource>(() => new MyVlcBackend());

// or play a source type of your own
public sealed class MjpegMediaSource : MediaSource { public Uri? Uri { get; set; } }
MediaPlayerBackends.Register<MjpegMediaSource>(() => new MjpegBackend());
```

`MediaPlayerBackends.Unregister<TSource>()` goes back to the default, and `GetFactory(source)` says which factory
would play a source.

### Trying it without a camera

```bash
docker run --rm -p 8554:8554 bluenviron/mediamtx
ffmpeg -re -f lavfi -i testsrc2=size=1280x720:rate=30 -f lavfi -i sine \
  -c:v libx264 -tune zerolatency -g 30 -c:a aac -f rtsp rtsp://localhost:8554/test
```

Then play `rtsp://localhost:8554/test` (`rtsp://10.0.2.2:8554/test` from the Android emulator). The sample app's
**RTSP Camera** page has a URL box, credentials and the transport switch. The engine's tests can run against the
same server: `SHINY_RTSP_URL=rtsp://localhost:8554/test dotnet test --filter RtspLiveServerTests`.

## Playback speed

`PlaybackRate` sets the speed from code (0.25–4×). `ShowPlaybackRateButton="True"` adds a speed button to the
transport bar that reads the current speed ("1×", "1.5×", in the current culture's digits) and steps to the next
one in `PlaybackRates` on each tap, wrapping from the fastest back to the slowest; a speed set in code that isn't in
the list steps to the next one above it. Its screen-reader name is `PlaybackRateText` ("Playback speed") followed by
the speed. In fullscreen the button moves the inline element's `PlaybackRate` too. It is hidden where the backend
can't change speed (no `MediaPlaybackCapabilities.PlaybackRate` — GTK). On Blazor the same parameters exist, and
`@bind-PlaybackRate` picks up the button's changes through `PlaybackRateChanged`.

```xml
<media:MediaElement Source="lecture.mp4" ShowPlaybackRateButton="True" />
```

```csharp
player.PlaybackRates = [1, 1.5, 2, 3];   // a podcast player's speeds
```

`MediaPlaybackRates.Next(rates, current)` and `MediaPlaybackRates.Format(rate)` are the stepping and labelling
rules, for a speed control of your own.

## Audio filters

`AudioFilter` changes the audio as it plays. Assign one filter, or several in an `AudioFilterChain`; change a
setting while it plays and it is heard on the next buffer.

| Filter | What it does |
| --- | --- |
| `EqualizerFilter` | Any number of `EqualizerBand`s (peaking, shelf, pass, notch). `EqualizerFilter.ThreeBand(bass, mid, treble)` and `EqualizerFilter.Graphic(...)` (10 octave bands) to start from |
| `BiquadFilter` | One RBJ biquad: `Kind` (`LowPass`, `HighPass`, `BandPass`, `LowShelf`, `HighShelf`, `Peaking`, `Notch`, `AllPass`), `Frequency`, `Q`, `GainDb` |
| `HighPassFilter` / `LowPassFilter` | Rumble removal (100 Hz) / hiss removal (8 kHz) |
| `GainFilter` | `GainDb`, ramped so changes don't click |
| `CompressorFilter` | `ThresholdDb`, `Ratio`, `KneeDb`, `AttackMs`, `ReleaseMs`, `MakeupGainDb` |
| `NoiseGateFilter` | `ThresholdDb`, `AttackMs`, `HoldMs`, `ReleaseMs`, `RangeDb` — silences the room between phrases |
| `AudioFilterChain` | Runs its filters in order; a filter itself, so chains nest. In XAML the filters are its children |
| `AudioFilters.*` | Presets: `VoiceClarity()`, `SpeechCleanup()`, `NightMode()`, `BassBoost()`, `HumRemoval(50 or 60)` |

```xml
<media:MediaElement Source="podcast.mp3">
    <media:MediaElement.AudioFilter>
        <media:AudioFilterChain>
            <media:HighPassFilter Frequency="90" />
            <media:CompressorFilter ThresholdDb="-20" Ratio="3" MakeupGainDb="4" />
        </media:AudioFilterChain>
    </media:MediaElement.AudioFilter>
</media:MediaElement>
```

```csharp
var eq = EqualizerFilter.ThreeBand();
player.AudioFilter = eq;
eq.Bands[0].GainDb = 6;   // bass up, live
```

Every filter derives from `AudioFilter` (an `IsEnabled` bypass, `PropertyChanged`, and `Changed` for any setting
inside it). Their properties are plain CLR properties: XAML can set them but not bind them, so keep the filter in
your view model and set it from there. Implement `IAudioFilter` (`Process(Span<float> interleaved, sampleRate,
channels)` and `Reset()`) for processing of your own; it runs on the real-time audio thread, so don't allocate,
lock or block, and an exception bypasses it (logged once) rather than crashing. A filter instance belongs to one
player at a time. The `AudioAnalyzer` hears the filtered audio.

| Platform | Audio filters |
| --- | --- |
| iOS, Mac Catalyst, macOS | Yes, in the item's `MTAudioProcessingTap` — not for HLS streams, which expose no audio track to tap |
| Android | Yes, an `AudioProcessor` in ExoPlayer's audio sink, ahead of the speed stage |
| Blazor | Yes, built from Web Audio nodes (`BiquadFilterNode`, `DynamicsCompressorNode`, a gate worklet). Built-in filters only — a custom `IAudioFilter` is reported through `OnAnalysisError` and ignored. Cross-origin media needs CORS headers and `CrossOrigin="anonymous"`, or Web Audio is handed silence |
| Windows, Linux | Not yet — the audio plays unfiltered |

Check `Capabilities` for `MediaPlaybackCapabilities.AudioFilters`. A custom backend opts in through
`IMediaPlayerBackend.SetAudioFilter`; `AudioFilterProcessor` does the swapping, resetting and fault containment.
`CameraView` takes the same filters for its microphone: see [CameraView](camera.md#audio-filters).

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
RTSP sources (IP cameras) are planned too: [docs/mediaelement-rtsp-plan.md](../mediaelement-rtsp-plan.md).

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

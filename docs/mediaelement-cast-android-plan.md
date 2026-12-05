# MediaElement: casting on Android (Google Cast) — plan

**Status:** not started. The cross-platform surface exists: `MediaPlaybackCapabilities.ExternalPlayback`, the
`IMediaPlayerBackend` external-playback members, `MediaElement.ShowCastButton` / `AllowsExternalPlayback` /
`IsExternalPlaybackActive` / `ExternalPlaybackDeviceName` / `ExternalPlaybackChanged`, `StopExternalPlaybackAsync`,
the "Playing on …" overlay, and `CastButton`. They ship for iOS, Mac Catalyst, macOS (AirPlay), Windows
(`CastingDevicePicker`) and Blazor (Safari AirPlay, Chrome Remote Playback). Android currently advertises no
`ExternalPlayback` capability, and `CastButton` collapses to 0×0 there. This plan fills that gap.

Blazor running in Chrome on Android already casts through the Remote Playback API. This plan covers only the MAUI
Android backend.

## Goal

On Android, `ShowCastButton="True"` (or a `CastButton`) shows the standard cast button. Picking a Chromecast or
Google TV moves playback to it, starting at the current position, and `IsExternalPlaybackActive` /
`ExternalPlaybackDeviceName` report it. Ending the session brings playback back to the phone at the receiver's
position. Everything else on `MediaElement` (transport bar, seek, `Position`, lock-screen controls) keeps
working while casting.

## Decision 1: a separate add-on package

Google Cast depends on Google Play Services (`play-services-cast-framework`). That is a large dependency, and it
does not exist on devices without Google Mobile Services (Amazon Fire, Huawei, AOSP builds, many kiosks). The core
`Shiny.Maui.Controls.MediaElement` must not pull it in.

**New package: `Shiny.Maui.Controls.MediaElement.Cast`** (TFMs `net11.0` + `net11.0-android`. The plain TFM is a
no-op, so the package can be referenced from a multi-targeted app head without `#if`).

- Registered with `.UseShinyMediaElementCast(o => o.ReceiverApplicationId = "...")` after
  `UseShinyMediaElement()`. The default receiver is the Default Media Receiver,
  `CastMediaControlIntent.DEFAULT_MEDIA_RECEIVER_APPLICATION_ID` (`CC1AD845`), which needs no Cast console
  registration.
- It plugs into the core through a new internal seam instead of replacing `MediaPlayerBackends.Factory`. Core gets
  an `IAndroidCastBridge` (internal and `InternalsVisibleTo` the Cast package, or a public-but-EditorBrowsable
  hook) that `AndroidMediaPlayerBackend` asks for when one is registered. Without the add-on, Android behaves
  exactly as it does today.
- New-package checklist from CLAUDE.md: slnx + Build.slnf, README badge and summary, both issue-template dropdowns,
  and the Repo layout bullet.

## Decision 2: Media3 `CastPlayer`, with the player swapped under one backend

Media3 ships `androidx.media3:media3-cast` (`CastPlayer`), which implements the same `Player` interface as
ExoPlayer. The backend keeps one public face and switches the active `Player` underneath:

```
AndroidMediaPlayerBackend
 ├── ExoPlayer        (local)
 └── CastPlayer       (remote, when a cast session is available)
       ↑ SessionAvailabilityListener.onCastSessionAvailable / onCastSessionUnavailable
```

- **Moving to the receiver** (`onCastSessionAvailable`): read the local position, play-when-ready and current
  `MediaItem`. Build a cast `MediaItem` with an explicit `MimeType` (the receiver needs it; infer it from the URL
  extension, and HLS/DASH from `.m3u8`/`.mpd`) and `MediaMetadata` from `MediaElement.Metadata` (title, artist,
  artwork). Then `castPlayer.SetMediaItem(item, positionMs)`, carry over play-when-ready, and stop the ExoPlayer
  without releasing it. Raise `ExternalPlaybackChanged`.
- **Coming back** (`onCastSessionUnavailable`): do the reverse with the cast player's last position.
- The position timer, `State`, `Duration` and `BufferedProgress` read the **active** player. Events from both
  players go through the existing `AndroidPlayerListener`, tagged so a stale event from the inactive player is
  dropped.
- **MediaSession:** `ShinyMediaSessionService` must re-point its `MediaSession` at the active player
  (`session.SetPlayer(...)`) so the lock-screen and notification controls drive the receiver while casting.
- Check the Media3 version alignment: the cast artifact must match the `1.10.x` Media3 packages in
  `Directory.Packages.props`. Confirm that a `Xamarin.AndroidX.Media3.Cast` binding exists at that version. If it
  doesn't, that blocks the work: binding it ourselves is a separate task. Recent Media3 releases have been reworking
  the cast module, so confirm whether `CastPlayer` or its successor (`RemoteCastPlayer`) is the class to use at the
  version we pin.

## Decision 3: the button

Android, unlike Apple, can open the device chooser from code. Two options:

1. **The native `MediaRouteButton`** (`androidx.mediarouter`) set up with `CastButtonFactory.SetUpMediaRouteButton`.
   It's the familiar Cast icon with the connecting animation, but it needs an AppCompat-themed context (MAUI's
   `MauiAppCompatActivity` qualifies) and it is styled through Android theme attributes, not a `Color` property.
2. **The Shiny cast glyph** (already drawn for Windows), opening `MediaRouteChooserDialog` /
   `MediaRouteControllerDialog` from code. This matches the Windows button and honours `Color` / `ActiveColor`.

**Recommendation: option 2**, with the chooser dialog when idle and the controller dialog ("Stop casting") when
connected. Then `TryShowExternalPlaybackPickerAsync()` works from code on Android too, and `CastButton` uses the
same glyph path as Windows (`#if WINDOWS || ANDROID`, plus a check that the add-on is registered). If the cast
"connecting" state needs animating, add a `MediaGlyph.CastConnecting` frame later.

## Backend members (Android implementation)

| Member | Android |
| --- | --- |
| `Capabilities` | `ExternalPlayback` added only when the add-on is registered **and** `GoogleApiAvailability.IsGooglePlayServicesAvailable == Success` **and** `CastContext` has initialised |
| `IsExternalPlaybackActive` | A cast session is connected and the `CastPlayer` is active |
| `ExternalPlaybackDeviceName` | `CastSession.CastDevice.FriendlyName` |
| `ExternalPlaybackChanged` | From the session availability callbacks and `SessionManagerListener` (raised on the UI thread) |
| `SetAllowsExternalPlayback(false)` | `SessionManager.EndCurrentSession(stopCasting: true)` and refuse the picker |
| `TryShowExternalPlaybackPickerAsync` | Show `MediaRouteChooserDialog` (idle) or `MediaRouteControllerDialog` (connected) using a `MediaRouteSelector` built from the receiver ID |
| `StopExternalPlaybackAsync` | `SessionManager.EndCurrentSession(true)` |

## Things that need care

- **Local files and `Resources/Raw` can't be cast.** The receiver fetches the URL itself. For a
  `FileMediaSource`/`ResourceMediaSource`, either drop `ExternalPlayback` from `Capabilities` (which hides the
  button) or, later, serve the file to the LAN from a loopback-bound `Shiny.Net.HttpServer`. Start with the first
  option and document it. Since `MediaElement` currently refreshes `Capabilities` only on `MediaOpened`, check it
  also refreshes when the source changes.
- **Capabilities change while casting.** `CastPlayer` doesn't support every local feature (playback speed has
  historically been unsupported, and volume is the receiver's volume). `MediaElement` reads `Capabilities` on
  `MediaOpened` only, so add a refresh when `ExternalPlaybackChanged` fires, so the transport bar drops the rate
  control while casting. That is a small core change that also benefits Windows.
- **Analysis stops** while casting (no local frames). Note it like the other platforms; no code change needed.
- **`OptionsProvider` is a Java library interface.** The Cast framework finds it through the manifest meta-data
  `com.google.android.gms.cast.framework.OPTIONS_PROVIDER_CLASS_NAME`. The add-on contributes it with
  `[assembly: MetaData(...)]` and a `[Register("…")]` `Java.Lang.Object` implementing `OptionsProvider`. Per the
  CLAUDE.md Android rule, **implement every method of the interface, defaults included**
  (`getAdditionalSessionProviders` returns `null`), and check the generated `obj/.../android/src/crc*/*.java` for
  `n_…` handlers on the interface type. Add R8/trimming keep rules for the provider class.
- **`CastContext` initialisation** is asynchronous in current Play Services (`CastContext.GetSharedInstance(context,
  executor)` returns a Task). Don't block startup on it. Advertise the capability once it resolves, and raise a
  capability refresh.
- **Background playback while casting** keeps the foreground service alive. That's correct (the phone is the
  remote control), but make sure the notification shows the cast device.
- **Fullscreen mirror:** the mirror shares the backend, so it sees the same active player. Check that the overlay
  appears on the fullscreen page too.
- **Devices without GMS:** the capability stays off and nothing throws.

## Phases

1. **Spike (½ day):** confirm the binding packages and versions (`Xamarin.AndroidX.Media3.Cast`,
   `Xamarin.GooglePlayServices.Cast.Framework`, `Xamarin.AndroidX.MediaRouter`) resolve alongside the current Media3
   1.10.x set, and that a bare `CastContext` initialises in the sample with the Default Media Receiver.
2. **Package + seam:** the `.Cast` project, `UseShinyMediaElementCast`, the `OptionsProvider`, and the internal
   bridge in core. No behaviour change without the add-on (covered by the existing tests).
3. **Player switching** in `AndroidMediaPlayerBackend`: active-player indirection, state transfer in both
   directions, listener tagging, and the MediaSession re-point.
4. **Button + picker:** `CastButton` on Android (glyph + chooser/controller dialogs) and
   `TryShowExternalPlaybackPickerAsync` / `StopExternalPlaybackAsync`.
5. **Capability refresh** on `ExternalPlaybackChanged` and on source change (core; unit-test with the fake
   backend).
6. **Docs:** `docs/controls/mediaelement.md`, the skill's capability table and AirPlay/casting section, the docs
   site `controls/mediaelement/airplay-casting.mdx` (move Android out of "not supported"), release notes, the
   Android sample (`Platforms/Android` needs nothing beyond `UseShinyMediaElementCast()` if the add-on contributes
   the manifest entries), then delete this plan.

## Testing

- Unit: the capability refresh and the external-state plumbing are already covered by the fake backend. Add tests
  for the refresh.
- Device: a Chromecast or Google TV on the same network. Run the matrix MP4 / HLS × start casting while
  playing / while paused × end from the phone / from the TV remote / by turning the TV off. Also check lock-screen
  controls while casting, and a device without GMS (an emulator image without Play Store) to confirm the capability
  stays off.

## Open questions

- Should the `.Cast` package also offer a custom receiver ID per `MediaElement`, or is one receiver per app enough?
  (One per app is how Cast works: the `OptionsProvider` is app-wide.)
- Do we want queueing (next/previous on the receiver) now, or keep one item per `MediaElement` like the rest of the
  control? Recommendation: one item.
- Serving local files to the receiver over `Shiny.Net.HttpServer`: worth a follow-up plan once the basics ship.

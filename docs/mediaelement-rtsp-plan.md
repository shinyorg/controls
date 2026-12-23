# MediaElement: RTSP sources — plan

**Status:** built for MAUI (Android, Windows, Linux, iOS, Mac Catalyst, macOS) in 3.2.0; Blazor was left out on
purpose. What shipped differs from this plan in three ways: the options live on `RtspMediaSource` rather than an
`RtspOptions` property on the element; there is no `MediaPlaybackCapabilities.Rtsp` flag, because each source type
picks its own player through `MediaPlayerBackends.Register<TSource>`; and Apple's client is in the core package (the
platform-free engine in `Shiny.Controls.MediaElement.Shared/Rtsp`) rather than an add-on. The user-facing doc is the
"RTSP streams" section of `docs/controls/mediaelement.md`. The original plan follows.

## What each player can do today

| Host | Player | RTSP | Work needed |
| --- | --- | --- | --- |
| Android | ExoPlayer (Media3) | Yes, through the `media3-exoplayer-rtsp` module (`RtspMediaSource`): RTP over UDP or TCP, H.264, H.265, AAC, AC-3, Opus, PCM | Small: add the package and route `rtsp://` to it |
| Windows | `Windows.Media.Playback.MediaPlayer` | Yes: Media Foundation's built-in RTSP source handles `MediaSource.CreateFromUri(rtsp://…)` (H.264 + AAC; RTP over UDP, with TCP interleave fallback) | Small: classify the scheme, test on real cameras, report errors |
| Linux | `GtkMediaFile` over GStreamer `playbin` | Yes, when `gst-plugins-good` (`rtspsrc`) and the codec plugins are installed | Small: classify the scheme, document the plugins |
| iOS, Mac Catalyst, macOS | `AVPlayer` | **No.** AVFoundation has no RTSP client and no public way to add one | Large: an RTSP/RTP client in C#, decoding with VideoToolbox (see Phase 3) |
| Blazor | `<video>` | **No.** Browsers cannot open RTSP: no raw TCP/UDP sockets | A server-side gateway that repackages the stream (see Phase 4) |

## Phase 1: the shared surface

- `MediaSource.FromUri` already accepts any absolute URI; add `MediaSource.IsRtsp` (scheme `rtsp` or `rtsps`), used
  by backends and by the control's error message.
- New capability flag `MediaPlaybackCapabilities.Rtsp`, set by backends that can open RTSP. `MediaElement` checks it
  before handing the source over; without it, it fails at once with
  `MediaFailure("RTSP streams aren't supported on this platform")` instead of a player error that varies by platform.
- `RtspOptions` on `MediaElement` (bindable, null = defaults):
  - `Transport`: `Auto` (UDP, then TCP interleaved on failure), `Tcp`, `Udp`. Most NAT and VPN setups need TCP.
  - `TimeoutSeconds`: how long without packets before the stream is treated as failed (default 10).
  - `UserName` / `Password` for cameras that won't take credentials in the URI. Leave them out of logs.
- A live RTSP stream has no duration: `Duration` stays `TimeSpan.Zero`, the scrubber hides itself (existing
  live-stream behaviour), and the speed button hides (live playback can't change rate). Seeking an RTSP
  *recording* (an NVR playback URL with a `Range` header) is out of scope for the first version.
- Low latency matters more than smoothness for a camera feed: each backend uses its smallest live buffer
  (target under 500 ms) and offers `RtspOptions.LowLatency = false` to go back to the default buffering.

## Phase 2: Android, Windows, Linux

**Android.** Add `Xamarin.AndroidX.Media3.ExoPlayer.Rtsp` (same version as the other Media3 packages). In
`AndroidMediaPlayerBackend.OpenAsync`, build an `RtspMediaSource.Factory` for `rtsp://` instead of the default
media source factory: `.SetForceUseRtpTcp(Transport == Tcp)`, `.SetTimeoutMs(...)`, and a `LiveConfiguration` with
`targetOffsetMs` around 300. Credentials go in the URI's user-info, which ExoPlayer's RTSP client reads for Basic
and Digest authentication. Audio filters and analysis keep working, since the audio goes through the same sink.
Frame analysis works too (the GL effect chain doesn't care where frames come from).

**Windows.** `MediaSource.CreateFromUri` with the `rtsp://` URI. Set `MediaPlayer.RealTimePlayback = true` for low
latency. Media Foundation takes credentials from the URI. TCP-only cameras: Media Foundation falls back to
interleaved TCP itself; there is no switch to force it, so `Transport = Tcp` is ignored here (document it).

**Linux.** `playbin` takes the URI as it is. `Transport` maps to `rtspsrc`'s `protocols` property through the
`source-setup` signal, and `latency` to `TimeoutSeconds`-independent `rtspsrc.latency` (default 2000 ms; set it to
200). Document `gst-plugins-good` and `gst-libav` as requirements.

**Tests.** A fake RTSP server isn't worth writing. Test against MediaMTX (`bluenviron/mediamtx`) in Docker,
publishing a looped file with ffmpeg: H.264+AAC, H.265, TCP-only, with authentication. Add a sample-page source
field so a real camera URL can be pasted in.

## Phase 3: Apple — our own RTSP client (the large one)

AVPlayer cannot be extended, so Apple needs a second playback path behind the same `IMediaPlayerBackend`:

1. **RTSP session (C#).** `OPTIONS` → `DESCRIBE` (parse the SDP: payload types, `sprop-parameter-sets` /
   `sprop-vps/sps/pps`, AAC `config`) → `SETUP` per track → `PLAY`, keep-alive with `GET_PARAMETER` (or `OPTIONS`)
   at half the session timeout, `TEARDOWN` on close. Basic and Digest authentication. RTP over TCP interleaved
   (`$` framing on the RTSP socket) first, since it works through NAT; RTP over UDP second. `rtsps://` over
   `SslStream`.
2. **Depacketizers.** H.264 (RFC 6184: single NAL, STAP-A, FU-A), H.265 (RFC 7798: single, AP, FU), AAC
   (RFC 3640, `mpeg4-generic` AU headers). Reorder by RTP sequence number in a small jitter buffer; drop to the next
   keyframe on loss.
3. **Decode and display.** Build `CMVideoFormatDescription` from the parameter sets, wrap each access unit in a
   `CMSampleBuffer`, and enqueue it on an `AVSampleBufferDisplayLayer` (VideoToolbox decodes inside the layer). Audio
   through `AVSampleBufferAudioRenderer`, both tied to one `AVSampleBufferRenderSynchronizer` clock, timestamps from
   the RTP clock plus RTCP sender reports for lip sync.
4. **What comes along and what doesn't.**
   - Audio filters and audio analysis: yes, by decoding AAC with `AudioConverter` to PCM ourselves and filtering it
     before the renderer.
   - Frame analysis: yes, with a `VTDecompressionSession` beside the display layer only while an analyzer is attached.
   - Picture-in-picture: possible with `AVPictureInPictureController(contentSource:)` over the sample-buffer layer
     (iOS 15+), but as a separate step.
   - AirPlay: no. Background audio: yes. Lock-screen controls: pause/play only.
5. **Packaging.** It is a lot of code that most apps won't need, so it ships as an add-on,
   `Shiny.Maui.Controls.MediaElement.Rtsp` (Apple TFMs only; registered with `UseShinyMediaElementRtsp()`). Core
   Apple reports no `Rtsp` capability without it. The parsing and depacketizing half is platform-free and can live
   in a shared project with unit tests over captured packet dumps. New-package checklist from CLAUDE.md applies.

Estimate: the parts in 1 and 2 are well specified; most of the time goes on 3 (sync, loss recovery, cameras that
bend the spec), so plan for a long tail of camera-specific fixes.

## Phase 4: Blazor — a gateway, documented rather than built

A browser can't speak RTSP, so the stream has to be repackaged on a server. Options, in order of latency:

- **WebRTC (WHEP)** from MediaMTX or go2rtc: under 500 ms. Would need a WHEP client in `MediaElement` (an
  `RTCPeerConnection` whose remote stream is set as `srcObject`), plus a `MediaSource.FromWhep(url)`.
- **LL-HLS** from MediaMTX: 1–3 s, and plays in the existing `MediaElement` with no changes (Safari natively,
  others through hls.js, which the Blazor element already loads for HLS).
- **MSE over WebSocket (fMP4)** from go2rtc: under 1 s, needs a small MSE loader.

First version: document the MediaMTX LL-HLS setup (no code). Add WHEP support later if low latency in the browser
is asked for. The Blazor element reports no `Rtsp` capability and fails clearly on an `rtsp://` source, pointing to
the doc.

## Order

1. Phase 1 + Android + Windows + Linux (small; most of the value, since Android tablets and Windows PCs are the
   usual camera-monitoring hosts).
2. Blazor documentation (gateway setup).
3. The Apple add-on, if there is demand.
4. WHEP in Blazor, if there is demand.

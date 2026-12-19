# IMediaService

[← All Shiny Controls](../../README.md)

**MAUI:** ships in `Shiny.Maui.Controls.Camera`, registered by `UseShinyCamera()`. The `Scan…` extensions
come from the analyzer add-ons (`.Analysis.Barcode`, `.Analysis.Ocr`, `.Analysis.Documents`, `.Analysis.Face`) —
install the ones you need and the matching verbs appear on the service.

**Blazor:** ships in `Shiny.Blazor.Controls.Camera`, registered by `AddShinyMediaService()` and drawn by a
`<MediaHost />` in your layout. Barcode and document-image scans come with the package; AI document scans
come from `Shiny.Blazor.Controls.Camera.Ai`. See [Blazor](#blazor) for what differs.

<!-- TODO: capture screenshots for media-service -->

One injectable service for everything camera- and gallery-shaped: permissions, taking a photo or video
through Shiny's **own** modal `CameraView` page, picking from the gallery, and scanning barcodes, text,
credit cards, driver's licenses, passports, health cards, receipts, invoices, business cards and faces.

The point of difference against MAUI's `IMediaPicker` is the modal. It is a page built from `CameraView`, so
it carries a scan reticle, live bounding boxes, an effect strip, your title and your instructions — none of
which the system camera UI can do, which is why apps that need any of it end up hand-rolling a camera page.
That page is what this service is.

```csharp
public class ExpenseViewModel(IMediaService media)
{
    public async Task AddReceiptPhoto()
    {
        var photo = await media.TakePhotoAsync(new PhotoCaptureOptions
        {
            Title = "Receipt",
            Instructions = "Fit the whole receipt in frame",
            CompressionQuality = 80,
            MaxDimension = 2048
        });

        if (photo is not null)
            await photo.SaveAsync(Path.Combine(FileSystem.AppDataDirectory, "receipt.jpg"));
    }
}
```

House defaults are set once at registration and every call inherits them:

```csharp
builder.UseShinyCamera(media =>
{
    media.CompressionQuality = 85;
    media.MaxDimension = 2048;
    media.OutputFormat = MediaImageFormat.Jpeg;
    media.ConfigureDefaults = o => o.Instructions ??= "Hold steady";
});
```

## The modal

Everything on the modal is a **drawn vector icon**, not a font glyph and not an emoji: a glyph needs a font
the package cannot assume, and an emoji renders at a different size, weight and colour on every head. The
practical consequence is that the modal ships **no localizable strings of its own** — the only text on it is
the `Title` and `Instructions` your app supplies, already localized.

| Chrome | Photo | Video | Scan |
|---|:-:|:-:|:-:|
| Close ✕ | ● | ● (hidden while recording) | ● |
| Torch (`AllowTorch`, `IsTorchOn`) | ● | ● | ● |
| Flip camera (`AllowCameraSwitch`) | ● | ● | ● |
| Flash auto/on/off (`AllowFlashToggle`) | ● | — | — |
| Shutter / record button | ● | ● | **absent** |
| Accept ✓ | review only | — | ● (`ShowDoneButton`) |
| Effect strip (`ShowEffectPicker`) | ● | ● | ● |
| Result count | — | elapsed time | ● (`ShowResultCount`) |

A scan modal has **no capture button at all** — not merely hidden. The camera is simply on and streaming
results, and a shutter would invite a tap with nothing for a still to be the result of.

Every button is a drawn icon, so the chrome's only words are what a screen reader says (and, on Blazor, the
tooltips). They're English unless the options say otherwise: `CloseText`, `SwitchCameraText`, `TorchText` and
`FlashText` (MAUI), `TakePhotoText`, `StartRecordingText`, `StopRecordingText`, `RetakeText`, `UsePhotoText`,
`CapturedPhotoText`, `DoneText`, `LooksText`, `DialogTitleText` (the modal's name when `Title` is null; each kind
sets its own) and `ResultCountFormat` (`"{0} found"`, the running scan count). Set them once for every modal in
`ConfigureDefaults` (Blazor) or per call. On Blazor, `MediaServiceOptions.UnnamedCameraFormat` (`"Camera {0}"`)
names a camera the browser hasn't labelled yet, and the extensions' running captions are static properties:
`MediaServiceDocumentExtensions.PageCapturedText`, `MediaServiceAiExtensions.WorkingText` / `DocumentText`; on
MAUI, `MediaServiceFaceExtensions.OneFaceText` / `FaceCountFormat`.

## Zoom

`Zoom` sets the opening factor, `MaxZoom` caps how far the user can get, and `AllowZoom = false` turns it
off entirely.

```csharp
// a document scan: no zoom at all, because a zoomed frame is a cropped one
await media.ScanReceiptAsync(new MediaScanOptions { AllowZoom = false });

// a photo that can reach 4x and no further
await media.TakePhotoAsync(new PhotoCaptureOptions { MaxZoom = 4, Zoom = 2 });
```

All three are applied against the range the **handler** reports, not guessed up front, because
`CameraView.MaxZoom` is 1 until the lens has been opened and interrogated. So a `Zoom` beyond the device's
reach lands at its maximum rather than being dropped; `MaxZoom` is a ceiling that never raises a weaker
lens above what it can do, and never falls below its minimum; and they are re-applied when a lens switch
republishes the range. `AllowZoom = false` pins the usable range shut rather than only disabling the pinch
gesture — otherwise a `ConfigureCamera` hook or a binding could still zoom past 1×, and the option would be
a UI hint rather than a rule.

## Permissions

```csharp
var status = await media.RequestCameraPermissionAsync(includeMicrophone: true);
if (status == MediaPermissionStatus.Denied)
    await media.OpenSettingsAsync();
```

`MediaPermissionStatus` is `Granted` / `Denied` / `Restricted` / `Unsupported`. iOS's *limited* photo
selection counts as `Granted` — the user chose what you may see, and you may proceed. There is deliberately
no `PermanentlyDenied`: whether a second request re-prompts is not knowable the same way on both platforms,
so a value claiming to mean it would be right on one head and a guess on the other. Treat `Denied` as "offer
them `OpenSettingsAsync`", which is correct either way.

On the macOS (AppKit) head the camera and microphone are asked of AVFoundation directly, because that head's Essentials does not implement those two permissions; the first request shows the system prompt as on iOS.

Every method that presents UI requests what it needs first and returns `null` on refusal or cancellation —
a cancelled camera is an ordinary outcome, not an exceptional one, so nothing here throws for it.

`RequestGalleryPermissionAsync(forWrite: true)` asks for the add-to-library grant rather than the read one;
on iOS these are separate, and asking for read when you only intend to save asks for more than you need.

## Capture and gallery

| Method | Returns |
|---|---|
| `TakePhotoAsync(PhotoCaptureOptions?)` | `MediaPhoto?` |
| `RecordVideoAsync(VideoCaptureOptions?)` | `MediaVideo?` |
| `PickPhotoAsync(MediaPickOptions?)` | `MediaPhoto?` |
| `PickPhotosAsync(maxCount, MediaPickOptions?)` | `IReadOnlyList<MediaPhoto>` |
| `PickVideoAsync(MediaPickOptions?)` | `MediaVideo?` |
| `GetAvailableCamerasAsync()` | `IReadOnlyList<CameraInfo>` |

`MediaPhoto` carries the encoded bytes plus `Width`/`Height`/`ContentType`, with `OpenRead()`,
`AsImageSource()` and `SaveAsync(path)`. `MediaVideo` stays a **file** — a minute of 1080p is hundreds of
megabytes and nothing good comes of holding that in memory.

### Compression

`CompressionQuality` (1–100), `MaxDimension`, `MaxWidth`, `MaxHeight`, `OutputFormat` (`Jpeg`/`Png`),
`RotateImage` and `PreserveMetadata` are **nullable** on the options, so `null` means "use the service
default" and there is no way for a call site to accidentally override a house setting it never meant to
touch. The size limits are what actually shrink a file — a 12MP capture stays multi-megabyte at any
compression rate. `MaxDimension` caps the longest edge, `MaxWidth`/`MaxHeight` cap one axis each, and they
combine: the tightest limit wins, aspect ratio is kept, and nothing is ever upscaled. Nothing is re-encoded
when nothing was asked for: a full-size, already-upright JPEG capture at quality 100 with metadata kept is
handed straight through.

### Rotation and metadata

These mirror MAUI 10's `MediaPickerOptions` (`MaximumWidth`/`MaximumHeight`, `CompressionQuality`,
`RotateImage`, `PreserveMetaData`) and apply to captures and gallery picks alike.

- **`RotateImage`** (service default `true`) bakes the EXIF orientation into the pixels, so the photo is
  upright everywhere, including upload targets and image pipelines that ignore EXIF. Set it to `false` to
  keep the pixels as the sensor stored them; the orientation tag is then always written, even with metadata
  stripped, because without it the picture would be sideways. PNG output always rotates, since almost
  nothing honours PNG orientation metadata.
- **`PreserveMetadata`** (service default `true`, matching MAUI) carries EXIF (capture date, camera, lens),
  GPS and TIFF fields into the result. Orientation, pixel dimensions and the embedded thumbnail are
  corrected rather than copied stale. Set it to `false` before uploading user photos anywhere public: a
  gallery pick can carry the location it was taken at.

Each platform does this natively. Apple uses ImageIO and keeps metadata for JPEG and PNG output from any
source, HEIC included. Android (`BitmapFactory`) and Windows (`BitmapDecoder`) keep it for JPEG output from
a JPEG source, by splicing the original EXIF segment into the re-encoded file. Before this, every resize
or recompress went through `PlatformImage` and dropped all metadata. On Android, where CameraX stores
sensor-orientation pixels plus an orientation tag, that meant a resized capture came back **sideways**.

### Photo options

| Property | Default | Notes |
|---|---|---|
| Quality | `PhotoQuality.Highest` | Full sensor resolution; `Session` for scan-shaped captures |
| CompressionQuality | service default (92) | 1–100, ignored for PNG |
| MaxDimension | service default (0) | Longest edge; 0 keeps the captured size |
| MaxWidth / MaxHeight | service default (0) | Per-axis limit; combines with `MaxDimension`, tightest wins |
| OutputFormat | service default (Jpeg) | `Jpeg` or `Png` |
| RotateImage | service default (`true`) | Bake EXIF orientation into the pixels |
| PreserveMetadata | service default (`true`) | Keep EXIF/GPS/TIFF; `false` strips it |
| FlashMode / AllowFlashToggle | `Auto` / `true` | |
| ShowConfirmation | `true` | Review with retake ✕ / accept ✓ before returning |

### Video options

`Quality` (default `High`/1080p), `IncludeAudio` (default `true` — which is why the service also asks for
the microphone), `MaxDuration` (stops itself), `Bitrate`, `FrameRate`, `FilePath`, `Overlay`
(an `IVideoOverlayRenderer` burned into every recorded frame) and `ShowElapsed`.

## Scanning

Each analyzer package contributes a singular verb returning `Task<T?>` — the modal closes on the first
result — and a plural one returning `IAsyncEnumerable<T>`, where the modal stays up and streams until the
user taps ✓, the caller stops enumerating, or `MaxResults`/`Timeout` is reached.

```csharp
// one code, then the modal closes
var code = await media.ScanBarcodeAsync();

// stream until the user is done
await foreach (var code in media.ScanBarcodesAsync(filterDuplicates: true))
    this.Codes.Add(code.Value);

// restrict symbologies and aim with a band
var qr = await media.ScanBarcodeAsync(
    [BarcodeFormat.QrCode],
    new MediaScanOptions { ScanWindow = new RectF(0.1f, 0.38f, 0.8f, 0.24f) }
);

var card = await media.ScanCreditCardAsync();
var licence = await media.ScanDriversLicenseAsync();   // the PDF417 on the BACK of the card
var text = await media.ScanTextStringAsync();
```

| Package | Verbs |
|---|---|
| `.Analysis.Barcode` | `ScanBarcodeAsync`, `ScanBarcodesAsync` |
| `.Analysis.Ocr` | `ScanTextAsync`, `ScanTextStringAsync`, `ScanTextBlocksAsync` |
| `.Analysis.Documents` | `ScanCreditCard(s)Async`, `ScanDriversLicense(s)Async`, `ScanPassport(s)Async`, `ScanHealthCard(s)Async`, `ScanReceipt(s)Async`, `ScanInvoice(s)Async`, `ScanBusinessCard(s)Async`, and the generic `ScanDocumentsAsync<TDocument>(analyzer, …)` |
| `.Analysis.Face` | `DetectFaceAsync`, `DetectFacesAsync` |

### Duplicate filtering

`filterDuplicates` (default `true`, except for faces) suppresses a result whose key was already returned in
this session — a code sitting in front of the lens is otherwise re-read every time it drifts out of view and
back. Keys are chosen per type: symbology + value for a barcode, the card number for a credit card, the
license number for a license, merchant + date + total for a receipt (which has no reliable identifier).
The argument **wins** over `MediaScanOptions.FilterDuplicates` when both are supplied, so the shorter
spelling is never the one that silently does nothing.

### Scan options

`ScanWindow` (normalized rect — restricts detection *and* draws the viewfinder reticle), `ShowBoundingBox`,
`MaxResults`, `Timeout`, `ShowResultCount`, `ShowDoneButton`, `VibrateOnResult`, `OnEnded`.


### Why a scan ended

The sequence ends the same way whether the user tapped ✓, closed the modal or the idle timeout ran out. Set
`OnEnded` to find out which. It is called once, after the modal has closed, with a `MediaScanEndReason`:

| Reason | When |
|---|---|
| `Done` | the user tapped ✓ |
| `Dismissed` | the user closed the modal (✕, back, or the page was navigated away) |
| `MaxResults` | `MaxResults` results were collected |
| `Timeout` | nothing was found within `Timeout` |
| `Cancelled` | the caller's `CancellationToken` was cancelled |
| `Stopped` | the caller stopped enumerating, which is how a single-result `Scan…Async` ends when it finds something |
| `PermissionDenied` | camera permission was refused, so the modal never opened |
| `CameraUnavailable` | there was no window (or, on Blazor, no camera) to open it on |

```csharp
var codes = await media.ScanBarcodesAsync(options: new MediaScanOptions
{
    Timeout = TimeSpan.FromSeconds(20),
    OnEnded = reason => this.NothingFound = reason == MediaScanEndReason.Timeout
}).ToListAsync();
```

### Scanning with your own analyzer

`IMediaService` knows nothing about symbologies or documents; the typed verbs above are each one call to
`ScanAsync<T>`. Use it directly for an analyzer Shiny does not ship a verb for:

```csharp
var analyzer = new MyAnalyzer();
await foreach (var hit in media.ScanAsync(new MediaScanRequest<MyResult>
{
    Analyzer = analyzer,
    Subscribe = emit => analyzer.OnDetected = args => { emit(args.Result); return Task.FromResult(true); },
    DuplicateKey = r => r.Id,
    Describe = r => r.Name
}))
    ...
```

`Subscribe` exists because analyzers deliver through their own strongly-typed `OnDetected`, which the
service cannot see without knowing the analyzer's type — so the code that *does* know it does the wiring,
and everything else (permissions, presentation, arming, duplicate filtering, cancellation, teardown) is
written once. Set `OnDetected` to return `true`; the service decides when to stop.

## Effects

`ShowEffectPicker` puts a strip of looks over the preview, tapping through `MediaEffectChoices.Default`
("None", the eleven colour grades, then Comic / Sketch / Poster / Pixelate / Blur) or your own
`EffectChoices` list. `Filter` and `Effects` set the opening look without offering the picker. The chosen
look is baked into the capture, not just the preview. Leave the picker off for scanning — a stylized frame
is actively unhelpful to a detector.

## Escape hatches

`ConfigureCamera` is handed the modal's `CameraView` after it is configured and before it starts;
`ConfigurePage` is handed the page itself before presentation. Reach for them when you need something these
option classes do not surface.

## Blazor

The same service, the same verbs and the same option names, over `getUserMedia` and the browser's file
chooser. Register it and render the host once:

```csharp
// Program.cs
builder.Services.AddShinyMediaService(o =>
{
    o.CompressionQuality = 85;
    o.MaxDimension = 2048;
});
```

```razor
@* MainLayout.razor — next to <DialogHost /> *@
<Shiny.Blazor.Controls.Camera.Media.MediaHost />
```

```razor
@inject IMediaService Media

var photo = await Media.TakePhotoAsync(new PhotoCaptureOptions { Title = "Receipt" });
if (photo is not null)
    imageUrl = photo.ToDataUrl();

var code = await Media.ScanBarcodeAsync();                 // DetectedBarcode, same type as MAUI

await foreach (var page in Media.ScanDocumentImagesAsync()) // cropped JPEG per page held up
    pages.Add(page.Jpeg);

var receipt = await Media.ScanDocumentAsync(chatClient);  // .Camera.Ai — the model reads the page
```

| Package | Verbs |
|---|---|
| `Shiny.Blazor.Controls.Camera` | `ScanBarcodeAsync`, `ScanBarcodesAsync`, `ScanDocumentImageAsync`, `ScanDocumentImagesAsync`, `IsBarcodeScanningSupportedAsync` |
| `Shiny.Blazor.Controls.Camera.Ai` | `ScanDocumentAsync(IChatClient)` → `AiDocument`, `ScanDocumentAsync<T>(AiDocumentScanner<T>)`, `ScanDocumentsAsync<T>(…)` |

What differs from MAUI, and why:

- **No OCR, face, or per-document verbs.** Browsers have no on-device text or face engine. Credit cards,
  licenses, receipts and the rest are covered by the AI verbs instead: define a record for the document and
  hand an `AiDocumentScanner<T>` to `ScanDocumentAsync`.
- **Barcodes need `BarcodeDetector`**, which ships in Chromium (Chrome, Edge, Android) only. Elsewhere the
  modal opens and says so; call `IsBarcodeScanningSupportedAsync()` first to hide the button instead.
- **Document pages stream one per page.** `ScanDocumentImagesAsync` waits for the last page to leave the
  frame before it captures the next, so holding one page up does not capture it over and over.
- **No torch, zoom or flash options.** `getUserMedia` has no portable control for them.
- **Gallery picks are always decoded upright,** because browsers apply EXIF orientation themselves, so there
  is no `RotateImage`. `MaxWidth`/`MaxHeight` work on picks and captures. `PreserveMetadata` copies a
  picked JPEG's EXIF/GPS into the re-encoded JPEG, with the orientation reset to upright. Camera captures
  have no metadata to keep, since they are drawn from the live video.
- **`MediaVideo` keeps its bytes in the browser.** It exposes `Url` (plays with no copy), `Length`,
  `Duration` and `OpenReadAsync()` (streamed in chunks), and must be disposed to free the blob. Photos are
  read into `MediaPhoto.Data` the same way, as a stream and never as one interop message, so large captures
  are safe on Blazor Server.
- **Permissions:** `IsCameraSupportedAsync()` replaces `IsCameraSupported`. There is no gallery permission
  and no `OpenSettingsAsync`, because browsers have neither. A capture or scan returns `null` without
  opening when the site is already blocked. Otherwise the modal opens and the camera's own prompt asks.
- **Scan requests are pulled, not pushed.** A custom `MediaScanRequest<T>` supplies
  `Next = (ctx, ct) => …` against `ctx.Camera` (browser analyzers are armed per request), and can show a
  status line with `ctx.SetStatus("Reading…")` while slow work runs.
- One modal at a time: starting a second while one is open throws `InvalidOperationException`, as does any
  call without a rendered `<MediaHost />`.

## Platform notes

- Frames, analyzers and capture come from `CameraView`, so every platform note in
  [CameraView](camera.md) applies — barcodes are read with Apple Vision / Android ML Kit, and with the
  managed ZXing.Net decoder on Windows; OCR is a no-op on the bare `net11.0` head, where there is no native
  engine.
- `IsCameraSupported` is false where there is no camera to present, which includes before the app has a
  window.
- Every `IMediaService` call can be made from any thread: the modal is built, pushed and popped on the UI
  thread whichever thread called, so a background worker or a server request handler can start a scan.

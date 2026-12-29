# Maps: an offline vector map control for MAUI and Blazor — plan

**Status:** proposal. Nothing built yet.

## Why

`Shiny.AppDeviceBridge.Maps` already has a complete offline map stack, but only a web app hosted by the bridge can use
it:

- **Data:** a PMTiles v3 reader (`PmTiles.cs`: header, directories, leaf directories, file and HTTP range sources), region
  packs listed in a signed catalog (`MapPackCatalog`/`MapPackRegion`/`MapPackPart` and `MapPackSignature` in
  `Shiny.AppDeviceBridge.Core`), resumable verified downloads and on-disk storage (`MapsService`, `MapStorage`), a
  tile cache, and the glyphs and sprites the style draws with.
- **Basemaps:** `IBasemapProvider` with Protomaps, Azure Maps and Google Maps providers.
- **Extras:** traffic and incidents (`ITrafficProvider`, `ITrafficIncidentProvider`), directions and geocoding
  (`IRouteProvider`, `IGeocoder`, `ValhallaRouteProvider`, and on-device Valhalla in `Maps.Valhalla`).
- **Rendering:** `BridgeMap` (Blazor), drawn with bundled MapLibre GL JS and the Protomaps style (`bridgemap.js`,
  `basemaps.mjs`). It has pins, shapes, circles, click-to-draw, routes, fly/fit, and traffic and incident layers.

It is all wired to the bridge's loopback server: `MapsService` takes `AppDeviceBridgeOptions` and the `WebAppEventHub`,
tiles reach the map through `/_bridge/maps/tiles/{z}/{x}/{y}`, and `BridgeMap` injects `IMapsBridge`. The goal is a map
control in Shiny Controls that any MAUI or Blazor app can drop in, online or offline, with the bridge then built on top
of it instead of owning the code.

## Packages

| Package | What it holds | Depends on |
| --- | --- | --- |
| `Shiny.Controls.Maps.Shared` | The engine: PMTiles reader, the catalog and signature verification, the pack store and downloader, the tile cache, the `IMapTileSource` seam, and the overlay model (`GeoPoint`, `MapPin`, `MapShape`, `MapDrawMode`, events) | Nothing beyond the BCL (like the other `*.Shared` engines) |
| `Shiny.Blazor.Controls.Maps` | `MapView` component, bundled MapLibre GL JS + `pmtiles` JS + the Protomaps style, the WASM offline store (OPFS) | Shared, `Microsoft.AspNetCore.Components.Web` |
| `Shiny.Maui.Controls.Maps` | `MapView` control: MapLibre GL JS in a `HybridWebView`, tile and asset requests answered from the engine with `WebResourceRequested` (no local server) | Shared, `Shiny.Maui.Controls` |

The map is an add-on, not part of core, for the same reason FloorPlan is: it carries a ~600 KB renderer and its style
assets.

Directions, geocoding and traffic are **not** in the first version (see Phase 5). The control draws a route that it is
given (`ShowRouteAsync(IReadOnlyList<GeoPoint> shape)`), and the bridge keeps computing routes as it does today.

## The tile source seam

One abstraction in the Shared engine, so each host only has to move bytes:

```csharp
public interface IMapTileSource
{
    MapSourceInfo Info { get; }        // vector or raster, min/max zoom, bounds, attribution, glyph/sprite base
    ValueTask<MapTileResult?> GetTileAsync(int z, int x, int y, CancellationToken ct);  // bytes + content type/encoding
    ValueTask<byte[]?> GetAssetAsync(string path, CancellationToken ct);                // glyphs/{fontstack}/{range}.pbf, sprites/…
}
```

Built-in sources:

- `UrlTileSource`: an online `{z}/{x}/{y}` template. On Blazor it is passed straight to MapLibre; it never goes
  through .NET.
- `PmTilesTileSource`: a single `.pmtiles` file, local or over HTTP range requests (the existing `FileRangeSource` and
  `HttpRangeSource`).
- `MapPackTileSource`: every installed region from the pack store, merged. A tile comes from the first region that
  covers it, and the online fallback is used when none does. This is `MapsService.GetTileAsync` today.
- A provider basemap (Azure Maps, Google Maps): its keys stay in .NET on MAUI and on Blazor Server. On Blazor WASM the
  key would be visible in the browser, so the docs say to proxy it.

`MapView.Source` takes an `IMapTileSource`. `MapView.Overlay` (optional) takes a raster source drawn over the vector
tiles, which is what the bridge does with raster basemaps today.

## Phase 0: spikes (go/no-go before anything ships)

1. **MAUI `HybridWebView` interception on every head.** MapLibre requests tiles, glyphs and sprites with `fetch` from
   web workers. Check that `WebResourceRequested` sees worker requests (not just the page's) and can return binary
   bodies with `Content-Encoding: gzip` on iOS, Mac Catalyst, Android and Windows. Then check the maui-labs macOS
   (AppKit) and Linux (GTK4) heads. If a head can't intercept worker fetches, fall back to MapLibre's
   `addProtocol`: the page asks .NET for the bytes over the HybridWebView JS bridge instead of over HTTP. That is
   slower, but it works anywhere JS interop does.
2. **MapLibre workers inside the app's WebView origin.** Workers load from `app://`/`https://0.0.0.1`, so confirm the
   CSP and worker URL work, and check that `maplibre-gl-worker.mjs` loads as a module worker on WKWebView, WebView2,
   the Android WebView and WebKitGTK.
3. **Blazor WASM offline.** Store downloaded `.pmtiles` files in OPFS and read tiles with the `pmtiles` JS library
   over a `FileSource`. Measure tile latency and memory against reading the same file through .NET. Expected outcome:
   JS reads OPFS directly, and .NET only handles the catalog, verification and download bookkeeping.
4. **WebGL missing or lost.** Decide on the fallback (a message in the control's area plus a `Failed` event) and test
   context loss on Android when the app is backgrounded.

## Phase 1: `Shiny.Controls.Maps.Shared`

Move from `Shiny.AppDeviceBridge.Maps`, changing the namespace to `Shiny.Controls.Maps` and removing the bridge
dependencies:

- `PmTiles.cs` as is (`PmTilesHeader`, entries, `IRangeSource`, `PmTilesArchive`). Make the reader and source types
  public (they are `internal` today).
- `MapStorage` becomes `MapPackStore(string root, string cacheRoot)`. The host passes the folders in:
  `FileSystem.AppDataDirectory` on MAUI, OPFS on Blazor WASM.
- From `MapsService`, split out:
  - `MapPackCatalogClient`: fetch, cache for `CatalogLifetime`, and verify.
  - `MapPackDownloader`: queue, resume, stall timeout, attempts, SHA-256 verify, atomic install. Progress is reported
    through an `IObservable<MapPackDownload>`/event in place of `WebAppEventSource`.
  - `MapTileCache`: size-capped.
- **Catalog contract.** `MapPackCatalog`, `MapPackRegion`, `MapPackPart` and the verification half of
  `MapPackSignature` move into Shared as their own types. They match the current JSON and signing payload byte for
  byte, so catalogs and packs built by `shiny-map-packs` today keep working. The server side (`AspNetCore`'s
  `MapMapPacks`, the `MapPacks` tool) keeps `Shiny.AppDeviceBridge.Core`'s copies. The wire format is the contract, so
  neither repo has to reference the other's assembly for it. A shared test vector checks this: a catalog signed by
  the tool, committed as a fixture, must verify in Shared.
- Overlay model from `Maps.Blazor/MapOverlays.cs`: `GeoPoint`, `MapPin`, `MapShape`/`MapShapeKind`, `MapDrawMode`,
  `MapClick`, `MapDrawn`, `MapPinMoved`. Rename `MapView(Center, Zoom)` to `MapCamera`, because `MapView` is the
  control.
- Tests: port `PmTilesTests`, `MapPackCatalogTests` and the download and verification parts of `MapsBridgeTests` to
  `tests/Shiny.Controls.Maps.Tests`, plus the signature fixture test above.

## Phase 2: Blazor `MapView`

Start from `BridgeMap.razor` + `bridgemap.js`. Mostly a lift: the JS already does all the drawing.

- Parameters, keeping `BridgeMap`'s: `Latitude`, `Longitude`, `Zoom`, `Flavor` (light/dark/white/grayscale/black),
  `Language`, `Navigation`. New ones:
  - `Source`.
  - `Overlay`.
  - `FollowTheme`: picks light or dark from `ShinyThemeHost`; on by default.
  - `CooperativeGestures`: see the checklist.
  - `ShowBorder`.
  - `Class`/`Style`.
- Events: `OnReady`, `OnClick`, `OnDrawn`, `OnPinClicked`, `OnPinMoved`, `OnMoved(MapCamera)`, `OnFailed`.
- Methods: `AddPinAsync`, `RemovePinAsync`, `AddShapeAsync`, `AddCircleAsync`, `RemoveShapeAsync`, `ShowRouteAsync`,
  `SetDrawModeAsync`, `FlyToAsync`, `FitBoundsAsync`, `FitAllAsync`, `ClearAsync`, `SnapshotAsync`.
- Declarative overlays: `<MapPins Items="…" />` and `<MapShapes Items="…" />` child components bound to collections,
  next to the imperative calls, so MVVM-style pages don't have to diff by hand.
- **Sources in the browser.**
  - `UrlTileSource` goes to MapLibre as is.
  - A hosted `.pmtiles` uses the `pmtiles` JS protocol (`pmtiles://…`).
  - Installed packs on WASM: a `maplibregl.addProtocol("shinypack", …)` handler reads OPFS files through `pmtiles`.
  - Blazor Server and Hybrid serve packs from the server or device through a small endpoint, or through the bridge.
- `MapPackManager` service (`services.AddShinyMaps(o => { o.Catalog = …; o.CatalogPublicKey = …; })`): catalog,
  install, cancel, remove and progress, on top of the Shared engine. On WASM the downloader writes to OPFS through a
  JS stream.
- Bundle MapLibre, `pmtiles` and the Protomaps style, glyphs and sprites under `wwwroot`, and keep
  `THIRD-PARTY-NOTICES.md` (MapLibre BSD-3, Protomaps basemaps BSD-3, fonts OFL, OSM data ODbL attribution).
  Glyphs and sprites are also published as an asset pack so they can be installed offline rather than bundled. Bundling
  all font ranges is several MB, so decide this with measurements from Phase 0.
- Theme: map flavor follows the theme pack and the overlay colours default to the theme's primary/error tokens.

## Phase 3: MAUI `MapView`

- A `ContentView` hosting a `HybridWebView` that loads a small `map.html` + the same `bridgemap.js`. The JS is shared
  by linking the files from the Blazor project, so there is one renderer and the two hosts draw identically.
- `WebResourceRequested` answers `https://…/_map/tiles/{z}/{x}/{y}`, `/_map/glyphs/…` and `/_map/sprites/…` from
  `IMapTileSource`, passing the stored compression through as `Content-Encoding` the way `MapsBridge.TileAsync` does.
  Commands (add pin, fly to, …) and events go over the HybridWebView JS bridge as source-generated JSON.
- Bindable properties mirror the Blazor parameters. `Pins` and `Shapes` are bindable collections (an
  `INotifyCollectionChanged` diff is sent to JS), with `PinTappedCommand`, `MapTappedCommand` and `DrawnCommand`
  alongside the events.
- `MapPackManager` registered by `builder.UseShinyMaps(o => …)`. The store is under `FileSystem.AppDataDirectory/maps`
  and excluded from iCloud backup (the existing `MapStorage.ExcludeFromBackup`). Downloads keep using the engine's
  resumable downloader. Background transfers are out of scope.
- Location dot: `ShowUserLocation` takes positions the app pushes in (`SetUserLocationAsync`). The control doesn't ask
  for location permission itself; that is up to the app (Shiny.Locations or Essentials).
- Platforms: iOS, Android, Mac Catalyst, Windows, plus macOS (AppKit) and Linux (GTK4) if spike 1 passes. Any head
  that fails is listed as unsupported in the docs, not silently blank.

## Phase 4: move the bridge onto it (appdevicebridge repo)

- `Shiny.AppDeviceBridge.Maps` references `Shiny.Controls.Maps.Shared`. `MapsService` keeps its public surface and
  bridge routes, but delegates to `PmTilesArchive`, `MapPackStore`, `MapPackDownloader` and `MapTileCache`. Delete the
  moved code there.
- `Shiny.AppDeviceBridge.Maps.Blazor`'s `BridgeMap` becomes a thin wrapper:
  `<MapView Source="@bridgeSource" … />`, with a `BridgeTileSource` pointing at `/_bridge/maps/…`. Its public
  parameters and methods stay, forwarding to `MapView`, so existing web apps don't change. Traffic and incident
  toggles stay in `BridgeMap` until Phase 5.
- The bridge keeps directions, geocoding, traffic and on-device Valhalla.
- Existing tests in `tests/Shiny.AppDeviceBridge.Tests/Maps` must pass unchanged. `BridgeMapScriptTests` moves to the
  controls repo with the script.
- Release order: ship Controls first, then bump `ShinyControlsVersion` in appdevicebridge's `Directory.Packages.props`.

## Phase 5: later

- **Directions add-on** (`Shiny.Controls.Maps.Directions`): `IRouteProvider`, `ValhallaRouteProvider`, the Azure and
  Google providers, `IGeocoder` and the `Directions*` contracts. On-device Valhalla stays a separate native add-on
  (Android and iOS). The bridge would then consume these instead of owning them.
- **Traffic layers:** `ITrafficProvider` sources drawn by `MapView`. The keys are proxied through .NET on MAUI and on
  Blazor Server.
- Clustering for large pin sets, heatmaps, GeoJSON source binding, offline search over the installed regions.

## Repo work for each new package (from CLAUDE.md)

- Add to `Shiny.Controls.slnx` and `Build.slnf`. Add README badges and a mention in the summary paragraph. Add to the
  `Package` and `Target Package` dropdowns in both issue templates. Update the Repo layout bullet in `CLAUDE.md`.
- `docs/controls/maps.md`, `SKILLS/shiny-controls/maps.md` (+ reference in `SKILL.md`), and an index row in
  `README.md`.
- Docs site: `src/content/docs/controls/maps/` (+ `try-blazor.mdx` on a new `Catalog.cs` route), the homepage
  "UI Controls" card under **Display & Media**, a sidebar node, and release notes.
- Sample pages on both hosts: an online map, offline regions (catalog, download progress, remove), overlays and
  drawing. For the sample catalog, reuse `samples/Sample.ReleaseServer/maps` from appdevicebridge or a small region
  built with `shiny-map-packs`.
- `TODO: capture screenshots for maps`.

## Jon Dick checklist, specific to a map

1. **Scrolling.** The map pans with the wheel and one finger, which fights a scrolling page. `MapView` fills its parent
   by default (`height:100%` + `min-height:0` on Blazor, a `*` row on MAUI). When it is placed inline in a scrolling
   page, `CooperativeGestures` (MapLibre's option: Ctrl/⌘ + wheel to zoom, two fingers to pan) is on, so the page
   keeps scrolling. The sample page that shows the map in a scrolling layout uses it, and the full-screen page uses
   `.demo-fill`. Never put a MAUI `ScrollView` around it.
2. **Borders.** The control draws no border by default (`ShowBorder="false"`); when on, it uses the theme's outline
   token and radius and clips the canvas to it, so a rounded card around a map shows no gap of background. The
   attribution and navigation controls sit inside the clip.

## Open questions

- Package names: `Maps` (plural, matching the bridge) or `Map`?
- Should Blazor WASM offline packs (OPFS) be in the first release, or follow it? Online and hosted `.pmtiles` work
  without them.
- Should the directions add-on (Phase 5) move from the bridge in the same release as Phase 4, or stay bridge-only for
  now?
- Glyphs and sprites: bundle a Latin subset and offer the rest as an asset pack, or always use an asset pack?

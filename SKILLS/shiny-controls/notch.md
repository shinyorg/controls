# NotchView

A Dynamic Island / camera-notch style surface that holds **any** content and morphs its width, height and corner radius to fit it. Both hosts, **core** packages (`Shiny.Maui.Controls`, `Shiny.Blazor.Controls`). The over-every-app notch window lives in `Shiny.Maui.Controls.Desktop` and works on macOS (AppKit), Windows and Linux (GTK4).

**Rules for generated code**

- There are **no** compact/expanded states, `IsExpanded`, `CompactContent` or `ExpandedContent`. To "expand", swap `Content` (MAUI) or what `ChildContent` renders (Blazor) for bigger content. To collapse, swap back or set `Content = null` (that is the `MinNotchWidth`×`MinNotchHeight` size).
- Giving wrapping content a fixed `WidthRequest` (e.g. a message stack at 280) is fine and is the usual way to make text wrap inside the notch: the notch measures it at that width.
- Content is pinned to the top of the surface while it morphs, so a persistent header or tab strip at the top of each content view stays put across swaps. Keep that chrome at the top; don't vertically centre content expecting it to stay centred mid-morph.
- Content that changes its own size needs no call; the notch follows it. On MAUI, `Refresh()` only covers changes that don't invalidate measure.
- The default surface is **black on every theme**, so give the content light text (`TextColor="White"`). Don't bind it to a theme surface token unless asked.
- Place it beside the page's scroller (same `Grid` cell) to float it over the page. Never put it inside a `ScrollView` of its own; it never scrolls.
- On Blazor, set `ContentKey` when the content is a different "state" so the new content fades in. A `@switch` on a state string with `ContentKey="@state"` is the idiomatic pattern.
- MAUI tap: `Tapped` event or `Command`/`CommandParameter`. Blazor: `OnClick`, and inner buttons need `@onclick:stopPropagation` if they should not count as a notch click.
- `Shape="Notch"` squares the top corners (flush with the top edge); `Island` rounds every corner. Default is `Island` on MAUI, `Notch` on Blazor.
- **Blazor overlays the top of the screen by default.** It opens in the browser top layer (manual popover), flush with the viewport's top edge, wherever the component is placed — so put it once in a page or layout, don't wrap it in a positioned container, and don't add your own `position: fixed`/`z-index`. Use `Inline="true"` only for a notch shown inside the page flow (a card, a device mock-up).

## MAUI

```xml
<Grid>
    <ScrollView>
        <VerticalStackLayout Padding="16,120,16,16"><!-- page --></VerticalStackLayout>
    </ScrollView>

    <shiny:NotchView x:Name="Notch"
                     Margin="0,12,0,0"
                     MaxNotchWidth="420"
                     Command="{Binding ExpandCommand}">
        <HorizontalStackLayout Spacing="8">
            <Ellipse Fill="Red" WidthRequest="10" HeightRequest="10" VerticalOptions="Center" />
            <Label Text="{Binding Elapsed}" TextColor="White" FontAttributes="Bold" />
        </HorizontalStackLayout>
    </shiny:NotchView>
</Grid>
```

```csharp
Notch.Content = new NowPlayingView();   // grows to fit, new content fades in
Notch.Content = null;                   // shrinks to MinNotchWidth x MinNotchHeight
Notch.NotchSizeChanged += (_, e) => Debug.WriteLine($"{e.OldSize} -> {e.NewSize}");
```

Properties: `Content`, `Shape` (Island/Notch), `SurfaceColor` (Black), `Stroke`, `StrokeThickness`, `ContentPadding` (14,8), `MinNotchWidth` (120), `MinNotchHeight` (36), `MaxNotchWidth`/`MaxNotchHeight` (∞, and the parent's width less the notch's own `Margin` also caps it), `CornerRadius` (-1 = auto pill capped at 28), `MorphDuration` (420ms), `MorphEasing` (null = soft spring), `HasShadow` (true), `Command`, `CommandParameter`, read-only `NotchSize`. Events: `Tapped`, `NotchSizeChanged` (when a morph starts), `MorphCompleted`.

## Blazor

```razor
<NotchView ContentKey="@state" MaxNotchWidth="420" OnClick="Toggle"
           OnNotchSizeChanged="s => size = s">
    @switch (state)
    {
        case "recording":
            <span style="font-weight:700">● 0:42</span>
            break;
        case "playing":
            <NowPlaying />
            break;
    }
</NotchView>
```

Parameters: `ChildContent`, `ContentKey`, `Inline` (false = top of the screen), `Shape` (Notch), `SurfaceColor` (string?, null = black via `--shiny-notch-surface`), `Stroke`, `StrokeThickness`, `ContentPadding` ("8px 14px"), `MinNotchWidth`, `MinNotchHeight`, `MaxNotchWidth?`, `MaxNotchHeight?`, `CornerRadius`, `MorphDuration` (int ms), `HasShadow`, `OnClick`, `OnNotchSizeChanged` (`EventCallback<NotchSize>`), `CssClass`, plus splatted attributes (a `style` is merged, not swapped). Read-only `Size`. Honours `prefers-reduced-motion`.

## Desktop notch window (Desktop add-on)

`INotchWindowService` puts a `NotchView` in a borderless window at the top-centre of the screen, above all apps, on **macOS (AppKit), Windows and Linux (GTK4)**. On a MacBook it lives in the camera notch; everywhere else (Macs without one, every Windows/Linux screen) it is a floating island at the top of the screen. It only exists on `net11.0-macos`, Windows and the plain `net11.0` (Linux GTK4) build, so **always wrap code that uses it in `#if !ANDROID && !IOS && !MACCATALYST`**. Don't call it from shared code without the guard, and don't invent an `IsSupported` check; there isn't one. `UseShinyDesktop()` registers the service wherever it exists and needs no guard. Only `cfg.ConfigureNotch(...)` does. **Never emit `UseDesktopNotch()`**: it was removed.

```csharp
#if !ANDROID && !IOS && !MACCATALYST
builder
    .UseShinyControls()
    .UseShinyDesktop(cfg => cfg.ConfigureNotch(o =>
    {
        o.MaxWidth = 520;                 // points
        o.UseHardwareNotch = true;        // false = floating island under the menu bar
        o.Configure = notch => notch.ContentPadding = new Thickness(18, notch.ContentPadding.Top, 18, 16);
        o.WindowTitle = "Notch";          // window title (screen readers, window switchers); English default
        o.UnnamedDisplayText = "Display {0}"; // NotchDisplay.Name for a display the OS has no name for
    }));

// inject INotchWindowService
await notchWindow.ShowAsync(new Label { Text = "Recording 0:42", TextColor = Colors.White });
await notchWindow.SetContentAsync(new NowPlayingView());  // grows out of the notch
await notchWindow.SetContentAsync(null);                  // back into the notch
notchWindow.Hide();
notchWindow.Tapped += (_, _) => { /* ... */ };
bool notched = notchWindow.HasHardwareNotch;    // only ever true on macOS
Size cutout = notchWindow.HardwareNotchSize;   // Size.Zero without a notch (always on Windows/Linux)

// per-content styling (runs after options.Configure; each content gets a fresh NotchView)
await notchWindow.SetContentAsync(new PeekView(cutout.Width), n =>
{
    n.ContentPadding = new Thickness(10, 0);   // beside the camera, not below it
    n.MinNotchHeight = cutout.Height;
});

// hover-to-expand: no accessibility permission needed on any platform
notchWindow.PointerEntered += (_, _) => Expand();
notchWindow.PointerExited += (_, _) => Collapse();   // also bool notchWindow.IsPointerOver
#endif
```

**Several displays:** `INotchWindowService` is the primary display's notch. For a notch on other displays (or several at once) inject `INotchWindowFactory` (also registered by `UseShinyDesktop()`): `GetDisplays()` returns `NotchDisplay(Id, Name, IsPrimary, HardwareNotchSize)` records, primary first, and `Create(displayId)` returns a new `INotchWindowService` on that display (null = primary; an unplugged id falls back to the primary). The caller owns it, since `INotchWindowService : IDisposable`, and disposes it when the display goes. Save `NotchDisplay.Id` to remember a choice, because it survives relaunches. Each notch reads its own display's camera cut-out, so a notched MacBook display and a plain monitor side by side each get the right shape. `INotchWindowService.DisplayId` says which display a notch is on, and `Window` is its MAUI window (null before the first show), which tells its file-drop events from other windows'.

**A panel under something else** (an icon beside the notch, say): make a second window with `factory.Create(notch.DisplayId)` and set `Anchor` (a `Point?`: its top left corner, in points from the display's own top left corner) before `ShowAsync`. It ignores the camera cut-out and `HorizontalPosition`, is kept on the display and can't be dragged; null puts it back in the notch's place. It unrolls from its top edge as it shows; hide it with `await panel.HideAsync()` to roll it back up (`Hide()` is immediate). `AnimatesResize = false` makes content resizing itself instant instead of a morph. Work the anchor out from `notch.Frame` (where that window is, in the same points) and `DisplaySize`.

```csharp
#if !ANDROID && !IOS && !MACCATALYST
// INotchWindowFactory, injected (UseShinyDesktop registers it next to INotchWindowService)
foreach (var display in factory.GetDisplays())   // the primary first
{
    // display.Id survives relaunches: save it to remember the user's choice
    var notch = factory.Create(display.Id);        // you own it: Dispose() closes its window
    await notch.ShowAsync(new Label { Text = display.Name, TextColor = Colors.White });
}
#endif
```

`NotchWindowOptions`: `UseHardwareNotch` (true, macOS only), `TopMargin` (8, floating island only — below the menu bar / a top taskbar / a top panel; `0` + `Shape = Notch` hangs it from the top edge), `CoverMenuBar` (false, macOS only — measure `TopMargin` from the screen's top edge, over the menu bar, instead of below it), `MaxWidth` (640), `MaxHeight` (480), `MorphDuration` (300ms), `JoinAllSpaces` (true; macOS Spaces, Linux X11 workspaces, ignored on Windows), `Configure` (`Action<NotchView>`, runs after the service's own geometry so it wins). With a hardware notch the service sets `Shape = Notch`, sizes the empty notch to the cut-out, and pads the top by the cut-out's height so content sits below the camera. The window never takes keyboard focus, so content should be for glancing and clicking, not text entry. Every `SetContentAsync` on a showing window animates as an open/close: the new content fades in over the morph, and on macOS the old content is frozen into an image that collapses (or grows) with the window and fades out — so expand/collapse is just swapping content; no extra animation code is needed.

Platform differences to respect when generating code: on **Windows** the window is clipped to the outline with a window region (WinUI can't be transparent), so edges are aliased and a `Stroke` is clipped away — don't rely on a stroke there. Under **Linux Wayland** the compositor places the window and it isn't kept on top; X11 behaves like Windows/macOS. A page section that uses it goes behind `#if !ANDROID && !IOS && !MACCATALYST` (not `#if MACOS`, which would hide it on Windows and Linux).

## Automation ids (MAUI)

Set `AutomationId` on the notch and its surface is named after it, for UI tests:

| Part | Id |
|---|---|
| Surface (the morphing card, tap target) | `<id>_Surface` |

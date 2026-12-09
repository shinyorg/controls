# Border Animations

[← All Shiny Controls](../../README.md)

Animated card outlines in the style of Magic UI's [border beam](https://magicui.design/docs/components/border-beam) and [shine border](https://magicui.design/docs/components/shine-border). Both hosts have them, in the **core** packages:

- **`BorderBeam`** sends a beam of light around the border, without end. The head of the beam is `ColorFrom`, it shades into `ColorTo`, and the tail fades out. It can also take multi-colour palettes, an inner glow, an outer halo, a breathing pulse and press/focus feedback (see [below](#palettes-glow-pulse-and-feedback)).
- **`ShineBorder`** moves a soft glow in several colours across the border and back.

Each one is a rounded card that wraps your content. The effect is drawn **over** the content, so the content can never hide it. Taps and clicks go straight through it. Under the effect is a static **track**, which is the theme's outline-variant colour unless you set `TrackColor`. Set it to `Transparent` to show only the animation.

## MAUI

```xml
<shiny:BorderBeam CornerRadius="16" BorderWidth="2" Padding="20" Background="White">
    <Label Text="Upgrade to Pro" />
</shiny:BorderBeam>

<shiny:ShineBorder ShineColors="#A07CFE,#FE8FB5,#FFBE7B" BorderWidth="2" Padding="20">
    <Label Text="Sign in" />
</shiny:ShineBorder>

<!-- two beams: a beam with no content is a plain overlay -->
<Grid>
    <shiny:BorderBeam CornerRadius="16" Padding="20">
        <Label Text="Both ways round" />
    </shiny:BorderBeam>
    <shiny:BorderBeam CornerRadius="16" Reverse="True" InitialOffset="50"
                      ColorFrom="#40C4FF" ColorTo="#22C55E"
                      TrackColor="Transparent" InputTransparent="True" />
</Grid>
```

- **Clipping:** the control clips itself, its `Background` and its content to `CornerRadius`.
- **Content inset:** the content sits inside `Padding` plus `BorderWidth`.
- **Drawing:** the effect is drawn on a `GraphicsView`, so it looks the same on iOS, Android, Mac Catalyst, macOS (AppKit), Windows and Linux (GTK4).
- **Timing:** it runs on the window's shared frame ticker, the same one that Marquee and Motion Icons use.
- **When it stops:** it stops while unloaded, while `IsRunning` is false, and while the OS has reduced motion turned on (unless `RespectReducedMotion="False"`).
- **`ShineColors` in XAML:** a comma-separated list. One colour works too, and so does `rgb(...)`.

## Blazor

```razor
<BorderBeam CornerRadius="16" BorderWidth="2" Style="padding:20px; background:white">
    Upgrade to Pro
</BorderBeam>

<ShineBorder ShineColors="@(["#A07CFE", "#FE8FB5", "#FFBE7B"])" Style="padding:20px">
    Sign in
</ShineBorder>

<!-- a second beam over the card: Overlay renders only the ring, over the nearest positioned ancestor -->
<BorderBeam CornerRadius="16" Style="padding:20px">
    Both ways round
    <BorderBeam Overlay="true" CornerRadius="16" Reverse="true" InitialOffset="50"
                ColorFrom="#40c4ff" ColorTo="#22c55e" TrackColor="transparent" />
</BorderBeam>
```

- **No script:** the effect is pure CSS. It is a ring laid over the content and masked down to the border.
- **Padding:** the card's padding defaults to `BorderWidth`. Set padding, background, size and shadow through `Style` or `Class`.
- **Colours:** every colour can be any CSS colour, including `var(--shiny-color-primary)`.
- **Reduced motion:** the animation pauses under `prefers-reduced-motion: reduce` unless `RespectReducedMotion="false"`.
- **Browser support:** the beam uses CSS `offset-path: rect()`, which needs Chrome 116, Safari 17.2, Firefox 122 or later. Older browsers show the track without the beam.

## Palettes, glow, pulse and feedback

`BorderBeam` can do more than Magic UI's two-colour beam. Everything here is off or neutral by default, so an existing beam looks the same.

```xml
<!-- MAUI: an "AI is thinking" prompt field -->
<shiny:BorderBeam Palette="Spectrum" LengthRatio="0.45" Duration="0:0:3"
                  InnerGlowSize="18" InnerGlowOpacity="0.45"
                  OuterGlowSize="16" OuterGlowOpacity="0.35"
                  PulseAmount="0.4" IsActive="{Binding IsBusy}"
                  CornerRadius="20" Padding="14,6" Margin="12">
    <Entry Placeholder="Ask anything..." />
</shiny:BorderBeam>
```

```razor
@* Blazor *@
<BorderBeam Palette="BorderBeamPalette.Spectrum" LengthRatio="0.45" Duration="TimeSpan.FromSeconds(3)"
            InnerGlowSize="18" OuterGlowSize="16" PulseAmount="0.4" IsActive="busy"
            CornerRadius="20" Style="padding:10px 14px">
    <input placeholder="Ask anything..." />
</BorderBeam>
```

- **Colours:** `Colors` takes any number of colours, head first. They spread over the front half of the beam, and then the last one fades out to the tail. `Palette` picks a preset: `Theme` (the theme's primary into tertiary, following light/dark), `Spectrum`, `Ocean`, `Sunset`, `Aurora`, `Ember` or `Neon`. `Colors` wins over `Palette`, which wins over `ColorFrom`/`ColorTo`.
- **Length:** `LengthRatio` (0 to 1) makes the beam a share of the lap instead of a fixed `Size`, so it grows with the card. On Blazor this beam is a rotating conic gradient, so its share is measured by angle around the card's centre.
- **Inner glow:** `InnerGlowSize` and `InnerGlowOpacity` make a soft light that reaches in from the border, over the content, following the beam. MAUI draws faint strokes in layers. Blazor uses a blurred copy of the ring.
- **Outer glow:** `OuterGlowSize` and `OuterGlowOpacity` make a halo around the outside of the card in the beam's head colour. Leave room around the control for it. On MAUI it is the control's `Shadow`. It is built once and from then on only changed (off is opacity 0), so it takes over any shadow you set. On Blazor it is a `box-shadow`. Not every head draws `Shadow` (the macOS AppKit head did not show it in testing).
- **Pulse:** `PulseAmount` (0 to 1) makes the beam, the glow and the halo breathe. At the bottom of each breath they are that much dimmer. `PulseDuration` sets the length of one breath (4s).
- **`IsActive`:** set it to false to hide the beam and glow and leave only the track. Bind it to a busy or "thinking" state. `IsRunning="False"` is different: it freezes the beam where it is.
- **Press feedback** (`PressFeedback`, on by default): while a `Button` or `ImageButton` inside is held down (on Blazor, while the card is `:active`), the glow brightens and the pulse holds at full. You only see this when a glow is on.
- **Focus feedback** (`FocusFeedback`, on by default): while anything inside has focus (on Blazor, `:focus-within`), the border is drawn at least `FocusBorderWidth` (2) thick and the glow brightens. The content does not move.

## Shared properties

| Property | Default | Notes |
|---|---|---|
| `CornerRadius` | 12 | Radius of the outer corners |
| `BorderWidth` | 1 | Thickness of the track and the effect |
| `TrackColor` | theme outline-variant | The static border under the effect. `Transparent` hides it |
| `IsRunning` | true | False holds the effect where it is |
| `RespectReducedMotion` | true | Holds still when the OS or browser asks for reduced motion |
| `Overlay` (Blazor) | false | Renders only the ring, absolutely positioned. On MAUI, leave out the content and lay it over a sibling instead |

### BorderBeam

| Property | Default | Notes |
|---|---|---|
| `Size` | 50 | Length of the beam along the border |
| `Duration` | 6s | Time for one lap |
| `Delay` | 0 | A head start into the lap, as in Magic UI. The beam does not wait; it starts this far along |
| `ColorFrom` | `#FFAA40` | Colour at the head of the beam |
| `ColorTo` | `#9C40FF` | Colour the beam shades into before the tail fades out |
| `Reverse` | false | Travels anticlockwise |
| `InitialOffset` | 0 | Where the lap starts, as a percentage of the way round from the top-left |
| `LengthRatio` | 0 | The beam's share of the lap (0 to 1). 0 uses `Size` |
| `Colors` | none | Any number of colours, head first. Wins over `Palette` and `ColorFrom`/`ColorTo`. MAUI: comma list in XAML. Blazor: `IReadOnlyList<string>` |
| `Palette` | `Default` | `Default` (from/to), `Theme`, `Spectrum`, `Ocean`, `Sunset`, `Aurora`, `Ember`, `Neon` |
| `IsActive` | true | False hides the beam and glow, leaving the track |
| `InnerGlowSize` / `InnerGlowOpacity` | 0 / 0.5 | Glow reaching in from the border along the beam. 0 size is off |
| `OuterGlowSize` / `OuterGlowOpacity` | 0 / 0.35 | Halo outside the card in the head colour (MAUI `Shadow`, Blazor `box-shadow`) |
| `PulseAmount` / `PulseDuration` | 0 / 4s | How much dimmer the beam gets at the bottom of each breath, and how long a breath takes |
| `PressFeedback` | true | A pressed button inside brightens the glow and holds the pulse |
| `FocusFeedback` / `FocusBorderWidth` | true / 2 | Focus inside thickens the drawn border and brightens the glow |

### ShineBorder

| Property | Default | Notes |
|---|---|---|
| `ShineColors` | `#A07CFE, #FE8FB5, #FFBE7B` | The colours the glow passes through. MAUI: `IReadOnlyList<Color>`, a comma list in XAML. Blazor: `IReadOnlyList<string>` |
| `Duration` | 14s | Time for the glow to move across the border and back |


# Theming in MAUI

A Shiny Controls theme on MAUI is **one C# class**. It names a seed colour and a scheme variant, states
whatever personality it wants (corners, type, depth, density, motion, materials), and the light and
dark `ResourceDictionary`s are built from that **at runtime** — the colour scheme is solved by a real
Material 3 HCT engine when the theme is first used. There is no generator, no JSON and no XAML.

Controls consume the result exactly as before: `SetDynamicResource(…, ShinyThemeKeys.X)`. The key
names are the contract shared with Blazor (`docs/theming/tokens.md`); nothing else is shared.

- [Using a theme](#using-a-theme)
- [Writing a theme](#writing-a-theme)
- [Runtime, seed and dynamic themes](#runtime-seed-and-dynamic-themes)
- [Contrast and accessibility](#contrast-and-accessibility)
- [Materials and glass](#materials-and-glass)
- [Motion](#motion)
- [Component tokens](#component-tokens)
- [Migrating from v1](#migrating-from-v1)

## Using a theme

Basic is applied automatically by `UseShinyControls()`. A pack installs and selects the same way it
always has:

```csharp
// dotnet add package Shiny.Maui.Controls.Themes.Glass
builder.UseShinyControls(cfg => cfg.UseGlassTheme());
// .UseBasicTheme() / .UseOceanTheme() / .UseMaterialTheme() / .UseTerminalTheme() / .UseAuroraTheme()
```

Switch live — light/dark and the OS accessibility settings follow automatically:

```csharp
ShinyThemeManager.SetTheme(new OceanTheme());
Application.Current.UserAppTheme = AppTheme.Dark;
```

| Pack | Character |
|---|---|
| **Basic** (core) | Neutral, saturated brand blue, M3 corners, standard shadows |
| **Material** | Complete Material 3: baseline `#6750A4` TonalSpot scheme (or any seed), Roboto, M3 corner scale, tonal elevation, M3 Expressive motion |
| **Glass** | Apple-style glass on every surface role, capsule buttons and chips, concentric corners, glass springs, no drop shadows except under floating sheets |
| **Ocean** | Teal, pillowy (corner scale 1.75), airy (density 1.2), faint soft shadows |
| **Terminal** | Phosphor green, square, dense, the platform's monospace face, no shadows |
| **Aurora** | Violet/cyan, rounded, bold throughout, glows instead of shadows |

## Writing a theme

Subclass `ShinyTheme`, pass a name and a seed, and override `Configure`. Everything has a default (the
defaults *are* Basic), so state only what differs:

```csharp
public sealed class TeamTheme : ShinyTheme
{
    public TeamTheme() : base("Team", Color.FromArgb("#5B21B6"), SchemeVariant.Vibrant) { }

    protected override void Configure(ShinyThemeBuilder t)
    {
        t.Scheme.Tertiary = Color.FromArgb("#0EA5E9");   // pin a palette to a brand colour
        t.Scheme.Override("SurfaceContainer", light: Color.FromArgb("#F4F2FA"), dark: null);

        t.Shape.Scale = 1.25;                              // every corner, except CornerFull
        t.Shape.Corners["CornerFull"] = 12;                 // square off pills too

        t.Type.FontFamily = "Inter";                       // an alias registered with ConfigureFonts
        t.Type.WeightOffset = 100;                          // 600+ renders Bold on MAUI
        t.Type.Scale = 1.05;

        t.Elevation.Style = ElevationStyle.Shadow;          // Shadow, Flat, Outline, Glow
        t.Elevation.Intensity = 0.6;                        // how dark
        t.Elevation.Softness = 2;                           // how large and diffuse
        t.Elevation.Tint = ElevationTint.Primary;

        t.Density.Scale = 0.9;                              // spacing and control heights (never the touch target)
        t.Border.Thin = 1.5;
        t.State.Pressed = 0.14;

        t.Motion.Scheme = MotionScheme.Expressive;

        t.Material.Bar = MaterialSpec.Glass(GlassStyle.Regular) with { Interactive = true };
        t.Material.Card = MaterialSpec.Tonal("SurfaceContainerLow");

        t.Component.ButtonShape = "CornerFull";             // capsule buttons, cards untouched
    }
}
```

What the builder covers:

| Section | Knobs |
|---|---|
| `Scheme` | `Seed`, `Variant`, `Contrast` (-1…1), `PinContrast`, `PreservePrimaryChroma`, pinned `Secondary` / `Tertiary` / `Neutral` / `NeutralVariant` / `Error` and the status seeds `Success` / `Info` / `Warning` / `Caution` / `Critical`, `Override(role, light, dark)` |
| `Shape` | `Scale`, `Corners[name]` (the M3 ramp plus Expressive's `LargeIncreased`, `ExtraLargeIncreased`, `ExtraExtraLarge`) |
| `Type` | `FontFamily`, `DisplayFamily`, `MonoFamily`, `Scale`, `WeightOffset`, `TrackingOffset`, `LineHeightScale` |
| `Elevation` | `Style`, `Intensity`, `Softness`, `Tint` |
| `Density` | `Scale`, `ControlHeight`, `ControlHeightSmall`, `RowHeight` |
| `Border` / `State` | the stroke ramp; hover / focus / pressed / dragged opacities |
| `Motion` | `Scheme` (Standard / Expressive), `GlassPress`, `GlassMorph` springs |
| `Material` | a `MaterialSpec` per role: `Bar`, `Sheet`, `Popover`, `Card`, `Control`, `Scrim` |
| `Component` | `ButtonShape`, `ChipShape` (corner names) |

A font family is a MAUI font **alias** the app registered with `ConfigureFonts`; an unregistered alias
falls back to the system font and the rest of the theme still applies. Terminal uses the platform's
own monospace face (Menlo, Consolas, `monospace`) so it needs nothing registered.

A pinned palette takes its seed's hue **and** chroma, the way Material Theme Builder treats an
overridden key colour. `PreservePrimaryChroma` keeps the primary seed's chroma too — Basic, Ocean,
Terminal and Aurora use it so their brand colours are not muted to TonalSpot's chroma 36.

## Runtime, seed and dynamic themes

```csharp
// From one colour, picked at runtime
ShinyThemeManager.SetTheme(ShinyTheme.FromSeed(Colors.Teal, SchemeVariant.Expressive, contrast: 0.5));

// With personality on top
ShinyThemeManager.SetTheme(ShinyTheme.FromSeed(brand, configure: t => t.Shape.Scale = 1.5));

// Full M3 from your seed
cfg.UseMaterialTheme(Color.FromArgb("#B33B15"), SchemeVariant.Fidelity);

// Dynamic colour
ShinyThemeManager.SetTheme(ShinyTheme.FromSystemAccent(fallback: brand));
```

Variants: `TonalSpot` (M3 default), `Neutral`, `Vibrant`, `Expressive`, `Fidelity`, `Content`,
`Monochrome`, `Rainbow`, `FruitSalad` — the M3 palette rules, including the Vibrant and Expressive
hue-rotation tables.

`FromSystemAccent` per platform:

| Platform | Source |
|---|---|
| Android 12+ | Material You: the five system palettes (`system_accent1/2/3`, `system_neutral1/2`) at tone 500 pin the scheme's five palettes |
| Windows | `UISettings.GetColorValue(UIColorType.Accent)` seeds the scheme |
| macOS (AppKit, with `UseShinyDesktop()`) | `NSColor.controlAccentColor` |
| iOS, Mac Catalyst | **No user accent exists** — iOS's tint is the app's own, not a system preference — so `fallback` (or the Basic blue) is used |
| Linux (GTK) | No accent API is read; `fallback` is used |

The theme does not follow a later accent change by itself: build a new one and `SetTheme` it when your
app learns the accent moved.

The engine is public if you want colours directly: `Hct`, `TonalPalette`, `DynamicScheme`
(`new DynamicScheme(seed, variant, isDark, contrast)["PrimaryContainer"]`) and `Contrast`.

## Contrast and accessibility

Each scheme is resolved at a **contrast level** from -1 (reduced) through 0 (standard), 0.5 (medium) to
1 (high). Every role carries the M3 contrast curve it must meet against its background; a role keeps
its preferred tone while that tone clears the curve and moves only as far as it has to when it does
not — so level 0 lands on the familiar M3 tones.

`ShinyThemeManager` tracks the OS settings and re-applies the theme live where the platform notifies:

| Setting | iOS | Android | Windows | macOS (Desktop add-on) | GTK |
|---|---|---|---|---|---|
| Increase contrast → contrast ≥ 0.5 | Increase Contrast | Android 14+ contrast level (passed through as-is) | Contrast themes (→ 1.0) | Increase contrast | — |
| Reduce transparency → glass becomes its `reduced` solid | Reduce Transparency | — (no such setting) | Transparency effects off | Reduce transparency | — |
| Reduce motion → springs collapse to effects-fast, durations to 50 ms | Reduce Motion | Remove animations (animator scale 0) | Animation effects off | Reduce motion | — |

```csharp
t.Scheme.PinContrast = true;                     // a theme tuned by hand for one level
ShinyThemeManager.ContrastOverride = 1;          // the app pins it for every theme
ShinyThemeManager.SetEnvironmentOverride(new(ReduceTransparency: true));   // preview / test
ShinyThemeManager.SetEnvironmentSource(mySource);                           // a host the core cannot read
```

Under increase contrast every glass recipe also gets a rim of at least 0.6 and a wash of at least 85%
opacity.

## Materials and glass

A theme says what each **surface role** is made of: `Bar`, `Sheet`, `Popover`, `Card`, `Control`,
`Scrim`. Each is a `MaterialRecipe` published under `ShinyThemeKeys.Material.{Role}` (plus a
`…Brush` of its solid fill): `Kind` (`Solid`, `Tonal`, `Glass`), `Style` (`Regular`, `Clear`,
`Tinted`), background/tint, blur, saturation, specular, rim, refraction, shadow level, the `Reduced`
solid, and `Interactive`.

Give any `Border` or layout a role and it follows the theme — glass under Glass, tonal under
Material, solid elsewhere — re-rendering on every swap:

```xml
<Border shiny:ShinyMaterial.Role="Sheet" StrokeShape="RoundRectangle 28">…</Border>
```

```csharp
ShinyMaterial.SetRole(card, MaterialRole.Card);
ShinyMaterial.SetRecipe(hero, new MaterialRecipe { Kind = MaterialKind.Glass, Background = …, Reduced = … });
```

While a role is set the material owns the view's `Background` (and its `Shadow`, unless
`ShinyMaterial.ManageShadow="False"`). On a `Border`, glass also draws a gradient rim on `Stroke`; set
`ShinyMaterial.StrokeToken` to the Brush token the stroke should return to afterwards.

### Glass per platform

| Platform | Glass | Below the floor / limits |
|---|---|---|
| iOS 26+ | System glass: `UIGlassEffect` (regular / clear / tinted, `isInteractive` press response); UIKit draws wash, edge light and press | — |
| iOS 15–25 | `UIBlurEffect` system material (`systemMaterial`, `systemUltraThinMaterial`, `systemThinMaterial`) with the theme's wash, plus the shared rim | No refraction or specular |
| Android 13+ | Shiny-drawn: a live blurred capture of the backdrop (`RenderEffect`) chained into an AGSL `RuntimeShader` for saturation, a specular edge and edge lensing; the wash on top; the shared rim | Costs one quarter-resolution draw of the parent per frame |
| Android 12 | Blurred backdrop + wash + rim, no shader optics | |
| Android < 12 | Translucent fill (wash pushed to ≥ 82% opacity) + rim | No `RenderEffect`; a static pre-blurred snapshot was rejected because it goes stale on scroll |
| Windows | WinUI in-app `AcrylicBrush` (tint, luminosity, the recipe's reduced colour as fallback) + the shared rim | No refraction/specular; Windows itself falls back to solid with transparency off or on battery saver |
| macOS AppKit (`UseShinyDesktop()`) | `NSGlassEffectView` on macOS 26+, `NSVisualEffectView` (within-window blending) below | |
| Linux (GTK4) | Translucent fill + rim | **GTK4 has no API for a widget to sample what is drawn behind it**, so there is no blur |
| Mac Catalyst | Translucent fill + rim | The core package has no Catalyst build yet |

Neighbouring glass panes do not merge (`UIGlassContainerEffect`): that needs the panes to share one
native container, which MAUI's layouts do not give without re-parenting native views. Interactive glass
without a native press response (everything but iOS 26 / macOS 26) swells slightly on press on the
theme's `SpringGlassPress`.

A package or app can add or replace a renderer:

```csharp
ShinyMaterial.RegisterRenderer(new MyRenderer());   // IMaterialRenderer: Supports / Apply / Remove
```

### Controls on the material layer

| Control | Role | Notes |
|---|---|---|
| `ShinyTabBar` / `ShinyTabbedPage` | Bar | `BarMaterial="Glass"/"GlassClear"` now works on every platform above; `Solid` follows the theme's bar material unless `BarBackgroundColor` is set. Glass that cannot sample the backdrop (GTK, Android < 12) keeps the painted fill and the content does not run under the bar |
| `FloatingPanel` | Sheet | `PanelBackgroundColor` opts out |
| Dialogs (`DialogView`) | Sheet | `DialogConfig.BackgroundColor` opts out |
| `AutoCompleteEntry` suggestion list | Popover | `DropDownBackgroundColor` opts out |
| `ButtonGroup` segments | Control | `SegmentBackgroundColor` / `BorderColor` opt out |
| `ChipView` / `ChipGroup` (unselected) | Control | Selected chips stay a solid tonal fill in every theme; `ChipBackgroundColor` / `ChipBorderColor` opt out |
| Toast / Snackbar (neutral) | Popover | On glass the ink switches from inverse-on-surface to on-surface, the action and loading bar from inverse-primary to primary. Typed (status) toasts keep their status colours; `BackgroundColor` opts out |
| `Tooltip` / walkthrough callout | Popover | On glass the text switches to on-surface and the drawn tail takes the material's colour (the wash at backdrop-less opacity) and drops its outline; `BubbleColor` opts out |
| `FabMenuItem` pills | Control | On glass the pill becomes **tinted** glass in its own primary (a FAB action is prominent, not chrome); `FabBackgroundColor` keeps a solid pill |
| `KanbanView` cards | Card | Glass or tonal under those themes, the v1 surface fill otherwise |

Solid themes keep every one of these on its v1 colour (the role's `FallbackToken`), so only glass and
tonal themes change them. A control watches `ShinyMaterial.IsGlass` (read-only, raises
`PropertyChanged`) to swap the ink it draws on its surface, and `ShinyMaterial.GetApproximateFill`
gives the colour to paint anything drawn by hand beside a glass surface.

## Motion

| Key | Type | Value |
|---|---|---|
| `Motion.DurationShort1…ExtraLong4` | `double` (ms) | 50 … 1000 |
| `Motion.EasingStandard`, `…Accelerate`, `…Decelerate`, `EasingEmphasized…` | `Easing` | the M3 cubic-beziers |
| `Motion.Spring{Spatial,Effects}{Fast,Default,Slow}` | `SpringSpec` | Standard or Expressive table |
| `Motion.SpringGlassPress`, `SpringGlassMorph` | `SpringSpec` | 500/0.55, 300/0.7 |

A `SpringSpec` is a stiffness and a damping ratio. MAUI animates with a duration and an easing, so it
gives you both: `Duration` (settle within 0.1%) and `ToEasing()` (the spring's displacement over that
time, overshoot included):

```csharp
var spring = (SpringSpec)Application.Current.Resources[ShinyThemeKeys.Motion.SpringSpatialDefault];
view.Animate("open", t => view.TranslationY = 200 * (1 - t), length: spring.DurationMilliseconds, easing: spring.ToEasing());
```

`ShinyEasing.CubicBezier(x1, y1, x2, y2)` builds any CSS-style curve. Under reduce motion the theme
already hands out the effects-fast spring and 50 ms durations.

## Component tokens

`ShinyThemeKeys.Component.ButtonContainerShape(Radius)` (ShinyButton, ButtonGroup) and
`ChipContainerShape(Radius)` (chips) default to `CornerMedium` / `CornerSmall`. A theme moves them with
`t.Component.ButtonShape = "CornerFull"` — capsule buttons without rounding every card that also uses
`CornerMedium`.

## Migrating from v1

- **Generator gone.** `tools/ShinyThemeGen`, `/themes/*.json` and every `Generated/` folder are deleted.
  A JSON theme becomes a `ShinyTheme` subclass: `seeds` → `t.Scheme.*` (set `PreservePrimaryChroma`
  to keep the old look), `shape` / `typography` / `elevation` / `density` / `border` / `state` map to the
  builder sections one-to-one. A JSON `tokens` block maps to `t.Scheme.Override`.
- **`BasicLightTheme` / `BasicDarkTheme` (and the pack equivalents) are gone.** Use
  `new BasicTheme().Light` / `.Dark`. The pack classes (`OceanTheme`, …) and their `UseXTheme()`
  extensions keep their names.
- **Colours moved slightly.** v1 derived containers by mixing in oklab; v2 solves every role with HCT,
  so containers and surfaces land on true M3 tones. Every ink/ground pair still clears WCAG AA
  (`ThemeContrastTests`).
- **Material is now real M3.** TonalSpot from `#6750A4`, M3 corner scale (1.0, was 1.5), standard M3
  weights (the v1 +100 offset is gone), tonal elevation, Expressive motion.
- **`ShinyTabBar` glass is no longer iOS 26-only.** It now renders on iOS 15+, Android 12+, Windows and
  macOS. The public API (`BarMaterial`, `BarGlassTint`) is unchanged.
- **New keys** (also in the token contract): the full M3 role set, `Shape.Corner{LargeIncreased,
  ExtraLargeIncreased,ExtraExtraLarge}`, `Type.*EmphasizedAttributes`, `Motion.*`, `Material.*`,
  `Component.*`, and the MAUI-only `Type.{Role}LineHeight` / `Type.{Role}CharacterSpacing`.

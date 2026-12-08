# Theming (v2) — MAUI + Blazor

Themes are **host-native**. A MAUI theme is a C# `ShinyTheme` class whose light/dark
`ResourceDictionary`s are built at runtime by a Material 3 HCT engine. A Blazor theme is a stylesheet
of CSS custom properties. There is **no JSON, no generator, no shared code** — never emit a
`themes/*.json` file or a `dotnet run --project tools/ShinyThemeGen` step; both are gone. The hosts
share only token names (`docs/theming/tokens.md`).

Packs (both hosts): **Basic** (core, automatic), **Material** (full M3), **Glass** (Apple-style glass;
never call it "Liquid Glass"), **Ocean**, **Terminal**, **Aurora**.

## MAUI

### Select a theme
```csharp
builder.UseShinyControls(cfg => cfg.UseGlassTheme());          // Shiny.Maui.Controls.Themes.Glass
builder.UseShinyControls(cfg => cfg.UseMaterialTheme());       // M3 baseline (#6750A4, TonalSpot)
builder.UseShinyControls(cfg => cfg.UseMaterialTheme(Color.FromArgb("#B33B15"), SchemeVariant.Fidelity));

ShinyThemeManager.SetTheme(new OceanTheme());                  // switch live
ShinyThemeManager.SetTheme(ShinyTheme.FromSeed(Colors.Teal, SchemeVariant.Expressive, contrast: 0.5));
ShinyThemeManager.SetTheme(ShinyTheme.FromSystemAccent(fallback: brand)); // Android 12+, Windows, macOS (Desktop)
```
iOS has no user accent colour, so `FromSystemAccent` uses `fallback` there.

### Write a theme
```csharp
using Shiny.Maui.Controls.Themes;

public sealed class TeamTheme : ShinyTheme
{
    public TeamTheme() : base("Team", Color.FromArgb("#5B21B6"), SchemeVariant.Vibrant) { }

    protected override void Configure(ShinyThemeBuilder t)
    {
        t.Scheme.Tertiary = Color.FromArgb("#0EA5E9");
        t.Shape.Scale = 1.25;
        t.Type.FontFamily = "Inter";              // alias registered with ConfigureFonts
        t.Elevation.Style = ElevationStyle.Shadow; // Shadow | Flat | Outline | Glow
        t.Density.Scale = 0.9;
        t.Motion.Scheme = MotionScheme.Expressive;
        t.Material.Bar = MaterialSpec.Glass(GlassStyle.Regular) with { Interactive = true };
        t.Material.Card = MaterialSpec.Tonal("SurfaceContainerLow");
        t.Component.ButtonShape = "CornerFull";   // capsule buttons only
    }
}
```
Builder sections: `Scheme` (Seed, Variant, Contrast, PinContrast, PreservePrimaryChroma, pinned
Secondary/Tertiary/Neutral/NeutralVariant/Error + status seeds, `Override(role, light, dark)`),
`Shape`, `Type`, `Elevation`, `Density`, `Border`, `State`, `Motion`, `Material`, `Component`.

Variants: `TonalSpot`, `Neutral`, `Vibrant`, `Expressive`, `Fidelity`, `Content`, `Monochrome`,
`Rainbow`, `FruitSalad`. Contrast -1…1; the OS increase-contrast setting raises it to ≥ 0.5 unless
`PinContrast` / `ShinyThemeManager.ContrastOverride`.

### Materials (glass)
Roles: `Bar`, `Sheet`, `Popover`, `Card`, `Control`, `Scrim`. Give a `Border`/layout a role and it
follows the theme (glass in Glass, tonal in Material, solid elsewhere):
```xml
<Border shiny:ShinyMaterial.Role="Sheet" StrokeShape="RoundRectangle 28">…</Border>
```
```csharp
ShinyMaterial.SetRole(card, MaterialRole.Card);
```
While a role is set the material owns `Background` (and `Shadow`, unless `ShinyMaterial.ManageShadow="False"`).
Platform rendering: iOS 26+ `UIGlassEffect`; iOS 15–25 `UIBlurEffect`; Android 12+ blurred backdrop
(13+ adds an AGSL lens/specular shader); Windows `AcrylicBrush`; macOS AppKit `NSGlassEffectView`
(with `UseShinyDesktop()`); GTK, Mac Catalyst and Android < 12 a translucent fill + rim. Reduce
transparency turns glass into the recipe's `Reduced` solid.

### Motion
`ShinyThemeKeys.Motion.Duration*` (ms), `Motion.Easing*` (`Easing`), `Motion.Spring*` (`SpringSpec`:
`DurationMilliseconds`, `ToEasing()`), `ShinyEasing.CubicBezier(...)`. Reduce motion is applied by
the theme.

### In control code
Bind tokens with `SetDynamicResource(prop, ShinyThemeKeys.X)`; `BasicLightTheme`/`BasicDarkTheme`
no longer exist — use `new BasicTheme().Light` / `.Dark`.

## Blazor

### Select a theme
```html
<link href="_content/Shiny.Blazor.Controls/css/shiny-theme.css" rel="stylesheet" />          <!-- required -->
<link href="_content/Shiny.Blazor.Controls.Themes.Glass/css/shiny-theme-glass.css" rel="stylesheet" />
```
Or `<ShinyThemeHost />` in the layout and `await Theme.SetPackAsync("glass")` (`IShinyThemeService`).

### Override / write a theme
```css
:root { --shiny-primary: #5B21B6; --shiny-radius: 4px; --shiny-density: 0.9; }
.shiny-theme-dark { --shiny-primary: #A78BFA; }
```
A pack is a delta stylesheet linked after the core one (authoring palette in `:root`, pinned derived
values in `:root, .shiny-theme-dark, .shiny-theme-light`, per-scheme palettes).

### Seed scheme at runtime
```csharp
await Theme.SetSchemeAsync("#0061A4", SchemeVariant.Expressive, contrast: 0);   // exact HCT, light + dark
await Theme.ClearSchemeAsync();
```

### Materials (glass)
```html
<div data-shiny-material="sheet">…</div>
```
```razor
<GlassSurface Role="MaterialRole.Card">…</GlassSurface>
<GlassSurface Role="MaterialRole.Control" Glass="true" Interactive="true">Press</GlassSurface>
```
Recipe tokens: `--shiny-material-{role}-{background,blur,saturation,specular,rim,refraction,shadow,reduced,backdrop,fill}`.
Refraction (lensing) is Chromium-only; Safari/Firefox get blur + rim. `glass.js` is started by
`ShinyThemeHost` (`EnableGlass="false"` to opt out). `.shiny-concentric` gives children
`radius − inset` corners.

### Motion
`--shiny-motion-duration-*`, `--shiny-motion-easing-*`, `--shiny-motion-spring-*` (a `linear()`
easing) with `-duration`; `.shiny-motion-expressive` swaps in Expressive springs.

### Rules
- Never `var(--shiny-color-x, #hex)` — no hex fallbacks on theme tokens.
- Accessibility classes/media: `prefers-contrast: more` / `.shiny-contrast-high`,
  `prefers-reduced-transparency` / `.shiny-transparency-reduced`, `prefers-reduced-motion`.

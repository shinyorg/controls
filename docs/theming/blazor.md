# Theming in Blazor

On Blazor **a theme is a stylesheet**. You don't need a generator, a build step or a NuGet package
to make one. The token *names* are the contract shared with MAUI (`docs/theming/tokens.md`). The
implementation is plain CSS custom properties and has no code in common with the MAUI host.

```html
<!-- index.html / App.razor: the core theme. It @imports the material layer (shiny-material.css). -->
<link href="_content/Shiny.Blazor.Controls/css/shiny-theme.css" rel="stylesheet" />
```

The core stylesheet is **required** in v2. Component CSS no longer carries hex fallbacks
(`var(--shiny-color-primary)`, not `var(--shiny-color-primary, #0055D9)`), so a page without the
theme renders unstyled colours on purpose: a mistyped token shows up straight away.

## Two layers

| Layer | What | Who edits it |
|---|---|---|
| **Authoring** | ~35 values: `--shiny-background`, `--shiny-foreground`, `--shiny-primary`(+`-foreground`), `secondary`, `accent`, `destructive`, the status colours, `border`, `input`, `ring`, `radius`, `density`, `text-scale`, fonts… | you, a pack |
| **Derived** | the contract controls read: `--shiny-color-*` (full M3 role set), `--shiny-shape-*`, `--shiny-type-*`, `--shiny-spacing-*`, `--shiny-elevation-*`, `--shiny-motion-*`, `--shiny-material-*` | the core sheet, written over the authoring layer |

The derived block is declared on `:root, .shiny-theme-dark, .shiny-theme-light`. A custom property
that refers to another one resolves where it is declared, so a nested scheme scope has to restate
the derivation. Because of that, editing `--shiny-primary` moves `primary-container`, the fixed
family, the surface tint and the focus ring along with it.

v2 derivations worth knowing:

- `surface-dim` / `surface-bright` use `light-dark()`. In dark mode the page itself is the dim end.
- The fixed families (`primary-fixed`, `-fixed-dim`, `on-primary-fixed`, `on-primary-fixed-variant`,
  and the same for secondary and tertiary) use oklch relative colour, e.g.
  `oklch(from var(--shiny-primary) 0.92 calc(c * 0.3) h)`. They are close to the HCT tones but not
  exact. Use `SetSchemeAsync` (below) when you need exact HCT tones.
- Surface containers `high` / `highest` follow the M3 tone ladder in each scheme.

### Light and dark

Dark mode follows the OS. You can force it with `.shiny-theme-dark` or `.shiny-theme-light` on
`<html>` or on any container, or with `IShinyThemeService.SetModeAsync`. Each scheme scope sets
`color-scheme`, so the browser's own widgets (selects, scrollbars) follow the scheme too.

## Overriding in app CSS

```css
/* app.css, linked after the theme */
:root { --shiny-primary: #5B21B6; --shiny-radius: 4px; --shiny-density: 0.9; }
.shiny-theme-dark { --shiny-primary: #A78BFA; }
```

You can also pin one derived token, e.g. `--shiny-color-primary-container: #EDE9FE;`, or a
component token (see below). At runtime, `IShinyThemeService.SetOverrideAsync("primary", "#5B21B6")`
writes authoring tokens onto `<html>`.

## Writing a pack

A pack is a small delta stylesheet linked **after** the core one. It restates only what differs from
the core:

1. `:root { … }`: the light palette and the knobs (radius, density, fonts…).
2. `:root, .shiny-theme-dark, .shiny-theme-light { … }`: derived values you want to pin, such as a
   squared `corner-full`, an outline-style elevation, springs or material recipes.
3. `:root.shiny-theme-dark, .shiny-theme-dark { … }`, `:root.shiny-theme-light, .shiny-theme-light { … }`
   and `@media (prefers-color-scheme: dark) { :root:not(.shiny-theme-light) { … } }`: the palette for
   each scheme.

Package it like `src/Shiny.Blazor.Controls.Themes.Ocean` (a Razor class library with
`wwwroot/css/shiny-theme-{slug}.css`). `ShinyThemeHost` then loads it by slug:
`Theme.SetPackAsync("ocean")` resolves to
`_content/Shiny.Blazor.Controls.Themes.Ocean/css/shiny-theme-ocean.css`.

Shipped packs: **Ocean**, **Terminal**, **Aurora**, **Material** and **Glass**.

- **Material** is full Material 3. Every role states Google's published baseline scheme (seed
  `#6750A4`) as literal values for light and dark, including the fixed, dim and bright roles and the
  container ramp. It also sets Roboto, the M3 type and corner scales (4/8/12/16/20/28/32/48/full),
  Expressive spatial springs, M3 state-layer opacities, tonal elevation and the M3 shadow levels.
- **Glass** (`Shiny.Blazor.Controls.Themes.Glass`, slug `glass`) is an Apple-style glass look. It
  puts glass on every material role (the scrim stays solid), uses capsule controls and concentric
  containers, the `-apple-system, BlinkMacSystemFont, 'SF Pro Text', system-ui` stack with Dynamic
  Type sizes on the 15 type roles, and glass springs. Glass gets no drop shadows, except under
  floating sheets.

## A scheme from a seed: `SetSchemeAsync`

```csharp
@inject IShinyThemeService Theme

await Theme.SetSchemeAsync("#0061A4", SchemeVariant.Expressive, contrast: 0);
await Theme.ClearSchemeAsync();
```

`Shiny.Blazor.Controls` has its own C# implementation of HCT/CAM16 (`Theming/Color/`). It includes
tonal palettes, all 9 Material 3 variants (`TonalSpot`, `Neutral`, `Vibrant`, `Expressive`,
`Fidelity`, `Content`, `Monochrome`, `Rainbow`, `FruitSalad`, with the Vibrant and Expressive
hue-rotation tables and the temperature-based tertiary for Fidelity and Content), and role resolution
with contrast curves and tone-delta pairs. It computes **both** the light and the dark scheme and
injects them as one managed `<style id="shiny-scheme">`. The style holds `:root` and
`.shiny-theme-light` blocks, a `.shiny-theme-dark` block and a `prefers-color-scheme` block, so dark
mode still flips. The style sets authoring tokens and every `--shiny-color-*` role, and its
selectors use an ID-level specificity bump so they win over any pack, whatever order the two load in.

`ShinyColorScheme.Create(seed, variant, contrast, isDark)` gives you the role → hex map if you only
want the numbers.

### Contrast

`contrast` runs from -1 to 1 (0 standard, 0.5 medium, 1 high). By default the scheme **follows the
system**: when `prefers-contrast: more` matches, the service computes at `max(contrast, 0.5)` and
recomputes live when the setting changes. Pass `pinContrast: true` to use your value exactly.
`Theme.SystemPrefersMoreContrast` and `Theme.EffectiveContrast` report what is in force.

CSS themes without a seed also respond to the contrast setting. Under `@media (prefers-contrast: more)`,
or with `.shiny-contrast-high` on any ancestor, the core sheet widens outlines and muted ink, and
gives materials an opaque fill and a 0.6 rim.

## Materials and glass

There are six surface **roles**: `bar`, `sheet`, `popover`, `card`, `control` and `scrim`. Each role
has a recipe:

| Token | Meaning |
|---|---|
| `--shiny-material-{role}-background` | fill (solid) or tint wash (glass) |
| `-blur`, `-saturation` | backdrop blur (px) and saturation multiplier |
| `-specular`, `-rim`, `-refraction` | 0..1: sheen, light edge, edge lensing |
| `-shadow` | box-shadow |
| `-reduced` | the solid fill used under reduce-transparency |
| `-backdrop` | the composed `backdrop-filter` (`none` for solid surfaces) |
| `-fill` | what a surface paints: the sheen over `-background` |

`-backdrop` and `-fill` are Blazor-side additions to the contract. They exist because CSS can't
branch on `blur: 0`. Even `blur(0)` makes an element the containing block for its `position:fixed`
descendants, so a solid recipe has to say `none`. A pack that turns a role into glass sets
`-backdrop: blur(var(--…-blur)) saturate(var(--…-saturation))`.

In Basic every role is solid, in roughly the colours v1 painted. The shadows are bar elevation-2,
sheet elevation-5, popover elevation-3 and card elevation-1.

### Using a material

```html
<div data-shiny-material="sheet">…</div>
<!-- or class="shiny-material-sheet" -->
```

```razor
<GlassSurface Role="MaterialRole.Card">…</GlassSurface>                    @* follows the theme *@
<GlassSurface Role="MaterialRole.Control" Glass="true" Interactive="true"  @* always glass, press spring *@
              Blur="24" Tint="rgb(255 255 255 / .4)" Refraction="0.8">Press</GlassSurface>
```

`shiny-material.css` paints any `[data-shiny-material]` element: the fill, the backdrop filter, the
shadow, and a 1px masked-gradient rim (`::before` with `mask-composite: exclude`) whose highlight
follows the pointer. Its painting rules use `:where()`, so a control's own CSS always wins. Library
controls read the role tokens directly and add the attribute.

Controls on materials in v2: `ShinyTabBar` and `ShinyToolbar` (bar), toolbar menus, `FloatingToolbar`
(bar and popover), `SheetView`, `ModalView` and dialogs (sheet), toasts, `Tooltip` and
`AutoCompleteEntry` (popover), Kanban cards (card), and FAB menu items (control). `ButtonGroup` and
`ChipGroup` in single selection, and `ShinyTabBar`, get a **lens** that travels to the selected item.
The lens only appears while the control material is glass. `FrostedGlass` is now a forced-glass
`GlassSurface`, with unchanged parameters.

Component tokens: some controls' default colours aren't their material's. M3 snackbars and tooltips
are inverse-surface, for example. Those controls expose `--shiny-toast-container-color`,
`--shiny-tooltip-container-color`, `--shiny-modal-header-color`, `--shiny-dialog-floor` /
`--shiny-dialog-ink-layer` and `--shiny-fabmenu-item-container-color`, and Themes.Glass repoints them.

### glass.js

`ShinyThemeHost` starts `_content/Shiny.Blazor.Controls/glass.js`. You can turn that off with
`EnableGlass="false"`. `GlassSurface` also starts it. glass.js watches the document for material
surfaces and re-reads their recipes whenever a pack, a scheme or the `<html>` class changes. It adds:

- **Refraction**: a displacement map built for each element from its size, radius and edge normals.
  It is regenerated when a `ResizeObserver` fires and is applied as
  `backdrop-filter: url(#lens) blur() saturate()`. glass.js only applies it where a probe
  (`CSS.supports` plus a Chromium brand check) passes, and only when the recipe's refraction is above 0.
- **Pointer light**: `--shiny-glass-light-x/y` follow the pointer, and the rim highlight moves with it.
- **Press and stretch**: `[data-shiny-glass-interactive]` swells on the glass-press spring and leans
  toward a drag.
- **`attachLens(container, { selected })`**: the travelling selection lens on the glass-morph spring.

It is safe on Server, WebAssembly and Hybrid. Nothing runs at import, every call from .NET swallows
a disconnected circuit, and without JS a surface is still CSS glass.

| Browser | Blur + saturation | Specular rim | Refraction (lensing) |
|---|---|---|---|
| Chrome, Edge (Chromium) | ✓ | ✓ | ✓ |
| Safari | ✓ | ✓ | – (blur only) |
| Firefox | ✓ | ✓ | – (blur only) |

Accessibility:

- `prefers-reduced-transparency: reduce` (or `.shiny-transparency-reduced`) paints every role with
  its solid `-reduced` fill and no backdrop. This also covers glass forced inline.
- Increase contrast gives an opaque fill and a visible rim.
- `prefers-reduced-motion` switches springs off.

### Concentric corners

Put `.shiny-concentric` on a container and its direct children get `radius − inset` corners.
`--shiny-concentric-radius` and `--shiny-concentric-inset` retune both values.

## Motion

| Tokens | Values |
|---|---|
| `--shiny-motion-duration-{short,medium,long,extra-long}{1..4}` | 50…1000 ms |
| `--shiny-motion-easing-{standard,emphasized}{,-accelerate,-decelerate}` | M3 cubic-béziers |
| `--shiny-motion-spring-{spatial,effects}-{fast,default,slow}` | a precomputed CSS `linear()` easing |
| …`-duration`, `-stiffness`, `-damping` | settle time, and the physical spring for JS |
| `--shiny-motion-spring-glass-{press,morph}` | glass response springs |

```css
.panel { transition: transform var(--shiny-motion-spring-spatial-default-duration)
                               var(--shiny-motion-spring-spatial-default); }
```

The Standard scheme is the default. `.shiny-motion-expressive` (or a pack, as Material and Aurora
do) swaps in the bouncy Expressive spatial springs, and `.shiny-motion-standard` swaps them back.
Under `prefers-reduced-motion` every spring collapses to effects-fast and every duration to 50ms.
The numeric tokens (radius, density, text scale, material blur, light position) are registered with
`@property`, so they animate.

## Theme Playground

The Blazor sample's **Theme Playground** (`/theme-playground`, also embeddable with `?embed=1`) lets
you try the pack, light/dark, seed, variant, contrast with system following, the motion scheme and a
per-role material override against live controls in front of a colourful backdrop.

## Migrating from v1

- **The generator is gone.** `/themes/*.json` and `tools/ShinyThemeGen` are deleted, and every
  Blazor theme stylesheet is hand-maintained. A custom JSON theme becomes a pack stylesheet: copy its
  emitted CSS and edit it from there.
- **The theme stylesheet is required.** Hex fallbacks were removed from component CSS. If you relied
  on controls looking right without `shiny-theme.css`, link it.
- **Material pack**: it is now exact M3. The radius drops from 18px to the M3 scale, the weights go
  back to M3's (no +100 offset), and the palette is the published baseline. Apps that liked the old
  look can pin `--shiny-radius` and `--shiny-font-weight-offset`.
- **Surfaces read material tokens.** A tab bar or toolbar now paints `--shiny-material-bar-fill`
  (surface-container) instead of surface-container-low, sheets and dialogs paint
  `--shiny-material-sheet-*`, and so on. Override a role's recipe to restyle every surface of that
  kind at once. Component parameters (`BackgroundColor`, `TintColor`, …) still pin a single control.
- **Dialogs** use the sheet material for their surface layer. The opaque-floor construction is
  unchanged unless a pack switches it off (Glass does).
- **FAB menu items**: the fill and ink moved into the stylesheet (`--shiny-fabmenu-item-*`), so an
  app rule can restyle them. `FabBackgroundColor` / `TextColor` still pin a single item.
- **`ColourFallbacksMatchTheTheme`** became `NoHexFallbacksOnThemeTokens`. A theme token must not
  carry a hex fallback. A component's own knob (e.g. `--shiny-dialog-floor`) may keep one.
- **New API**: `SetSchemeAsync` / `ClearSchemeAsync` / `Scheme` / `SystemPrefersMoreContrast` /
  `EffectiveContrast` on `IShinyThemeService`, plus `ShinyColorScheme`, `Hct`, `TonalPalette`,
  `SchemeVariant`, `MaterialRole`, `GlassSurface` and `ShinyThemeHost.EnableGlass`. A custom
  implementation of `IShinyThemeService` has to add the new members.

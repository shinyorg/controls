# Theming v2 — host-native themes, full Material 3, Glass

Make the themes actually themeable: full Material 3 (Expressive included) and a full Apple-style
glass look, on both hosts, without the generator.

**Status:** planned. Nothing built yet.
**Release:** a **major** version. Token renames, pack rewrites and the removal of `/themes/*.json`
are breaking, and that is accepted — no compatibility aliases.

## Decisions

| | Decision |
|---|---|
| Generator | **Deleted.** `tools/ShinyThemeGen`, `/themes/*.json`, `shiny-theme.schema.json` and every `Generated/` folder go. |
| Shared technology | **None.** Blazor themes are CSS, MAUI themes are C#. The only thing the hosts share is the documented token *names* (`token-reference.md`). Small colour differences between hosts are accepted. |
| Glass reach | **Every platform.** Apple's own glass views on Apple platforms, our own implementation everywhere else. Translucent solid only where a platform genuinely cannot sample what is behind a view. |
| Breaking changes | Allowed — major release. |
| Packs | `Themes.Material` is rebuilt as full Material 3. New `Themes.Glass` (MAUI + Blazor). "Liquid Glass" stays out of package names (Apple's term); docs may say "Apple-style glass". |

## Why the current themes aren't themeable

1. **No material axis.** A theme can change colour, corners and shadow, but not what a surface is
   *made of* (solid / tonal / glass). Glass exists only as `GlassSurface` (iOS/Catalyst 26, used by
   `ShinyTabBar` alone) and `FrostedGlassView` / `FrostedGlass.razor` (blur + tint), neither driven
   by the theme.
2. **Not real M3 colour.** `TonalPalette` approximates HCT in CIELAB. No scheme variants, no
   contrast levels, and missing roles (`surface-dim`/`-bright`, `*-fixed`, `*-fixed-dim`,
   `on-*-fixed(-variant)`).
3. **MAUI themes are compile-time.** All derivation happens in the generator, so there is no
   runtime seed → scheme, no Android dynamic colour, no OS accent, no OS contrast following.
4. **No motion tokens.** Durations, easings and springs are hardcoded per control.
5. **No component tokens.** Controls read the global roles directly; a theme cannot say "filled
   buttons are pill-shaped and tonal" without restyling everything.
6. **Blazor can't always reach a control.** 668 hex fallbacks in component CSS and parameter
   defaults inlined as `style` (already flagged at the end of `themes/token-reference.md`).

## The token contract (both hosts, implemented separately)

`token-reference.md` stays the single source of truth for *names*. v2 adds:

| Axis | Contents |
|---|---|
| **Color** | Full M3 role set (adds `surface-dim`, `surface-bright`, `primary/secondary/tertiary-fixed`, `-fixed-dim`, `on-*-fixed`, `on-*-fixed-variant`). Scheme `variant`, `contrast` (−1…+1), `dynamic` (seed from the OS). |
| **Material** | One recipe per surface role: **bar, sheet, popover, card, control, scrim**. Each: `kind` (solid / tonal / glass), `glass` (regular / clear / tinted), `blur`, `saturation`, `tint` + opacity, `specular` (strength, angle), `refraction` (edge lensing), `rim`, `shadow`, `reduced` (what to paint under reduce-transparency). |
| **Motion** | M3 durations (`short1`…`extra-long4`), easings (standard, standard-accelerate/decelerate, emphasized, emphasized-accelerate/decelerate), M3 Expressive springs (spatial / effects × fast / default / slow — stiffness + damping), glass springs (press, stretch, morph). |
| **Shape** | Existing corner ramp + per-component overrides + **concentric** rule (inner radius = outer − inset), which glass needs. M3 Expressive's extra corner sizes (`large-increased`, `extra-large-increased`, `extra-extra-large`). |
| **Typography** | Full 15 M3 roles (display/headline/title/body/label × L/M/S) plus the Expressive *emphasized* variants. Apple Dynamic Type styles mapped onto them for the Glass pack. |
| **Component** | M3-style component tokens, e.g. `button.filled.container-color`, `button.filled.container-shape`, `fab.large.container-height`, defaulting to the global roles. Introduced per control as it is migrated. |

## Blazor — themes are CSS

### Authoring
- A theme is a plain stylesheet. No build step, no NuGet package required to make one.
- Authoring values stay the ~35 `--shiny-*` custom properties plus the new axes. Everything else is
  derived **in CSS**:
  - Tonal ramps and containers via relative colour syntax, e.g.
    `--shiny-color-primary-container: oklch(from var(--shiny-primary) 0.90 calc(c * 0.45) h);`
  - Light and dark written once with `light-dark()` instead of a duplicated dark block;
    `.shiny-theme-dark` / `.shiny-theme-light` set `color-scheme` to force one.
  - Contrast levels via `@media (prefers-contrast: more)` (and a `.shiny-contrast-high` class)
    widening the tone gaps.
  - `@property` registrations for numeric tokens (radius, blur, spring values) so they animate and
    are typed.
- `shiny-theme.css` becomes hand-maintained; each pack is a small delta file.
- `ShinyThemeService` gains `SetSeedAsync(color, variant, contrast)` which only writes authoring
  variables — CSS does the rest.

### Glass
- `--shiny-material-{role}-*` custom properties per surface role.
- `.shiny-surface[data-material-role="sheet"]` (applied by controls) paints the recipe:
  - `backdrop-filter: blur() saturate() brightness()`
  - tint via `color-mix(in oklab, …)`
  - specular + rim: masked gradient `::before` (`mask-composite: exclude`) plus inset box-shadows
  - optional noise layer
- **Refraction:** SVG `feDisplacementMap` referenced from `backdrop-filter: url(#…)`, gated by
  `@supports` + a JS feature probe (Chromium). Safari/Firefox get blur + specular without lensing.
- **`glass.js`** module:
  - generates a per-element displacement map (rounded-rect edge normals) on `ResizeObserver`
  - pointer-tracked specular (`--shiny-glass-light-x/y`)
  - press / stretch springs, tab-selection lens travel, menu-grows-from-button morph
- **Accessibility:** `prefers-reduced-transparency: reduce` → the recipe's `reduced` solid;
  `prefers-contrast: more` → stronger tint + visible rim; `prefers-reduced-motion` → springs off.
- A WebGL "lens" tier (single canvas behind the DOM, like liquidglass.onemorethink.dev) is
  **deferred** — only if CSS/SVG proves insufficient.

### Clean-up first
- Move inline parameter defaults into stylesheets; drop the 668 hex fallbacks so a bad token name
  is visible.

## MAUI — themes are C#

### Authoring
```csharp
public sealed class MaterialTheme : ShinyTheme
{
    public MaterialTheme() : base(seed: Color.FromArgb("#6750A4"), variant: SchemeVariant.TonalSpot) { }

    protected override void Configure(ThemeTokens t)
    {
        t.Shape.Scale = 1.5;
        t.Type.FontFamily = "Roboto";
        t.Material.Bar = MaterialRecipe.Tonal;
        t.Motion.Scheme = MotionScheme.Expressive;
    }
}
```
- `ShinyTheme` (base class implementing `IShinyTheme`) builds the light and dark
  `ResourceDictionary`s **in code at runtime**, keyed by the existing `ShinyThemeKeys`.
- Colour engine inside `Shiny.Maui.Controls`: a real HCT / CAM16 implementation with M3
  `DynamicScheme`, all variants (TonalSpot, Neutral, Vibrant, Expressive, Fidelity, Content,
  Monochrome, Rainbow, FruitSalad) and contrast levels.
- Runtime: `ShinyThemeManager.SetTheme(ShinyTheme.FromSeed(color, variant, contrast))`.
- Dynamic colour: Android 12+ system accent palette, iOS/Catalyst tint, macOS accent, Windows
  `UISettings` accent. OS increase-contrast (iOS "Darker System Colors", Android high-contrast text,
  Windows contrast themes) raises the contrast level.
- Each pack is **one `.cs` file**; the XAML + code-behind pairs are deleted.

### Glass
Promote `GlassSurface` to a public attached property, `ShinyMaterial.Role`, resolved from the
theme's recipe (and settable per view). Renderers per platform:

| Platform | Glass | Older OS / fallback |
|---|---|---|
| iOS / Mac Catalyst 26+ | `UIGlassEffect` (regular / clear / tint, `isInteractive` for the press response) inside `UIGlassContainerEffect` so neighbours merge; concentric corners | `UIBlurEffect` system materials + drawn specular rim |
| macOS (AppKit) 26+ | `NSGlassEffectView` / `NSGlassEffectContainerView` | `NSVisualEffectView` |
| Android 33+ | Our own: backdrop snapshot (the `FrostedGlassView` pre-draw path) + `RenderEffect` blur + AGSL `RuntimeShader` for lensing and specular | 31–32: blur without lensing; below: translucent solid + rim |
| Windows | Our own: composition backdrop brush (acrylic-style blur + saturation) + composition lighting / gradient rim; Mica for the window | Translucent solid + rim |
| Linux (GTK4) | No backdrop sampling API — translucent solid + rim + specular, documented as a platform limit | — |

- Specular, rim and press/stretch springs on non-Apple platforms are drawn with MAUI Graphics /
  managed springs, so they look the same everywhere we draw them ourselves.
- Merging / morphing (two glass shapes melting together, menu growing out of its button) is native
  on Apple via the container effect; ours emulates it with a shared backdrop layer and SDF-style
  shape interpolation in the shader (Android) or animated geometry (Windows).

### Motion and component tokens
Typed properties on `ThemeTokens`, emitted as resources and bound with `SetDynamicResource` like
today. Springs are exposed as a `SpringSpec` resource consumed by the existing animation helpers.

## Material 3 — what "full" means

The `Themes.Material` pack is rebuilt (major release) as complete M3, including **M3 Expressive**.

| Area | Delivers | MAUI | Blazor |
|---|---|---|---|
| Colour | HCT schemes from a seed, all 9 variants, contrast −1…+1, the complete role set incl. fixed/dim/bright | Runtime HCT engine | **Baseline scheme states Google's published M3 hex values outright** (exact); custom seeds via `oklch` relative colour (close, not HCT-exact) |
| Dynamic colour | Wallpaper/OS accent as seed | Android 12+ palette, OS accents | Not available in browsers; `SetSeedAsync` for app-chosen seeds |
| Typography | 15 roles + emphasized, Roboto Flex / Roboto | Font alias (app registers) | CSS stack |
| Shape | M3 corner scale + Expressive sizes; Expressive shape morphing for FAB/loading indicator | MAUI Graphics paths | SVG / `clip-path` |
| Elevation | Tonal elevation (surface-container ramp) + shadow levels 0–5 | `Shadow` resources | `box-shadow` |
| State | State layers (hover 8%, focus 10%, pressed 10%, dragged 16%), ripple | Android ripple native; our layer elsewhere | CSS ripple + state layer |
| Motion | Standard and Expressive motion schemes (springs) | `SpringSpec` | CSS `linear()` easings + `glass.js`-style spring runner |
| Components | Variants via component tokens: buttons (filled / tonal / outlined / text / elevated, sizes XS–XL, toggle), FAB sizes + extended, segmented → ButtonGroup, chips (assist / filter / input / suggestion), cards (elevated / filled / outlined), navigation bar / rail, top app bar, sheets, dialogs, menus, snackbar, sliders, switches, progress (Expressive wavy) | per control | per control |

## Themes.Glass — what "full" means

| Area | Delivers |
|---|---|
| Materials | Glass on every surface role; bar/control use `regular`, media overlays `clear`, prominent actions `tinted` |
| Shape | Capsules for controls, concentric corners for containers |
| Typography | SF Pro / Dynamic Type mapping on Apple; system UI stack elsewhere |
| Motion | Glass springs: press swell, pull stretch, morph, lens travel for tab/segmented selection |
| Elevation | No drop shadows on glass — depth from specular + rim; soft shadow only under floating sheets |
| Behaviours | Tab bar minimises on scroll, toolbars float over content, sheets grow from their source, menus morph from their button |
| Accessibility | Reduce transparency → solid; increase contrast → rim + stronger tint; reduce motion → no springs |

## Phases

1. **Clean-up.** Blazor inline-default + hex-fallback removal. MAUI coverage test: a surface control
   that paints its own fill fails the build (extend `ThemeGeometryCoverageTests`).
2. **Kill the generator.** Port Basic, Ocean, Terminal, Aurora to hand-written CSS and `ShinyTheme`
   classes. Delete `tools/ShinyThemeGen`, `/themes/*.json`, the schema and `Generated/` folders;
   remove from `Shiny.Controls.slnx`; repoint `ThemeContrastTests` at the runtime themes.
   `ShinyThemeKeys` becomes hand-maintained.
3. **Token contract v2** on each host: colour roles, 15-role type scale, motion, material, shape
   additions.
4. **Colour engines.** MAUI HCT + DynamicScheme + dynamic colour. Blazor relative-colour derivation
   + `SetSeedAsync`.
5. **Material layer.** Blazor CSS recipes + `glass.js`. MAUI `ShinyMaterial.Role` + the five
   platform renderers.
6. **Control rollout** (material role + component tokens): tab bar, toolbar/nav bar → floating
   panel, sheet, dialogs, toast → menus, popover, tooltip, autocomplete → FAB / FAB menu → chips,
   ButtonGroup, switch and slider thumbs → cards, table cells.
7. **Packs.** `Themes.Material` (full M3), `Themes.Glass` (new). Theme Playground sample page on
   both hosts (seed, variant, contrast, material recipe, motion) — also the docs embed.
8. **Docs & housekeeping.**
   - Replace `themes/README.md` / `token-reference.md` with "Theming in Blazor" and "Theming in
     MAUI" guides + the shared token-name contract; `docs/controls/styling.md`; skill files.
   - Docs site: theming pages, release notes (major), sidebar nodes, homepage card for Glass.
   - New packages `Shiny.Maui.Controls.Themes.Glass` / `Shiny.Blazor.Controls.Themes.Glass`:
     `Shiny.Controls.slnx`, `Build.slnf`, README badges + summary, both issue-template dropdowns,
     CLAUDE.md repo-layout bullet (also drop the generator mention).
   - Release + `net11.0-windows` compile checks; Jon Dick checklist on the playground and glass
     surfaces (no double borders where glass sits on a card).
   - `TODO: capture screenshots for Themes.Glass and Themes.Material`.

## Open questions

- Blazor M3 custom-seed accuracy: is `oklch` approximation acceptable, or should the Blazor service
  also compute exact HCT in C# (its own copy, not shared with MAUI)?
- Android below API 31: translucent solid, or a static pre-blurred snapshot?
- Should `Themes.Glass` on Apple platforms also restyle native MAUI controls (`Entry`, `Picker`), or
  only Shiny controls?

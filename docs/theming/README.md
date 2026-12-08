# Theming

Shiny Controls themes are **host-native**: a Blazor theme is a stylesheet, a MAUI theme is a C#
`ShinyTheme` class. There is no generator and no shared theming code. The two hosts agree only on
token **names** and their meaning.

| | |
|---|---|
| [`tokens.md`](tokens.md) | The token contract: colour roles, shape, type, motion, materials, component tokens |
| [`blazor.md`](blazor.md) | Theming in Blazor: packs, app overrides, `SetSchemeAsync`, glass in the browser |
| [`maui.md`](maui.md) | Theming in MAUI: writing a `ShinyTheme`, seed and dynamic themes, glass per platform |

Packs on both hosts: **Basic** (core), **Material** (full Material 3), **Glass** (Apple-style glass),
**Ocean**, **Terminal**, **Aurora**.

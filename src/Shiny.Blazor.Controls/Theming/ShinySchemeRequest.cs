namespace Shiny.Blazor.Controls.Theming;

/// <summary>What an app asked <see cref="IShinyThemeService.SetSchemeAsync"/> for.</summary>
/// <param name="Seed">The seed colour, <c>#RRGGBB</c>.</param>
/// <param name="Variant">The scheme variant.</param>
/// <param name="Contrast">The requested contrast level, -1..1.</param>
/// <param name="PinContrast">True when the system's increase-contrast setting is ignored.</param>
public sealed record ShinySchemeRequest(string Seed, SchemeVariant Variant, double Contrast, bool PinContrast);

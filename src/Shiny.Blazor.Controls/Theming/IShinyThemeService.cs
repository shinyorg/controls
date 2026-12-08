namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// The theme in force: which pack, which colour scheme, and any tokens the app is overriding.
/// </summary>
/// <remarks>
/// <para>
/// Before this existed, "switching theme" on Blazor meant injecting a <c>&lt;link&gt;</c> element and
/// relying on source order, and "dark mode" meant putting a class on a div by hand — every app
/// reinvented both, and the sample's version was the reference implementation by accident.
/// </para>
/// <para>
/// <b>Scoped, not singleton.</b> The chosen theme is per-user state. Under WebAssembly the two are
/// the same thing, so a singleton would only show up on Blazor Server — where it would have given
/// every connected user whichever theme the last one picked.
/// </para>
/// </remarks>
public interface IShinyThemeService
{
    /// <summary>The theme pack slug (<c>ocean</c>, <c>terminal</c>, …), or null for the built-in Basic.</summary>
    string? Pack { get; }

    /// <summary>The colour scheme in force.</summary>
    ShinyThemeMode Mode { get; }

    /// <summary>
    /// Authoring tokens the app is overriding, without the <c>--shiny-</c> prefix
    /// (<c>primary</c>, <c>radius</c>, …). Written onto the document root, so they beat the
    /// stylesheet without any specificity fight.
    /// </summary>
    IReadOnlyDictionary<string, string> Overrides { get; }

    /// <summary>
    /// The seeded colour scheme in force (<see cref="SetSchemeAsync"/>), or null when the pack's own
    /// palette applies.
    /// </summary>
    ShinySchemeRequest? Scheme { get; }

    /// <summary>
    /// Whether the user's system asks for more contrast (<c>prefers-contrast: more</c>). Known once a
    /// scheme has been applied in a browser; false before that and when there is no browser.
    /// </summary>
    bool SystemPrefersMoreContrast { get; }

    /// <summary>The contrast level the seeded scheme was actually computed at, after following the system.</summary>
    double EffectiveContrast { get; }

    /// <summary>Raised whenever any of the above changes.</summary>
    event EventHandler? Changed;

    /// <summary>Switches theme pack. Null selects the built-in Basic.</summary>
    Task SetPackAsync(string? pack);

    /// <summary>Switches the colour scheme.</summary>
    Task SetModeAsync(ShinyThemeMode mode);

    /// <summary>
    /// Replaces the token overrides wholesale. Pass null or an empty map to drop back to the pack's
    /// own values.
    /// </summary>
    Task SetOverridesAsync(IReadOnlyDictionary<string, string>? tokens);

    /// <summary>Overrides one token, leaving the rest alone. A null value removes it.</summary>
    Task SetOverrideAsync(string token, string? value);

    /// <summary>
    /// Computes a full Material 3 colour scheme from one seed colour - light AND dark - and applies it
    /// over whichever pack is linked. Dark mode keeps working: both schemes are injected as one
    /// managed stylesheet keyed on the same classes and media query the packs use.
    /// </summary>
    /// <param name="seedHex">The seed, <c>#RRGGBB</c>.</param>
    /// <param name="variant">How the seed is spread over the palettes.</param>
    /// <param name="contrast">-1 (reduced) .. 0 (standard) .. 0.5 (medium) .. 1 (high).</param>
    /// <param name="pinContrast">
    /// False (the default) follows the system: when it asks for more contrast the scheme is computed at
    /// no less than 0.5, and recomputed live when the setting changes. True uses
    /// <paramref name="contrast"/> exactly.
    /// </param>
    /// <exception cref="FormatException">The seed is not a hex colour.</exception>
    Task SetSchemeAsync(string seedHex, SchemeVariant variant = SchemeVariant.TonalSpot, double contrast = 0, bool pinContrast = false);

    /// <summary>Removes the seeded scheme; the pack's own palette applies again.</summary>
    Task ClearSchemeAsync();

    /// <summary>Back to the built-in theme, the system scheme, no seeded scheme and no overrides.</summary>
    Task ResetAsync();
}

using System.Globalization;
using System.Text;

namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// A complete colour scheme computed from one seed colour: every Material 3 role plus Shiny's status
/// families, for light or dark, at a contrast level.
/// </summary>
/// <remarks>
/// This is what <see cref="IShinyThemeService.SetSchemeAsync"/> applies. It is public so an app can
/// compute a scheme without applying it - to preview swatches, or to write a pack's palette.
/// </remarks>
public sealed class ShinyColorScheme
{
    ShinyColorScheme(string seed, SchemeVariant variant, double contrast, bool isDark, IReadOnlyDictionary<string, string> roles)
    {
        this.Seed = seed;
        this.Variant = variant;
        this.Contrast = contrast;
        this.IsDark = isDark;
        this.Roles = roles;
    }

    /// <summary>The seed, normalised to <c>#RRGGBB</c>.</summary>
    public string Seed { get; }
    public SchemeVariant Variant { get; }

    /// <summary>-1 (reduced) .. 0 (standard) .. 0.5 (medium) .. 1 (high).</summary>
    public double Contrast { get; }
    public bool IsDark { get; }

    /// <summary>
    /// Role name (the CSS suffix: <c>primary</c>, <c>on-primary-container</c>, <c>surface-dim</c>, …)
    /// to <c>#RRGGBB</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> Roles { get; }

    public string this[string role] => this.Roles[role];


    /// <summary>Builds the scheme. Throws <see cref="FormatException"/> for a seed that is not a hex colour.</summary>
    public static ShinyColorScheme Create(string seedHex, SchemeVariant variant = SchemeVariant.TonalSpot, double contrast = 0, bool isDark = false)
    {
        var source = Hct.FromHex(seedHex);
        var level = Math.Clamp(contrast, -1.0, 1.0);
        var scheme = new DynamicScheme(source, variant, isDark, level);

        var roles = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var role in MaterialRoles.All)
            roles[role.Name] = role.GetHct(scheme).Hex;

        return new ShinyColorScheme(source.Hex, variant, level, isDark, roles);
    }


    /// <summary>
    /// The authoring tokens (<c>--shiny-primary</c>, <c>--shiny-background</c>, …) that correspond to
    /// this scheme, so anything a pack derives from the authoring layer follows the seed too.
    /// </summary>
    public IReadOnlyDictionary<string, string> AuthoringTokens() => new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["background"] = this.Roles["background"],
        ["foreground"] = this.Roles["on-background"],
        ["card"] = this.Roles["surface-container-lowest"],
        ["popover"] = this.Roles["surface-container-low"],
        ["muted"] = this.Roles["surface-container"],
        ["muted-foreground"] = this.Roles["on-surface-variant"],
        ["primary"] = this.Roles["primary"],
        ["primary-foreground"] = this.Roles["on-primary"],
        ["secondary"] = this.Roles["secondary"],
        ["secondary-foreground"] = this.Roles["on-secondary"],
        ["accent"] = this.Roles["tertiary"],
        ["accent-foreground"] = this.Roles["on-tertiary"],
        ["destructive"] = this.Roles["error"],
        ["destructive-foreground"] = this.Roles["on-error"],
        ["success"] = this.Roles["success"],
        ["success-foreground"] = this.Roles["on-success"],
        ["info"] = this.Roles["info"],
        ["info-foreground"] = this.Roles["on-info"],
        ["warning"] = this.Roles["warning"],
        ["warning-foreground"] = this.Roles["on-warning"],
        ["caution"] = this.Roles["caution"],
        ["caution-foreground"] = this.Roles["on-caution"],
        ["critical"] = this.Roles["critical"],
        ["critical-foreground"] = this.Roles["on-critical"],
        ["border"] = this.Roles["outline-variant"],
        ["input"] = this.Roles["outline"],
        ["ring"] = this.Roles["primary"],
        ["shadow-color"] = this.Roles["shadow"]
    };


    /// <summary>
    /// The stylesheet that applies a light and a dark scheme over whatever theme is linked, keeping
    /// dark mode working: light on <c>:root</c> and <c>.shiny-theme-light</c>, dark on
    /// <c>.shiny-theme-dark</c> and under <c>prefers-color-scheme: dark</c>.
    /// </summary>
    /// <remarks>
    /// Selectors carry an <c>:not(#…)</c> bump (two IDs' worth) so the scheme beats a pack linked
    /// later and the generic increase-contrast widening in shiny-theme.css (one ID's worth) - the
    /// scheme was already computed at the contrast it should have.
    /// </remarks>
    public static string ToCss(ShinyColorScheme light, ShinyColorScheme dark)
    {
        const string bump = ":not(#shiny-scheme):not(#shiny-scheme-)";
        var sb = new StringBuilder();

        sb.Append("/* Shiny seeded scheme: ").Append(light.Seed).Append(' ').Append(light.Variant)
          .Append(" contrast ").Append(light.Contrast.ToString("0.##", CultureInfo.InvariantCulture)).AppendLine(" */");

        sb.Append(":root").Append(bump).Append(", .shiny-theme-light").Append(bump).AppendLine(" {");
        AppendTokens(sb, light, "    ");
        sb.AppendLine("}");

        sb.Append(":root.shiny-theme-dark").Append(bump).Append(", .shiny-theme-dark").Append(bump).AppendLine(" {");
        AppendTokens(sb, dark, "    ");
        sb.AppendLine("}");

        sb.AppendLine("@media (prefers-color-scheme: dark) {");
        sb.Append("    :root:not(.shiny-theme-light)").Append(bump).AppendLine(" {");
        AppendTokens(sb, dark, "        ");
        sb.AppendLine("    }");
        sb.AppendLine("}");

        return sb.ToString();
    }


    static void AppendTokens(StringBuilder sb, ShinyColorScheme scheme, string indent)
    {
        foreach (var (name, value) in scheme.AuthoringTokens())
            sb.Append(indent).Append("--shiny-").Append(name).Append(": ").Append(value).AppendLine(";");

        foreach (var (name, value) in scheme.Roles)
            sb.Append(indent).Append("--shiny-color-").Append(name).Append(": ").Append(value).AppendLine(";");
    }
}

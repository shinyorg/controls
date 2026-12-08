namespace Shiny.Maui.Controls.Themes;

/// <summary>What a surface is made of.</summary>
public enum MaterialKind
{
    /// <summary>An opaque fill.</summary>
    Solid,

    /// <summary>
    /// An opaque fill from the tonal surface-container ramp — M3's tonal elevation, where depth is a
    /// lighter (light scheme) or tinted (dark scheme) surface rather than a shadow. Painted like Solid.
    /// </summary>
    Tonal,

    /// <summary>A translucent pane that blurs, saturates and lights whatever is behind it.</summary>
    Glass,
}

/// <summary>The weight of a glass material. On Apple platforms each maps to the native glass style.</summary>
public enum GlassStyle
{
    /// <summary>The system's own weight for bars and controls: blurred enough to read on anything.</summary>
    Regular,

    /// <summary>Thin and very transparent — for media overlays, where the content behind is the point.</summary>
    Clear,

    /// <summary>Regular glass washed with a colour, for a prominent action.</summary>
    Tinted,
}

/// <summary>The surface roles a theme gives a material to. Controls declare which one they are.</summary>
public enum MaterialRole
{
    /// <summary>Tab bars, toolbars, navigation bars.</summary>
    Bar,

    /// <summary>Floating panels, bottom sheets, dialogs.</summary>
    Sheet,

    /// <summary>Menus, tooltips, autocomplete lists, toasts.</summary>
    Popover,

    /// <summary>Cards.</summary>
    Card,

    /// <summary>Buttons, chips, switch and slider thumbs, segmented selection.</summary>
    Control,

    /// <summary>The dimming layer behind a modal.</summary>
    Scrim,
}


/// <summary>
/// A resolved surface material: exactly what one role looks like in one scheme.
/// </summary>
/// <remarks>
/// <para>This is the value a theme publishes under <c>ShinyThemeKeys.Material.{Role}</c>, one per scheme,
/// so a light/dark flip or a theme swap hands every surface a new recipe through the ordinary dynamic
/// resource mechanism. Colours are concrete here; a theme states its materials as
/// <see cref="MaterialSpec"/>s (role names and alphas) and they are resolved against the scheme.</para>
/// <para>Renderers read what they can honour and ignore the rest — UIKit's glass has its own blur and
/// specular, so <see cref="Blur"/> and <see cref="Specular"/> only steer the platforms where Shiny draws
/// the glass itself. Every renderer honours <see cref="Kind"/>, <see cref="Background"/> and
/// <see cref="Reduced"/>.</para>
/// </remarks>
public sealed record MaterialRecipe
{
    /// <summary>What the surface is made of.</summary>
    public MaterialKind Kind { get; init; }

    /// <summary>The glass weight, when <see cref="Kind"/> is <see cref="MaterialKind.Glass"/>.</summary>
    public GlassStyle Style { get; init; }

    /// <summary>The fill for solid/tonal; the translucent wash laid over the backdrop for glass.</summary>
    public required Microsoft.Maui.Graphics.Color Background { get; init; }

    /// <summary>The colour of <see cref="GlassStyle.Tinted"/> glass. Null uses the system's tint.</summary>
    public Microsoft.Maui.Graphics.Color? Tint { get; init; }

    /// <summary>Backdrop blur radius, in device-independent units. 0 for solid.</summary>
    public double Blur { get; init; }

    /// <summary>Backdrop saturation multiplier. 1 leaves the backdrop's colour alone.</summary>
    public double Saturation { get; init; } = 1;

    /// <summary>0..1: strength of the highlight along the lit (top-left) edge.</summary>
    public double Specular { get; init; }

    /// <summary>0..1: opacity of the thin light stroke round the edge.</summary>
    public double Rim { get; init; }

    /// <summary>0..1: edge lensing strength, where the platform can bend the backdrop. 0 is none.</summary>
    public double Refraction { get; init; }

    /// <summary>The elevation level (0–5) of the drop shadow the surface casts.</summary>
    public int ShadowLevel { get; init; }

    /// <summary>The opaque colour painted instead of glass under reduce-transparency.</summary>
    public required Microsoft.Maui.Graphics.Color Reduced { get; init; }

    /// <summary>Whether the surface responds to touch with the glass press response (swell / light).</summary>
    public bool Interactive { get; init; }

    /// <summary>True for glass.</summary>
    public bool IsGlass => this.Kind == MaterialKind.Glass;

    /// <summary>The colour a renderer that cannot sample the backdrop should paint: the reduced solid for glass, the fill otherwise.</summary>
    public Microsoft.Maui.Graphics.Color SolidFill => this.IsGlass ? this.Reduced : this.Background;

    /// <summary>This recipe as it must render under the OS reduce-transparency setting.</summary>
    public MaterialRecipe ForReducedTransparency() => this.IsGlass
        ? this with { Kind = MaterialKind.Solid, Background = this.Reduced, Blur = 0, Saturation = 1, Refraction = 0, Specular = 0 }
        : this;

    /// <summary>
    /// This recipe as it must render under the OS increase-contrast setting: a rim of at least 0.6 and
    /// a wash of at least 85% opacity, so the surface's edge and the text on it both survive.
    /// </summary>
    public MaterialRecipe ForIncreasedContrast() => this.IsGlass
        ? this with
        {
            Rim = Math.Max(this.Rim, 0.6),
            Background = this.Background.WithAlpha(Math.Max(this.Background.Alpha, 0.85f))
        }
        : this;
}


/// <summary>
/// A material as a theme states it: in terms of colour <em>roles</em>, resolved into a
/// <see cref="MaterialRecipe"/> for each scheme.
/// </summary>
/// <remarks>
/// Role names are <c>ShinyThemeKeys.Color</c> names (<c>"SurfaceContainer"</c>, <c>"Primary"</c>). Stating
/// a material this way is what lets one definition serve light and dark, any seed, and any contrast
/// level — the glass wash over a light surface and over a dark one are the same spec.
/// </remarks>
public sealed record MaterialSpec
{
    public MaterialKind Kind { get; init; }
    public GlassStyle Style { get; init; }

    /// <summary>The role whose colour fills a solid surface, or washes a glass one.</summary>
    public string BackgroundRole { get; init; } = "SurfaceContainer";

    /// <summary>Opacity applied to <see cref="BackgroundRole"/>. 1 for solid; the wash strength for glass.</summary>
    public double BackgroundAlpha { get; init; } = 1;

    /// <summary>The role tinting <see cref="GlassStyle.Tinted"/> glass, or null.</summary>
    public string? TintRole { get; init; }

    /// <summary>Opacity of the tint.</summary>
    public double TintAlpha { get; init; } = 0.5;

    public double Blur { get; init; }
    public double Saturation { get; init; } = 1;
    public double Specular { get; init; }
    public double Rim { get; init; }
    public double Refraction { get; init; }
    public int ShadowLevel { get; init; }

    /// <summary>The role painted under reduce-transparency. Defaults to <see cref="BackgroundRole"/>, opaque.</summary>
    public string? ReducedRole { get; init; }

    public bool Interactive { get; init; }

    /// <summary>An opaque fill of <paramref name="role"/>.</summary>
    public static MaterialSpec Solid(string role, int shadowLevel = 0) => new()
    {
        Kind = MaterialKind.Solid,
        BackgroundRole = role,
        ShadowLevel = shadowLevel
    };

    /// <summary>A tonal-elevation fill of <paramref name="role"/> (a surface-container step), no shadow.</summary>
    public static MaterialSpec Tonal(string role) => new()
    {
        Kind = MaterialKind.Tonal,
        BackgroundRole = role
    };

    /// <summary>
    /// Glass of the given weight, with Shiny's default optics for it. Adjust with <c>with { … }</c>.
    /// </summary>
    public static MaterialSpec Glass(GlassStyle style = GlassStyle.Regular, string washRole = "Surface") => style switch
    {
        GlassStyle.Clear => new()
        {
            Kind = MaterialKind.Glass, Style = style, BackgroundRole = washRole, BackgroundAlpha = 0.18,
            Blur = 10, Saturation = 1.5, Specular = 0.6, Rim = 0.45, Refraction = 0.25,
            ReducedRole = "SurfaceContainer"
        },
        GlassStyle.Tinted => new()
        {
            Kind = MaterialKind.Glass, Style = style, BackgroundRole = "Primary", BackgroundAlpha = 0.45,
            TintRole = "Primary", TintAlpha = 0.55,
            Blur = 20, Saturation = 1.8, Specular = 0.5, Rim = 0.4, Refraction = 0.15,
            ReducedRole = "Primary"
        },
        _ => new()
        {
            Kind = MaterialKind.Glass, Style = style, BackgroundRole = washRole, BackgroundAlpha = 0.55,
            Blur = 24, Saturation = 1.8, Specular = 0.5, Rim = 0.35, Refraction = 0.15,
            ReducedRole = "SurfaceContainer"
        },
    };

    /// <summary>A dimming layer of <paramref name="role"/> at <paramref name="alpha"/>.</summary>
    public static MaterialSpec Dim(string role = "Scrim", double alpha = 0.32) => new()
    {
        Kind = MaterialKind.Solid,
        BackgroundRole = role,
        BackgroundAlpha = alpha,
        ReducedRole = role
    };

    /// <summary>Resolves this spec against a set of resolved colour roles.</summary>
    public MaterialRecipe Resolve(Func<string, Microsoft.Maui.Graphics.Color> role)
    {
        var background = role(this.BackgroundRole);
        var reduced = role(this.ReducedRole ?? this.BackgroundRole);

        // A dimming layer stays translucent under reduce-transparency - it is not a material, and an
        // opaque scrim would hide the page the modal belongs to.
        var reducedAlpha = this.Kind == MaterialKind.Glass ? 1f : (float)this.BackgroundAlpha;

        return new MaterialRecipe
        {
            Kind = this.Kind,
            Style = this.Style,
            Background = background.WithAlpha((float)Math.Clamp(this.BackgroundAlpha, 0, 1)),
            Tint = this.TintRole is null ? null : role(this.TintRole).WithAlpha((float)Math.Clamp(this.TintAlpha, 0, 1)),
            Blur = this.Kind == MaterialKind.Glass ? this.Blur : 0,
            Saturation = this.Saturation,
            Specular = this.Specular,
            Rim = this.Rim,
            Refraction = this.Refraction,
            ShadowLevel = Math.Clamp(this.ShadowLevel, 0, 5),
            Reduced = reduced.WithAlpha(reducedAlpha),
            Interactive = this.Interactive
        };
    }
}

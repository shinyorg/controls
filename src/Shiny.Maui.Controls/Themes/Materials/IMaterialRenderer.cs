namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// Draws a glass <see cref="MaterialRecipe"/> behind a view, natively.
/// </summary>
/// <remarks>
/// <para>The core package ships one renderer per platform it has a build for (iOS, Android, Windows).
/// Another package registers its own with <see cref="ShinyMaterial.RegisterRenderer"/> — the Desktop
/// add-on does for macOS AppKit — and the most recently registered renderer whose
/// <see cref="Supports"/> includes <see cref="MaterialRendering.Backdrop"/> wins, so an app can also
/// replace a built-in one.</para>
/// <para>A renderer only does what needs the platform: sampling and blurring the backdrop, and whatever
/// of the wash and rim it can draw natively. It declares up front what it will draw
/// (<see cref="Supports"/>), and <see cref="ShinyMaterial"/> paints the rest from shared code — a
/// translucent wash on the view's background, a gradient rim on a <c>Border</c>'s stroke — so every
/// platform gets the same look for the parts it cannot do natively. The shared painting happens
/// <em>before</em> <see cref="Apply"/>: setting a MAUI property re-runs the handler's mapper, which would
/// paint over anything the renderer had already put on the native view.</para>
/// </remarks>
public interface IMaterialRenderer
{
    /// <summary>
    /// What this renderer will draw for <paramref name="recipe"/> on <paramref name="host"/> right now,
    /// or <see cref="MaterialRendering.None"/> when it cannot (an OS version check, a disabled system
    /// blur). Called before every render. Must include <see cref="MaterialRendering.Backdrop"/> to be
    /// chosen at all.
    /// </summary>
    MaterialRendering Supports(VisualElement host, MaterialRecipe recipe);

    /// <summary>
    /// Attaches or updates the native glass behind <paramref name="host"/>. Must be idempotent: it is
    /// called again on every theme change, resize and handler change, and must reuse what it attached.
    /// Called with no platform view yet is fine — return, and the handler change calls again.
    /// </summary>
    void Apply(VisualElement host, MaterialRecipe recipe, MaterialShape shape);

    /// <summary>Takes the native glass back off. A host that never had any is left alone.</summary>
    void Remove(VisualElement host);
}


/// <summary>What an <see cref="IMaterialRenderer"/> drew.</summary>
[Flags]
public enum MaterialRendering
{
    /// <summary>Nothing — the renderer declined after all.</summary>
    None = 0,

    /// <summary>The backdrop behind the view is sampled and blurred (real glass, not a translucent fill).</summary>
    Backdrop = 1,

    /// <summary>The renderer painted the tint wash itself; the view's own background goes transparent.</summary>
    Wash = 2,

    /// <summary>The renderer drew the edge light; no gradient rim is added to the view's stroke.</summary>
    Rim = 4,
}


/// <summary>The outline a material is drawn in.</summary>
/// <param name="CornerRadius">Uniform corner radius, ignored for a capsule.</param>
/// <param name="Capsule">Ends that are semicircles whatever the height.</param>
public readonly record struct MaterialShape(double CornerRadius, bool Capsule);

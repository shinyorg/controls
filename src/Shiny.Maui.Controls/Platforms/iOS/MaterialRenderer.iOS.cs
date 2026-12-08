using Shiny.Maui.Controls.Infrastructure;
using UIKit;

namespace Shiny.Maui.Controls.Themes;

static partial class PlatformMaterialRenderer
{
    static readonly IMaterialRenderer instance = new AppleGlassRenderer();

    private static partial IMaterialRenderer? PlatformInstance() => instance;
}


/// <summary>
/// iOS glass: the system's own glass on iOS 26+, a system blur material below it.
/// </summary>
/// <remarks>
/// <para>On iOS 26 this is <see cref="GlassSurface"/> — a real <c>UIGlassEffect</c> behind the view,
/// regular or clear, tinted for <see cref="GlassStyle.Tinted"/>, interactive when the recipe says so.
/// UIKit draws the wash, the edge light and the press response itself, so the renderer claims all of
/// them and the view's own background goes transparent.</para>
/// <para>Below iOS 26 the closest native thing is a <c>UIBlurEffect</c> system material: regular glass
/// maps to <c>systemMaterial</c>, clear to <c>systemUltraThinMaterial</c>, tinted to
/// <c>systemThinMaterial</c> with the tint as the wash. It blurs the real backdrop but has no edge light,
/// so the rim comes from shared code.</para>
/// <para>Neighbouring glass does not merge (<c>UIGlassContainerEffect</c>): that needs the panes to share
/// one container view, which a MAUI layout does not give us without re-parenting native views.</para>
/// </remarks>
sealed class AppleGlassRenderer : IMaterialRenderer
{
    public MaterialRendering Supports(VisualElement host, MaterialRecipe recipe)
    {
        if (!recipe.IsGlass)
            return MaterialRendering.None;

        return GlassSurface.IsSupported
            ? MaterialRendering.Backdrop | MaterialRendering.Wash | MaterialRendering.Rim
            : MaterialRendering.Backdrop | MaterialRendering.Wash;
    }

    public void Apply(VisualElement host, MaterialRecipe recipe, MaterialShape shape)
    {
        if (GlassSurface.IsSupported)
        {
            var tint = recipe.Style == GlassStyle.Tinted ? recipe.Tint ?? recipe.Background : null;
            GlassSurface.Apply(host, new GlassSurfaceOptions(
                Clear: recipe.Style == GlassStyle.Clear,
                Tint: tint,
                CornerRadius: shape.CornerRadius,
                Capsule: shape.Capsule,
                Interactive: recipe.Interactive
            ));
            return;
        }

        var style = recipe.Style switch
        {
            GlassStyle.Clear => UIBlurEffectStyle.SystemUltraThinMaterial,
            GlassStyle.Tinted => UIBlurEffectStyle.SystemThinMaterial,
            _ => UIBlurEffectStyle.SystemMaterial
        };

        // The system material already carries its own light/dark tint, so the theme's wash goes on
        // at reduced strength - at full strength the two stack into an opaque slab.
        var wash = recipe.Style == GlassStyle.Tinted
            ? recipe.Tint ?? recipe.Background
            : recipe.Background.WithAlpha(recipe.Background.Alpha * 0.4f);

        GlassSurface.ApplyBlur(host, style, wash, shape.CornerRadius, shape.Capsule);
    }

    public void Remove(VisualElement host) => GlassSurface.Remove(host);
}

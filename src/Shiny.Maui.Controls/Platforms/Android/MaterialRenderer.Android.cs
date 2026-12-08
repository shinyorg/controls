using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using Shiny.Maui.Controls.Infrastructure;
using AView = Android.Views.View;

namespace Shiny.Maui.Controls.Themes;

static partial class PlatformMaterialRenderer
{
    static readonly IMaterialRenderer instance = new AndroidGlassRenderer();

    private static partial IMaterialRenderer? PlatformInstance() => instance;
}


/// <summary>
/// Android glass, drawn by Shiny: a live blurred copy of the backdrop (<see cref="BackdropBlurLayer"/>)
/// with the recipe's wash laid over it, and on Android 13+ an AGSL shader for saturation, the specular
/// edge and edge lensing.
/// </summary>
/// <remarks>
/// <para>Android 12 (API 31) is the floor: that is where <c>RenderEffect</c> arrives. Below it the
/// renderer declines and the material layer paints a translucent fill with a rim — a static
/// pre-blurred snapshot was considered and rejected, because it goes stale the moment the content
/// behind it scrolls.</para>
/// <para>The capture costs a draw of the parent per frame at quarter resolution. That is why only
/// glass surfaces get it, and why a recipe's blur is applied to the downscaled capture rather than to
/// a full-resolution one.</para>
/// <para>The rim is not drawn here: the layer is inset by the host's stroke width so the shared
/// gradient rim on the <c>Border</c>'s stroke stays visible around it.</para>
/// </remarks>
sealed class AndroidGlassRenderer : IMaterialRenderer
{
    readonly ConditionalWeakTable<AView, object> layers = new();

    public MaterialRendering Supports(VisualElement host, MaterialRecipe recipe)
        => recipe.IsGlass && OperatingSystem.IsAndroidVersionAtLeast(31)
            ? MaterialRendering.Backdrop | MaterialRendering.Wash
            : MaterialRendering.None;

    public void Apply(VisualElement host, MaterialRecipe recipe, MaterialShape shape)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31) || host.Handler?.PlatformView is not AView native)
            return;

        this.ApplyLayer(host, native, recipe, shape);
    }

    [SupportedOSPlatform("android31.0")]
    void ApplyLayer(VisualElement host, AView native, MaterialRecipe recipe, MaterialShape shape)
    {
        BackdropBlurLayer layer;
        if (this.layers.TryGetValue(native, out var existing))
        {
            layer = (BackdropBlurLayer)existing;
        }
        else
        {
            layer = new BackdropBlurLayer(native);
            layer.Attach();
            this.layers.Add(native, layer);
        }

        var inset = host is Border border ? (float)Math.Max(0, border.StrokeThickness) : 0f;
        var corner = shape.Capsule ? 99999f : (float)shape.CornerRadius;

        var wash = recipe.Style == GlassStyle.Tinted ? recipe.Tint ?? recipe.Background : recipe.Background;
        wash.ToRgba(out var r, out var g, out var b, out var a);
        var argb = (a << 24) | (r << 16) | (g << 8) | b;

        var optics = new BackdropOptics(
            (float)recipe.Saturation,
            (float)Math.Clamp(recipe.Specular, 0, 1),
            (float)Math.Clamp(recipe.Refraction, 0, 1));

        layer.Configure((float)recipe.Blur, corner, inset, argb, optics);
    }

    public void Remove(VisualElement host)
    {
        if (host.Handler?.PlatformView is not AView native || !this.layers.TryGetValue(native, out var existing))
            return;

        this.layers.Remove(native);
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            ((BackdropBlurLayer)existing).Detach();
    }
}

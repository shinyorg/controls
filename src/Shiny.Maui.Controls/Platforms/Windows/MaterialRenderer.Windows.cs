using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinShapes = Microsoft.UI.Xaml.Shapes;

namespace Shiny.Maui.Controls.Themes;

static partial class PlatformMaterialRenderer
{
    static readonly IMaterialRenderer instance = new WindowsAcrylicRenderer();

    private static partial IMaterialRenderer? PlatformInstance() => instance;
}


/// <summary>
/// Windows glass: WinUI's in-app <see cref="AcrylicBrush"/> — a live blur of the app content behind the
/// view, tinted with the recipe's wash.
/// </summary>
/// <remarks>
/// <para>MAUI draws a <c>Border</c> on Windows as a <c>ContentPanel</c> whose fill is a XAML
/// <see cref="WinShapes.Path"/> (that is what gives it rounded corners), so the acrylic goes on that
/// path's <c>Fill</c>; any other host is a <see cref="Panel"/> and takes it as its <c>Background</c>.
/// The stroke stays MAUI's, so the shared gradient rim shows over the acrylic.</para>
/// <para>Acrylic has no refraction and no specular. Windows itself turns acrylic into its solid
/// fallback colour when "Transparency effects" is off, on battery saver, or in a contrast theme — the
/// fallback is the recipe's reduced colour, so that matches what the material layer paints under
/// reduce transparency.</para>
/// </remarks>
sealed class WindowsAcrylicRenderer : IMaterialRenderer
{
    readonly ConditionalWeakTable<FrameworkElement, object> applied = new();

    public MaterialRendering Supports(VisualElement host, MaterialRecipe recipe)
        => recipe.IsGlass ? MaterialRendering.Backdrop | MaterialRendering.Wash : MaterialRendering.None;

    public void Apply(VisualElement host, MaterialRecipe recipe, MaterialShape shape)
    {
        if (host.Handler?.PlatformView is not FrameworkElement native)
            return;

        var tint = recipe.Style == GlassStyle.Tinted ? recipe.Tint ?? recipe.Background : recipe.Background;
        var brush = new AcrylicBrush
        {
            TintColor = ToWindows(tint.WithAlpha(1f)),
            TintOpacity = Math.Clamp(tint.Alpha, 0f, 1f),

            // Luminosity is what keeps text readable over a bright backdrop; tie it to the wash so a
            // clear recipe stays clear.
            TintLuminosityOpacity = Math.Clamp(tint.Alpha * 0.9, 0, 1),
            FallbackColor = ToWindows(recipe.Reduced)
        };

        if (!SetFill(native, brush))
            return;

        this.applied.AddOrUpdate(native, brush);
    }

    public void Remove(VisualElement host)
    {
        if (host.Handler?.PlatformView is not FrameworkElement native || !this.applied.TryGetValue(native, out _))
            return;

        this.applied.Remove(native);

        // Hand the fill back to MAUI: re-mapping Background repaints it from the virtual view.
        host.Handler?.UpdateValue(nameof(IView.Background));
    }

    static bool SetFill(FrameworkElement native, Microsoft.UI.Xaml.Media.Brush brush)
    {
        if (native is Panel panel)
        {
            var path = panel.Children.OfType<WinShapes.Path>().FirstOrDefault();
            if (path is not null)
                path.Fill = brush;
            else
                panel.Background = brush;
            return true;
        }

        if (native is Control control)
        {
            control.Background = brush;
            return true;
        }

        return false;
    }

    static Windows.UI.Color ToWindows(Microsoft.Maui.Graphics.Color color)
    {
        color.ToRgba(out var r, out var g, out var b, out var a);
        return Windows.UI.Color.FromArgb(a, r, g, b);
    }
}

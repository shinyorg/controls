using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// A material renderer that claims to sample the backdrop and draw everything itself — what the iOS 26
/// system glass does. The test host is plain net11.0, which has no native renderer, so without this
/// every consequence of real glass (a transparent fill, no shadow, content under the bar) is unreachable.
/// </summary>
sealed class FakeGlassRenderer : IMaterialRenderer
{
    public int Applied { get; private set; }

    public MaterialRendering Supports(VisualElement host, MaterialRecipe recipe)
        => recipe.IsGlass ? MaterialRendering.Backdrop | MaterialRendering.Wash | MaterialRendering.Rim : MaterialRendering.None;

    public void Apply(VisualElement host, MaterialRecipe recipe, MaterialShape shape) => this.Applied++;

    public void Remove(VisualElement host)
    {
    }

    /// <summary>Registers one for the duration of the returned scope.</summary>
    public static IDisposable Install(out FakeGlassRenderer renderer)
    {
        var r = new FakeGlassRenderer();
        ShinyMaterial.RegisterRenderer(r);
        renderer = r;
        return new Scope(r);
    }

    sealed class Scope(FakeGlassRenderer renderer) : IDisposable
    {
        public void Dispose() => ShinyMaterial.UnregisterRenderer(renderer);
    }
}

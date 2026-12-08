using Android.Animation;
using Android.App;
using Android.Content;

namespace Shiny.Maui.Controls.Themes;

public static partial class ShinyThemeManager
{
    static ContrastListener? contrastListener;

    /// <remarks>
    /// <para>Contrast: Android 14 added a real contrast level (Settings → Accessibility → Colour and
    /// motion → Contrast: standard, medium, high), exposed as <c>UiModeManager.getContrast()</c> on the
    /// same -1…1 scale the M3 schemes use, so it is passed straight through. The older "high contrast
    /// text" switch is not public API.</para>
    /// <para>Reduce motion: there is no such setting, but "Remove animations" sets the animator duration
    /// scale to 0, which <c>ValueAnimator.areAnimatorsEnabled()</c> reports.</para>
    /// <para>Reduce transparency: Android has no equivalent, so it is always false here. The glass
    /// renderer separately falls back to a solid when cross-window blur is disabled (battery saver,
    /// low-end devices).</para>
    /// </remarks>
    private static partial ShinyThemeEnvironment PlatformReadEnvironment()
    {
        var context = Android.App.Application.Context;
        var contrast = 0.0;
        if (OperatingSystem.IsAndroidVersionAtLeast(34) && context.GetSystemService(Context.UiModeService) is UiModeManager ui)
            contrast = ui.Contrast;

        var reduceMotion = OperatingSystem.IsAndroidVersionAtLeast(26) && !ValueAnimator.AreAnimatorsEnabled();

        return new ShinyThemeEnvironment(
            IncreaseContrast: contrast >= 0.5,
            ReduceTransparency: false,
            ReduceMotion: reduceMotion,
            SystemContrastLevel: contrast
        );
    }

    static partial void PlatformObserveEnvironment(Action changed)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(34))
            return;

        var context = Android.App.Application.Context;
        if (context.GetSystemService(Context.UiModeService) is not UiModeManager ui || context.MainExecutor is not { } executor)
            return;

        contrastListener = new ContrastListener(changed);
        ui.AddContrastChangeListener(executor, contrastListener);
    }

    /// <summary>A framework (<c>android.*</c>) interface, so there are no desugared default methods to cover.</summary>
    sealed class ContrastListener(Action changed) : Java.Lang.Object, UiModeManager.IContrastChangeListener
    {
        public void OnContrastChanged(float contrast) => changed();
    }
}


static partial class SystemAccent
{
    /// <summary>
    /// Material You: the five system palettes at tone 500. Android 12 (API 31) and up; null below.
    /// </summary>
    private static partial SchemeSeeds? PlatformRead()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31))
            return null;

        var context = Android.App.Application.Context;
        Microsoft.Maui.Graphics.Color Read(int id) => Microsoft.Maui.Graphics.Color.FromUint((uint)context.GetColor(id));

        return new SchemeSeeds
        {
            Primary = Read(Android.Resource.Color.SystemAccent1500),
            Secondary = Read(Android.Resource.Color.SystemAccent2500),
            Tertiary = Read(Android.Resource.Color.SystemAccent3500),
            Neutral = Read(Android.Resource.Color.SystemNeutral1500),
            NeutralVariant = Read(Android.Resource.Color.SystemNeutral2500)
        };
    }
}

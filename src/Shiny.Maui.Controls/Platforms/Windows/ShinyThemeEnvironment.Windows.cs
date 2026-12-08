using Windows.UI.ViewManagement;

namespace Shiny.Maui.Controls.Themes;

public static partial class ShinyThemeManager
{
    static UISettings? uiSettings;
    static AccessibilitySettings? accessibilitySettings;

    static UISettings Ui => uiSettings ??= new UISettings();

    static AccessibilitySettings Accessibility => accessibilitySettings ??= new AccessibilitySettings();

    /// <remarks>
    /// A Windows contrast theme replaces the palette wholesale, so it maps to the highest contrast
    /// level rather than merely "increased". "Transparency effects" off is
    /// <c>AdvancedEffectsEnabled</c> false — the switch that also turns off acrylic and Mica system-wide.
    /// </remarks>
    private static partial ShinyThemeEnvironment PlatformReadEnvironment()
    {
        var high = Accessibility.HighContrast;
        return new ShinyThemeEnvironment(
            IncreaseContrast: high,
            ReduceTransparency: !Ui.AdvancedEffectsEnabled,
            ReduceMotion: !Ui.AnimationsEnabled,
            SystemContrastLevel: high ? 1 : 0
        );
    }

    static partial void PlatformObserveEnvironment(Action changed)
    {
        // "Animation effects" has a change event only from Windows 10 21H2 (10.0.20348); below that the
        // setting is read each time the theme is applied.
        Ui.AdvancedEffectsEnabledChanged += (_, _) => changed();
        Accessibility.HighContrastChanged += (_, _) => changed();
    }
}


static partial class SystemAccent
{
    private static partial SchemeSeeds? PlatformRead()
    {
        var accent = new UISettings().GetColorValue(UIColorType.Accent);
        return new SchemeSeeds { Primary = Microsoft.Maui.Graphics.Color.FromRgb(accent.R, accent.G, accent.B) };
    }
}

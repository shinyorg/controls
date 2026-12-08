namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// The OS accessibility settings a theme renders differently under.
/// </summary>
/// <param name="IncreaseContrast">
/// iOS "Increase Contrast" (Darker System Colors), Windows contrast themes, Android 14+ contrast
/// above standard. Raises the theme's contrast level to at least 0.5 unless the theme pins it.
/// </param>
/// <param name="ReduceTransparency">
/// iOS "Reduce Transparency", Windows "Transparency effects" off. Every glass recipe renders as its
/// reduced solid.
/// </param>
/// <param name="ReduceMotion">
/// iOS "Reduce Motion", Windows "Animation effects" off, Android animator scale 0. Springs collapse to
/// the effects-fast spring and durations to short1.
/// </param>
/// <param name="SystemContrastLevel">
/// A contrast level the OS states as a number (Android 14+ <c>UiModeManager.getContrast()</c>, -1…1).
/// 0 where the OS has no such setting.
/// </param>
public readonly record struct ShinyThemeEnvironment(
    bool IncreaseContrast = false,
    bool ReduceTransparency = false,
    bool ReduceMotion = false,
    double SystemContrastLevel = 0);


/// <summary>
/// Supplies <see cref="ShinyThemeEnvironment"/> where the core package cannot read it itself — the
/// maui-labs AppKit and GTK heads, or a test. Register with
/// <see cref="ShinyThemeManager.SetEnvironmentSource"/>.
/// </summary>
public interface IThemeEnvironmentSource
{
    /// <summary>The current settings.</summary>
    ShinyThemeEnvironment Read();

    /// <summary>Raised when any of them changes; the manager re-applies the theme.</summary>
    event EventHandler? Changed;
}

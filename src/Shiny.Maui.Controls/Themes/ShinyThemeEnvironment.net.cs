#if !IOS && !ANDROID && !WINDOWS
namespace Shiny.Maui.Controls.Themes;

public static partial class ShinyThemeManager
{
    /// <summary>
    /// Plain .NET (the maui-labs AppKit and GTK heads, tests) has no OS settings to read here; a host
    /// can supply them with <see cref="SetEnvironmentSource"/>.
    /// </summary>
    private static partial ShinyThemeEnvironment PlatformReadEnvironment() => default;
}


static partial class SystemAccent
{
    private static partial SchemeSeeds? PlatformRead() => null;
}
#endif

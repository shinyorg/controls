#if !IOS && !ANDROID && !WINDOWS
namespace Shiny.Maui.Controls.Themes;

/// <remarks>
/// Plain .NET — the maui-labs GTK head and tests — has no backdrop to sample: GTK4 offers no API for
/// a widget to read what is drawn beneath it. Glass there is the shared translucent wash and rim. The
/// AppKit head gets a native renderer from the Desktop add-on instead.
/// </remarks>
static partial class PlatformMaterialRenderer
{
    private static partial IMaterialRenderer? PlatformInstance() => null;
}
#endif

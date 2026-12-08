namespace Shiny.Maui.Controls.Themes;

/// <summary>Reads the OS accent colour (or palettes) for <see cref="ShinyTheme.FromSystemAccent"/>.</summary>
static partial class SystemAccent
{
    /// <summary>
    /// Overrides the platform answer — for a test, or a head (AppKit, GTK) whose accent the core
    /// package cannot read. Null asks the platform.
    /// </summary>
    internal static Func<SchemeSeeds?>? Override { get; set; }

    public static SchemeSeeds? Read()
    {
        if (Override is { } read)
            return read();

        try
        {
            return PlatformRead();
        }
        catch
        {
            // Dynamic colour is a nicety: a platform call that fails must not take the theme down with it.
            return null;
        }
    }

    private static partial SchemeSeeds? PlatformRead();
}

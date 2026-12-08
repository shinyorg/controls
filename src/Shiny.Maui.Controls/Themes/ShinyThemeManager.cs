using Microsoft.Maui.Handlers;

namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// Applies the active <see cref="IShinyTheme"/> to the running application and keeps it in
/// sync with the OS light/dark appearance and accessibility settings. Controls consume the merged
/// token resources via <c>SetDynamicResource</c>, so swapping the dictionary here restyles the whole
/// control set live — no per-control work required.
/// </summary>
/// <remarks>
/// <para>Besides light/dark, the manager tracks the OS settings a theme renders differently under
/// (<see cref="ShinyThemeEnvironment"/>): increase contrast, reduce transparency and reduce motion.
/// Where the platform notifies — iOS, Windows, Android 14+ for contrast — a change re-applies the
/// theme live; a <see cref="ShinyTheme"/> answers with the dictionary for the new environment, built
/// once and cached. Elsewhere the settings are read when the theme is applied.</para>
/// </remarks>
public static partial class ShinyThemeManager
{
    const string MapperKey = "ShinyThemeApply";

    static ResourceDictionary? applied;
    static bool hookedAppearance;
    static bool hookedHandlers;
    static bool hookedEnvironment;
    static double? contrastOverride;
    static ShinyThemeEnvironment? environmentOverride;
    static IThemeEnvironmentSource? environmentSource;

    /// <summary>The currently selected theme (may not yet be applied if the app has not started).</summary>
    public static IShinyTheme? CurrentTheme { get; private set; }

    /// <summary>Raised after a theme, scheme or environment change has been applied to the application.</summary>
    public static event EventHandler? ThemeApplied;

    /// <summary>
    /// Select the active theme. Safe to call during <c>UseShinyControls</c> (before the app
    /// exists) — application is deferred until startup — or at any time afterwards to switch live.
    /// </summary>
    public static void SetTheme(IShinyTheme theme)
    {
        CurrentTheme = theme;
        if (Application.Current is not null)
            EnsureApplied();
    }

    /// <summary>
    /// Pins the contrast level of every <see cref="ShinyTheme"/> (-1…1), overriding both the theme's
    /// own and the OS increase-contrast setting. Null (the default) lets the theme and OS decide.
    /// </summary>
    public static double? ContrastOverride
    {
        get => contrastOverride;
        set
        {
            contrastOverride = value is { } v ? Math.Clamp(v, -1, 1) : null;
            Reapply();
        }
    }

    /// <summary>The OS accessibility settings the theme is currently rendered for.</summary>
    public static ShinyThemeEnvironment Environment
    {
        get
        {
            if (environmentOverride is { } forced)
                return forced;

            if (environmentSource is not null)
                return environmentSource.Read();

            return PlatformReadEnvironment();
        }
    }

    /// <summary>
    /// Forces the environment, ignoring the OS — for a settings screen that previews "reduce
    /// transparency", or a test. Null goes back to reading the OS.
    /// </summary>
    public static void SetEnvironmentOverride(ShinyThemeEnvironment? environment)
    {
        environmentOverride = environment;
        Reapply();
    }

    /// <summary>
    /// Supplies the environment from somewhere the core package cannot read itself (the Desktop
    /// add-on registers an AppKit source). Its <see cref="IThemeEnvironmentSource.Changed"/> re-applies
    /// the theme.
    /// </summary>
    public static void SetEnvironmentSource(IThemeEnvironmentSource? source)
    {
        if (environmentSource is not null)
            environmentSource.Changed -= OnEnvironmentChanged;

        environmentSource = source;
        if (source is not null)
            source.Changed += OnEnvironmentChanged;

        Reapply();
    }

    /// <summary>Re-reads the OS settings and re-applies the theme. Call when the app learns a setting changed that the platform does not announce.</summary>
    public static void NotifyEnvironmentChanged() => Reapply();

    static void OnEnvironmentChanged(object? sender, EventArgs e) => Reapply();

    static void Reapply()
    {
        var app = Application.Current;
        if (app is null || CurrentTheme is null)
            return;

        // OS notifications arrive on whatever thread the platform likes (Windows raises UISettings
        // events off the UI thread), and swapping merged dictionaries re-resolves every view.
        var dispatcher = TryGetDispatcher(app);
        if (dispatcher is { IsDispatchRequired: true })
            dispatcher.Dispatch(ApplyScheme);
        else
            ApplyScheme();
    }

    static IDispatcher? TryGetDispatcher(Application app)
    {
        try
        {
            return app.Dispatcher;
        }
        catch (InvalidOperationException)
        {
            // An Application built off a dispatcher thread (unit tests) has none to find.
            return null;
        }
    }

    /// <summary>
    /// Applies the theme as the app and its windows get their handlers. Controls bind token resources
    /// at construction; if the dictionary is merged after that, their brushes stay unresolved (which
    /// crashes the Windows stroke mapper).
    /// </summary>
    /// <remarks>
    /// On <see cref="ElementHandler.ElementMapper"/>, not <c>ApplicationHandler.Mapper</c>: that one
    /// only serves MAUI's own backends. The maui-labs AppKit and GTK backends bring application and
    /// window handlers of their own, which chain <see cref="ElementHandler.ElementMapper"/> but not
    /// MAUI's, so a hook there never ran and every token-bound colour stayed unset - a quick entry
    /// card with no fill, text floating on nothing.
    /// </remarks>
    internal static void HookHandlers()
    {
        if (hookedHandlers)
            return;

        hookedHandlers = true;
        ElementHandler.ElementMapper.PrependToMapping(MapperKey, (_, element) =>
        {
            if (element is IApplication or IWindow)
                EnsureApplied();
        });
    }

    /// <summary>
    /// Applies the current theme if the application is available. Invoked at startup once the app
    /// or a window gets its handler (when <see cref="Application.Current"/> is guaranteed) and again
    /// whenever the theme or OS appearance changes.
    /// </summary>
    internal static void EnsureApplied()
    {
        var app = Application.Current;
        if (app is null || CurrentTheme is null)
            return;

        if (!hookedAppearance)
        {
            app.RequestedThemeChanged += (_, _) => ApplyScheme();
            hookedAppearance = true;
        }

        if (!hookedEnvironment)
        {
            hookedEnvironment = true;

            // Best effort: a platform that cannot observe a setting simply never calls back, and the
            // setting is still read every time the theme is applied.
            try
            {
                PlatformObserveEnvironment(Reapply);
            }
            catch
            {
            }
        }

        ApplyScheme();
    }

    static void ApplyScheme()
    {
        var app = Application.Current;
        if (app is null || CurrentTheme is null)
            return;

        var next = app.RequestedTheme == AppTheme.Dark
            ? CurrentTheme.Dark
            : CurrentTheme.Light;

        var merged = app.Resources.MergedDictionaries;
        if (ReferenceEquals(applied, next))
            return;

        if (applied is not null)
            merged.Remove(applied);

        merged.Add(next);
        applied = next;
        ThemeApplied?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Reads the OS settings. Each platform supplies its own; plain .NET reports none.</summary>
    private static partial ShinyThemeEnvironment PlatformReadEnvironment();

    /// <summary>Subscribes to the OS notifications for those settings, where there are any.</summary>
    static partial void PlatformObserveEnvironment(Action changed);
}

using Foundation;
using UIKit;

namespace Shiny.Maui.Controls.Themes;

public static partial class ShinyThemeManager
{
    // Held so the observers live as long as the app; UIKit drops an observer whose token is collected.
    static NSObject[]? environmentObservers;

    /// <remarks>
    /// "Increase Contrast" is <c>DarkerSystemColorsEnabled</c> in UIKit's naming - it is the setting
    /// that makes the system's own colours darker, which is the closest thing iOS has to a contrast level.
    /// </remarks>
    private static partial ShinyThemeEnvironment PlatformReadEnvironment() => new(
        IncreaseContrast: UIAccessibility.DarkerSystemColorsEnabled,
        ReduceTransparency: UIAccessibility.IsReduceTransparencyEnabled,
        ReduceMotion: UIAccessibility.IsReduceMotionEnabled
    );

    static partial void PlatformObserveEnvironment(Action changed)
    {
        // By name: the binding exposes these notification constants inconsistently across versions,
        // and the names are UIKit's stable public API.
        string[] names =
        [
            "UIAccessibilityDarkerSystemColorsStatusDidChangeNotification",
            "UIAccessibilityReduceTransparencyStatusDidChangeNotification",
            "UIAccessibilityReduceMotionStatusDidChangeNotification",
        ];

        environmentObservers = names
            .Select(n => NSNotificationCenter.DefaultCenter.AddObserver(new NSString(n), _ => changed()))
            .ToArray();
    }
}


static partial class SystemAccent
{
    /// <summary>iOS has no user-chosen accent an app can read: the tint colour is the app's own.</summary>
    private static partial SchemeSeeds? PlatformRead() => null;
}

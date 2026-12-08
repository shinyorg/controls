using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using Shiny.Maui.Controls.Media;
using Shiny.Maui.Controls.Themes;

namespace Sample;

// SupportsPictureInPicture is what makes MediaElement.TryEnterPictureInPictureAsync work on Android:
// Activity.EnterPictureInPictureMode throws without it, and only the app can declare it. PictureInPicture
// is added to ConfigurationChanges so entering PiP resizes the activity instead of recreating it.
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    SupportsPictureInPicture = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    // The status bar is the activity's, not MAUI's, so it never sees a dynamic resource. Repaint it from
    // the theme's bar colour whenever a theme (or its light/dark scheme) is applied, so it doesn't stay
    // the sample's brand purple over a Glass or Material page.
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        ShinyThemeManager.ThemeApplied += (_, _) => this.RunOnUiThread(this.PaintStatusBar);

        // Shell builds its app bar after the theme is first applied, and rebuilds it on navigation.
        if (Microsoft.Maui.Controls.Application.Current is { } app)
            app.PageAppearing += (_, _) => this.Window?.DecorView.Post(this.PaintStatusBar);

        this.PaintStatusBar();
    }

    void PaintStatusBar()
    {
        object? value = null;
        var resources = Microsoft.Maui.Controls.Application.Current?.Resources;
        resources?.TryGetValue(ShinyThemeKeys.Color.SurfaceContainer, out value);
        var color = value as Microsoft.Maui.Graphics.Color;
        var window = this.Window;
        if (color is null || window is null)
            return;

#pragma warning disable CA1422 // the bar colour is still honoured below Android 15's edge-to-edge default
        window.SetStatusBarColor(Android.Graphics.Color.Argb(255, (int)(color.Red * 255), (int)(color.Green * 255), (int)(color.Blue * 255)));
#pragma warning restore CA1422
        var argb = Android.Graphics.Color.Argb(255, (int)(color.Red * 255), (int)(color.Green * 255), (int)(color.Blue * 255));
        if (window.DecorView is Android.Views.ViewGroup decor)
            PaintAppBars(decor, argb);

        var dark = color.GetLuminosity() < 0.5f;
        var controller = AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView);
        controller.AppearanceLightStatusBars = !dark;
    }


    // MAUI's AppBarLayout draws the area under the status bar in colorPrimary.
    static void PaintAppBars(Android.Views.ViewGroup group, Android.Graphics.Color color)
    {
        for (var i = 0; i < group.ChildCount; i++)
        {
            var child = group.GetChildAt(i);
            if (child is Google.Android.Material.AppBar.AppBarLayout appBar)
                appBar.SetBackgroundColor(color);

            if (child is Android.Views.ViewGroup inner)
                PaintAppBars(inner, color);
        }
    }

    // Android reports PiP transitions only to the activity, so forward them or the control never learns
    // that the user collapsed the floating window.
    public override void OnPictureInPictureModeChanged(bool isInPictureInPictureMode, Configuration? newConfig)
    {
        base.OnPictureInPictureModeChanged(isInPictureInPictureMode, newConfig);
        AndroidMediaIntegration.NotifyPictureInPictureModeChanged(isInPictureInPictureMode);
    }
}

#if IOS || MACCATALYST || MACOS
namespace Shiny.Maui.Controls.Media;

/// <summary>
/// The system <c>AVRoutePickerView</c> as a MAUI view: the AirPlay button that <see cref="CastButton"/> hosts on
/// Apple. Internal because it's an implementation detail of <see cref="CastButton"/>; place that instead.
/// </summary>
class CastRouteSurface : View
{
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(CastRouteSurface), null);

    public static readonly BindableProperty ActiveColorProperty = BindableProperty.Create(
        nameof(ActiveColor), typeof(Color), typeof(CastRouteSurface), null);

    public static readonly BindableProperty PrioritizesVideoDevicesProperty = BindableProperty.Create(
        nameof(PrioritizesVideoDevices), typeof(bool), typeof(CastRouteSurface), true);

    public static readonly BindableProperty BackendProperty = BindableProperty.Create(
        nameof(Backend), typeof(IMediaPlayerBackend), typeof(CastRouteSurface), null);

    public Color? Color
    {
        get => (Color?)this.GetValue(ColorProperty);
        set => this.SetValue(ColorProperty, value);
    }

    public Color? ActiveColor
    {
        get => (Color?)this.GetValue(ActiveColorProperty);
        set => this.SetValue(ActiveColorProperty, value);
    }

    public bool PrioritizesVideoDevices
    {
        get => (bool)this.GetValue(PrioritizesVideoDevicesProperty);
        set => this.SetValue(PrioritizesVideoDevicesProperty, value);
    }

    /// <summary>The player to route. Only macOS uses it; iOS and Catalyst route the app's whole audio session.</summary>
    public IMediaPlayerBackend? Backend
    {
        get => (IMediaPlayerBackend?)this.GetValue(BackendProperty);
        set => this.SetValue(BackendProperty, value);
    }
}
#endif

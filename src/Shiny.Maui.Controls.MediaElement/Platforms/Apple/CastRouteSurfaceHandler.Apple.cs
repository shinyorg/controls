using AVKit;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace Shiny.Maui.Controls.Media;

/// <summary>Hosts the system AirPlay button (<see cref="AVRoutePickerView"/>) for <see cref="CastButton"/> on iOS and Mac Catalyst.</summary>
/// <remarks>
/// AirPlay on iOS routes the app's audio session rather than one player, so the picker needs no player: an
/// <c>AVPlayer</c> with <c>AllowsExternalPlayback</c> sends its video along when the user picks an Apple TV.
/// </remarks>
class CastRouteSurfaceHandler : ViewHandler<CastRouteSurface, AVRoutePickerView>
{
    public static readonly IPropertyMapper<CastRouteSurface, CastRouteSurfaceHandler> Mapper =
        new PropertyMapper<CastRouteSurface, CastRouteSurfaceHandler>(ViewMapper)
        {
            [CastRouteSurface.ColorProperty.PropertyName] = MapColor,
            [CastRouteSurface.ActiveColorProperty.PropertyName] = MapActiveColor,
            [CastRouteSurface.PrioritizesVideoDevicesProperty.PropertyName] = MapPrioritizesVideoDevices
        };

    public CastRouteSurfaceHandler() : base(Mapper)
    {
    }

    protected override AVRoutePickerView CreatePlatformView() => new();

    static void MapColor(CastRouteSurfaceHandler handler, CastRouteSurface view)
    {
        // null hands the tint back to the view hierarchy (the system default) rather than pinning a colour.
        handler.PlatformView.TintColor = view.Color?.ToPlatform()!;
    }

    static void MapActiveColor(CastRouteSurfaceHandler handler, CastRouteSurface view)
    {
        if (view.ActiveColor is { } active)
            handler.PlatformView.ActiveTintColor = active.ToPlatform();
    }

    static void MapPrioritizesVideoDevices(CastRouteSurfaceHandler handler, CastRouteSurface view)
        => handler.PlatformView.PrioritizesVideoDevices = view.PrioritizesVideoDevices;
}

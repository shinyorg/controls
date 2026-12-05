using AVKit;
using Microsoft.Maui.Handlers;
using AppKit;

namespace Shiny.Maui.Controls.Media;

/// <summary>Hosts the system AirPlay button (<see cref="AVRoutePickerView"/>) for <see cref="CastButton"/> on macOS AppKit.</summary>
/// <remarks>
/// Unlike iOS, the macOS picker routes one particular <c>AVPlayer</c>, so it is handed the player's own. Until the
/// player's handler has connected there is no player, and the picker routes the system output instead.
/// </remarks>
class CastRouteSurfaceHandler : ViewHandler<CastRouteSurface, AVRoutePickerView>
{
    public static readonly IPropertyMapper<CastRouteSurface, CastRouteSurfaceHandler> Mapper =
        new PropertyMapper<CastRouteSurface, CastRouteSurfaceHandler>(ViewMapper)
        {
            [CastRouteSurface.ColorProperty.PropertyName] = MapColors,
            [CastRouteSurface.ActiveColorProperty.PropertyName] = MapColors,
            [CastRouteSurface.BackendProperty.PropertyName] = MapBackend
        };

    public CastRouteSurfaceHandler() : base(Mapper)
    {
    }

    // The bordered style draws a bezel that no other transport glyph has.
    protected override AVRoutePickerView CreatePlatformView() => new() { RoutePickerButtonBordered = false };

    // MAUI arranges nothing for a custom view on net11.0-macos; without this the button stays 0x0 (see MediaPlayerNSView).
    public override void PlatformArrange(Rect frame)
    {
        base.PlatformArrange(frame);

        if (this.PlatformView is null || frame.Width <= 0 || frame.Height <= 0)
            return;

        this.PlatformView.Frame = new CoreGraphics.CGRect(frame.X, frame.Y, frame.Width, frame.Height);
    }

    static void MapColors(CastRouteSurfaceHandler handler, CastRouteSurface view)
    {
        if (view.Color is { } normal)
        {
            var color = ToNSColor(normal);
            handler.PlatformView.SetRoutePickerButtonColor(color, AVRoutePickerViewButtonState.Normal);
            handler.PlatformView.SetRoutePickerButtonColor(color, AVRoutePickerViewButtonState.NormalHighlighted);
        }

        if (view.ActiveColor is { } active)
        {
            var color = ToNSColor(active);
            handler.PlatformView.SetRoutePickerButtonColor(color, AVRoutePickerViewButtonState.Active);
            handler.PlatformView.SetRoutePickerButtonColor(color, AVRoutePickerViewButtonState.ActiveHighlighted);
        }
    }

    // The AppKit head has no Color.ToPlatform() for NSColor.
    static NSColor ToNSColor(Color color)
        => NSColor.FromSrgb((nfloat)color.Red, (nfloat)color.Green, (nfloat)color.Blue, (nfloat)color.Alpha);

    static void MapBackend(CastRouteSurfaceHandler handler, CastRouteSurface view)
        => handler.PlatformView.Player = (view.Backend as AppleMediaPlayerBackend)?.AVPlayer;
}

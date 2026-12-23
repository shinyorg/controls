using AVFoundation;
using CoreAnimation;

namespace Shiny.Maui.Controls.Media;

/// <summary>
/// Implemented by the per-platform video view (a <c>UIView</c> on iOS/Catalyst, an <c>NSView</c> on
/// macOS) so the one shared AVFoundation backend can reach the layer it has to drive, without the
/// backend needing to know which UI framework it's running under.
/// </summary>
interface IApplePlayerOutput
{
    /// <summary>The layer that renders the video, and that Picture-in-Picture attaches to.</summary>
    AVPlayerLayer PlayerLayer { get; }

    /// <summary>
    /// Whether the backend should offer Picture-in-Picture from this layer. <c>false</c> for VideoText,
    /// whose video is decoration masked to glyphs rather than something to float over other apps.
    /// </summary>
    bool SupportsPictureInPicture => true;

    /// <summary>
    /// Host a layer of another player over the player layer, sized to the view, or pass <c>null</c> to remove it. The
    /// RTSP backend draws into an <c>AVSampleBufferDisplayLayer</c> here, since AVPlayer can't play RTSP.
    /// </summary>
    /// <remarks>A view that doesn't implement it (the default) shows nothing for such a player.</remarks>
    void SetSampleLayer(CALayer? layer) { }
}

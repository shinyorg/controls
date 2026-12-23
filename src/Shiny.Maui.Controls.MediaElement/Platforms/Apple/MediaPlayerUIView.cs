using AVFoundation;
using CoreAnimation;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace Shiny.Maui.Controls.Media;

/// <summary>The iOS / Mac Catalyst video surface: a <see cref="UIView"/> whose backing layer <i>is</i> the player layer.</summary>
/// <remarks>
/// Overriding <c>layerClass</c> rather than adding a sublayer means the layer resizes with the view for
/// free. A hosted sublayer would need its frame re-set on every layout pass, and any pass missed while
/// rotating leaves the video the wrong size.
/// </remarks>
public class MediaPlayerUIView : UIView, IApplePlayerOutput
{
    [Export("layerClass")]
    public static Class GetLayerClass() => new(typeof(AVPlayerLayer));

    /// <inheritdoc />
    public AVPlayerLayer PlayerLayer => (AVPlayerLayer)this.Layer;

    CALayer? sampleLayer;

    void IApplePlayerOutput.SetSampleLayer(CALayer? layer)
    {
        if (ReferenceEquals(this.sampleLayer, layer))
            return;

        this.sampleLayer?.RemoveFromSuperLayer();
        this.sampleLayer = layer;

        if (layer is null)
            return;

        this.Layer.AddSublayer(layer);
        this.SetNeedsLayout();
    }

    /// <inheritdoc />
    public override void LayoutSubviews()
    {
        base.LayoutSubviews();

        if (this.sampleLayer is null)
            return;

        // no implicit animation: the video would otherwise ease to its new size behind the resized view
        CATransaction.Begin();
        CATransaction.DisableActions = true;
        this.sampleLayer.Frame = this.Layer.Bounds;
        CATransaction.Commit();
    }
}

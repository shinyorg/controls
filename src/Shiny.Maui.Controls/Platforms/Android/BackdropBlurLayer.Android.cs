using System.Runtime.Versioning;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using AView = Android.Views.View;

namespace Shiny.Maui.Controls.Infrastructure;

/// <summary>The optics a glass pane adds on top of the blur: the parts only a shader can draw.</summary>
/// <param name="Saturation">Backdrop saturation multiplier (1 = unchanged).</param>
/// <param name="Specular">0..1 highlight along the lit top-left edge.</param>
/// <param name="Refraction">0..1 edge lensing — the backdrop bends inward near the rim.</param>
readonly record struct BackdropOptics(float Saturation, float Specular, float Refraction);


/// <summary>
/// A blurred copy of whatever is behind a view, kept current every frame — Android's stand-in for a
/// backdrop filter, which the platform does not have.
/// </summary>
/// <remarks>
/// <para>Extracted from <c>FrostedGlassView</c>, which it now also serves, so the material layer's glass
/// and the older frosted view share one capture path and its fixes. Each frame, before drawing, the
/// target is hidden, its parent is drawn into a quarter-size bitmap at the target's position, and the
/// target is shown again; an <see cref="ImageView"/> behind the target's content shows that bitmap
/// through a <c>RenderEffect</c> blur.</para>
/// <para>On Android 13 (API 33) and up the blur is chained into an AGSL <c>RuntimeShader</c> that adds
/// what makes a pane read as glass rather than frost: saturation, a specular highlight along the lit
/// edge, and edge lensing that pulls the backdrop inward near the rim. Android 12 gets the blur alone.
/// Below 12 there is no <c>RenderEffect</c>, and the material layer paints a translucent fill instead —
/// this class is never constructed there.</para>
/// <para>Everything drawn with is allocated once and reused: allocating a Bitmap, Canvas and
/// RenderEffect per frame (each a Java peer holding a JNI global reference) churned ~57 GREFs/s and
/// pushed apps to the GREF limit within minutes.</para>
/// <para>The layer is laid out by hand. MAUI's view groups arrange only their cross-platform children,
/// so a native child added behind them would otherwise never be measured and stay zero-sized.</para>
/// </remarks>
[SupportedOSPlatform("android31.0")]
sealed class BackdropBlurLayer : Java.Lang.Object, ViewTreeObserver.IOnPreDrawListener
{
    const float Scale = 0.25f;

    // Rounded-rectangle signed distance, then lensing, saturation and the specular edge. Coordinates are
    // the image view's own pixels; radius is in pixels too.
    const string Agsl = """
        uniform shader content;
        uniform float2 size;
        uniform float radius;
        uniform float saturation;
        uniform float specular;
        uniform float refraction;

        half4 main(float2 coord) {
            float2 halfSize = size * 0.5;
            float2 p = coord - halfSize;
            float r = min(radius, min(halfSize.x, halfSize.y));
            float2 q = abs(p) - (halfSize - r);
            float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            float band = max(min(halfSize.x, halfSize.y) * 0.35, 1.0);
            float edge = clamp(-d / band, 0.0, 1.0);
            float rimFalloff = (1.0 - edge) * (1.0 - edge);

            float2 dir = p / max(length(p), 0.0001);
            float2 sampleAt = coord - dir * refraction * rimFalloff * band * 0.6;
            half4 c = content.eval(clamp(sampleAt, float2(0.0), size));

            half l = dot(c.rgb, half3(0.2126, 0.7152, 0.0722));
            c.rgb = mix(half3(l), c.rgb, half(saturation));

            float2 n = p / halfSize;
            float lit = clamp(dot(-n, float2(0.7071, 0.7071)), 0.0, 1.0);
            float spec = specular * rimFalloff * (0.35 + 0.65 * lit);
            c.rgb = min(c.rgb + half3(spec) * c.a, half3(1.0));
            return c;
        }
        """;

    readonly AView target;
    readonly float density;
    float blurPx;
    float cornerPx;
    int insetPx;
    int? washArgb;
    BackdropOptics? optics;
    bool effectDirty = true;

    ImageView? layer;
    bool capturing;
    Bitmap? bitmap;
    Canvas? canvas;
    RenderEffect? effect;
    int effectWidth;
    int effectHeight;

    public BackdropBlurLayer(AView target)
    {
        this.target = target;
        this.density = target.Resources?.DisplayMetrics?.Density ?? 1f;
    }

    /// <param name="blurDp">Blur radius in device-independent units.</param>
    /// <param name="cornerDp">Corner radius in device-independent units; a value past half the short side is a capsule.</param>
    /// <param name="insetDp">How far in from the edge the layer starts — the host's stroke width, so the stroke stays visible over it.</param>
    /// <param name="washArgb">A colour laid over the blur, or null.</param>
    /// <param name="optics">Shader optics (API 33+), or null for blur only.</param>
    public void Configure(float blurDp, float cornerDp, float insetDp, int? washArgb, BackdropOptics? optics)
    {
        var blur = Math.Clamp(blurDp, 1f, 150f) * this.density;
        var corner = Math.Max(0f, cornerDp) * this.density;
        var inset = (int)Math.Round(Math.Max(0f, insetDp) * this.density);

        this.effectDirty |= blur != this.blurPx || corner != this.cornerPx || !Equals(optics, this.optics);
        this.blurPx = blur;
        this.cornerPx = corner;
        this.insetPx = inset;
        this.washArgb = washArgb;
        this.optics = optics;

        if (this.layer is not null)
            this.ApplyWash(this.layer);

        this.target.Invalidate();
    }

    public void Attach() => this.target.ViewTreeObserver?.AddOnPreDrawListener(this);

    public void Detach()
    {
        this.target.ViewTreeObserver?.RemoveOnPreDrawListener(this);
        this.Dispose();
    }

    public bool OnPreDraw()
    {
        if (this.capturing || this.target.Width <= 0 || this.target.Height <= 0 || this.target.RootView is not { } root)
            return true;

        try
        {
            this.capturing = true;
            this.Capture(root);
        }
        catch
        {
            // Glass is best-effort: a failed capture must never take the app down.
        }
        finally
        {
            this.capturing = false;
        }

        return true;
    }

    /// <remarks>
    /// The capture is drawn from the window's root, not from the pane's parent. A dialog, a toast or a
    /// sheet lives in an overlay layer whose own parent holds nothing but the scrim, so a parent-only
    /// capture had nothing to blur and the glass showed the page through it, sharp. Drawing the root at
    /// the pane's window position captures exactly what the user sees behind it, wherever the pane is
    /// hosted.
    /// </remarks>
    void Capture(AView root)
    {
        var w = (int)(this.target.Width * Scale);
        var h = (int)(this.target.Height * Scale);
        if (w <= 0 || h <= 0)
            return;

        var resized = this.EnsureBitmap(w, h);
        if (this.bitmap is null || this.canvas is null)
            return;

        // Hide the target so the capture shows what is behind it, not itself.
        var wasVisible = this.target.Visibility;
        this.target.Visibility = ViewStates.Invisible;

        this.bitmap.EraseColor(Android.Graphics.Color.Transparent);
        this.canvas.Save();
        this.canvas.Scale(Scale, Scale);
        var targetAt = new int[2];
        var rootAt = new int[2];
        this.target.GetLocationInWindow(targetAt);
        root.GetLocationInWindow(rootAt);
        this.canvas.Translate(rootAt[0] - targetAt[0], rootAt[1] - targetAt[1]);
        root.Draw(this.canvas);
        this.canvas.Restore();

        this.target.Visibility = wasVisible;

        var layer = this.EnsureLayer();
        var lw = Math.Max(1, this.target.Width - (2 * this.insetPx));
        var lh = Math.Max(1, this.target.Height - (2 * this.insetPx));
        if (layer.Width != lw || layer.Height != lh || layer.Left != this.insetPx)
        {
            layer.Measure(
                AView.MeasureSpec.MakeMeasureSpec(lw, MeasureSpecMode.Exactly),
                AView.MeasureSpec.MakeMeasureSpec(lh, MeasureSpecMode.Exactly));
            layer.Layout(this.insetPx, this.insetPx, this.insetPx + lw, this.insetPx + lh);
            layer.InvalidateOutline();
        }

        if (this.effectDirty || this.effectWidth != lw || this.effectHeight != lh)
            this.RebuildEffect(layer, lw, lh);

        // A new bitmap has to be handed over; the same one redrawn only needs a repaint.
        if (resized)
            layer.SetImageBitmap(this.bitmap);
        else
            layer.Invalidate();
    }

    ImageView EnsureLayer()
    {
        if (this.layer is not null)
            return this.layer;

        var layer = new ImageView(this.target.Context);
        layer.SetScaleType(ImageView.ScaleType.FitXy!);
        layer.ClipToOutline = true;
        layer.OutlineProvider = new RoundedOutline(this);

        // Behind the MAUI content, which keeps its own children above it.
        if (this.target is ViewGroup group)
            group.AddView(layer, 0, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));

        this.ApplyWash(layer);
        this.layer = layer;
        return layer;
    }

    void ApplyWash(ImageView layer)
    {
        // The foreground draws over the image and is clipped by the same outline, which is exactly a
        // tint laid on the glass. The host's own background would sit *under* the blur and never show.
        layer.Foreground = this.washArgb is { } argb
            ? new Android.Graphics.Drawables.ColorDrawable(new Android.Graphics.Color(argb))
            : null;
    }

    void RebuildEffect(ImageView layer, int width, int height)
    {
        this.effect?.Dispose();

        var blur = RenderEffect.CreateBlurEffect(this.blurPx, this.blurPx, Shader.TileMode.Clamp!);
        this.effect = blur;

        if (this.optics is { } o && OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            var shader = new RuntimeShader(Agsl);
            shader.SetFloatUniform("size", width, height);
            shader.SetFloatUniform("radius", Math.Max(0f, this.cornerPx - this.insetPx));
            shader.SetFloatUniform("saturation", o.Saturation);
            shader.SetFloatUniform("specular", o.Specular);
            shader.SetFloatUniform("refraction", o.Refraction);

            var optical = RenderEffect.CreateRuntimeShaderEffect(shader, "content");

            // Blur first, then the shader over the blurred backdrop.
            this.effect = RenderEffect.CreateChainEffect(optical, blur);
        }

        layer.SetRenderEffect(this.effect);
        this.effectWidth = width;
        this.effectHeight = height;
        this.effectDirty = false;
    }

    /// <summary>Keeps one capture bitmap (and its canvas), replacing it only when the view's size changes.</summary>
    bool EnsureBitmap(int w, int h)
    {
        if (this.bitmap is not null && this.bitmap.Width == w && this.bitmap.Height == h)
            return false;

        this.ReleaseBitmap();
        this.bitmap = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888!);
        this.canvas = this.bitmap is null ? null : new Canvas(this.bitmap);
        return true;
    }

    void ReleaseBitmap()
    {
        this.canvas?.Dispose();
        this.canvas = null;
        if (this.bitmap is not null)
        {
            // The old bitmap may still be on screen until the new one is set; Recycle() is safe only after.
            this.layer?.SetImageBitmap(null);
            this.bitmap.Recycle();
            this.bitmap.Dispose();
            this.bitmap = null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (this.layer?.Parent is ViewGroup group)
                group.RemoveView(this.layer);
            this.ReleaseBitmap();
            this.effect?.Dispose();
            this.effect = null;
            this.layer?.Dispose();
            this.layer = null;
        }
        base.Dispose(disposing);
    }

    sealed class RoundedOutline(BackdropBlurLayer owner) : ViewOutlineProvider
    {
        public override void GetOutline(AView? view, Outline? outline)
        {
            if (view is null || outline is null)
                return;

            // Concentric with the host's outline: the layer starts insetPx in, so its corner is that much tighter.
            var radius = Math.Min(Math.Max(0f, owner.cornerPx - owner.insetPx), Math.Min(view.Width, view.Height) / 2f);
            outline.SetRoundRect(0, 0, view.Width, view.Height, radius);
        }
    }
}

using System.Runtime.CompilerServices;
using AppKit;
using Foundation;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Desktop.Theming;

/// <summary>
/// The macOS (AppKit) half of the theme's material layer and environment, which the core package
/// cannot supply because it has no AppKit build.
/// </summary>
static class MaterialPlatform
{
    static bool installed;

    public static void Install()
    {
        if (installed)
            return;

        installed = true;
        ShinyMaterial.RegisterRenderer(new AppKitGlassRenderer());
        ShinyThemeManager.SetEnvironmentSource(new AppKitThemeEnvironment());
        SystemAccent.Override = static () => new SchemeSeeds { Primary = ToMaui(NSColor.ControlAccent) };
    }

    internal static NSColor ToNative(Microsoft.Maui.Graphics.Color color)
        => NSColor.FromRgba(color.Red, color.Green, color.Blue, color.Alpha);

    internal static Microsoft.Maui.Graphics.Color ToMaui(NSColor color)
    {
        var rgb = color.UsingColorSpace(NSColorSpace.SRGBColorSpace) ?? color;
        rgb.GetRgba(out var r, out var g, out var b, out var a);
        return new Microsoft.Maui.Graphics.Color((float)r, (float)g, (float)b, (float)a);
    }
}


/// <summary>
/// AppKit glass: <c>NSGlassEffectView</c> on macOS 26+, an <c>NSVisualEffectView</c> material below it.
/// </summary>
/// <remarks>
/// <para>Like the iOS renderer, the glass is a <em>backdrop</em>: a native view inserted beneath the
/// host's own subviews, so the MAUI content keeps its parent, layout and input. On macOS 26 the system
/// glass draws its wash and edge light; the visual-effect fallback blurs the window content behind it
/// (<c>WithinWindow</c> blending) and the shared rim is drawn on the <c>Border</c>'s stroke.</para>
/// </remarks>
sealed class AppKitGlassRenderer : IMaterialRenderer
{
    readonly ConditionalWeakTable<NSView, NSView> panes = new();

    // Hosts whose size the pane follows. A dialog or toast gets its glass before its first layout, when
    // the platform view is still 0x0, and MAUI's AppKit views lay their children out themselves rather
    // than through the autoresizing mask - so a pane sized once at attach stayed 0x0 and the surface
    // showed no glass at all. The pane is re-framed on every size change instead.
    readonly ConditionalWeakTable<VisualElement, StrongBox<bool>> tracked = new();

    static bool HasSystemGlass => OperatingSystem.IsMacOSVersionAtLeast(26);

    public MaterialRendering Supports(VisualElement host, MaterialRecipe recipe)
    {
        if (!recipe.IsGlass)
            return MaterialRendering.None;

        // System glass does not claim the wash. macOS 26 glass is nearly clear on its own, so a dialog
        // or toast over busy content read straight through it; leaving the wash to the material layer
        // paints the theme's tint on the host, under the pane, where the glass refracts it.
        return HasSystemGlass
            ? MaterialRendering.Backdrop | MaterialRendering.Rim
            : MaterialRendering.Backdrop | MaterialRendering.Wash;
    }

    public void Apply(VisualElement host, MaterialRecipe recipe, MaterialShape shape)
    {
        if (host.Handler?.PlatformView is not NSView native)
            return;

        native.WantsLayer = true;
        var radius = shape.Capsule ? native.Bounds.Height / 2 : (nfloat)Math.Max(0, shape.CornerRadius);
        var pane = HasSystemGlass ? this.SystemGlass(native, recipe, radius) : this.VisualEffect(native, recipe, radius);

        pane.Frame = native.Bounds;
        pane.AutoresizingMask = NSViewResizingMask.WidthSizable | NSViewResizingMask.HeightSizable;
        if (pane.Superview != native)
            native.AddSubview(pane, NSWindowOrderingMode.Below, null);

        if (this.tracked.TryGetValue(host, out var capsule))
        {
            capsule.Value = shape.Capsule;
        }
        else
        {
            this.tracked.Add(host, new StrongBox<bool>(shape.Capsule));
            host.SizeChanged += this.OnHostSizeChanged;
        }
    }

    void OnHostSizeChanged(object? sender, EventArgs e)
    {
        if (sender is not VisualElement host || host.Handler?.PlatformView is not NSView native)
            return;

        if (!this.panes.TryGetValue(native, out var pane))
            return;

        pane.Frame = native.Bounds;

        // A capsule's radius is half its height, which is only known now.
        var isCapsule = this.tracked.TryGetValue(host, out var capsule) && capsule.Value;
        if (!isCapsule)
            return;

        var radius = native.Bounds.Height / 2;
        if (OperatingSystem.IsMacOSVersionAtLeast(26) && pane is NSGlassEffectView glass)
            glass.CornerRadius = radius;
        else if (pane.Layer is { } layer)
            layer.CornerRadius = radius;
    }

    NSView SystemGlass(NSView native, MaterialRecipe recipe, nfloat radius)
    {
        if (!OperatingSystem.IsMacOSVersionAtLeast(26))
            throw new PlatformNotSupportedException();

        if (!this.panes.TryGetValue(native, out var existing) || existing is not NSGlassEffectView glass)
        {
            this.Remove(native);
            glass = new NSGlassEffectView();
            this.panes.Add(native, glass);
        }

        glass.CornerRadius = radius;
        glass.Style = recipe.Style == GlassStyle.Clear ? NSGlassEffectViewStyle.Clear : NSGlassEffectViewStyle.Regular;
        glass.TintColor = recipe.Style == GlassStyle.Tinted ? MaterialPlatform.ToNative(recipe.Tint ?? recipe.Background) : null;
        return glass;
    }

    NSView VisualEffect(NSView native, MaterialRecipe recipe, nfloat radius)
    {
        if (!this.panes.TryGetValue(native, out var existing) || existing is not NSVisualEffectView effect)
        {
            this.Remove(native);
            effect = new NSVisualEffectView
            {
                BlendingMode = NSVisualEffectBlendingMode.WithinWindow,
                State = NSVisualEffectState.Active,
                WantsLayer = true
            };
            this.panes.Add(native, effect);
        }

        effect.Material = recipe.Style switch
        {
            GlassStyle.Clear => NSVisualEffectMaterial.HudWindow,
            _ => NSVisualEffectMaterial.Popover
        };

        if (effect.Layer is { } layer)
        {
            layer.CornerRadius = radius;
            layer.MasksToBounds = radius > 0;
            // The system material carries its own tint, so the theme's wash goes on at reduced strength.
            var wash = recipe.Style == GlassStyle.Tinted ? recipe.Tint ?? recipe.Background : recipe.Background.WithAlpha(recipe.Background.Alpha * 0.4f);
            layer.BackgroundColor = MaterialPlatform.ToNative(wash).CGColor;
        }

        return effect;
    }

    public void Remove(VisualElement host)
    {
        if (host.Handler?.PlatformView is NSView native)
            this.Remove(native);
    }

    void Remove(NSView native)
    {
        // The size tracking stays attached to the host: harmless once its pane is gone, and the host
        // may take glass again (a chip that is deselected) without re-registering.
        if (!this.panes.TryGetValue(native, out var pane))
            return;

        this.panes.Remove(native);
        pane.RemoveFromSuperview();
        pane.Dispose();
    }
}


/// <summary>macOS accessibility display options, for <see cref="ShinyThemeManager"/>.</summary>
sealed class AppKitThemeEnvironment : IThemeEnvironmentSource
{
    readonly NSObject observer;

    public AppKitThemeEnvironment()
    {
        this.observer = NSWorkspace.SharedWorkspace.NotificationCenter.AddObserver(
            // By name: not every binding version exposes the constant.
            new NSString("NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification"),
            _ => this.Changed?.Invoke(this, EventArgs.Empty));
    }

    public event EventHandler? Changed;

    public ShinyThemeEnvironment Read()
    {
        var ws = NSWorkspace.SharedWorkspace;
        return new ShinyThemeEnvironment(
            IncreaseContrast: ws.AccessibilityDisplayShouldIncreaseContrast,
            ReduceTransparency: ws.AccessibilityDisplayShouldReduceTransparency,
            ReduceMotion: ws.AccessibilityDisplayShouldReduceMotion
        );
    }
}

using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls.Shapes;

namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// Gives a view a surface material from the theme: set <c>ShinyMaterial.Role</c> on a <see cref="Border"/>
/// (or any <see cref="VisualElement"/>) and it is painted as that role's <see cref="MaterialRecipe"/> —
/// solid, tonal or glass — and re-painted on every theme swap, light/dark flip and accessibility change.
/// </summary>
/// <example>
/// <code>
/// &lt;Border shiny:ShinyMaterial.Role="Sheet" StrokeShape="RoundRectangle 28"&gt;…&lt;/Border&gt;
/// </code>
/// <code>
/// ShinyMaterial.SetRole(card, MaterialRole.Card);
/// ShinyMaterial.SetRecipe(hero, myRecipe);  // a recipe for this one view, overriding the theme
/// </code>
/// </example>
/// <remarks>
/// <para><b>How it follows the theme.</b> The role binds a hidden attached property to
/// <c>ShinyThemeKeys.Material.{Role}</c> with <c>SetDynamicResource</c> — the same mechanism every
/// colour token uses — so a theme swap delivers a new recipe and the view re-renders. The view must be
/// in the application's element tree for that, as for any dynamic resource.</para>
/// <para><b>What it owns.</b> While a role or recipe is set, ShinyMaterial owns the view's
/// <c>Background</c>, and, while the recipe asks for a shadow, its <c>Shadow</c> (turn that off with
/// <see cref="ManageShadowProperty"/> on a control that manages its own). On a <see cref="Border"/> it
/// also owns <c>Stroke</c> while the surface is glass with a rim; set <see cref="StrokeTokenProperty"/>
/// to the <c>Brush</c> token the stroke should return to afterwards. A control that lets the consumer
/// pick an explicit background clears the role while that colour is set, so the explicit colour wins.</para>
/// <para><b>Glass, per platform.</b> Solid and tonal recipes are a fill. A glass recipe goes to the
/// most recently registered <see cref="IMaterialRenderer"/> that can draw it (iOS 26 system glass,
/// an iOS system blur material below that, a blurred backdrop on Android 12+, acrylic on Windows, an
/// AppKit glass view from the Desktop add-on). Where no renderer can sample the backdrop — the GTK head,
/// Android below 12, a plain test host — glass becomes a translucent fill a little more opaque than the
/// recipe's wash, so text on it stays readable, with the gradient rim still drawn. That is a platform
/// limit, not a fallback to solid: the surface still reads as glass against a busy page.</para>
/// <para><b>Accessibility.</b> Theme recipes already arrive adjusted for the environment; a recipe set
/// per view with <see cref="SetRecipe"/> is adjusted here, so reduce transparency always produces the
/// reduced solid.</para>
/// </remarks>
public static class ShinyMaterial
{
    static readonly List<IMaterialRenderer> renderers = [];
    static readonly object gate = new();
    static readonly ConditionalWeakTable<VisualElement, MaterialState> states = new();

    /// <summary>The surface role whose theme recipe paints this view. Null (the default) leaves the view alone.</summary>
    public static readonly BindableProperty RoleProperty = BindableProperty.CreateAttached(
        "Role",
        typeof(MaterialRole?),
        typeof(ShinyMaterial),
        null,
        propertyChanged: OnRoleChanged);

    /// <summary>A recipe for this one view, overriding the role's theme recipe.</summary>
    public static readonly BindableProperty RecipeProperty = BindableProperty.CreateAttached(
        "Recipe",
        typeof(MaterialRecipe),
        typeof(ShinyMaterial),
        null,
        propertyChanged: (b, _, _) => Invalidate(b));

    /// <summary>
    /// The <c>ShinyThemeKeys.Brush.…</c> token a <see cref="Border"/>'s stroke returns to when the surface
    /// stops being glass. Null clears the stroke instead.
    /// </summary>
    public static readonly BindableProperty StrokeTokenProperty = BindableProperty.CreateAttached(
        "StrokeToken",
        typeof(string),
        typeof(ShinyMaterial),
        null);

    /// <summary>Whether the material sets the view's <c>Shadow</c> from the recipe's shadow level. Default true.</summary>
    public static readonly BindableProperty ManageShadowProperty = BindableProperty.CreateAttached(
        "ManageShadow",
        typeof(bool),
        typeof(ShinyMaterial),
        true,
        propertyChanged: (b, _, _) => Invalidate(b));

    /// <summary>
    /// What a <see cref="MaterialKind.Solid"/> recipe paints on this view. Null (the default) paints the
    /// recipe's own colour. A <c>ShinyThemeKeys.Brush.…</c> token paints that token instead — how a
    /// control keeps its v1 colour in every solid theme and only changes under glass or tonal ones.
    /// <see cref="HostFill"/> leaves the view's own fill alone (for a control that paints with
    /// <c>BackgroundColor</c>, which a <c>Background</c> brush would hide).
    /// </summary>
    public static readonly BindableProperty FallbackTokenProperty = BindableProperty.CreateAttached(
        "FallbackToken",
        typeof(string),
        typeof(ShinyMaterial),
        null,
        propertyChanged: (b, _, _) => Invalidate(b));

    static readonly BindablePropertyKey IsGlassPropertyKey = BindableProperty.CreateAttachedReadOnly(
        "IsGlass",
        typeof(bool),
        typeof(ShinyMaterial),
        false);

    /// <summary>
    /// Read-only: whether the view is currently painted as glass. A control watches it (its
    /// <c>PropertyChanged</c> fires with the name <c>"IsGlass"</c>) to switch the ink it draws on the
    /// surface — inverse-surface ink that reads on a dark solid toast is unreadable on a light glass wash.
    /// </summary>
    public static readonly BindableProperty IsGlassProperty = IsGlassPropertyKey.BindableProperty;

    public static bool GetIsGlass(BindableObject view) => (bool)view.GetValue(IsGlassProperty);

    /// <summary>
    /// The opaque-ish colour that stands in for this view's material where something has to be drawn
    /// by hand next to it (a tooltip's tail): the fill for a solid recipe, and for glass the wash pushed
    /// to the same opacity a backdrop-less glass surface gets. Null when no material is applied.
    /// </summary>
    public static Color? GetApproximateFill(VisualElement view)
    {
        var recipe = GetEffectiveRecipe(view);
        if (recipe is null)
            return null;

        if (!recipe.IsGlass)
            return recipe.Background;

        var wash = recipe.Style == GlassStyle.Tinted ? recipe.Tint ?? recipe.Background : recipe.Background;
        return wash.WithAlpha(Math.Max(wash.Alpha, 0.82f));
    }

    /// <summary>
    /// Internal: the host takes its role's material only when the recipe is glass, and keeps its own
    /// fill under solid and tonal recipes. For surfaces whose design colour is not their role's, such as
    /// the inverse-surface snackbar and tooltip: under Material's tonal popover they would otherwise
    /// switch to a light container while keeping their light inverse ink, and the text vanished.
    /// </summary>
    static readonly BindableProperty GlassOnlyProperty = BindableProperty.CreateAttached(
        "GlassOnly",
        typeof(bool),
        typeof(ShinyMaterial),
        false,
        propertyChanged: (b, _, _) => Invalidate(b));

    /// <summary><see cref="FallbackTokenProperty"/> value meaning "a solid surface keeps the host's own fill".</summary>
    public const string HostFill = "";

    /// <summary>The theme's recipe for the role, delivered by a dynamic resource. Internal plumbing.</summary>
    static readonly BindableProperty ThemeRecipeProperty = BindableProperty.CreateAttached(
        "ThemeRecipe",
        typeof(MaterialRecipe),
        typeof(ShinyMaterial),
        null,
        propertyChanged: (b, _, _) => Invalidate(b));

    public static MaterialRole? GetRole(BindableObject view) => (MaterialRole?)view.GetValue(RoleProperty);

    public static void SetRole(BindableObject view, MaterialRole? role) => view.SetValue(RoleProperty, role);

    public static MaterialRecipe? GetRecipe(BindableObject view) => (MaterialRecipe?)view.GetValue(RecipeProperty);

    public static void SetRecipe(BindableObject view, MaterialRecipe? recipe) => view.SetValue(RecipeProperty, recipe);

    public static string? GetStrokeToken(BindableObject view) => (string?)view.GetValue(StrokeTokenProperty);

    public static void SetStrokeToken(BindableObject view, string? token) => view.SetValue(StrokeTokenProperty, token);

    public static string? GetFallbackToken(BindableObject view) => (string?)view.GetValue(FallbackTokenProperty);

    public static void SetFallbackToken(BindableObject view, string? token) => view.SetValue(FallbackTokenProperty, token);

    /// <summary>
    /// The adoption pattern controls use: an explicit consumer colour wins outright (the material is
    /// taken off and the colour painted), otherwise the role's material paints the surface and a solid
    /// recipe keeps <paramref name="fallbackToken"/>.
    /// </summary>
    /// <param name="host">The control's surface.</param>
    /// <param name="role">Which surface role it is.</param>
    /// <param name="explicitColor">The consumer's colour property, or null.</param>
    /// <param name="fallbackToken">A Brush token, or <see cref="HostFill"/> when the control paints with <c>BackgroundColor</c>.</param>
    /// <param name="paintExplicit">Paints the explicit colour; called after the material is off.</param>
    /// <param name="glassOnly">Keep <paramref name="fallbackToken"/> under tonal recipes too, not just solid ones.</param>
    internal static void Adopt(VisualElement host, MaterialRole role, Color? explicitColor, string fallbackToken, Action? paintExplicit = null, bool glassOnly = false)
    {
        SetManageShadow(host, false);
        SetFallbackToken(host, fallbackToken);
        host.SetValue(GlassOnlyProperty, glassOnly);

        if (explicitColor is null)
        {
            // Invalidated as well as set: the control may just have repainted its own fill (a token
            // brush) over a glass surface, and re-setting the same role would otherwise be a no-op.
            SetRole(host, role);
            Invalidate(host);
        }
        else
        {
            // The control has usually painted its explicit colour already, so handing the surface back
            // must not repaint the theme fill over it: only the material's own brush comes off.
            if (states.TryGetValue(host, out var state))
                state.KeepHostFillOnRelease = true;

            SetRole(host, null);
            paintExplicit?.Invoke();
        }
    }

    public static bool GetManageShadow(BindableObject view) => (bool)view.GetValue(ManageShadowProperty);

    public static void SetManageShadow(BindableObject view, bool value) => view.SetValue(ManageShadowProperty, value);

    /// <summary>The theme key holding a role's recipe.</summary>
    public static string RecipeKey(MaterialRole role) => $"Shiny.Material.{role}";

    /// <summary>The theme key holding a role's solid-fill brush.</summary>
    public static string BrushKey(MaterialRole role) => $"Shiny.Material.{role}Brush";

    /// <summary>
    /// Adds a renderer. Later registrations are asked first, so a package or app can replace a built-in
    /// renderer for the platforms it covers.
    /// </summary>
    public static void RegisterRenderer(IMaterialRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        lock (gate)
        {
            renderers.Remove(renderer);
            renderers.Insert(0, renderer);
        }
    }

    /// <summary>Removes a renderer added with <see cref="RegisterRenderer"/>.</summary>
    public static void UnregisterRenderer(IMaterialRenderer renderer)
    {
        lock (gate)
            renderers.Remove(renderer);
    }

    /// <summary>The recipe this view is painted with right now, after accessibility adjustments. Null when no role or recipe is set.</summary>
    public static MaterialRecipe? GetEffectiveRecipe(VisualElement view)
    {
        var recipe = GetRecipe(view);
        if (recipe is not null)
        {
            var environment = ShinyThemeManager.Environment;
            if (environment.IncreaseContrast)
                recipe = recipe.ForIncreasedContrast();
            if (environment.ReduceTransparency)
                recipe = recipe.ForReducedTransparency();
            return recipe;
        }

        // No role, no theme recipe. Clearing a role drops the dynamic resource, but the value it last
        // delivered survives (ClearValue does not reach a value set at dynamic-resource precedence), so
        // without this a chip that was glass and then got selected kept rendering as glass: a stale
        // light wash over its selection fill, which hid the text after a dark flip.
        return GetRole(view) is null ? null : (MaterialRecipe?)view.GetValue(ThemeRecipeProperty);
    }

    /// <summary>
    /// Whether a glass recipe would sample the real backdrop on this view (a native renderer can draw
    /// it), rather than becoming a translucent fill. Controls use it to decide whether content should
    /// run underneath a surface — glass over a blank strip is an expensive grey rectangle.
    /// </summary>
    public static bool CanSampleBackdrop(VisualElement view, MaterialRecipe recipe)
        => recipe.IsGlass && FindRenderer(view, recipe).Renderer is not null;

    /// <summary>What the last render of this view drew natively.</summary>
    public static MaterialRendering GetRendering(VisualElement view)
        => states.TryGetValue(view, out var state) ? state.Rendering : MaterialRendering.None;

    static (IMaterialRenderer? Renderer, MaterialRendering Rendering) FindRenderer(VisualElement host, MaterialRecipe recipe)
    {
        IMaterialRenderer[] candidates;
        lock (gate)
            candidates = [.. renderers];

        var builtIn = PlatformMaterialRenderer.Instance;
        var all = builtIn is null ? candidates : [.. candidates, builtIn];

        return all
            .Select(r => (Renderer: (IMaterialRenderer?)r, Rendering: r.Supports(host, recipe)))
            .Where(x => x.Rendering.HasFlag(MaterialRendering.Backdrop))
            .FirstOrDefault();
    }

    static void OnRoleChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is not VisualElement view)
            return;

        if (newValue is MaterialRole role)
        {
            view.SetDynamicResource(ThemeRecipeProperty, RecipeKey(role));
        }
        else
        {
            view.RemoveDynamicResource(ThemeRecipeProperty);
            view.ClearValue(ThemeRecipeProperty);
        }

        Render(view);
    }

    /// <summary>
    /// Forces a full re-render. A setting that is not part of the recipe (the fallback token, shadow
    /// management) would otherwise be skipped by the unchanged-recipe guard.
    /// </summary>
    static void Invalidate(BindableObject bindable)
    {
        if (bindable is VisualElement host && states.TryGetValue(host, out var state))
            state.Invalidate();

        Render(bindable);
    }

    /// <summary>Re-renders a view's material. Called by every trigger; cheap and idempotent.</summary>
    public static void Render(BindableObject bindable)
    {
        if (bindable is not VisualElement host)
            return;

        var state = states.GetValue(host, h => new MaterialState(h));
        var recipe = GetEffectiveRecipe(host);

        if (recipe is null)
        {
            state.Release();
            host.SetValue(IsGlassPropertyKey, false);
            return;
        }

        host.SetValue(IsGlassPropertyKey, recipe.IsGlass);

        state.Hook();

        if (!recipe.IsGlass)
        {
            var flat = new MaterialShape(0, false);
            if (state.IsUnchanged(recipe, flat, null))
                return;

            state.RemoveNative();
            state.RestoreStroke();
            var keepsOwnFill = recipe.Kind == MaterialKind.Solid || (bool)host.GetValue(GlassOnlyProperty);
            if (keepsOwnFill && GetFallbackToken(host) is { } fallback)
            {
                RestoreFill(host, fallback);
                state.Fill = null;
            }
            else
                state.Fill = SetFill(host, new SolidColorBrush(recipe.Background));
            ApplyShadow(host, recipe.ShadowLevel);
            state.SetInteractive(false);
            state.Remember(recipe, flat, null);
            return;
        }

        var shape = ShapeOf(host);
        var (renderer, rendering) = FindRenderer(host, recipe);

        if (state.IsUnchanged(recipe, shape, renderer))
            return;

        if (!ReferenceEquals(state.Renderer, renderer))
            state.RemoveNative();

        // The wash, painted before the renderer runs: setting Background re-runs the handler's mapper,
        // which would paint over a native fill the renderer had already put down. Without a sampled
        // backdrop the pane cannot blur anything, so the wash is pushed towards opaque - what reads as
        // frosted glass over a blurred backdrop reads as a faint smear over sharp content, and the text
        // on it is what pays.
        if (rendering.HasFlag(MaterialRendering.Wash))
        {
            state.Fill = SetFill(host, new SolidColorBrush(Colors.Transparent));
        }
        else if (rendering.HasFlag(MaterialRendering.Backdrop))
        {
            state.Fill = SetFill(host, new SolidColorBrush(recipe.Background));
        }
        else
        {
            var wash = recipe.Background;
            var alpha = wash.Alpha <= 0f ? 0f : Math.Max(wash.Alpha, 0.82f);
            state.Fill = SetFill(host, new SolidColorBrush(wash.WithAlpha(alpha)));
        }

        if (rendering.HasFlag(MaterialRendering.Rim) || recipe.Rim <= 0)
            state.RestoreStroke();
        else
            state.ApplyRim(recipe);

        ApplyShadow(host, recipe.ShadowLevel);

        state.Renderer = renderer;
        state.Rendering = rendering;
        renderer?.Apply(host, recipe, shape);

        state.SetInteractive(recipe.Interactive && !rendering.HasFlag(MaterialRendering.Rim));
        state.Remember(recipe, shape, renderer);
    }

    /// <summary>A local brush, replacing any token binding on <c>Background</c> (a local value would otherwise be outranked on the next theme pass).</summary>
    static Brush SetFill(VisualElement host, Brush brush)
    {
        host.RemoveDynamicResource(VisualElement.BackgroundProperty);
        host.Background = brush;
        return brush;
    }

    /// <summary>Puts the host's own fill back: its token, or nothing so its <c>BackgroundColor</c> shows.</summary>
    static void RestoreFill(VisualElement host, string fallback)
    {
        if (fallback.Length == 0)
        {
            host.RemoveDynamicResource(VisualElement.BackgroundProperty);
            host.ClearValue(VisualElement.BackgroundProperty);
        }
        else
        {
            ThemeBrush.Apply(host, VisualElement.BackgroundProperty, fallback);
        }
    }

    static void ApplyShadow(VisualElement host, int level)
    {
        if (!GetManageShadow(host))
            return;

        if (level > 0)
            host.WithElevation($"Shiny.Elevation.Level{Math.Clamp(level, 1, 5)}");
        else
            host.WithoutElevation();
    }

    /// <summary>The host's outline: a <see cref="Border"/>'s rounded rectangle, square otherwise.</summary>
    static MaterialShape ShapeOf(VisualElement host)
    {
        if (host is Border { StrokeShape: RoundRectangle rect })
        {
            var radius = rect.CornerRadius.TopLeft;

            // CornerFull is 9999, and anything at least half the short side is a capsule by geometry.
            var shortSide = Math.Min(host.Width, host.Height);
            var capsule = radius >= 9999 || (shortSide > 0 && radius >= shortSide / 2);
            return new MaterialShape(radius, capsule);
        }

        return new MaterialShape(0, false);
    }

    /// <summary>
    /// The edge light: a thin stroke bright along the lit top-left edge and faint elsewhere, with the
    /// specular strength folded into the bright end. Drawn as a gradient <c>Border</c> stroke, so it is
    /// identical on every platform that cannot draw its own.
    /// </summary>
    internal static Brush RimBrush(MaterialRecipe recipe)
    {
        var rim = (float)Math.Clamp(recipe.Rim, 0, 1);
        var lit = (float)Math.Clamp(recipe.Rim * (1 + recipe.Specular), 0, 1);

        return new LinearGradientBrush(
            [
                new GradientStop(Colors.White.WithAlpha(lit), 0f),
                new GradientStop(Colors.White.WithAlpha(rim * 0.35f), 0.45f),
                new GradientStop(Colors.White.WithAlpha(rim * 0.2f), 0.7f),
                new GradientStop(Colors.White.WithAlpha(rim * 0.55f), 1f),
            ],
            new Point(0, 0),
            new Point(1, 1));
    }


    /// <summary>Per-view bookkeeping: hooks, the renderer in use, and the press response.</summary>
    sealed class MaterialState(VisualElement host)
    {
        readonly WeakReference<VisualElement> host = new(host);
        bool hooked;
        bool rimApplied;
        double thicknessBeforeRim;
        PointerGestureRecognizer? press;

        MaterialRecipe? lastRecipe;
        MaterialShape lastShape;
        IMaterialRenderer? lastRenderer;
        object? lastHandler;

        public IMaterialRenderer? Renderer { get; set; }

        /// <summary>
        /// True when nothing that affects the paint moved since the last render. Renders are triggered
        /// by every resize, and repainting an unchanged surface on each one would hand Windows a new
        /// brush per layout pass.
        /// </summary>
        public bool IsUnchanged(MaterialRecipe recipe, MaterialShape shape, IMaterialRenderer? renderer)
            => this.Host is { } h
               && Equals(this.lastRecipe, recipe)
               && this.lastShape == shape
               && ReferenceEquals(this.lastRenderer, renderer)
               && ReferenceEquals(this.lastHandler, h.Handler);

        bool painted;

        public void Remember(MaterialRecipe recipe, MaterialShape shape, IMaterialRenderer? renderer)
        {
            this.painted = true;
            this.lastRecipe = recipe;
            this.lastShape = shape;
            this.lastRenderer = renderer;
            this.lastHandler = this.Host?.Handler;
        }

        void Forget() => this.lastRecipe = null;

        public void Invalidate() => this.lastRecipe = null;

        public MaterialRendering Rendering { get; set; }

        VisualElement? Host => this.host.TryGetTarget(out var h) ? h : null;

        public void Hook()
        {
            if (this.hooked || this.Host is not { } h)
                return;

            this.hooked = true;

            // Native renderers need the platform view, which arrives (and is rebuilt on re-parenting)
            // with the handler; a capsule and the Android capture need the size.
            h.HandlerChanged += OnInvalidated;
            h.SizeChanged += OnInvalidated;
            ShinyThemeManager.ThemeApplied += this.OnThemeApplied;
        }

        void OnThemeApplied(object? sender, EventArgs e)
        {
            // An explicit per-view recipe does not come through a dynamic resource, so an
            // environment change (reduce transparency switched on) has to reach it this way.
            if (this.Host is { } h && GetRecipe(h) is not null)
            {
                this.Forget();
                Render(h);
            }
        }

        static void OnInvalidated(object? sender, EventArgs e)
        {
            if (sender is VisualElement view)
                Render(view);
        }

        /// <summary>The brush the material last put on the host's <c>Background</c>, if it is still the material's.</summary>
        public Brush? Fill { get; set; }

        /// <summary>Set by an explicit-colour adoption: the next release leaves the host's own fill alone.</summary>
        public bool KeepHostFillOnRelease { get; set; }

        public void Release()
        {
            var painted = this.painted;
            var keepHostFill = this.KeepHostFillOnRelease;
            var fill = this.Fill;
            this.painted = false;
            this.KeepHostFillOnRelease = false;
            this.Fill = null;
            this.Forget();
            this.RemoveNative();

            if (this.Host is { } owner)
            {
                if (keepHostFill)
                {
                    // Explicit colour: take off only a brush the material painted, so the control's own
                    // BackgroundColor or Background shows.
                    if (fill is not null && ReferenceEquals(owner.Background, fill))
                        owner.ClearValue(VisualElement.BackgroundProperty);
                }
                else if (painted && GetFallbackToken(owner) is { } fallback)
                {
                    // Only a host the material actually painted gets its fill handed back; one that never
                    // had a recipe (the role set and cleared before a theme arrived) is left as its
                    // control left it.
                    RestoreFill(owner, fallback);
                }
            }
            this.RestoreStroke();
            this.SetInteractive(false);

            if (this.Host is { } h && this.hooked)
            {
                h.HandlerChanged -= OnInvalidated;
                h.SizeChanged -= OnInvalidated;
            }

            ShinyThemeManager.ThemeApplied -= this.OnThemeApplied;
            this.hooked = false;
        }

        public void RemoveNative()
        {
            if (this.Renderer is { } renderer && this.Host is { } h)
                renderer.Remove(h);

            this.Renderer = null;
            this.Rendering = MaterialRendering.None;
        }

        public void ApplyRim(MaterialRecipe recipe)
        {
            if (this.Host is not Border border)
                return;

            if (!this.rimApplied)
                this.thicknessBeforeRim = border.StrokeThickness;

            border.RemoveDynamicResource(Border.StrokeProperty);
            border.Stroke = RimBrush(recipe);

            // A hairline: the rim is light catching the edge, not an outline.
            if (border.StrokeThickness <= 0)
                border.StrokeThickness = 1;
            this.rimApplied = true;
        }

        public void RestoreStroke()
        {
            if (!this.rimApplied || this.Host is not Border border)
                return;

            this.rimApplied = false;
            if (this.thicknessBeforeRim <= 0)
                border.StrokeThickness = this.thicknessBeforeRim;

            var token = GetStrokeToken(border);
            if (token is null)
                border.ClearValue(Border.StrokeProperty);
            else
                ThemeBrush.Apply(border, Border.StrokeProperty, token);
        }

        /// <summary>
        /// The glass press response where the platform has none of its own: the pane swells slightly
        /// on press and springs back on the theme's glass-press spring.
        /// </summary>
        public void SetInteractive(bool interactive)
        {
            if (this.Host is not View view)
                return;

            if (interactive && this.press is null)
            {
                this.press = new PointerGestureRecognizer();
                this.press.PointerPressed += (_, _) => Swell(view, 1.03);
                this.press.PointerReleased += (_, _) => Swell(view, 1.0);
                this.press.PointerExited += (_, _) => Swell(view, 1.0);
                view.GestureRecognizers.Add(this.press);
            }
            else if (!interactive && this.press is not null)
            {
                view.GestureRecognizers.Remove(this.press);
                this.press = null;
                view.Scale = 1;
            }
        }

        static void Swell(View view, double scale)
        {
            var spring = Application.Current?.Resources.TryGetValue(ShinyThemeKeys.Motion.SpringGlassPress, out var value) == true
                ? value as SpringSpec
                : null;
            spring ??= new SpringSpec(500, 0.55);

            view.AbortAnimation("ShinyGlassPress");
            var from = view.Scale;
            var easing = spring.ToEasing();
            view.Animate("ShinyGlassPress", t => view.Scale = from + ((scale - from) * t), length: spring.DurationMilliseconds, easing: easing);
        }
    }
}


/// <summary>The renderer the core package ships for the platform it was built for (null on plain .NET).</summary>
static partial class PlatformMaterialRenderer
{
    public static IMaterialRenderer? Instance => PlatformInstance();

    private static partial IMaterialRenderer? PlatformInstance();
}

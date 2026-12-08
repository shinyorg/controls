using Microsoft.JSInterop;

namespace Shiny.Blazor.Controls.Theming;

/// <inheritdoc cref="IShinyThemeService"/>
public sealed class ShinyThemeService(IJSRuntime js) : IShinyThemeService, IAsyncDisposable
{
    readonly Dictionary<string, string> overrides = new(StringComparer.Ordinal);
    IJSObjectReference? module;
    DotNetObjectReference<ShinyThemeService>? self;
    bool watchingContrast;

    public ShinySchemeRequest? Scheme { get; private set; }

    public bool SystemPrefersMoreContrast { get; private set; }

    public double EffectiveContrast => this.Scheme is { } scheme ? EffectiveContrastFor(scheme, this.SystemPrefersMoreContrast) : 0;

    public string? Pack { get; private set; }

    public ShinyThemeMode Mode { get; private set; } = ShinyThemeMode.System;

    public IReadOnlyDictionary<string, string> Overrides => this.overrides;

    public event EventHandler? Changed;


    public async Task SetPackAsync(string? pack)
    {
        var slug = String.IsNullOrWhiteSpace(pack) ? null : pack.Trim().ToLowerInvariant();
        if (slug == this.Pack)
            return;

        this.Pack = slug;

        // The stylesheet itself is rendered by ShinyThemeHost - a <link> belongs in the markup, where
        // Blazor can take it away again, rather than being appended to <head> by hand and left there.
        this.Raise();
        await Task.CompletedTask;
    }


    public async Task SetModeAsync(ShinyThemeMode mode)
    {
        if (mode == this.Mode)
            return;

        this.Mode = mode;
        await this.ApplyAsync();
        this.Raise();
    }


    public async Task SetOverridesAsync(IReadOnlyDictionary<string, string>? tokens)
    {
        this.overrides.Clear();

        if (tokens is not null)
        {
            foreach (var (token, value) in tokens)
                this.overrides[Normalize(token)] = value;
        }

        await this.ApplyAsync();
        this.Raise();
    }


    public async Task SetOverrideAsync(string token, string? value)
    {
        var key = Normalize(token);

        if (String.IsNullOrWhiteSpace(value))
            this.overrides.Remove(key);
        else
            this.overrides[key] = value;

        await this.ApplyAsync();
        this.Raise();
    }


    public async Task ResetAsync()
    {
        this.Pack = null;
        this.Mode = ShinyThemeMode.System;
        this.overrides.Clear();
        this.Scheme = null;

        await this.ApplyAsync();
        await this.ApplySchemeAsync();
        this.Raise();
    }


    public async Task SetSchemeAsync(string seedHex, SchemeVariant variant = SchemeVariant.TonalSpot, double contrast = 0, bool pinContrast = false)
    {
        // Parse up front so a bad seed throws here, at the caller, not from inside a JS callback later.
        var seed = Hct.FromHex(seedHex).Hex;

        this.Scheme = new ShinySchemeRequest(seed, variant, Math.Clamp(contrast, -1, 1), pinContrast);
        await this.EnsureContrastWatchAsync();
        await this.ApplySchemeAsync();
        this.Raise();
    }


    public async Task ClearSchemeAsync()
    {
        if (this.Scheme is null)
            return;

        this.Scheme = null;
        await this.ApplySchemeAsync();
        this.Raise();
    }


    /// <summary>Called by theme.js when the system's increase-contrast setting flips.</summary>
    [JSInvokable]
    public async Task OnSystemContrastChanged(bool prefersMore)
    {
        if (prefersMore == this.SystemPrefersMoreContrast)
            return;

        this.SystemPrefersMoreContrast = prefersMore;

        if (this.Scheme is { PinContrast: false })
            await this.ApplySchemeAsync();

        this.Raise();
    }


    /// <summary>
    /// The stylesheet a seeded scheme becomes: light and dark, at the contrast the system asks for
    /// unless pinned. Public and static so it can be produced (and tested) without a browser.
    /// </summary>
    public static string BuildSchemeCss(ShinySchemeRequest request, bool systemPrefersMoreContrast)
    {
        var contrast = EffectiveContrastFor(request, systemPrefersMoreContrast);
        var light = ShinyColorScheme.Create(request.Seed, request.Variant, contrast, isDark: false);
        var dark = ShinyColorScheme.Create(request.Seed, request.Variant, contrast, isDark: true);
        return ShinyColorScheme.ToCss(light, dark);
    }


    static double EffectiveContrastFor(ShinySchemeRequest request, bool systemPrefersMoreContrast)
        => !request.PinContrast && systemPrefersMoreContrast ? Math.Max(request.Contrast, 0.5) : request.Contrast;


    async Task EnsureContrastWatchAsync()
    {
        if (this.watchingContrast)
            return;

        try
        {
            var module = await this.GetModuleAsync();
            this.self ??= DotNetObjectReference.Create(this);
            this.SystemPrefersMoreContrast = await module.InvokeAsync<bool>("watchContrast", this.self, nameof(OnSystemContrastChanged));
            this.watchingContrast = true;
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (InvalidOperationException)
        {
            // Prerendering: no JS yet. The next call after the circuit connects starts the watch.
        }
    }


    async Task ApplySchemeAsync()
    {
        try
        {
            var module = await this.GetModuleAsync();
            var css = this.Scheme is { } scheme ? BuildSchemeCss(scheme, this.SystemPrefersMoreContrast) : null;
            await module.InvokeVoidAsync("applyScheme", css);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }


    async Task<IJSObjectReference> GetModuleAsync()
        => this.module ??= await js.InvokeAsync<IJSObjectReference>("import", "./_content/Shiny.Blazor.Controls/theme.js");


    /// <summary>
    /// The scheme class and the token overrides both go on the document root.
    /// </summary>
    /// <remarks>
    /// On <c>&lt;html&gt;</c> rather than on a container, because <c>color-scheme</c> is declared
    /// alongside the colour tokens and that is what makes the browser's own widgets — selects,
    /// scrollbars, date pickers — follow the theme. A class on a div themes everything except those.
    /// </remarks>
    async Task ApplyAsync()
    {
        try
        {
            var module = await this.GetModuleAsync();

            await module.InvokeVoidAsync(
                "applyTheme",
                this.Mode switch
                {
                    ShinyThemeMode.Light => "light",
                    ShinyThemeMode.Dark => "dark",
                    _ => "system"
                },
                this.overrides
            );
        }
        catch (JSDisconnectedException)
        {
            // The circuit is gone; there is no document left to theme.
        }
        catch (OperationCanceledException)
        {
        }
    }


    /// <summary>Accepts <c>primary</c>, <c>--shiny-primary</c> or <c>shiny-primary</c> alike.</summary>
    static string Normalize(string token)
    {
        var name = token.Trim();

        if (name.StartsWith("--", StringComparison.Ordinal))
            name = name[2..];

        if (name.StartsWith("shiny-", StringComparison.Ordinal))
            name = name["shiny-".Length..];

        return name;
    }


    void Raise() => this.Changed?.Invoke(this, EventArgs.Empty);


    public async ValueTask DisposeAsync()
    {
        if (this.module is null)
            return;

        try
        {
            if (this.watchingContrast)
                await this.module.InvokeVoidAsync("unwatchContrast");

            await this.module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            this.self?.Dispose();
        }
    }
}

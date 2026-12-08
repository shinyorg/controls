using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Shiny.Blazor.Controls;

/// <summary>
/// The travelling selection lens from glass.js, for a control that wants one (tab bar, segmented
/// selection). Inert outside a glass theme: glass.js only adds the lens while the theme's control
/// material is glass, so a solid theme keeps the control's own selection painting.
/// </summary>
/// <remarks>
/// Owned by the control: create it in OnAfterRenderAsync(firstRender), dispose it in DisposeAsync.
/// Every call swallows a disconnected circuit or a missing module - the lens is decoration.
/// </remarks>
sealed class GlassLens : IAsyncDisposable
{
    IJSObjectReference? module;
    int handle;
    bool disposed;

    public async Task AttachAsync(IJSRuntime js, ElementReference container, string selectedSelector, double inset = 0)
    {
        try
        {
            var imported = await js.InvokeAsync<IJSObjectReference>("import", "./_content/Shiny.Blazor.Controls/glass.js");
            if (this.disposed)
            {
                await imported.ReleaseLateAsync();
                return;
            }

            this.module = imported;
            await this.module.InvokeVoidAsync("start");
            this.handle = await this.module.InvokeAsync<int>("attachLens", container, new GlassLensOptions(selectedSelector, inset));
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        this.disposed = true;
        if (this.module is null)
            return;

        try
        {
            if (this.handle != 0)
                await this.module.InvokeVoidAsync("detachLens", this.handle);

            await this.module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
    }
}

/// <summary>Options for glass.js attachLens - a named DTO, never an anonymous type over interop.</summary>
sealed record GlassLensOptions(string Selected, double Inset);

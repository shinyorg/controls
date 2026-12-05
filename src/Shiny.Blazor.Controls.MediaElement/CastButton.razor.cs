using Microsoft.AspNetCore.Components;

namespace Shiny.Blazor.Controls.Media;

/// <summary>
/// A cast button for a <see cref="MediaElement"/> placed anywhere on the page: it opens Safari's AirPlay picker, or
/// the cast dialog in Chrome and Edge. The counterpart of the MAUI <c>CastButton</c>.
/// </summary>
/// <remarks>
/// Renders nothing until the player can cast (<see cref="MediaElement.CanCast"/>): where the browser has no picker,
/// external playback is off, or no device has been found yet. Takes the theme's primary colour while casting.
/// </remarks>
/// <example>
/// <code>
/// &lt;MediaElement @ref="player" Source="clip.mp4" /&gt;
/// &lt;CastButton Player="player" /&gt;
/// </code>
/// </example>
public partial class CastButton : IDisposable
{
    MediaElement? subscribed;

    /// <summary>The player to send to another device.</summary>
    [Parameter] public MediaElement? Player { get; set; }

    /// <summary>Extra CSS classes on the button.</summary>
    [Parameter] public string? CssClass { get; set; }

    /// <summary>Inline style on the button.</summary>
    [Parameter] public string? Style { get; set; }

    string Label => this.Player?.IsExternalPlaybackActive == true ? "Playing on another device" : "Play on another device";

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (ReferenceEquals(this.subscribed, this.Player))
            return;

        if (this.subscribed is not null)
            this.subscribed.ExternalPlaybackStateChanged -= this.OnPlayerChanged;

        this.subscribed = this.Player;

        if (this.subscribed is not null)
            this.subscribed.ExternalPlaybackStateChanged += this.OnPlayerChanged;
    }

    void OnPlayerChanged() => _ = this.InvokeAsync(this.StateHasChanged);

    Task ShowPickerAsync() => this.Player?.TryShowExternalPlaybackPickerAsync() ?? Task.CompletedTask;

    /// <inheritdoc />
    public void Dispose()
    {
        if (this.subscribed is not null)
            this.subscribed.ExternalPlaybackStateChanged -= this.OnPlayerChanged;

        this.subscribed = null;
    }
}

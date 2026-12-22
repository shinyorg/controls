using System.Diagnostics.CodeAnalysis;

namespace Shiny.Blazor.Controls.Analysis;

/// <summary>
/// Tracks the <see cref="IAudioFilter"/> a Blazor host was given and turns it into the Web Audio node list its script
/// builds (<see cref="AudioFilterGraph"/>), re-sending it whenever a setting inside the filter changes.
/// </summary>
/// <remarks>Used by the Blazor <c>MediaElement</c> and <c>CameraView</c>; public for hosts of your own.</remarks>
public sealed class BrowserAudioFilter : IDisposable
{
    const DynamicallyAccessedMemberTypes JsonSerialized = DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicConstructors;

    IDisposable? watch;
    bool hasApplied;

    /// <summary>The filter last passed to <see cref="Track"/>.</summary>
    public IAudioFilter? Filter { get; private set; }

    /// <summary>
    /// Start tracking <paramref name="filter"/>. Returns <c>true</c> when it differs from the one tracked before (or on
    /// the first call), meaning its nodes need sending. <paramref name="onChanged"/> is raised — on whatever thread
    /// made the change — when a setting inside it changes later.
    /// </summary>
    public bool Track(IAudioFilter? filter, Action onChanged)
    {
        if (this.hasApplied && ReferenceEquals(filter, this.Filter))
            return false;

        this.hasApplied = true;
        this.watch?.Dispose();
        this.Filter = filter;
        this.watch = AudioFilterGraph.Watch(filter, onChanged);
        return true;
    }

    /// <summary>
    /// The nodes for the tracked filter (empty for none), and whether it could be described at all: a custom
    /// <see cref="IAudioFilter"/> cannot run in a browser, so it yields an empty list and <c>false</c>.
    /// </summary>
    [DynamicDependency(JsonSerialized, typeof(AudioFilterNode))]
    public IReadOnlyList<AudioFilterNode> Describe(out bool supported)
    {
        var nodes = AudioFilterGraph.Describe(this.Filter);
        supported = nodes is not null;
        return nodes ?? [];
    }

    /// <summary>Whether a filter (with anything enabled in it) is tracked.</summary>
    public bool IsActive => this.Filter is not null && this.Describe(out _).Count > 0;

    /// <summary>The message a host reports when the filter is custom.</summary>
    public const string UnsupportedMessage = "A custom IAudioFilter cannot run in the browser, which processes audio on a thread .NET cannot reach; use the built-in filters (EqualizerFilter, BiquadFilter, GainFilter, CompressorFilter, NoiseGateFilter, AudioFilterChain, AudioFilters presets).";

    /// <inheritdoc />
    public void Dispose()
    {
        this.watch?.Dispose();
        this.watch = null;
    }
}

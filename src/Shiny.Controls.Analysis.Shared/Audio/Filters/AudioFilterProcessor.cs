namespace Shiny.Controls.Analysis;

/// <summary>
/// Runs a host's current <see cref="IAudioFilter"/> on the audio thread: swaps it in safely when the host assigns a
/// new one, resets it on a discontinuity, and contains a filter that throws (logged once, then bypassed) so a bug in
/// a custom filter is heard as unfiltered audio rather than a crashed app.
/// </summary>
/// <remarks>
/// The hosts use this internally; it is public for anyone writing their own <c>IMediaPlayerBackend</c>.
/// <see cref="Filter"/> and <see cref="Reset"/> may be called from any thread; <see cref="Process"/> from one audio
/// thread.
/// </remarks>
public sealed class AudioFilterProcessor
{
    IAudioFilter? filter;
    IAudioFilter? running;
    volatile bool resetPending;
    bool faulted;

    /// <summary>The filter to run, or <c>null</c> to pass audio through. Takes effect at the next buffer.</summary>
    public IAudioFilter? Filter
    {
        get => Volatile.Read(ref this.filter);
        set => Volatile.Write(ref this.filter, value);
    }

    /// <summary>Whether a filter is assigned (whether or not it has faulted).</summary>
    public bool HasFilter => this.Filter is not null;

    /// <summary>Tell the filter the audio jumped (a seek, a new source, a new recording).</summary>
    public void Reset() => this.resetPending = true;

    /// <summary>Filter <paramref name="interleaved"/> in place. Returns whether a filter ran.</summary>
    public bool Process(Span<float> interleaved, int sampleRate, int channels)
    {
        var current = this.Filter;
        if (!ReferenceEquals(current, this.running))
        {
            this.running = current;
            this.faulted = false;
            this.resetPending = true;
        }

        if (current is null || this.faulted)
            return false;

        try
        {
            if (this.resetPending)
            {
                this.resetPending = false;
                current.Reset();
            }
            current.Process(interleaved, sampleRate, channels);
            return true;
        }
        catch (Exception ex)
        {
            this.faulted = true;
            Console.Error.WriteLine($"[Shiny] audio filter {current.GetType().Name} threw and is bypassed: {ex}");
            return false;
        }
    }
}

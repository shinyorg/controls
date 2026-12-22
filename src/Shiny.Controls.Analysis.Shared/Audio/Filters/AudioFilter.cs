using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Shiny.Controls.Analysis;

/// <summary>
/// Base for the built-in audio filters: change notification, an <see cref="IsEnabled"/> bypass, and format tracking
/// so a subclass only has to say what to do when the format changes and how to process a buffer.
/// </summary>
/// <remarks>
/// Properties may be set from any thread while audio is flowing; the audio thread picks a change up at its next
/// buffer. They are plain CLR properties, so XAML can set them but not bind them — keep the filter in your view
/// model and set its properties from there to drive them from UI.
/// </remarks>
public abstract class AudioFilter : IAudioFilter, INotifyPropertyChanged
{
    int preparedRate;
    int preparedChannels;
    int version;
    int appliedVersion = -1;
    bool enabled = true;

    /// <summary>Whether the filter runs. A disabled filter passes audio through untouched. Default <c>true</c>.</summary>
    public bool IsEnabled
    {
        get => this.enabled;
        set
        {
            if (this.Set(ref this.enabled, value) && value)
                this.resetPending = true; // stale state from before it was bypassed would click
        }
    }

    volatile bool resetPending;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised (on the thread that made the change) whenever any setting of this filter, or of a filter or band inside it, changes.</summary>
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void Process(Span<float> interleaved, int sampleRate, int channels)
    {
        if (!this.enabled || sampleRate <= 0 || channels <= 0 || interleaved.Length < channels)
            return;

        if (sampleRate != this.preparedRate || channels != this.preparedChannels)
        {
            this.preparedRate = sampleRate;
            this.preparedChannels = channels;
            this.appliedVersion = -1;
            this.OnFormatChanged(sampleRate, channels);
        }
        else if (this.resetPending)
        {
            this.OnReset();
        }
        this.resetPending = false;

        var current = Volatile.Read(ref this.version);
        if (current != this.appliedVersion)
        {
            this.appliedVersion = current;
            this.OnSettingsChanged(sampleRate, channels);
        }

        var length = interleaved.Length - interleaved.Length % channels;
        this.OnProcess(interleaved[..length], sampleRate, channels);
    }

    /// <inheritdoc />
    public void Reset() => this.resetPending = true;

    /// <summary>The format changed (and on first use): size per-channel state. Settings are applied right after.</summary>
    protected abstract void OnFormatChanged(int sampleRate, int channels);

    /// <summary>A setting changed: recompute coefficients. Called on the audio thread before the next buffer.</summary>
    protected virtual void OnSettingsChanged(int sampleRate, int channels) { }

    /// <summary>Clear the state carried between buffers (filter memory, envelopes).</summary>
    protected abstract void OnReset();

    /// <summary>Process a buffer of whole frames in place.</summary>
    protected abstract void OnProcess(Span<float> interleaved, int sampleRate, int channels);

    /// <summary>Mark the settings dirty and raise the change events.</summary>
    protected void NotifyChanged([CallerMemberName] string? property = null)
    {
        Interlocked.Increment(ref this.version);
        if (property is not null)
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Assign <paramref name="value"/> and notify when it differs.</summary>
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        this.NotifyChanged(property);
        return true;
    }

    internal static float DbToGain(double db) => (float)Math.Pow(10, db / 20);

    internal static double GainToDb(double gain) => 20 * Math.Log10(Math.Max(gain, 1e-9));

    // one-pole smoothing coefficient for a time constant in milliseconds
    internal static float TimeCoefficient(double ms, int sampleRate)
        => ms <= 0 ? 0f : (float)Math.Exp(-1d / (ms / 1000d * sampleRate));
}

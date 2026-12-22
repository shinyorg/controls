using System.Collections;

namespace Shiny.Controls.Analysis;

/// <summary>
/// Several filters run one after another, in order — a high-pass, then a gate, then a compressor. Add, remove or
/// reorder them while audio is flowing. A chain is itself a filter, so chains nest.
/// </summary>
/// <example>
/// In XAML the filters are the chain's children:
/// <code>
/// &lt;media:MediaElement.AudioFilter&gt;
///     &lt;media:AudioFilterChain&gt;
///         &lt;media:HighPassFilter Frequency="90" /&gt;
///         &lt;media:CompressorFilter ThresholdDb="-20" Ratio="3" /&gt;
///     &lt;/media:AudioFilterChain&gt;
/// &lt;/media:MediaElement.AudioFilter&gt;
/// </code>
/// </example>
public class AudioFilterChain : AudioFilter, IList<IAudioFilter>, IList
{
    readonly List<IAudioFilter> filters = [];
    IAudioFilter[] snapshot = [];

    /// <summary>An empty chain (a pass-through).</summary>
    public AudioFilterChain() { }

    /// <summary>A chain of <paramref name="filters"/>, in order.</summary>
    public AudioFilterChain(params IEnumerable<IAudioFilter> filters)
    {
        foreach (var filter in filters)
            this.Add(filter);
    }

    /// <summary>The filters, in the order they run.</summary>
    public IReadOnlyList<IAudioFilter> Filters => Volatile.Read(ref this.snapshot);

    /// <inheritdoc />
    protected override void OnFormatChanged(int sampleRate, int channels) { } // each filter tracks the format itself

    /// <inheritdoc />
    protected override void OnReset()
    {
        foreach (var filter in Volatile.Read(ref this.snapshot))
            filter.Reset();
    }

    /// <inheritdoc />
    protected override void OnProcess(Span<float> interleaved, int sampleRate, int channels)
    {
        foreach (var filter in Volatile.Read(ref this.snapshot))
            filter.Process(interleaved, sampleRate, channels);
    }

    void OnChildChanged(object? sender, EventArgs e) => this.NotifyChanged(null);

    void Attach(IAudioFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (ReferenceEquals(filter, this))
            throw new ArgumentException("A chain cannot contain itself.", nameof(filter));

        if (filter is AudioFilter observable)
            observable.Changed += this.OnChildChanged;

        // a filter joining mid-stream starts clean rather than with whatever it last heard elsewhere
        filter.Reset();
    }

    void Detach(IAudioFilter filter)
    {
        if (filter is AudioFilter observable)
            observable.Changed -= this.OnChildChanged;
    }

    void Publish()
    {
        Volatile.Write(ref this.snapshot, [.. this.filters]);
        this.NotifyChanged(nameof(this.Filters));
    }


    // ── IList<IAudioFilter> ──────────────────────────────────────────────────────────────────────

    /// <inheritdoc />
    public IAudioFilter this[int index]
    {
        get => this.filters[index];
        set
        {
            this.Detach(this.filters[index]);
            this.Attach(value);
            this.filters[index] = value;
            this.Publish();
        }
    }

    /// <inheritdoc cref="ICollection{T}.Count" />
    public int Count => this.filters.Count;

    /// <inheritdoc />
    public bool IsReadOnly => false;

    /// <inheritdoc />
    public void Add(IAudioFilter item)
    {
        this.Attach(item);
        this.filters.Add(item);
        this.Publish();
    }

    /// <inheritdoc />
    public void Insert(int index, IAudioFilter item)
    {
        this.Attach(item);
        this.filters.Insert(index, item);
        this.Publish();
    }

    /// <inheritdoc />
    public bool Remove(IAudioFilter item)
    {
        if (!this.filters.Remove(item))
            return false;

        this.Detach(item);
        this.Publish();
        return true;
    }

    /// <inheritdoc cref="IList{T}.RemoveAt" />
    public void RemoveAt(int index)
    {
        this.Detach(this.filters[index]);
        this.filters.RemoveAt(index);
        this.Publish();
    }

    /// <inheritdoc cref="ICollection{T}.Clear" />
    public void Clear()
    {
        foreach (var filter in this.filters)
            this.Detach(filter);
        this.filters.Clear();
        this.Publish();
    }

    /// <inheritdoc />
    public bool Contains(IAudioFilter item) => this.filters.Contains(item);

    /// <inheritdoc />
    public int IndexOf(IAudioFilter item) => this.filters.IndexOf(item);

    /// <inheritdoc />
    public void CopyTo(IAudioFilter[] array, int arrayIndex) => this.filters.CopyTo(array, arrayIndex);

    /// <inheritdoc />
    public IEnumerator<IAudioFilter> GetEnumerator() => this.filters.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();


    // ── IList (XAML adds children through it) ────────────────────────────────────────────────────

    bool IList.IsFixedSize => false;
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this.filters;

    object? IList.this[int index]
    {
        get => this[index];
        set => this[index] = (IAudioFilter)value!;
    }

    int IList.Add(object? value)
    {
        this.Add((IAudioFilter)value!);
        return this.filters.Count - 1;
    }

    bool IList.Contains(object? value) => value is IAudioFilter f && this.Contains(f);
    int IList.IndexOf(object? value) => value is IAudioFilter f ? this.IndexOf(f) : -1;
    void IList.Insert(int index, object? value) => this.Insert(index, (IAudioFilter)value!);

    void IList.Remove(object? value)
    {
        if (value is IAudioFilter f)
            this.Remove(f);
    }

    void ICollection.CopyTo(Array array, int index) => ((ICollection)this.filters).CopyTo(array, index);
}

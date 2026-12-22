using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Shiny.Controls.Analysis;

/// <summary>
/// A parametric equalizer: any number of <see cref="EqualizerBand"/>s run in series. Start from
/// <see cref="ThreeBand"/> (bass / mid / treble) or <see cref="Graphic"/> (ten octave bands), or add bands of your own.
/// </summary>
/// <example>
/// <code>
/// var eq = EqualizerFilter.ThreeBand(bassDb: 4, midDb: 0, trebleDb: -2);
/// media.AudioFilter = eq;
/// eq.Bands[0].GainDb = 6;   // live — heard on the next buffer
/// </code>
/// </example>
public class EqualizerFilter : AudioFilter
{
    EqualizerBand[] snapshot = [];
    Biquad[] sections = [];

    /// <summary>An equalizer with no bands (a pass-through until bands are added).</summary>
    public EqualizerFilter()
    {
        this.Bands.CollectionChanged += this.OnBandsChanged;
    }

    /// <summary>The bands, applied in order. Add, remove or change them at any time.</summary>
    public ObservableCollection<EqualizerBand> Bands { get; } = [];

    /// <summary>
    /// Bass, mid and treble: a low shelf at 250 Hz, a peaking band at 1 kHz and a high shelf at 4 kHz.
    /// </summary>
    public static EqualizerFilter ThreeBand(double bassDb = 0, double midDb = 0, double trebleDb = 0)
    {
        var eq = new EqualizerFilter();
        eq.Bands.Add(new EqualizerBand(BiquadKind.LowShelf, 250, bassDb));
        eq.Bands.Add(new EqualizerBand(BiquadKind.Peaking, 1000, midDb, 0.7));
        eq.Bands.Add(new EqualizerBand(BiquadKind.HighShelf, 4000, trebleDb));
        return eq;
    }

    /// <summary>
    /// A ten-band graphic equalizer: peaking bands an octave apart at 31, 62, 125, 250, 500 Hz and 1, 2, 4, 8, 16 kHz
    /// (Q 1.41, one octave wide), all at 0 dB unless <paramref name="gainsDb"/> gives them a level.
    /// </summary>
    public static EqualizerFilter Graphic(params double[] gainsDb)
    {
        double[] centres = [31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000];
        var eq = new EqualizerFilter();
        for (var i = 0; i < centres.Length; i++)
            eq.Bands.Add(new EqualizerBand(BiquadKind.Peaking, centres[i], i < gainsDb.Length ? gainsDb[i] : 0, 1.41));
        return eq;
    }

    void OnBandsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (EqualizerBand band in e.OldItems)
                band.PropertyChanged -= this.OnBandChanged;
        }
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var band in this.snapshot)
                band.PropertyChanged -= this.OnBandChanged;
        }
        foreach (var band in this.Bands)
        {
            band.PropertyChanged -= this.OnBandChanged;
            band.PropertyChanged += this.OnBandChanged;
        }

        // the audio thread reads an array, never the collection, so a change on the UI thread can't race it
        Volatile.Write(ref this.snapshot, [.. this.Bands]);
        this.NotifyChanged(nameof(this.Bands));
    }

    void OnBandChanged(object? sender, PropertyChangedEventArgs e) => this.NotifyChanged(null);

    /// <inheritdoc />
    protected override void OnFormatChanged(int sampleRate, int channels) => this.sections = [];

    /// <inheritdoc />
    protected override void OnSettingsChanged(int sampleRate, int channels)
    {
        var bands = Volatile.Read(ref this.snapshot);
        if (this.sections.Length != bands.Length)
        {
            // keep the memory of bands that survive so a band added mid-play doesn't click the rest
            var resized = new Biquad[bands.Length];
            Array.Copy(this.sections, resized, Math.Min(this.sections.Length, bands.Length));
            this.sections = resized;
        }

        for (var i = 0; i < bands.Length; i++)
        {
            var band = bands[i];
            this.sections[i].Configure(band.Kind, band.Frequency, band.Q, band.GainDb, sampleRate, channels);
        }
    }

    /// <inheritdoc />
    protected override void OnReset()
    {
        foreach (var section in this.sections)
            section.Clear();
    }

    /// <inheritdoc />
    protected override void OnProcess(Span<float> interleaved, int sampleRate, int channels)
    {
        var bands = Volatile.Read(ref this.snapshot);
        var count = Math.Min(bands.Length, this.sections.Length);
        for (var i = 0; i < count; i++)
        {
            // a flat peaking or shelf band changes nothing — skip the work
            if (!bands[i].IsFlat)
                this.sections[i].Process(interleaved, channels);
        }
    }
}


/// <summary>One band of an <see cref="EqualizerFilter"/>.</summary>
public class EqualizerBand : INotifyPropertyChanged
{
    BiquadKind kind = BiquadKind.Peaking;
    double frequency = 1000;
    double gainDb;
    double q = 1;

    /// <summary>A peaking band at 1 kHz, 0 dB, Q 1.</summary>
    public EqualizerBand() { }

    /// <summary>A band of <paramref name="kind"/> at <paramref name="frequency"/> Hz.</summary>
    public EqualizerBand(BiquadKind kind, double frequency, double gainDb = 0, double q = 1)
    {
        this.kind = kind;
        this.frequency = frequency;
        this.gainDb = gainDb;
        this.q = q;
    }

    /// <summary>The band's response. Default <see cref="BiquadKind.Peaking"/>.</summary>
    public BiquadKind Kind { get => this.kind; set => this.Set(ref this.kind, value); }

    /// <summary>The centre (peaking) or corner (shelf, pass) frequency in Hz. Default 1000.</summary>
    public double Frequency { get => this.frequency; set => this.Set(ref this.frequency, value); }

    /// <summary>Boost or cut in dB for peaking and shelf bands. Default 0.</summary>
    public double GainDb { get => this.gainDb; set => this.Set(ref this.gainDb, value); }

    /// <summary>How narrow a peaking band is (1.41 ≈ one octave, 4.3 ≈ a third), or how sharp a pass corner. Default 1.</summary>
    public double Q { get => this.q; set => this.Set(ref this.q, value); }

    // peaking and shelf bands at (near) 0 dB are an identity
    internal bool IsFlat => this.kind is BiquadKind.Peaking or BiquadKind.LowShelf or BiquadKind.HighShelf && Math.Abs(this.gainDb) < 0.01;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    void Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}

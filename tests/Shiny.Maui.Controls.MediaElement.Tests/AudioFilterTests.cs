using Shiny.Controls.Media;
using Shiny.Maui.Controls.Media;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Media.Tests;

public class AudioFilterTests
{
    const int Rate = 48000;

    static float[] Sine(double frequency, double amplitude = 0.5, int channels = 1, double seconds = 0.5)
    {
        var frames = (int)(Rate * seconds);
        var samples = new float[frames * channels];
        for (var f = 0; f < frames; f++)
        {
            var v = (float)(amplitude * Math.Sin(2 * Math.PI * frequency * f / Rate));
            for (var c = 0; c < channels; c++)
                samples[f * channels + c] = v;
        }
        return samples;
    }

    // RMS of the second half, after the filter has settled
    static double Rms(float[] samples)
    {
        var tail = samples.AsSpan(samples.Length / 2);
        var sum = 0d;
        foreach (var s in tail)
            sum += s * s;
        return Math.Sqrt(sum / tail.Length);
    }

    static double Db(float[] after, float[] before) => 20 * Math.Log10(Rms(after) / Rms(before));

    static float[] Run(IAudioFilter filter, float[] input, int channels = 1, int block = 512)
    {
        var output = (float[])input.Clone();
        for (var i = 0; i < output.Length; i += block * channels)
            filter.Process(output.AsSpan(i, Math.Min(block * channels, output.Length - i)), Rate, channels);
        return output;
    }

    [Fact]
    public void A_high_pass_removes_rumble_and_keeps_speech()
    {
        var low = Sine(30);
        var mid = Sine(1000);

        Db(Run(new HighPassFilter { Frequency = 120 }, low), low).ShouldBeLessThan(-18);
        Db(Run(new HighPassFilter { Frequency = 120 }, mid), mid).ShouldBeInRange(-0.5, 0.5);
    }

    [Fact]
    public void A_low_pass_removes_hiss_and_keeps_speech()
    {
        var high = Sine(16000);
        var mid = Sine(500);

        Db(Run(new LowPassFilter { Frequency = 3000 }, high), high).ShouldBeLessThan(-25);
        Db(Run(new LowPassFilter { Frequency = 3000 }, mid), mid).ShouldBeInRange(-0.5, 0.5);
    }

    [Fact]
    public void A_peaking_band_boosts_its_centre_by_its_gain()
    {
        var tone = Sine(1000);
        var eq = new EqualizerFilter();
        eq.Bands.Add(new EqualizerBand(BiquadKind.Peaking, 1000, 6, 1));

        Db(Run(eq, tone), tone).ShouldBeInRange(5.8, 6.2);
    }

    [Fact]
    public void Shelves_move_the_bass_and_treble_and_leave_the_middle()
    {
        var bass = Sine(60);
        var treble = Sine(12000);
        var mid = Sine(1000);

        Db(Run(EqualizerFilter.ThreeBand(bassDb: 6), bass), bass).ShouldBeInRange(5.5, 6.2);
        Db(Run(EqualizerFilter.ThreeBand(trebleDb: -6), treble), treble).ShouldBeInRange(-6.2, -5.5);
        Db(Run(EqualizerFilter.ThreeBand(bassDb: 6, trebleDb: -6), mid), mid).ShouldBeInRange(-1, 1);
    }

    [Fact]
    public void A_notch_removes_mains_hum()
    {
        var hum = Sine(50, seconds: 2);   // a notch this narrow takes a moment to settle
        Db(Run(AudioFilters.HumRemoval(50), hum), hum).ShouldBeLessThan(-30);
    }

    [Fact]
    public void Gain_scales_the_level()
    {
        var tone = Sine(440);
        Db(Run(new GainFilter(6), tone), tone).ShouldBeInRange(5.9, 6.1);
        Db(Run(new GainFilter(-12), tone), tone).ShouldBeInRange(-12.1, -11.9);
    }

    [Fact]
    public void A_compressor_turns_loud_audio_down_and_leaves_quiet_audio_alone()
    {
        var loud = Sine(440, amplitude: 0.9);    // ≈ −1 dBFS peak
        var quiet = Sine(440, amplitude: 0.01);  // −40 dBFS

        var compressor = new CompressorFilter { ThresholdDb = -20, Ratio = 4, KneeDb = 0 };
        Db(Run(compressor, loud), loud).ShouldBeLessThan(-10);

        Db(Run(new CompressorFilter { ThresholdDb = -20, Ratio = 4, KneeDb = 0 }, quiet), quiet).ShouldBeInRange(-0.1, 0.1);
    }

    [Fact]
    public void A_noise_gate_silences_noise_below_its_threshold_and_passes_speech()
    {
        var noise = Sine(200, amplitude: 0.001);   // −60 dBFS
        var speech = Sine(200, amplitude: 0.3);

        Db(Run(new NoiseGateFilter { ThresholdDb = -40, RangeDb = -60 }, noise), noise).ShouldBeLessThan(-50);
        Db(Run(new NoiseGateFilter { ThresholdDb = -40 }, speech), speech).ShouldBeInRange(-0.1, 0.1);
    }

    [Fact]
    public void Stereo_channels_are_filtered_independently_of_each_other()
    {
        var stereo = Sine(30, channels: 2);
        stereo.AsSpan().Fill(0);
        var left = Sine(30);
        for (var i = 0; i < left.Length; i++)
            stereo[i * 2] = left[i];   // right stays silent

        var output = Run(new HighPassFilter { Frequency = 120 }, stereo, channels: 2);

        for (var i = 1; i < output.Length; i += 2)
            output[i].ShouldBe(0f);
    }

    [Fact]
    public void A_disabled_filter_passes_audio_through_untouched()
    {
        var tone = Sine(440);
        var output = Run(new GainFilter(12) { IsEnabled = false }, tone);
        output.ShouldBe(tone);
    }

    [Fact]
    public void A_chain_runs_its_filters_in_order_and_reports_changes()
    {
        var tone = Sine(440);
        var chain = new AudioFilterChain { new GainFilter(6), new GainFilter(-12) };
        Db(Run(chain, tone), tone).ShouldBeInRange(-6.1, -5.9);

        var changes = 0;
        chain.Changed += (_, _) => changes++;
        ((GainFilter)chain[0]).GainDb = 3;
        chain.Add(new HighPassFilter());
        changes.ShouldBe(2);
    }

    [Fact]
    public void A_setting_changed_mid_stream_is_heard_on_the_next_buffer()
    {
        var tone = Sine(440);
        var gain = new GainFilter(0);
        Run(gain, tone);

        gain.GainDb = -20;
        Db(Run(gain, tone), tone).ShouldBeInRange(-20.1, -19.9);
    }

    [Fact]
    public void The_processor_bypasses_a_filter_that_throws()
    {
        var processor = new AudioFilterProcessor { Filter = new ThrowingFilter() };
        var buffer = new float[] { 0.5f, 0.5f };

        processor.Process(buffer, Rate, 1).ShouldBeFalse();
        processor.Process(buffer, Rate, 1).ShouldBeFalse();
        buffer.ShouldBe([0.5f, 0.5f]);

        // a new filter gets a fresh start
        processor.Filter = new GainFilter(-6);
        processor.Process(buffer, Rate, 1).ShouldBeTrue();
    }

    [Fact]
    public void The_browser_description_flattens_chains_and_equalizers()
    {
        var chain = new AudioFilterChain
        {
            new HighPassFilter { Frequency = 90, Q = 1 },
            EqualizerFilter.ThreeBand(bassDb: 3),          // the flat mid and treble bands are dropped
            new CompressorFilter { AttackMs = 10 },
            new NoiseGateFilter(),
            new GainFilter(2) { IsEnabled = false }        // disabled: dropped
        };

        var nodes = AudioFilterGraph.Describe(chain)!;

        nodes.Select(n => n.Type).ShouldBe(["biquad", "biquad", "compressor", "gate"]);
        nodes[0].Kind.ShouldBe("highpass");
        nodes[0].Q.ShouldBe(0, 1e-9);                      // Q 1 is 0 dB in Web Audio's low/high-pass
        nodes[1].Kind.ShouldBe("lowshelf");
        nodes[2].Attack.ShouldBe(0.01, 1e-9);              // seconds in Web Audio
    }

    [Fact]
    public void The_browser_description_refuses_a_custom_filter()
        => AudioFilterGraph.Describe(new AudioFilterChain { new GainFilter(), new ThrowingFilter() }).ShouldBeNull();

    sealed class ThrowingFilter : IAudioFilter
    {
        public void Process(Span<float> interleaved, int sampleRate, int channels) => throw new InvalidOperationException("boom");
        public void Reset() { }
    }
}


public class MediaElementAudioFilterTests : MediaTestBase
{
    [Fact]
    public void The_filter_reaches_the_backend_on_connect_and_on_change()
    {
        var eq = EqualizerFilter.ThreeBand();
        var element = new MediaElement { AudioFilter = eq }.Connected();
        this.Backend.AudioFilter.ShouldBeSameAs(eq);

        var night = AudioFilters.NightMode();
        element.AudioFilter = night;
        this.Backend.AudioFilter.ShouldBeSameAs(night);

        element.AudioFilter = null;
        this.Backend.AudioFilter.ShouldBeNull();
    }

    [Fact]
    public void The_fullscreen_mirror_does_not_clear_the_owners_filter()
    {
        var eq = EqualizerFilter.ThreeBand();
        var owner = new MediaElement { AudioFilter = eq }.Connected();

        _ = new MediaElement(owner).Connected();

        this.Backend.AudioFilter.ShouldBeSameAs(eq);
    }
}


public class MediaPlaybackRateTests : MediaTestBase
{
    [Theory]
    [InlineData(1, 1.25)]
    [InlineData(2, 0.5)]        // wraps from the fastest to the slowest
    [InlineData(1.1, 1.25)]     // a speed set in code that isn't in the list steps to the next one up
    [InlineData(1.2500001, 1.5)]
    public void Next_steps_up_and_wraps(double current, double expected)
        => MediaPlaybackRates.Next(MediaPlaybackRates.Default, current).ShouldBe(expected);

    [Fact]
    public void Format_drops_trailing_zeros_and_follows_the_culture()
    {
        MediaPlaybackRates.Format(1, System.Globalization.CultureInfo.InvariantCulture).ShouldBe("1×");
        MediaPlaybackRates.Format(0.75, System.Globalization.CultureInfo.InvariantCulture).ShouldBe("0.75×");
        MediaPlaybackRates.Format(1.5, new System.Globalization.CultureInfo("fr-FR")).ShouldBe("1,5×");
    }

    [Fact]
    public void The_fullscreen_mirror_moves_the_owners_speed_too()
    {
        var owner = new MediaElement { ShowPlaybackRateButton = true }.Connected();
        var mirror = new MediaElement(owner).Connected();

        mirror.PlaybackRate.ShouldBe(1);
        typeof(MediaElement).GetMethod("StepPlaybackRate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(mirror, null);

        mirror.PlaybackRate.ShouldBe(1.25);
        owner.PlaybackRate.ShouldBe(1.25);
        this.Backend.Rate.ShouldBe(1.25);
    }
}

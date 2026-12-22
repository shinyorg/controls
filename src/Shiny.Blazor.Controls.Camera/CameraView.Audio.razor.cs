using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Shiny.Blazor.Controls.Camera;

// The microphone, fed to an IAudioAnalyzer (a speech caption analyzer) — independent of the video stream, so it runs
// whether or not the preview is started.
public partial class CameraView
{
    readonly string audioKey = $"shiny-camera-audio-{Guid.NewGuid():N}";
    IJSObjectReference? audioModule;
    IAudioAnalyzer? appliedAudioAnalyzer;
    AudioAnalysisSession? audioSession;

    /// <summary>
    /// The audio analyzer fed the microphone (null = none) — the same analyzers a <c>MediaElement</c> takes. The
    /// microphone is opened (asking permission) while one is assigned and closed when it is cleared. Positions are
    /// time since the microphone opened.
    /// </summary>
    [Parameter] public IAudioAnalyzer? AudioAnalyzer { get; set; }

    /// <summary>
    /// The filter applied to the microphone (null = none): a <see cref="NoiseGateFilter"/>, a
    /// <see cref="HighPassFilter"/>, a preset such as <see cref="AudioFilters.SpeechCleanup"/>, several in an
    /// <see cref="AudioFilterChain"/>. It changes what the <see cref="AudioAnalyzer"/> hears and the sound of a
    /// recording started while it is assigned; changing a setting on it is heard straight away.
    /// </summary>
    /// <remarks>
    /// Built from Web Audio nodes, so only the built-in filters run here — a custom <see cref="IAudioFilter"/> is
    /// reported through <c>OnError</c> and ignored. A filter assigned after a recording started is not added to it.
    /// </remarks>
    [Parameter] public IAudioFilter? AudioFilter { get; set; }

    readonly BrowserAudioFilter browserFilter = new();
    bool audioFilterDirty;

    IReadOnlyList<AudioFilterNode> AudioFilterNodes() => this.browserFilter.Describe(out _);

    async Task ApplyAudioFilterAsync()
    {
        var changed = this.browserFilter.Track(this.AudioFilter, this.OnAudioFilterSettingChanged);
        if (!changed && !this.audioFilterDirty)
            return;

        this.audioFilterDirty = false;
        var nodes = this.browserFilter.Describe(out var supported);
        if (changed && !supported)
            await this.OnError.InvokeAsync(BrowserAudioFilter.UnsupportedMessage);

        try
        {
            if (this.audioModule is not null && this.audioSession is not null)
                await this.audioModule.InvokeVoidAsync("setStreamFilters", this.audioKey, nodes);
            if (this.module is not null)
                await this.module.InvokeVoidAsync("setRecordingFilters", this.videoEl, nodes);
        }
        catch (JSDisconnectedException)
        {
            // circuit gone
        }
    }

    void OnAudioFilterSettingChanged()
    {
        this.audioFilterDirty = true;
        _ = this.InvokeAsync(this.ApplyAudioFilterAsync);
    }

    async Task ApplyAudioAnalyzerAsync()
    {
        await this.ApplyAudioFilterAsync();

        if (ReferenceEquals(this.appliedAudioAnalyzer, this.AudioAnalyzer) || this.selfRef is null)
            return;

        this.appliedAudioAnalyzer = this.AudioAnalyzer;
        await this.StopAudioAsync();
        if (this.AudioAnalyzer is null)
            return;

        this.audioSession = new AudioAnalysisSession(this.AudioAnalyzer);
        this.audioModule ??= await this.JS.InvokeAsync<IJSObjectReference>("import", "./_content/Shiny.Blazor.Controls.Analysis/audio-analysis.js");
        var opened = await this.audioModule.InvokeAsync<bool>("startMicrophone", this.audioKey, this.selfRef, this.audioSession.SampleRate, this.AudioFilterNodes());
        if (!opened)
            await this.OnError.InvokeAsync("Microphone access was denied, so the audio analyzer receives no audio.");
    }

    async Task StopAudioAsync()
    {
        if (this.audioModule is not null)
        {
            try
            {
                await this.audioModule.InvokeVoidAsync("stopStream", this.audioKey);
            }
            catch (JSDisconnectedException)
            {
                // circuit gone
            }
        }

        if (this.audioSession is not null)
        {
            await this.audioSession.DisposeAsync();
            this.audioSession = null;
        }
    }

    /// <summary>Invoked from the audio worklet with ~100 ms of float32 mono samples.</summary>
    [JSInvokable]
    public void OnAudio(byte[] samples, int sampleRate, double position) => this.audioSession?.Push(samples, sampleRate, position);
}

using System.Diagnostics;
using System.Runtime.InteropServices;
using AudioToolbox;
using AVFoundation;
using CoreFoundation;
using CoreMedia;
using Foundation;
using Shiny.Controls.Media.Rtsp;
#if IOS || MACCATALYST
using UIKit;
#endif

namespace Shiny.Maui.Controls.Media;

/// <summary>
/// Plays an <see cref="RtspMediaSource"/> on iOS, Mac Catalyst and macOS, where AVPlayer has no RTSP client. Shiny's
/// own client (<see cref="RtspStreamClient"/>, RTP over TCP) hands H.264/H.265 pictures to an
/// <see cref="AVSampleBufferDisplayLayer"/> and AAC/G.711 audio to an <see cref="AVSampleBufferAudioRenderer"/>, both
/// decoded by the system (VideoToolbox, AudioToolbox) and kept in step by one <see cref="AVSampleBufferRenderSynchronizer"/>.
/// </summary>
/// <remarks>
/// <para>
/// <b>The clock.</b> Each track's RTP timestamps are turned into seconds from that track's first packet, and placed on
/// one host clock at the moment that packet arrived. The synchronizer runs a fixed delay behind that clock (a quarter
/// of a second with <see cref="RtspMediaSource.LowLatency"/>, a second without), which is the jitter it can absorb.
/// A track that drifts more than half a second from the host clock (a camera clock that runs fast or slow) is put
/// back on it. Audio and video line up to within the network's jitter; RTCP sender reports are not used.
/// </para>
/// <para>
/// <b>Pause</b> on a live stream means stop showing it: packets keep arriving and are dropped, and resuming goes back
/// to live at the next keyframe. <b>Stop</b> ends the RTSP session; <see cref="Play"/> after it opens a new one.
/// </para>
/// <para>
/// Not supported here (and not advertised in <see cref="Capabilities"/>): Picture-in-Picture, AirPlay, background
/// audio, frame and audio analysis, audio filters and playback rate.
/// </para>
/// </remarks>
sealed class AppleRtspPlayerBackend : IMediaPlayerBackend
{
    readonly object gate = new();
    readonly AVSampleBufferDisplayLayer displayLayer = new();
    readonly AVSampleBufferAudioRenderer audioRenderer = new();
    readonly AVSampleBufferRenderSynchronizer synchronizer = new();
    // null before iOS 17, where samples go to the layer itself (see the constructor)
    readonly AVSampleBufferVideoRenderer? videoRenderer;

    IApplePlayerOutput? output;
    RtspMediaSource? source;
    RtspStreamClient? client;
    CancellationTokenSource? sessionCts;
    int generation;

    // read-loop state, under the gate
    CMVideoFormatDescription? videoFormat;
    int videoFormatVersion = -1;
    CMFormatDescription? audioFormat;
    RtpClock? videoClock;
    RtpClock? audioClock;
    double? videoOrigin;
    double? audioOrigin;
    long hostStart;
    bool clockRunning;
    bool playing;
    long playStartTicks;
    TimeSpan playedBefore;

    MediaAspect aspect = MediaAspect.AspectFit;
    bool keepScreenOn;
    bool disposed;
#if MACOS
    NSObject? idleActivity;
#endif

    public AppleRtspPlayerBackend()
    {
        // iOS 17 / macOS 14 split the layer's renderer out so it can join a synchronizer; before that, the layer
        // follows the synchronizer's clock as its control timebase instead.
        if (OperatingSystem.IsIOSVersionAtLeast(17) || OperatingSystem.IsMacCatalystVersionAtLeast(17) || OperatingSystem.IsMacOSVersionAtLeast(14))
        {
            this.videoRenderer = this.displayLayer.SampleBufferRenderer;
            this.synchronizer.Add(this.videoRenderer);
        }
        else
        {
            // the binding doesn't declare IAVQueuedSampleBufferRendering on the layer, so it can't join the synchronizer
            this.displayLayer.ControlTimebase = this.synchronizer.Timebase;
        }

        this.synchronizer.Add(this.audioRenderer);
        this.displayLayer.BackgroundColor = new CoreGraphics.CGColor(0, 0, 0);
        this.ApplyGravity();
    }


    public MediaPlaybackCapabilities Capabilities => MediaPlaybackCapabilities.Volume;

    public MediaElementState State { get; private set; } = MediaElementState.None;

    /// <summary>How long the stream has been shown: a live stream has no position in a timeline.</summary>
    public TimeSpan Position
    {
        get
        {
            lock (this.gate)
            {
                return this.playing && this.playStartTicks != 0
                    ? this.playedBefore + Stopwatch.GetElapsedTime(this.playStartTicks)
                    : this.playedBefore;
            }
        }
    }

    public TimeSpan Duration => TimeSpan.Zero;

    public double BufferedProgress => 0d;

    public Size VideoSize { get; private set; }

    public bool IsPictureInPictureActive => false;

    public event EventHandler<MediaElementState>? StateChanged;
    public event EventHandler? MediaOpened;
    public event EventHandler? VideoSizeChanged;
    public event EventHandler<MediaFailure>? Failed;

    // A live camera feed has no end, no PiP and no lock-screen controls here.
#pragma warning disable CS0067
    public event EventHandler? MediaEnded;
    public event EventHandler<bool>? PictureInPictureChanged;
    public event EventHandler<MediaRemoteCommand>? RemoteCommandReceived;
#pragma warning restore CS0067


    // ── output ───────────────────────────────────────────────────────────────────────────────────

    public void SetOutput(object? nativeView)
    {
        this.output?.SetSampleLayer(null);
        this.output = nativeView as IApplePlayerOutput;
        this.output?.SetSampleLayer(this.displayLayer);
    }


    // ── source ───────────────────────────────────────────────────────────────────────────────────

    public async Task OpenAsync(MediaSource? source, CancellationToken ct = default)
    {
        var generation = await this.CloseSessionAsync().ConfigureAwait(true);
        this.source = source as RtspMediaSource;
        this.SetVideoSize(Size.Zero);
        this.playedBefore = TimeSpan.Zero;

        if (source is null)
        {
            this.SetState(MediaElementState.None);
            return;
        }

        if (this.source?.Uri is null)
        {
            this.RaiseFailed(new MediaFailure($"Could not resolve media source '{source}'"));
            return;
        }

        await this.StartSessionAsync(generation, ct).ConfigureAwait(true);
    }

    async Task StartSessionAsync(int generation, CancellationToken ct)
    {
        var rtsp = this.source!;
        this.SetState(MediaElementState.Opening);

        var client = new RtspStreamClient(new RtspStreamOptions
        {
            Uri = rtsp.Uri!,
            UserName = rtsp.UserName,
            Password = rtsp.Password,
            Timeout = rtsp.Timeout > TimeSpan.Zero ? rtsp.Timeout : TimeSpan.FromSeconds(10),
            IncludeAudio = rtsp.IncludeAudio
        });

        var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        this.client = client;
        this.sessionCts = cts;
        client.Failed += ex => this.OnMain(() => this.OnSessionFailed(generation, ex));

        try
        {
            await client.StartAsync(c => this.OnTracksReady(c, generation), cts.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested || generation != this.generation)
        {
            // superseded by another source, or closed
            return;
        }
        catch (Exception ex)
        {
            if (generation == this.generation)
            {
                await this.CloseSessionAsync().ConfigureAwait(true);
                this.RaiseFailed(new MediaFailure(Describe(ex), ex));
            }
            return;
        }

        if (generation != this.generation)
            return;

        this.SetState(this.playing ? MediaElementState.Buffering : MediaElementState.Paused);
        this.MediaOpened?.Invoke(this, EventArgs.Empty);
    }

    // Called on the connecting thread between SETUP and PLAY: no packet has arrived yet.
    void OnTracksReady(RtspStreamClient client, int generation)
    {
        lock (this.gate)
        {
            this.ResetClock();

            if (client.Video is { } video)
            {
                this.videoClock = new RtpClock(client.VideoClockRate);
                video.AccessUnitReady += unit => this.OnVideo(video, unit, generation);

                // the SDP usually carries the parameter sets, so the size is known before the first picture
                this.UpdateVideoFormat(video);
            }

            if (client.Audio is { } audio)
            {
                this.audioClock = new RtpClock(audio.SampleRate);
                this.audioFormat = CreateAudioFormat(audio);
                audio.AccessUnitReady += unit => this.OnAudio(unit, generation);
            }
        }
    }

    static string Describe(Exception ex) => ex switch
    {
        UnauthorizedAccessException or RtspException or NotSupportedException or TimeoutException => ex.Message,
        System.Net.Sockets.SocketException socket => $"Could not connect to the RTSP server: {socket.Message}",
        _ => $"RTSP playback failed: {ex.Message}"
    };

    void OnSessionFailed(int generation, Exception ex)
    {
        if (generation != this.generation || this.disposed)
            return;

        _ = this.CloseSessionAsync();
        this.RaiseFailed(new MediaFailure(Describe(ex), ex));
    }

    /// <summary>End the current session (if any) and invalidate its callbacks. Returns the new generation.</summary>
    async Task<int> CloseSessionAsync()
    {
        var generation = Interlocked.Increment(ref this.generation);
        var client = this.client;
        this.client = null;

        this.sessionCts?.Cancel();
        this.sessionCts?.Dispose();
        this.sessionCts = null;

        lock (this.gate)
        {
            this.ResetClock();
            this.videoFormat = null;
            this.videoFormatVersion = -1;
            this.audioFormat = null;
            this.videoClock = null;
            this.audioClock = null;
        }

        this.synchronizer.Rate = 0;
        this.FlushVideo();
        this.audioRenderer.Flush();

        if (client is not null)
            await client.DisposeAsync().ConfigureAwait(true);

        return generation;
    }


    // ── samples (read loop) ──────────────────────────────────────────────────────────────────────

    void OnVideo(VideoDepacketizer video, VideoAccessUnit unit, int generation)
    {
        CMSampleBuffer? sample;

        lock (this.gate)
        {
            if (generation != this.generation || this.videoClock is null)
                return;

            this.UpdateVideoFormat(video);

            if (!this.playing || this.videoFormat is null)
                return;

            // after a pause or a format change the decoder has to start again at a keyframe
            if (!this.clockRunning && !unit.IsKeyframe)
                return;

            var pts = this.ToHostSeconds(ref this.videoOrigin, this.videoClock, unit.RtpTimestamp);
            sample = CreateVideoSample(this.videoFormat, unit, pts);
            if (sample is null)
                return;

            this.EnsureClockRunning(pts);
        }

        using (sample)
        {
            // the decoder stops after an interruption (app backgrounded, decoder reset) until it is flushed
            if (this.RequiresFlush())
                this.FlushVideo();

            this.EnqueueVideo(sample);
        }
    }

    // the layer's own flag is the pre-iOS 17 path, obsoleted once the renderer carries it
#pragma warning disable CA1422, CA1416
    bool RequiresFlush() => this.videoRenderer?.RequiresFlushToResumeDecoding ?? this.displayLayer.RequiresFlushToResumeDecoding;

    void EnqueueVideo(CMSampleBuffer sample)
    {
        if (this.videoRenderer is not null)
            this.videoRenderer.Enqueue(sample);
        else
            this.displayLayer.Enqueue(sample);
    }

    void FlushVideo()
    {
        if (this.videoRenderer is not null)
            this.videoRenderer.Flush();
        else
            this.displayLayer.Flush();
    }
#pragma warning restore CA1422, CA1416

    void OnAudio(AudioAccessUnit unit, int generation)
    {
        CMSampleBuffer? sample;

        lock (this.gate)
        {
            if (generation != this.generation || this.audioClock is null || this.audioFormat is null || !this.playing)
                return;

            // with video, audio waits for the first picture so the two start together
            if (!this.clockRunning && this.videoClock is not null)
                return;

            var pts = this.ToHostSeconds(ref this.audioOrigin, this.audioClock, unit.RtpTimestamp);
            sample = CreateAudioSample(this.audioFormat, unit, pts);
            if (sample is null)
                return;

            this.EnsureClockRunning(pts);
        }

        using (sample)
            this.audioRenderer.Enqueue(sample);
    }

    /// <summary>
    /// Place an RTP timestamp on the host clock: the track's first packet lands at the moment it arrived, the rest
    /// follow by their timestamps. A track more than half a second off the host clock is re-anchored.
    /// </summary>
    double ToHostSeconds(ref double? origin, RtpClock clock, uint timestamp)
    {
        var now = Stopwatch.GetElapsedTime(this.hostStart).TotalSeconds;
        var media = clock.ToSeconds(timestamp);

        origin ??= now - media;
        var pts = origin.Value + media;

        if (Math.Abs(pts - now) > 0.5)
        {
            origin = now - media;
            pts = now;
        }

        return pts;
    }

    void EnsureClockRunning(double firstPts)
    {
        if (this.clockRunning)
            return;

        this.clockRunning = true;
        var delay = this.source?.LowLatency == false ? 1.0 : 0.25;
        this.synchronizer.SetRate(1, CMTime.FromSeconds(firstPts - delay, 90000));
        this.OnMain(this.OnFirstSample);
    }

    void OnFirstSample()
    {
        if (this.playing && this.State is MediaElementState.Buffering or MediaElementState.Paused or MediaElementState.Opening)
            this.SetState(MediaElementState.Playing);
    }

    void ResetClock()
    {
        this.hostStart = Stopwatch.GetTimestamp();
        this.videoOrigin = null;
        this.audioOrigin = null;
        this.videoClock?.Reset();
        this.audioClock?.Reset();
        this.clockRunning = false;
    }

    void UpdateVideoFormat(VideoDepacketizer video)
    {
        if (video.ParameterSetVersion == this.videoFormatVersion || !video.HasParameterSets)
            return;

        this.videoFormatVersion = video.ParameterSetVersion;
        var format = CreateVideoFormat(video);
        if (format is null)
            return;

        this.videoFormat = format;

        // a new format starts from a keyframe, on a decoder flushed of the old one
        if (this.clockRunning)
            this.clockRunning = false;

        var dimensions = format.Dimensions;
        this.OnMain(() => this.SetVideoSize(new Size(dimensions.Width, dimensions.Height)));
    }

    static CMVideoFormatDescription? CreateVideoFormat(VideoDepacketizer video)
    {
        CMFormatDescriptionError error;
        var format = video.Codec == RtspVideoCodec.H265
            ? CMVideoFormatDescription.FromHevcParameterSets([video.Vps!, video.Sps!, video.Pps!], 4, null!, out error)
            : CMVideoFormatDescription.FromH264ParameterSets([video.Sps!, video.Pps!], 4, out error);

        return error == CMFormatDescriptionError.None ? format : null;
    }

    /// <summary>
    /// Wrap encoded bytes in a block buffer. ⚠️ <c>AssureMemoryNow</c> is required: without it the managed-array
    /// overload leaves the block unallocated, and the decoder reports <c>kCMBlockBufferUnallocatedBlockErr</c> (-12707)
    /// for every sample while the layer stays black and reports nothing.
    /// </summary>
    static CMBlockBuffer? CreateBlock(byte[] data, out CMBlockBufferError error)
        => CMBlockBuffer.FromMemoryBlock(data, 0, CMBlockBufferFlags.AssureMemoryNow, out error);

    static CMSampleBuffer? CreateVideoSample(CMVideoFormatDescription format, VideoAccessUnit unit, double pts)
    {
        using var block = CreateBlock(unit.Data, out var blockError);
        if (block is null || blockError != CMBlockBufferError.None)
            return null;

        var timing = new CMSampleTimingInfo
        {
            PresentationTimeStamp = CMTime.FromSeconds(pts, 90000),
            DecodeTimeStamp = CMTime.Invalid,
            Duration = CMTime.Invalid
        };

        var sample = CMSampleBuffer.CreateReady(block, format, 1, [timing], [(nuint)unit.Data.Length], out var sampleError);
        if (sample is null || sampleError != CMSampleBufferError.None)
            return null;

        if (!unit.IsKeyframe)
        {
            if (sample.GetSampleAttachments(true) is [{ } attachment, ..])
                attachment.NotSync = true;
        }

        return sample;
    }

    static CMSampleBuffer? CreateAudioSample(CMFormatDescription format, AudioAccessUnit unit, double pts)
    {
        using var block = CreateBlock(unit.Data, out var blockError);
        if (block is null || blockError != CMBlockBufferError.None)
            return null;

        var time = CMTime.FromSeconds(pts, 90000);

        // AAC is one compressed packet; G.711 is one byte per sample, a packet per sample
        var packets = format.AudioFormatType == AudioFormatType.MPEG4AAC
            ? new[] { new AudioStreamPacketDescription { StartOffset = 0, DataByteSize = unit.Data.Length, VariableFramesInPacket = 0 } }
            : null;

        var sample = packets is not null
            ? CMSampleBuffer.CreateReadyWithPacketDescriptions(block, format, 1, time, packets, out var error)
            : CMSampleBuffer.CreateReadyWithPacketDescriptions(block, format, unit.SampleFrames, time, null!, out error);

        return error == CMSampleBufferError.None ? sample : null;
    }


    // ── audio format (no managed constructor exists for CMAudioFormatDescription) ─────────────────

    [DllImport("/System/Library/Frameworks/CoreMedia.framework/CoreMedia")]
    static extern int CMAudioFormatDescriptionCreate(
        IntPtr allocator, ref AudioStreamBasicDescription asbd, nuint layoutSize, IntPtr layout,
        nuint magicCookieSize, byte[]? magicCookie, IntPtr extensions, out IntPtr formatDescriptionOut);

    static CMFormatDescription? CreateAudioFormat(AudioDepacketizer audio)
    {
        AudioStreamBasicDescription asbd;
        byte[]? cookie = null;

        if (audio.Codec == RtspAudioCodec.Aac)
        {
            asbd = new AudioStreamBasicDescription
            {
                SampleRate = audio.SampleRate,
                Format = AudioFormatType.MPEG4AAC,
                FramesPerPacket = 1024,
                ChannelsPerFrame = audio.Channels
            };
            cookie = BuildEsds(audio.AudioSpecificConfig!);
        }
        else
        {
            asbd = new AudioStreamBasicDescription
            {
                SampleRate = audio.SampleRate,
                Format = audio.Codec == RtspAudioCodec.Pcmu ? AudioFormatType.ULaw : AudioFormatType.ALaw,
                FramesPerPacket = 1,
                ChannelsPerFrame = audio.Channels,
                BitsPerChannel = 8,
                BytesPerFrame = audio.Channels,
                BytesPerPacket = audio.Channels
            };
        }

        var status = CMAudioFormatDescriptionCreate(IntPtr.Zero, ref asbd, 0, IntPtr.Zero,
            (nuint)(cookie?.Length ?? 0), cookie, IntPtr.Zero, out var handle);

        return status == 0 && handle != IntPtr.Zero ? CMFormatDescription.Create(handle, true) : null;
    }

    /// <summary>
    /// Wrap an AAC <c>AudioSpecificConfig</c> in the MPEG-4 <c>ES_Descriptor</c> (ISO 14496-1 7.2.6.5) AudioToolbox
    /// takes as the AAC magic cookie, as an MP4 file's <c>esds</c> box carries it.
    /// </summary>
    internal static byte[] BuildEsds(byte[] audioSpecificConfig)
    {
        byte[] decoderSpecific = [0x05, (byte)audioSpecificConfig.Length, .. audioSpecificConfig];
        byte[] decoderConfig =
        [
            0x04, (byte)(13 + decoderSpecific.Length),
            0x40,                   // objectTypeIndication: MPEG-4 audio
            0x15,                   // streamType audio (5) << 2 | reserved 1
            0x00, 0x00, 0x00,       // bufferSizeDB
            0x00, 0x00, 0x00, 0x00, // maxBitrate
            0x00, 0x00, 0x00, 0x00, // avgBitrate
            .. decoderSpecific
        ];
        byte[] slConfig = [0x06, 0x01, 0x02];

        return [0x03, (byte)(3 + decoderConfig.Length + slConfig.Length), 0x00, 0x00, 0x00, .. decoderConfig, .. slConfig];
    }


    // ── transport ────────────────────────────────────────────────────────────────────────────────

    public void Play()
    {
        if (this.disposed)
            return;

        // after Stop (or a failure) the session is gone: open a new one and play it
        if (this.client is null && this.source?.Uri is not null)
        {
            lock (this.gate)
                this.playing = true;

            _ = this.RestartAsync();
            return;
        }

        lock (this.gate)
        {
            if (this.playing)
                return;

            this.playing = true;
            this.playStartTicks = Stopwatch.GetTimestamp();
            this.ResetClock();
            this.client?.Video?.RequestKeyframe();
        }

        this.FlushVideo();
        this.audioRenderer.Flush();

        if (this.State is MediaElementState.Paused or MediaElementState.Stopped)
            this.SetState(MediaElementState.Buffering);
    }

    async Task RestartAsync()
    {
        var generation = await this.CloseSessionAsync().ConfigureAwait(true);
        lock (this.gate)
            this.playStartTicks = Stopwatch.GetTimestamp();

        await this.StartSessionAsync(generation, CancellationToken.None).ConfigureAwait(true);
    }

    public void Pause()
    {
        lock (this.gate)
        {
            if (!this.playing)
                return;

            this.playedBefore += Stopwatch.GetElapsedTime(this.playStartTicks);
            this.playing = false;
            this.clockRunning = false;
        }

        this.synchronizer.Rate = 0;

        if (this.State is MediaElementState.Playing or MediaElementState.Buffering)
            this.SetState(MediaElementState.Paused);
    }

    public void Stop()
    {
        lock (this.gate)
        {
            this.playing = false;
            this.playedBefore = TimeSpan.Zero;
        }

        _ = this.CloseSessionAsync();
        this.SetState(MediaElementState.Stopped);
    }

    // a live stream can't be moved through
    public void Seek(TimeSpan position)
    {
    }

    public void SetVolume(double volume) => this.audioRenderer.Volume = (float)Math.Clamp(volume, 0d, 1d);

    public void SetMuted(bool muted) => this.audioRenderer.Muted = muted;

    // live: real time only
    public void SetRate(double rate)
    {
    }

    // a live stream doesn't end, so there is nothing to loop
    public void SetLooping(bool looping)
    {
    }

    public void SetAspect(MediaAspect aspect)
    {
        this.aspect = aspect;
        this.ApplyGravity();
    }

    void ApplyGravity()
        => this.displayLayer.VideoGravity = this.aspect switch
        {
            MediaAspect.AspectFill => AVPlayerLayer.GravityResizeAspectFill.ToString(),
            MediaAspect.Fill => AVPlayerLayer.GravityResize.ToString(),
            _ => AVPlayerLayer.GravityResizeAspect.ToString()
        };

    public void SetKeepScreenOn(bool keepOn)
    {
        if (this.keepScreenOn == keepOn)
            return;

        this.keepScreenOn = keepOn;

#if IOS || MACCATALYST
        UIApplication.SharedApplication.IdleTimerDisabled = keepOn;
#elif MACOS
        if (keepOn)
        {
            this.idleActivity ??= NSProcessInfo.ProcessInfo.BeginActivity(
                NSActivityOptions.IdleDisplaySleepDisabled, "Shiny RTSP playback");
        }
        else if (this.idleActivity is not null)
        {
            NSProcessInfo.ProcessInfo.EndActivity(this.idleActivity);
            this.idleActivity = null;
        }
#endif
    }

    // no BackgroundAudio capability: the session keeps running while backgrounded only as long as the OS allows
    public void SetBackgroundPlayback(bool enabled, MediaMetadata? metadata)
    {
    }

    public Task<bool> TryEnterPictureInPictureAsync() => Task.FromResult(false);

    public Task ExitPictureInPictureAsync() => Task.CompletedTask;


    // ── state ────────────────────────────────────────────────────────────────────────────────────

    void SetVideoSize(Size size)
    {
        if (size == this.VideoSize)
            return;

        this.VideoSize = size;
        this.VideoSizeChanged?.Invoke(this, EventArgs.Empty);
    }

    void SetState(MediaElementState state)
    {
        if (this.State == state)
            return;

        this.State = state;
        this.StateChanged?.Invoke(this, state);
    }

    void RaiseFailed(MediaFailure failure)
    {
        lock (this.gate)
            this.playing = false;

        this.State = MediaElementState.Failed;
        this.StateChanged?.Invoke(this, MediaElementState.Failed);
        this.Failed?.Invoke(this, failure);
    }

    void OnMain(Action action)
    {
        if (NSThread.IsMain)
            action();
        else
            DispatchQueue.MainQueue.DispatchAsync(action);
    }


    public void Dispose()
    {
        if (this.disposed)
            return;

        this.disposed = true;
        this.SetKeepScreenOn(false);
        this.output?.SetSampleLayer(null);
        this.output = null;

        _ = this.CloseSessionAsync().ContinueWith(_ => this.OnMain(() =>
        {
            this.displayLayer.Dispose();
            this.audioRenderer.Dispose();
            this.synchronizer.Dispose();
        }), TaskScheduler.Default);
    }
}

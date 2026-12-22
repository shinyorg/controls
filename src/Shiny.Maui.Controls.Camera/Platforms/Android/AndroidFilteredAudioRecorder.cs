using Android.Media;
using Java.Nio;

namespace Shiny.Maui.Controls.Camera;

/// <summary>
/// The sound track of a filtered Android recording. CameraX's <c>Recorder</c> captures its own audio with no way to
/// change it, so a recording with an <see cref="CameraView.AudioFilter"/> records the picture silently while this
/// reads the microphone, runs the filter, encodes AAC and keeps the encoded samples; <see cref="Mux"/> then joins
/// them with CameraX's video track into the final file. The camera's audio analyzer is fed from here for the
/// duration, since two captures of one microphone are not something every device allows.
/// </summary>
sealed class AndroidFilteredAudioRecorder
{
    const int SampleRate = 48000;
    const int ChunkFrames = 1024;
    const int BitRate = 128_000;
    const string AacMime = "audio/mp4a-latm";

    // MediaCodec.INFO_* and BUFFER_FLAG_* by value — stable since API 16
    const int InfoOutputFormatChanged = -2;
    const int FlagCodecConfig = 2;
    const int FlagEndOfStream = 4;

    readonly AudioFilterProcessor filter;
    readonly AudioAnalysisPipeline analysis;
    readonly List<EncodedAudio> encoded = [];
    readonly TaskCompletionSource done = new(TaskCreationOptions.RunContinuationsAsynchronously);

    AudioRecord? record;
    MediaCodec? codec;
    Thread? thread;
    volatile bool running;
    long framesQueued;

    public AndroidFilteredAudioRecorder(AudioFilterProcessor filter, AudioAnalysisPipeline analysis)
    {
        this.filter = filter;
        this.analysis = analysis;
    }

    /// <summary>The encoder's output format, once it has produced one.</summary>
    public MediaFormat? Format { get; private set; }

    /// <summary><c>System.nanoTime()</c> of the first sample captured, 0 until the first read.</summary>
    public long FirstSampleNanos { get; private set; }

    /// <summary>Open the microphone and the encoder and start capturing. False when either could not be opened.</summary>
    public bool Start()
    {
        var minimum = AudioRecord.GetMinBufferSize(SampleRate, ChannelIn.Mono, Encoding.Pcm16bit);
        var record = new AudioRecord(AudioSource.Camcorder, SampleRate, ChannelIn.Mono, Encoding.Pcm16bit, Math.Max(minimum, ChunkFrames * 8));
        if (record.State != State.Initialized)
        {
            record.Release();
            return false;
        }

        MediaCodec codec;
        try
        {
            var format = MediaFormat.CreateAudioFormat(AacMime, SampleRate, 1);
            format.SetInteger(MediaFormat.KeyAacProfile, (int)MediaCodecProfileType.Aacobjectlc);
            format.SetInteger(MediaFormat.KeyBitRate, BitRate);
            format.SetInteger(MediaFormat.KeyMaxInputSize, ChunkFrames * 2);
            codec = MediaCodec.CreateEncoderByType(AacMime);
            codec.Configure(format, null, null, MediaCodecConfigFlags.Encode);
            codec.Start();
        }
        catch
        {
            record.Release();
            return false;
        }

        this.record = record;
        this.codec = codec;
        this.filter.Reset();
        this.running = true;
        record.StartRecording();
        this.thread = new Thread(this.Run) { IsBackground = true, Name = "shiny.camera.recordaudio" };
        this.thread.Start();
        return true;
    }

    /// <summary>Stop capturing, flush the encoder and wait for the last sample.</summary>
    public async Task StopAsync()
    {
        if (!this.running)
            return;

        this.running = false;
        await this.done.Task.ConfigureAwait(false);
    }

    void Run()
    {
        var record = this.record!;
        var codec = this.codec!;
        var pcm = new short[ChunkFrames];
        var floats = new float[ChunkFrames];
        var bytes = new byte[ChunkFrames * 2];
        var info = new MediaCodec.BufferInfo();

        try
        {
            while (this.running)
            {
                var read = record.Read(pcm, 0, pcm.Length);
                if (read < 0)
                    break;

                if (read > 0)
                {
                    this.Anchor(record, read);
                    this.Filter(pcm, floats, bytes, read);
                    this.Queue(codec, bytes, read * 2, false);
                    this.Drain(codec, info);
                }
            }

            this.Queue(codec, bytes, 0, true);
            this.DrainToEnd(codec, info);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("[Shiny.Camera] filtered recording audio failed: " + ex);
        }
        finally
        {
            try { record.Stop(); } catch { /* already stopped */ }
            record.Release();
            try { codec.Stop(); } catch { /* already stopped */ }
            codec.Release();
            this.done.TrySetResult();
        }
    }

    // When frame 0 was captured, in System.nanoTime(): the device's own timestamp where it has one, else the time
    // the first read returned less the audio it carried.
    void Anchor(AudioRecord record, int read)
    {
        if (this.FirstSampleNanos != 0)
            return;

        var stamp = new AudioTimestamp();
        if (record.GetTimestamp(stamp, AudioTimebase.Monotonic) == 0 && stamp.NanoTime > 0)
            this.FirstSampleNanos = stamp.NanoTime - stamp.FramePosition * 1_000_000_000L / SampleRate;
        else
            this.FirstSampleNanos = Java.Lang.JavaSystem.NanoTime() - read * 1_000_000_000L / SampleRate;
    }

    void Filter(short[] pcm, float[] floats, byte[] bytes, int read)
    {
        for (var i = 0; i < read; i++)
            floats[i] = pcm[i] / 32768f;

        var span = floats.AsSpan(0, read);
        if (this.filter.Process(span, SampleRate, 1))
        {
            for (var i = 0; i < read; i++)
                pcm[i] = (short)Math.Clamp(MathF.Round(floats[i] * 32768f), short.MinValue, short.MaxValue);
        }

        if (this.analysis.WantsAudio())
            this.analysis.Push(span, SampleRate, 1);

        System.Buffer.BlockCopy(pcm, 0, bytes, 0, read * 2);
    }

    void Queue(MediaCodec codec, byte[] bytes, int length, bool endOfStream)
    {
        var index = codec.DequeueInputBuffer(10_000);
        if (index < 0)
            return; // the encoder is backed up; dropping 20 ms beats stalling the microphone

        var input = codec.GetInputBuffer(index)!;
        input.Clear();
        input.Put(bytes, 0, length);
        var pts = this.framesQueued * 1_000_000L / SampleRate;
        this.framesQueued += length / 2;
        codec.QueueInputBuffer(index, 0, length, pts, endOfStream ? MediaCodecBufferFlags.EndOfStream : MediaCodecBufferFlags.None);
    }

    // Take whatever the encoder has ready, without waiting. Returns true once it has produced end of stream.
    bool Drain(MediaCodec codec, MediaCodec.BufferInfo info, long timeoutUs = 0)
    {
        while (true)
        {
            var index = codec.DequeueOutputBuffer(info, timeoutUs);
            if (index == InfoOutputFormatChanged)
            {
                this.Format = codec.OutputFormat;
            }
            else if (index >= 0)
            {
                var flags = (int)info.Flags;
                if ((flags & FlagCodecConfig) == 0 && info.Size > 0)
                {
                    var output = codec.GetOutputBuffer(index)!;
                    var data = new byte[info.Size];
                    output.Position(info.Offset);
                    output.Get(data, 0, info.Size);
                    this.encoded.Add(new EncodedAudio(data, info.PresentationTimeUs));
                }
                codec.ReleaseOutputBuffer(index, false);
                if ((flags & FlagEndOfStream) != 0)
                    return true;
            }
            else
            {
                return false; // nothing ready (INFO_TRY_AGAIN_LATER)
            }
        }
    }

    void DrainToEnd(MediaCodec codec, MediaCodec.BufferInfo info)
    {
        var deadline = DateTime.UtcNow.AddSeconds(2);
        var ended = false;
        while (!ended && DateTime.UtcNow < deadline)
            ended = this.Drain(codec, info, 10_000);
    }


    /// <summary>
    /// Write <paramref name="output"/>: the video track of <paramref name="videoPath"/> (CameraX's silent recording)
    /// plus the filtered audio, shifted so the audio captured when the video started lands at 0. Without any audio
    /// (the encoder never produced a format) the video is moved over as it is.
    /// </summary>
    public void Mux(string videoPath, long videoStartNanos, string output)
    {
        if (this.Format is not { } audioFormat || this.encoded.Count == 0 || videoStartNanos == 0)
        {
            File.Move(videoPath, output, true);
            return;
        }

        var offsetUs = (videoStartNanos - this.FirstSampleNanos) / 1000L;

        using var extractor = new MediaExtractor();
        extractor.SetDataSource(videoPath);
        var videoIndex = Enumerable.Range(0, extractor.TrackCount)
            .FirstOrDefault(i => extractor.GetTrackFormat(i).GetString(MediaFormat.KeyMime)?.StartsWith("video/") == true, -1);
        if (videoIndex < 0)
        {
            File.Move(videoPath, output, true);
            return;
        }

        var videoFormat = extractor.GetTrackFormat(videoIndex);
        var muxer = new MediaMuxer(output, MuxerOutputType.Mpeg4);
        try
        {
            if (videoFormat.ContainsKey(MediaFormat.KeyRotation))
                muxer.SetOrientationHint(videoFormat.GetInteger(MediaFormat.KeyRotation));

            var videoTrack = muxer.AddTrack(videoFormat);
            var audioTrack = muxer.AddTrack(audioFormat);
            muxer.Start();

            extractor.SelectTrack(videoIndex);
            var capacity = videoFormat.ContainsKey(MediaFormat.KeyMaxInputSize) ? videoFormat.GetInteger(MediaFormat.KeyMaxInputSize) : 0;
            var buffer = ByteBuffer.Allocate(Math.Max(capacity, 4 * 1024 * 1024))!;
            var info = new MediaCodec.BufferInfo();

            var size = extractor.ReadSampleData(buffer, 0);
            while (size >= 0)
            {
                // MediaExtractor's SAMPLE_FLAG_SYNC and MediaCodec's BUFFER_FLAG_KEY_FRAME are both 1
                var key = ((int)extractor.SampleFlags & 1) != 0 ? MediaCodecBufferFlags.KeyFrame : MediaCodecBufferFlags.None;
                info.Set(0, size, extractor.SampleTime, key);
                muxer.WriteSampleData(videoTrack, buffer, info);
                extractor.Advance();
                size = extractor.ReadSampleData(buffer, 0);
            }

            // audio captured before the first video frame is dropped; AAC frames are all sync samples
            foreach (var sample in this.encoded.Where(s => s.PtsUs - offsetUs >= 0))
            {
                info.Set(0, sample.Data.Length, sample.PtsUs - offsetUs, MediaCodecBufferFlags.KeyFrame);
                muxer.WriteSampleData(audioTrack, ByteBuffer.Wrap(sample.Data)!, info);
            }

            muxer.Stop();
        }
        finally
        {
            muxer.Release();
        }

        File.Delete(videoPath);
    }

    readonly record struct EncodedAudio(byte[] Data, long PtsUs);
}

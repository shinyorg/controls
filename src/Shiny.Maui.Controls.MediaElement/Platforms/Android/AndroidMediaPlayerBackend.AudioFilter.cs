using AndroidX.Media3.Common.Audio;
using Java.Nio;

namespace Shiny.Maui.Controls.Media;

// Audio filters: an AudioProcessor in ExoPlayer's audio sink, ahead of the analysis tee and the speed/pitch stage.
partial class AndroidMediaPlayerBackend
{
    readonly AudioFilterProcessor filterProcessor = new();
    readonly FilterAudioProcessor filterAudio;

    public void SetAudioFilter(IAudioFilter? filter) => this.filterProcessor.Filter = filter;


    /// <summary>
    /// Runs the element's filter on ExoPlayer's playback thread. It accepts 16-bit and float PCM (what the default
    /// decoders produce) and stays active for both even with no filter assigned: ExoPlayer only reconfigures its
    /// processors at a format change, so one that went inactive couldn't be switched on mid-play. Unfiltered audio is
    /// a straight copy. A flush (a seek, a new item) resets the filter.
    /// </summary>
    internal sealed class FilterAudioProcessor(AudioFilterProcessor processor) : BaseAudioProcessor
    {
        const int EncodingPcm16 = 2;  // C.ENCODING_PCM_16BIT
        const int EncodingFloat = 4;  // C.ENCODING_PCM_FLOAT

        byte[] bytes = [];
        float[] samples = [];

        protected override AudioProcessorAudioFormat OnConfigure(AudioProcessorAudioFormat inputAudioFormat)
        {
            if (inputAudioFormat.Encoding is not (EncodingPcm16 or EncodingFloat))
                return AudioProcessorAudioFormat.NotSet!;

            return inputAudioFormat;
        }

        public override void QueueInput(ByteBuffer inputBuffer)
        {
            var n = inputBuffer.Remaining();
            if (n == 0)
                return;

            var output = this.ReplaceOutputBuffer(n)!;
            if (!processor.HasFilter)
            {
                output.Put(inputBuffer);
                output.Flip();
                return;
            }

            if (this.bytes.Length < n)
                this.bytes = new byte[n];
            inputBuffer.Get(this.bytes, 0, n);

            var format = this.InputAudioFormat!;
            var channels = format.ChannelCount;
            var rate = format.SampleRate;
            var isFloat = format.Encoding == EncodingFloat;
            var count = isFloat ? n / 4 : n / 2;
            count -= count % Math.Max(1, channels);

            if (this.samples.Length < count)
                this.samples = new float[count];

            if (isFloat)
            {
                System.Buffer.BlockCopy(this.bytes, 0, this.samples, 0, count * 4);
            }
            else
            {
                for (var i = 0; i < count; i++)
                    this.samples[i] = (short)(this.bytes[i * 2] | (this.bytes[i * 2 + 1] << 8)) / 32768f;
            }

            if (processor.Process(this.samples.AsSpan(0, count), rate, channels))
            {
                if (isFloat)
                {
                    System.Buffer.BlockCopy(this.samples, 0, this.bytes, 0, count * 4);
                }
                else
                {
                    for (var i = 0; i < count; i++)
                    {
                        var v = (short)Math.Clamp(MathF.Round(this.samples[i] * 32768f), short.MinValue, short.MaxValue);
                        this.bytes[i * 2] = (byte)v;
                        this.bytes[i * 2 + 1] = (byte)(v >> 8);
                    }
                }
            }

            output.Put(this.bytes, 0, n);
            output.Flip();
        }

        protected override void OnFlush() => processor.Reset();

        protected override void OnReset() => processor.Reset();
    }
}

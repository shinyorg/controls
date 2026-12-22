using AVFoundation;
using CoreMedia;
using Foundation;

namespace Shiny.Maui.Controls.Camera;

// Forwards audio CMSampleBuffers from an AVCaptureAudioDataOutput, through the camera's audio filter, to the overlay
// recorder's AVAssetWriter and/or the camera's audio analyzer. The recorder half is only used on the AVAssetWriter recording path (burn-in overlays,
// effects, or an attached audio analyzer); otherwise AVCaptureMovieFileOutput handles audio itself.
sealed class AppleAudioDelegate : AVCaptureAudioDataOutputSampleBufferDelegate
{
    public volatile AppleVideoOverlayRecorder? Recorder;

    /// <summary>The camera's audio analysis pipeline, while an audio analyzer is attached.</summary>
    public volatile AudioAnalysisPipeline? Analysis;

    /// <summary>The camera's audio filter. Applied to the buffer in place, before the analyzer and the recorder see it.</summary>
    public AudioFilterProcessor? Filter;

    float[] samples = [];
    byte[] scratch = [];
    byte[] writeScratch = [];

    public override void DidOutputSampleBuffer(AVCaptureOutput captureOutput, CMSampleBuffer sampleBuffer, AVCaptureConnection connection)
    {
        try
        {
            var filter = this.Filter is { HasFilter: true } f ? f : null;
            var analysis = this.Analysis is { } a && a.WantsAudio() ? a : null;
            if ((filter is not null || analysis is not null)
                && AppleAudioSamples.TryRead(sampleBuffer, ref this.samples, ref this.scratch, out var count, out var rate, out var channels))
            {
                var span = this.samples.AsSpan(0, count);
                if (filter is not null && filter.Process(span, rate, channels))
                    AppleAudioSamples.TryWrite(sampleBuffer, span, ref this.writeScratch);

                analysis?.Push(span, rate, channels);
            }

            this.Recorder?.AppendAudio(sampleBuffer);
        }
        catch
        {
            // native callback — never let a managed exception escape into ObjC
        }
        finally
        {
            sampleBuffer.Dispose();
        }
    }
}

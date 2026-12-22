using AndroidX.Camera.Video;
using AndroidX.Core.Util;

namespace Shiny.Maui.Controls.Camera;

// Listens to CameraX VideoRecordEvents and completes a Task when recording finalizes.
sealed class VideoRecordListener : Java.Lang.Object, IConsumer
{
    readonly TaskCompletionSource<CameraVideo> tcs = new();
    readonly string path;

    public VideoRecordListener(string path) => this.path = path;

    public Task<CameraVideo> Task => this.tcs.Task;

    /// <summary><c>System.nanoTime()</c> when CameraX reported the recording started — where a separately recorded sound track lines up.</summary>
    public long StartNanos { get; private set; }

    public void Accept(Java.Lang.Object? value)
    {
        if (value is VideoRecordEvent.Start)
            this.StartNanos = Java.Lang.JavaSystem.NanoTime();

        if (value is not VideoRecordEvent.Finalize fin)
            return;

        if (fin.HasError)
            this.tcs.TrySetException(new InvalidOperationException($"Video recording failed (error {fin.Error})"));
        else
            this.tcs.TrySetResult(new CameraVideo(this.path));
    }
}

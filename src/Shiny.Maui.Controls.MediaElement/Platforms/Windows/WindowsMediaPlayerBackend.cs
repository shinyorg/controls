using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Media.Casting;
using Windows.Media.Playback;
using Windows.System.Display;
using WinPlayer = Windows.Media.Playback.MediaPlayer;
using WinMediaSource = Windows.Media.Core.MediaSource;

namespace Shiny.Maui.Controls.Media;

/// <summary>
/// The Windows backend, built on <see cref="Windows.Media.Playback.MediaPlayer"/> with a
/// <c>MediaPlayerElement</c> as the output surface (its own transport controls switched off — Shiny draws
/// those).
/// </summary>
class WindowsMediaPlayerBackend : IMediaPlayerBackend
{
    readonly WinPlayer player = new();
    readonly DisplayRequest displayRequest = new();

    MediaPlayerElement? output;
    MediaAspect aspect = MediaAspect.AspectFit;
    MediaMetadata? metadata;
    bool backgroundEnabled;
    bool keepScreenOnActive;
    bool disposed;

    // casting
    bool allowsExternalPlayback = true;
    CastingDevicePicker? castPicker;
    CastingConnection? castConnection;
    string? castDeviceName;
    bool isCasting;

    public WindowsMediaPlayerBackend()
    {
        this.player.AutoPlay = false;
        this.player.MediaEnded += this.OnMediaEnded;
        this.player.MediaFailed += this.OnMediaFailed;
        this.player.MediaOpened += this.OnMediaOpened;
        this.player.PlaybackSession.PlaybackStateChanged += this.OnPlaybackStateChanged;

        // The SMTC integration is what gives Windows its "background" story: the player keeps running when
        // the window is minimised and the OS media flyout drives it.
        this.player.CommandManager.IsEnabled = true;
    }


    public MediaPlaybackCapabilities Capabilities =>
        MediaPlaybackCapabilities.BackgroundAudio
        | MediaPlaybackCapabilities.PlaybackRate
        | MediaPlaybackCapabilities.Volume
        | MediaPlaybackCapabilities.BufferProgress
        | MediaPlaybackCapabilities.ExternalPlayback;
    // No PictureInPicture: WinUI has no per-element PiP. The nearest thing, a compact-overlay AppWindow,
    // shrinks the whole app window rather than detaching the video, so it is not offered as PiP.

    public MediaElementState State { get; private set; } = MediaElementState.None;

    public TimeSpan Position => this.player.PlaybackSession.Position;

    public TimeSpan Duration { get; private set; }

    public double BufferedProgress => Math.Clamp(this.player.PlaybackSession.DownloadProgress, 0d, 1d);

    public Size VideoSize { get; private set; }

    public bool IsPictureInPictureActive => false;

    public event EventHandler<MediaElementState>? StateChanged;
    public event EventHandler? MediaOpened;
    public event EventHandler? VideoSizeChanged;
    public event EventHandler? MediaEnded;
    public event EventHandler<MediaFailure>? Failed;
    // Neither is raised on Windows: there is no per-element PiP API, and the SMTC drives the MediaPlayer
    // directly, so the resulting state change already comes back through PlaybackStateChanged.
#pragma warning disable CS0067
    public event EventHandler<bool>? PictureInPictureChanged;
    public event EventHandler<MediaRemoteCommand>? RemoteCommandReceived;
#pragma warning restore CS0067

    public event EventHandler? ExternalPlaybackChanged;


    public void SetOutput(object? nativeView)
    {
        this.output?.SetMediaPlayer(null);
        this.output = nativeView as MediaPlayerElement;

        if (this.output is null)
            return;

        this.output.AreTransportControlsEnabled = false;
        this.output.SetMediaPlayer(this.player);
        this.ApplyStretch();
    }


    public Task OpenAsync(MediaSource? source, CancellationToken ct = default)
    {
        this.Duration = TimeSpan.Zero;
        this.VideoSize = Size.Zero;

        if (source is null)
        {
            this.player.Source = null;
            this.SetState(MediaElementState.None);
            return Task.CompletedTask;
        }

        var uri = ResolveUri(source);
        if (uri is null)
        {
            this.RaiseFailed(new MediaFailure($"Could not resolve media source '{source}'"));
            return Task.CompletedTask;
        }

        this.SetState(MediaElementState.Opening);

        // Real-time playback drops Media Foundation's buffering, which is what a camera feed wants: no catching up
        // after a stall, just the latest picture. Media Foundation picks UDP or TCP itself; Transport has no effect.
        this.player.RealTimePlayback = source is RtspMediaSource { LowLatency: true };
        this.player.Source = WinMediaSource.CreateFromUri(uri);
        return Task.CompletedTask;
    }

    static Uri? ResolveUri(MediaSource source) => source switch
    {
        // Media Foundation's RTSP source reads the credentials from the URL's user info
        RtspMediaSource rtsp => rtsp.GetUriWithCredentials(),
        UriMediaSource { Uri: { } uri } => uri,
        FileMediaSource { Path: { Length: > 0 } path } => new Uri(path, UriKind.Absolute),
        // MAUI copies Resources/Raw into the package root, so the packaged-content scheme addresses them
        // directly — and works identically packaged or unpackaged.
        ResourceMediaSource { Path: { Length: > 0 } path } => new Uri($"ms-appx:///{path.TrimStart('/')}"),
        _ => null
    };


    public void Play() => this.player.Play();

    public void Pause() => this.player.Pause();

    public void Stop()
    {
        this.player.Pause();
        this.player.PlaybackSession.Position = TimeSpan.Zero;
        this.SetState(MediaElementState.Stopped);
    }

    public void Seek(TimeSpan position)
    {
        if (this.player.PlaybackSession.CanSeek)
            this.player.PlaybackSession.Position = position;
    }

    public void SetVolume(double volume) => this.player.Volume = Math.Clamp(volume, 0d, 1d);

    public void SetMuted(bool muted) => this.player.IsMuted = muted;

    public void SetRate(double rate) => this.player.PlaybackSession.PlaybackRate = rate;

    public void SetLooping(bool looping) => this.player.IsLoopingEnabled = looping;

    public void SetAspect(MediaAspect aspect)
    {
        this.aspect = aspect;
        this.ApplyStretch();
    }

    void ApplyStretch()
    {
        if (this.output is null)
            return;

        // Fully qualified: Microsoft.Maui.Controls also has a Stretch, and both namespaces are in scope
        // here, so the bare name is ambiguous.
        this.output.Stretch = this.aspect switch
        {
            MediaAspect.AspectFill => Microsoft.UI.Xaml.Media.Stretch.UniformToFill,
            MediaAspect.Fill => Microsoft.UI.Xaml.Media.Stretch.Fill,
            _ => Microsoft.UI.Xaml.Media.Stretch.Uniform
        };
    }

    public void SetKeepScreenOn(bool keepOn)
    {
        // RequestActive/RequestRelease are reference-counted; calling either twice in a row leaks a count
        // and the display never sleeps again.
        if (keepOn == this.keepScreenOnActive)
            return;

        if (keepOn)
            this.displayRequest.RequestActive();
        else
            this.displayRequest.RequestRelease();

        this.keepScreenOnActive = keepOn;
    }

    public void SetBackgroundPlayback(bool enabled, MediaMetadata? metadata)
    {
        this.backgroundEnabled = enabled;
        this.metadata = metadata;
        this.PublishTransportControls();
    }

    void PublishTransportControls()
    {
        try
        {
            var controls = this.player.SystemMediaTransportControls;
            controls.IsEnabled = true;
            controls.IsPlayEnabled = true;
            controls.IsPauseEnabled = true;
            controls.IsStopEnabled = true;

            var updater = controls.DisplayUpdater;
            if (this.backgroundEnabled && this.metadata is not null)
            {
                updater.Type = Windows.Media.MediaPlaybackType.Video;
                updater.VideoProperties.Title = this.metadata.Title ?? String.Empty;
                updater.VideoProperties.Subtitle = this.metadata.Artist ?? String.Empty;

                if (Uri.TryCreate(this.metadata.ArtworkUri, UriKind.Absolute, out var artwork))
                    updater.Thumbnail = Windows.Storage.Streams.RandomAccessStreamReference.CreateFromUri(artwork);
            }
            else
            {
                updater.ClearAll();
            }

            updater.Update();
        }
        catch (Exception)
        {
            // SMTC is unavailable in some host configurations (notably unpackaged test hosts). Losing the
            // OS flyout must not take playback down with it.
        }
    }

    public Task<bool> TryEnterPictureInPictureAsync() => Task.FromResult(false);

    public Task ExitPictureInPictureAsync() => Task.CompletedTask;


    // ── casting (Miracast, DLNA and other cast receivers) ────────────────────────────────────────

    public bool IsExternalPlaybackActive => this.isCasting;

    public string? ExternalPlaybackDeviceName => this.isCasting ? this.castDeviceName : null;

    public void SetAllowsExternalPlayback(bool allowed)
    {
        this.allowsExternalPlayback = allowed;
        if (!allowed)
            _ = this.StopExternalPlaybackAsync();
    }

    public Task<bool> TryShowExternalPlaybackPickerAsync(Rect anchor)
    {
        if (!this.allowsExternalPlayback || this.disposed)
            return Task.FromResult(false);

        var hwnd = GetWindowHandle();
        if (hwnd == IntPtr.Zero)
            return Task.FromResult(false);

        try
        {
            this.ReleasePicker();

            var picker = new CastingDevicePicker();
            picker.Filter.SupportsVideo = true;
            picker.Filter.SupportsAudio = true;
            picker.Filter.SupportedCastingSources.Add(this.player.GetAsCastingSource());

            // A WinUI 3 desktop app has no CoreWindow for the picker to find on its own, so it is told which window
            // to belong to, the way FileOpenPicker is.
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

            picker.CastingDeviceSelected += this.OnCastingDeviceSelected;
            this.castPicker = picker;

            picker.Show(
                new Windows.Foundation.Rect(anchor.X, anchor.Y, Math.Max(anchor.Width, 1), Math.Max(anchor.Height, 1)),
                Windows.UI.Popups.Placement.Above);

            return Task.FromResult(true);
        }
        catch (Exception)
        {
            // No picker in this host (some unpackaged or sandboxed configurations). A dead cast button beats a crash.
            this.ReleasePicker();
            return Task.FromResult(false);
        }
    }

    public async Task StopExternalPlaybackAsync()
    {
        var connection = this.castConnection;
        if (connection is null)
            return;

        try
        {
            await connection.DisconnectAsync();
        }
        catch (Exception)
        {
            // already gone
        }

        this.ReleaseConnection();
        this.SetCasting(false);
    }

    // Arrives off the UI thread.
    void OnCastingDeviceSelected(CastingDevicePicker sender, CastingDeviceSelectedEventArgs args)
    {
        var device = args.SelectedCastingDevice;
        OnMain(async () =>
        {
            if (this.disposed)
                return;

            // Picking another receiver while casting moves the cast rather than stacking a second connection.
            this.ReleaseConnection();

            var connection = device.CreateCastingConnection();
            connection.StateChanged += this.OnCastStateChanged;
            connection.ErrorOccurred += this.OnCastError;
            this.castConnection = connection;
            this.castDeviceName = device.FriendlyName;

            try
            {
                var status = await connection.RequestStartCastingAsync(this.player.GetAsCastingSource());
                if (status != CastingConnectionErrorStatus.Succeeded)
                {
                    this.ReleaseConnection();
                    this.SetCasting(false);
                }
            }
            catch (Exception)
            {
                this.ReleaseConnection();
                this.SetCasting(false);
            }
        });
    }

    void OnCastStateChanged(CastingConnection sender, object args)
        => OnMain(() =>
        {
            if (!ReferenceEquals(sender, this.castConnection))
                return;

            switch (sender.State)
            {
                case CastingConnectionState.Connected:
                case CastingConnectionState.Rendering:
                    this.SetCasting(true);
                    break;

                case CastingConnectionState.Disconnected:
                    this.ReleaseConnection();
                    this.SetCasting(false);
                    break;
            }
        });

    void OnCastError(CastingConnection sender, CastingConnectionErrorOccurredEventArgs args)
        => OnMain(() =>
        {
            if (!ReferenceEquals(sender, this.castConnection))
                return;

            this.ReleaseConnection();
            this.SetCasting(false);
        });

    void SetCasting(bool casting)
    {
        if (casting == this.isCasting)
            return;

        this.isCasting = casting;
        this.ExternalPlaybackChanged?.Invoke(this, EventArgs.Empty);
    }

    void ReleaseConnection()
    {
        if (this.castConnection is null)
            return;

        this.castConnection.StateChanged -= this.OnCastStateChanged;
        this.castConnection.ErrorOccurred -= this.OnCastError;
        this.castConnection.Dispose();
        this.castConnection = null;
    }

    void ReleasePicker()
    {
        if (this.castPicker is null)
            return;

        this.castPicker.CastingDeviceSelected -= this.OnCastingDeviceSelected;
        this.castPicker = null;
    }

    static IntPtr GetWindowHandle()
    {
        // Fully qualified: Microsoft.UI.Xaml has an Application too.
        var window = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView
            as Microsoft.UI.Xaml.Window;

        return window is null ? IntPtr.Zero : WinRT.Interop.WindowNative.GetWindowHandle(window);
    }


    // ── player events (all arrive off the UI thread) ─────────────────────────────────────────────

    void OnMediaOpened(WinPlayer sender, object args)
        => OnMain(() =>
        {
            var session = this.player.PlaybackSession;
            this.Duration = session.NaturalDuration;

            // Windows has the natural size by the time it says the media is open, so this always fires
            // ahead of MediaOpened rather than after it as Android's does. The control handles either.
            var size = new Size(session.NaturalVideoWidth, session.NaturalVideoHeight);
            if (size != this.VideoSize)
            {
                this.VideoSize = size;
                this.VideoSizeChanged?.Invoke(this, EventArgs.Empty);
            }

            this.MediaOpened?.Invoke(this, EventArgs.Empty);
            this.PublishTransportControls();
        });

    void OnMediaEnded(WinPlayer sender, object args)
        => OnMain(() => this.MediaEnded?.Invoke(this, EventArgs.Empty));

    void OnMediaFailed(WinPlayer sender, MediaPlayerFailedEventArgs args)
        => OnMain(() => this.RaiseFailed(new MediaFailure(args.ErrorMessage ?? args.Error.ToString())));

    void OnPlaybackStateChanged(MediaPlaybackSession sender, object args)
        => OnMain(() =>
        {
            var state = sender.PlaybackState switch
            {
                MediaPlaybackState.Opening => MediaElementState.Opening,
                MediaPlaybackState.Buffering => MediaElementState.Buffering,
                MediaPlaybackState.Playing => MediaElementState.Playing,
                MediaPlaybackState.Paused => MediaElementState.Paused,
                _ => MediaElementState.None
            };

            this.SetState(state);
        });

    void SetState(MediaElementState state)
    {
        if (this.State == state)
            return;

        this.State = state;
        this.StateChanged?.Invoke(this, state);
    }

    void RaiseFailed(MediaFailure failure)
    {
        this.State = MediaElementState.Failed;
        this.StateChanged?.Invoke(this, MediaElementState.Failed);
        this.Failed?.Invoke(this, failure);
    }

    static void OnMain(Action action)
    {
        if (MainThread.IsMainThread)
            action();
        else
            MainThread.BeginInvokeOnMainThread(action);
    }


    public void Dispose()
    {
        if (this.disposed)
            return;

        this.disposed = true;

        this.SetKeepScreenOn(false);
        this.ReleasePicker();

        // End a cast in progress so the receiver doesn't keep playing a player that no longer exists. Not awaited
        // (Dispose is synchronous), so the connection is unhooked but not disposed under its own disconnect.
        if (this.castConnection is { } connection)
        {
            connection.StateChanged -= this.OnCastStateChanged;
            connection.ErrorOccurred -= this.OnCastError;
            this.castConnection = null;
            try
            {
                _ = connection.DisconnectAsync();
            }
            catch (Exception)
            {
                // already gone
            }
        }

        this.player.MediaEnded -= this.OnMediaEnded;
        this.player.MediaFailed -= this.OnMediaFailed;
        this.player.MediaOpened -= this.OnMediaOpened;
        this.player.PlaybackSession.PlaybackStateChanged -= this.OnPlaybackStateChanged;

        this.output?.SetMediaPlayer(null);
        this.output = null;

        this.player.Pause();
        this.player.Source = null;
        this.player.Dispose();
    }
}

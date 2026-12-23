using Shiny.Maui.Controls;
using Shiny.Maui.Controls.Media;

namespace Sample.Features.Media;

public partial class RtspCameraPage : ShinyContentPage
{
    public RtspCameraPage()
    {
        this.InitializeComponent();

        // the Android emulator reaches the host machine at 10.0.2.2
        var host = DeviceInfo.Platform == DevicePlatform.Android && DeviceInfo.DeviceType == DeviceType.Virtual
            ? "10.0.2.2"
            : "localhost";
        this.UrlEntry.Text = $"rtsp://{host}:8554/test";
        this.TransportPicker.SelectedIndex = 0;

        this.Player.StateChanged += (_, state) => this.Status.Text = $"{state}{this.SizeText()}";
        this.Player.VideoSizeChanged += (_, _) => this.Status.Text = $"{this.Player.CurrentState}{this.SizeText()}";
        this.Player.MediaFailed += (_, failure) => this.Status.Text = failure.Message;
    }

    string SizeText() => this.Player.VideoSize == Size.Zero
        ? String.Empty
        : $" · {this.Player.VideoSize.Width:0}x{this.Player.VideoSize.Height:0}";

    void OnConnectClicked(object? sender, EventArgs e)
    {
        if (!Uri.TryCreate(this.UrlEntry.Text?.Trim(), UriKind.Absolute, out var uri) || !RtspMediaSource.IsRtspUri(uri))
        {
            this.Status.Text = "Enter an rtsp:// or rtsps:// URL";
            return;
        }

        this.Player.Source = new RtspMediaSource
        {
            Uri = uri,
            UserName = String.IsNullOrWhiteSpace(this.UserEntry.Text) ? null : this.UserEntry.Text.Trim(),
            Password = String.IsNullOrEmpty(this.PasswordEntry.Text) ? null : this.PasswordEntry.Text,
            Transport = this.TransportPicker.SelectedIndex switch
            {
                1 => RtspTransport.Tcp,
                2 => RtspTransport.Udp,
                _ => RtspTransport.Auto
            },
            LowLatency = this.LowLatencySwitch.IsToggled
        };
    }

    void OnStopClicked(object? sender, EventArgs e) => this.Player.Stop();

    // a file after a camera: the element swaps back to the platform's ordinary player
    void OnClipClicked(object? sender, EventArgs e) => this.Player.Source = MediaSource.FromUri("https://media.w3.org/2010/05/sintel/trailer.mp4");
}

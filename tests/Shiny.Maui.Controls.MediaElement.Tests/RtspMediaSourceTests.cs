using Shiny.Controls.Media;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Media.Tests;

public class RtspMediaSourceTests : MediaTestBase, IDisposable
{
    [Theory]
    [InlineData("rtsp://192.168.1.20/stream1")]
    [InlineData("rtsps://cam.example.com:322/live")]
    [InlineData("rtsp://admin:pw@10.0.0.5:8554/h264")]
    public void Rtsp_strings_become_an_rtsp_source(string value)
    {
        MediaSource.Parse(value).ShouldBeOfType<RtspMediaSource>().Uri!.OriginalString.ShouldBe(value);
        MediaSource.FromUri(value).ShouldBeOfType<RtspMediaSource>();

        MediaSource? fromUri = new Uri(value);
        fromUri.ShouldBeOfType<RtspMediaSource>();
    }

    [Fact]
    public void Xaml_strings_go_through_the_converter_to_an_rtsp_source()
        => new MediaSourceConverter().ConvertFrom(null, null, "rtsp://cam/live").ShouldBeOfType<RtspMediaSource>();

    [Fact]
    public void ToString_never_shows_the_password()
    {
        var source = new RtspMediaSource { Uri = new Uri("rtsp://admin:hunter2@cam/live"), Password = "other" };

        source.ToString().ShouldBe("rtsp://cam/live");
        source.ToString().ShouldNotContain("hunter2");
    }

    [Fact]
    public void Credentials_fold_into_the_url_for_players_that_only_read_it_there()
    {
        var source = new RtspMediaSource { Uri = new Uri("rtsp://cam:8554/live"), UserName = "view er", Password = "p@ss:1" };

        var uri = source.GetUriWithCredentials()!;
        uri.UserInfo.ShouldBe("view%20er:p%40ss%3A1");
        uri.Host.ShouldBe("cam");
        uri.Port.ShouldBe(8554);
    }


    // ── routing: a source type picks its own player ─────────────────────────────────────────────

    [Fact]
    public void A_registered_source_type_gets_its_own_factory_and_the_rest_the_default()
    {
        Func<IMediaPlayerBackend> rtsp = () => new FakeMediaPlayerBackend();
        MediaPlayerBackends.Register<RtspMediaSource>(rtsp);

        MediaPlayerBackends.GetFactory(MediaSource.Parse("rtsp://cam/live")).ShouldBeSameAs(rtsp);
        MediaPlayerBackends.GetFactory(MediaSource.Parse("https://example.com/a.mp4")).ShouldBeSameAs(MediaPlayerBackends.Factory);
        MediaPlayerBackends.GetFactory(null).ShouldBeSameAs(MediaPlayerBackends.Factory);
    }

    [Fact]
    public void A_registration_covers_subclasses()
    {
        Func<IMediaPlayerBackend> custom = () => new FakeMediaPlayerBackend();
        MediaPlayerBackends.Register<CameraSource>(custom);

        MediaPlayerBackends.GetFactory(new FrontCameraSource()).ShouldBeSameAs(custom);
        MediaPlayerBackends.Unregister<CameraSource>().ShouldBeTrue();
        MediaPlayerBackends.GetFactory(new FrontCameraSource()).ShouldBeSameAs(MediaPlayerBackends.Factory);
    }

    [Fact]
    public void Changing_to_a_source_of_another_kind_swaps_the_player_and_keeps_the_settings()
    {
        var rtspBackend = new FakeMediaPlayerBackend();
        MediaPlayerBackends.Register<RtspMediaSource>(() => rtspBackend);

        var element = new MediaElement
        {
            Source = MediaSource.FromUri("https://example.com/clip.mp4"),
            Volume = 0.4,
            IsMuted = true,
            Aspect = MediaAspect.AspectFill
        }.Connected();

        this.Backend.OpenCount.ShouldBe(1);

        element.Source = "rtsp://cam/live";

        this.Backend.Disposed.ShouldBeTrue();
        rtspBackend.OpenedSource.ShouldBeOfType<RtspMediaSource>();
        rtspBackend.Volume.ShouldBe(0.4);
        rtspBackend.Muted.ShouldBeTrue();
        rtspBackend.Aspect.ShouldBe(MediaAspect.AspectFill);
        element.Backend.ShouldBeSameAs(rtspBackend);

        // and back again, to the default player
        element.Source = "https://example.com/other.mp4";
        rtspBackend.Disposed.ShouldBeTrue();
        element.Backend.ShouldNotBeSameAs(rtspBackend);
    }

    [Fact]
    public void An_rtsp_source_set_before_connecting_creates_the_rtsp_player_directly()
    {
        var created = 0;
        var rtspBackend = new FakeMediaPlayerBackend();
        MediaPlayerBackends.Register<RtspMediaSource>(() => { created++; return rtspBackend; });

        var element = new MediaElement { Source = "rtsp://cam/live", AutoPlay = true }.Connected();

        created.ShouldBe(1);
        this.Backend.OpenCount.ShouldBe(0);   // the default player was never made
        rtspBackend.Calls.ShouldContain("Play");
        element.Backend.ShouldBeSameAs(rtspBackend);
    }

    [Fact]
    public void A_hand_made_uri_source_with_an_rtsp_url_still_goes_to_the_rtsp_player()
    {
        var rtspBackend = new FakeMediaPlayerBackend();
        MediaPlayerBackends.Register<RtspMediaSource>(() => rtspBackend);

        _ = new MediaElement { Source = new UriMediaSource { Uri = new Uri("rtsp://cam/live") } }.Connected();

        rtspBackend.OpenedSource.ShouldBeOfType<RtspMediaSource>();
    }

    [Fact]
    public void Same_kind_of_source_keeps_the_player()
    {
        var element = new MediaElement { Source = "https://example.com/a.mp4" }.Connected();
        element.Source = "https://example.com/b.mp4";

        this.Backend.Disposed.ShouldBeFalse();
        this.Backend.OpenCount.ShouldBe(2);
    }

    void IDisposable.Dispose()
    {
        MediaPlayerBackends.Unregister<RtspMediaSource>();
        MediaPlayerBackends.Unregister<CameraSource>();
        base.Dispose();
    }

    class CameraSource : MediaSource;

    sealed class FrontCameraSource : CameraSource;
}

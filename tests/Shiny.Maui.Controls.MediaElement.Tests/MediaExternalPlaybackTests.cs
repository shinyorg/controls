using Shiny.Controls.Media;
using Shiny.Maui.Controls.Media;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Media.Tests;

public class MediaExternalPlaybackTests : MediaTestBase
{
    [Fact]
    public void Going_external_updates_the_state_and_raises_the_event()
    {
        var element = new MediaElement().Connected();
        var raised = new List<bool>();
        element.ExternalPlaybackChanged += (_, active) => raised.Add(active);

        this.Backend.RaiseExternalPlayback(true, "Living Room");

        element.IsExternalPlaybackActive.ShouldBeTrue();
        element.ExternalPlaybackDeviceName.ShouldBe("Living Room");

        this.Backend.RaiseExternalPlayback(false, null);

        element.IsExternalPlaybackActive.ShouldBeFalse();
        element.ExternalPlaybackDeviceName.ShouldBeNull();
        raised.ShouldBe(new[] { true, false });
    }

    [Fact]
    public void A_device_name_change_alone_does_not_raise_the_event_again()
    {
        var element = new MediaElement().Connected();
        var count = 0;
        element.ExternalPlaybackChanged += (_, _) => count++;

        this.Backend.RaiseExternalPlayback(true, null);
        this.Backend.RaiseExternalPlayback(true, "Bedroom TV");

        count.ShouldBe(1);
        element.ExternalPlaybackDeviceName.ShouldBe("Bedroom TV");
    }

    [Fact]
    public void AllowsExternalPlayback_is_pushed_on_connect_and_on_change()
    {
        var element = new MediaElement { AllowsExternalPlayback = false }.Connected();
        this.Backend.AllowsExternalPlayback.ShouldBe(false);

        element.AllowsExternalPlayback = true;
        this.Backend.AllowsExternalPlayback.ShouldBe(true);
    }

    [Fact]
    public async Task The_picker_reports_the_platform_verdict()
    {
        var element = new MediaElement().Connected();

        (await element.TryShowExternalPlaybackPickerAsync()).ShouldBeFalse();

        this.Backend.PickerSucceeds = true;
        (await element.TryShowExternalPlaybackPickerAsync()).ShouldBeTrue();
    }

    [Fact]
    public async Task The_picker_is_refused_while_external_playback_is_off()
    {
        var element = new MediaElement { AllowsExternalPlayback = false }.Connected();
        this.Backend.PickerSucceeds = true;

        (await element.TryShowExternalPlaybackPickerAsync()).ShouldBeFalse();
        this.Backend.Calls.ShouldNotContain("ShowPicker");
    }

    [Fact]
    public async Task Stop_brings_playback_back()
    {
        var element = new MediaElement().Connected();
        this.Backend.RaiseExternalPlayback(true, "Living Room");

        await element.StopExternalPlaybackAsync();

        this.Backend.Calls.ShouldContain("StopExternal");
        element.IsExternalPlaybackActive.ShouldBeFalse();
    }

    [Fact]
    public void Losing_the_player_clears_the_external_state()
    {
        var element = new MediaElement().Connected();
        this.Backend.RaiseExternalPlayback(true, "Living Room");

        element.Disconnect();

        element.IsExternalPlaybackActive.ShouldBeFalse();
        element.ExternalPlaybackDeviceName.ShouldBeNull();
    }

    [Fact]
    public void A_cast_button_follows_its_players_backend()
    {
        var element = new MediaElement();
        var button = new CastButton { Player = element };

        // No handler yet, so no player; connecting creates one and the button keeps its player reference.
        element.Connected();

        button.Player.ShouldBe(element);
        CastButton.IsSupported.ShouldBeFalse(); // the plain net11.0 test target has no cast button
    }

    [Fact]
    public void A_cast_button_without_platform_support_takes_no_space()
    {
        var button = new CastButton();

        button.WidthRequest.ShouldBe(0);
        button.HeightRequest.ShouldBe(0);
        button.Content.ShouldBeNull();
    }
}

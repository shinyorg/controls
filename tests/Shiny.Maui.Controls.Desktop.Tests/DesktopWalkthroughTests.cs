using Shiny.Maui.Controls.Desktop.Walkthrough;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Desktop.Tests;

/// <summary>
/// What a desktop walkthrough decides without a screen: screen-to-point conversion per display, the
/// remembered flag, and that a tour with nothing to show (or nowhere to show it) ends at once rather than
/// waiting forever. The run itself is the shared runner, tested in the core tests.
/// </summary>
public class DesktopWalkthroughTests
{
    public DesktopWalkthroughTests() => Shiny.Maui.Controls.Walkthrough.Store = new InMemoryWalkthroughStore();

    [Fact]
    public void ScreenCoordinatesBecomePointsOnTheirDisplay()
    {
        // A 150% monitor to the right of a 1920-pixel one.
        var screen = new WalkthroughScreen("2", new Rect(1920, 0, 2880, 1620), new Size(1920, 1080), 1.5);

        screen.ToLocal(new Rect(2070, 300, 300, 150)).ShouldBe(new Rect(100, 200, 200, 100));
        screen.Contains(new Rect(2070, 300, 300, 150)).ShouldBeTrue();
        screen.Contains(new Rect(100, 300, 300, 150)).ShouldBeFalse();
    }

    [Fact]
    public void PointsOnAOneToOneDisplayAreItsScreenCoordinatesLessItsOrigin()
    {
        var screen = new WalkthroughScreen("main", new Rect(0, 0, 1512, 982), new Size(1512, 982), 1);
        screen.ToLocal(new Rect(700, 0, 112, 32)).ShouldBe(new Rect(700, 0, 112, 32));
    }

    [Fact]
    public async Task ATourWithNoVisibleStepsEndsAtOnce()
    {
        var tour = new DesktopWalkthrough();
        tour.Steps.Add(new DesktopWalkthroughStep { Text = "hidden", IsVisible = false });

        (await tour.RunAsync()).ShouldBe(WalkthroughEndReason.Stopped);
        tour.IsRunning.ShouldBeFalse();
    }

    [Fact]
    public async Task WithNowhereToDrawATourEndsAsStoppedAndRecordsNothing()
    {
        // The test host has no MAUI application (and on macOS runs the Linux asset, unsupported off Linux).
        var tour = new DesktopWalkthrough { RememberRunKey = "desktop-nowhere" };
        tour.Steps.Add(new DesktopWalkthroughStep { Text = "One" });

        (await tour.RunAsync()).ShouldBe(WalkthroughEndReason.Stopped);
        tour.HasRun.ShouldBeFalse();
        tour.IsRunning.ShouldBeFalse();
    }

    [Fact]
    public void TheRememberedFlagIsSharedWithThePageWalkthroughsStore()
    {
        var tour = new DesktopWalkthrough { RememberRunKey = "desktop-shared" };
        tour.HasRun.ShouldBeFalse();

        Shiny.Maui.Controls.Walkthrough.Store.SetHasRun("desktop-shared", true);
        tour.HasRun.ShouldBeTrue();

        tour.Reset();
        tour.HasRun.ShouldBeFalse();
    }

    [Fact]
    public void AStepAsksItsResolverEachTimeAndFallsBackToItsFixedTarget()
    {
        var fixedTarget = new Label();
        var step = new DesktopWalkthroughStep { Target = fixedTarget };
        step.ResolveView().ShouldBe(fixedTarget);

        Label? live = null;
        step.TargetResolver = () => live;
        step.ResolveView().ShouldBe(fixedTarget);

        live = new Label();
        step.ResolveView().ShouldBe(live);
    }
}

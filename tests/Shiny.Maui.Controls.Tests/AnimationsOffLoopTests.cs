using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// With system animations off (Android's Remove animations, Battery Saver, animator duration scale
/// 0) MAUI finishes every animation at once. A control that loops "await the next sweep" then never
/// gives the UI thread back, which is an ANR on Android. Each looping animation must notice and stop.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class AnimationsOffLoopTests
{
    public AnimationsOffLoopTests()
    {
        TestDispatcherProvider.Install();
        _ = new Application();
    }

    /// <summary>
    /// Runs <paramref name="action"/> on its own thread, so a loop that never yields fails the test
    /// instead of hanging the run.
    /// </summary>
    static void ShouldReturn(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        })
        { IsBackground = true };

        thread.Start();
        thread.Join(TimeSpan.FromSeconds(10)).ShouldBeTrue("the animation loop never gave the thread back");
        error.ShouldBeNull();
    }

    [Fact]
    public void BadgePulse_StopsWhenAnimationsAreOff()
    {
        var host = new FrozenAnimationHost(animationsEnabled: false);
        BadgeView? badge = null;

        ShouldReturn(() =>
        {
            badge = host.Attach(new BadgeView { IsPulsing = true });
            badge.Text = "3";
        });

        ((Border)badge!.Children[1]).Scale.ShouldBe(1, 0.001);
    }

    [Fact]
    public void SkeletonShimmer_StopsWhenAnimationsAreOff()
    {
        var host = new FrozenAnimationHost(animationsEnabled: false);

        ShouldReturn(() =>
        {
            var skeleton = host.Attach(new SkeletonView { Content = new Label { Text = "loaded" } });
            skeleton.Layout(new Rect(0, 0, 320, 200));
            skeleton.IsBusy = true;
        });
    }
}

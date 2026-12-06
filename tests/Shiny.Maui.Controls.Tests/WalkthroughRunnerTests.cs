using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// The walkthrough's run on a surface that draws nothing: the rules every surface shares (page or desktop),
/// with each of the surface's waits held open or let go by the test.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class WalkthroughRunnerTests
{
    readonly TestDispatcher dispatcher = new();
    readonly FakeSurface surface = new();
    readonly RecordingHost host = new();
    readonly List<WalkthroughStep> steps = [];
    readonly WalkthroughRunner runner;

    public WalkthroughRunnerTests()
    {
        this.runner = new WalkthroughRunner(this.surface, this.host, () => this.steps.Where(s => s.IsVisible).ToList(), () => this.dispatcher);
    }

    void Add(params string[] names)
    {
        foreach (var name in names)
            this.steps.Add(new WalkthroughStep { Name = name, Text = name });
    }

    [Fact]
    public async Task StepsRunInOrderAndTheLastNextCompletes()
    {
        this.Add("One", "Two");
        this.runner.Start();

        (await this.host.NextShown()).ShouldBe("One");
        this.runner.Next();
        (await this.host.NextShown()).ShouldBe("Two");
        this.runner.Next();

        (await this.host.NextEnded()).ShouldBe(WalkthroughEndReason.Completed);
        this.host.Log.ShouldBe(["running", "started", "enter One 0/2", "shown One", "leave One", "enter Two 1/2", "shown Two", "leave Two", "ended Completed"]);
        this.runner.IsRunning.ShouldBeFalse();
        this.runner.CurrentIndex.ShouldBe(-1);
        this.surface.Ended.ShouldBeTrue();
    }

    [Fact]
    public async Task BackOnTheFirstStepStaysPut()
    {
        this.Add("One", "Two");
        this.runner.Start();
        (await this.host.NextShown()).ShouldBe("One");

        this.runner.Back();
        (await this.host.NextShown()).ShouldBe("One");
        this.runner.IsActive.ShouldBeTrue();

        this.runner.Stop();
        (await this.host.NextEnded()).ShouldBe(WalkthroughEndReason.Stopped);
    }

    [Fact]
    public async Task SkipEndsAsSkipped()
    {
        this.Add("One", "Two");
        this.runner.Start();
        await this.host.NextShown();

        this.runner.Skip();
        (await this.host.NextEnded()).ShouldBe(WalkthroughEndReason.Skipped);
    }

    [Fact]
    public async Task AStopWhileTheSurfaceIsGettingReadyEndsAsStoppedWithNoStepShown()
    {
        this.Add("One");
        this.surface.Ready = new TaskCompletionSource();
        this.runner.Start();
        this.runner.IsRunning.ShouldBeTrue();

        this.runner.Stop();
        this.surface.Ready.SetResult();

        (await this.host.NextEnded()).ShouldBe(WalkthroughEndReason.Stopped);
        this.host.Log.ShouldNotContain(l => l.StartsWith("shown"));
    }

    [Fact]
    public async Task AStartDuringTheTeardownRunsOnceTheOldRunIsGone()
    {
        this.Add("One");
        this.surface.Teardown = new TaskCompletionSource();
        this.runner.Start();
        await this.host.NextShown();

        this.runner.Stop();
        this.runner.IsRunning.ShouldBeTrue();
        this.runner.Start();

        // Held in the teardown: the second run hasn't started over the first.
        this.host.Log.Count(l => l == "running").ShouldBe(1);

        this.surface.Teardown.SetResult();
        (await this.host.NextEnded()).ShouldBe(WalkthroughEndReason.Stopped);
        (await this.host.NextShown()).ShouldBe("One");
        this.host.Log.Count(l => l == "running").ShouldBe(2);
        this.runner.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task AStopDuringTheTeardownCancelsTheQueuedStart()
    {
        this.Add("One");
        this.surface.Teardown = new TaskCompletionSource();
        this.runner.Start();
        await this.host.NextShown();

        this.runner.Stop();
        this.runner.Start();
        this.runner.Stop();
        this.surface.Teardown.SetResult();

        await this.host.NextEnded();
        this.host.Log.Count(l => l == "running").ShouldBe(1);
        this.runner.IsRunning.ShouldBeFalse();
    }

    [Fact]
    public async Task AStepHiddenMidRunDropsOut()
    {
        this.Add("One", "Two", "Three");
        this.runner.Start();
        await this.host.NextShown();

        this.steps[1].IsVisible = false;
        this.runner.Next();

        (await this.host.NextShown()).ShouldBe("Three");
        this.host.Log.ShouldContain("enter Three 1/2");
    }

    [Fact]
    public async Task ADwellingStepMovesOnWhenItsTimeIsUp()
    {
        this.Add("One", "Two");
        this.steps[0].Duration = 500;
        this.runner.Start();
        await this.host.NextShown();

        var timer = this.dispatcher.Timers.Last();
        timer.Interval.ShouldBe(TimeSpan.FromMilliseconds(500));
        timer.Fire();

        (await this.host.NextShown()).ShouldBe("Two");
    }

    [Fact]
    public void NowhereToDrawMeansNoRun()
    {
        this.Add("One");
        this.surface.CanBegin = false;
        this.runner.Start();

        this.runner.IsRunning.ShouldBeFalse();
        this.host.Log.ShouldBeEmpty();
    }

    [Fact]
    public void NoVisibleStepsMeansNoRun()
    {
        this.Add("One");
        this.steps[0].IsVisible = false;
        this.runner.Start();

        this.runner.IsRunning.ShouldBeFalse();
        this.surface.Began.ShouldBeFalse();
    }

    [Fact]
    public async Task GoToJumpsWithinARun()
    {
        this.Add("One", "Two", "Three");
        this.runner.Start();
        await this.host.NextShown();

        this.runner.GoTo(2);
        (await this.host.NextShown()).ShouldBe("Three");
        this.runner.CurrentIndex.ShouldBe(2);
    }


    sealed class FakeSurface : IWalkthroughSurface
    {
        public bool CanBegin { get; set; } = true;
        public bool Began { get; private set; }
        public bool Ended { get; private set; }
        public TaskCompletionSource? Ready { get; set; }
        public TaskCompletionSource? Teardown { get; set; }

        public bool Begin()
        {
            this.Began = true;
            return this.CanBegin;
        }

        public void Prepare() { }

        public Task WaitReadyAsync() => this.Ready?.Task ?? Task.CompletedTask;

        public Task ShowBackdropAsync(bool visible) => Task.CompletedTask;

        public Task<bool> ShowStepAsync(WalkthroughStep step, int index, int count, CancellationToken token)
            => Task.FromResult(!token.IsCancellationRequested);

        public void ReleaseStep() { }

        public Task HideStepAsync(WalkthroughStep step) => Task.CompletedTask;

        public async Task EndAsync()
        {
            if (this.Teardown is { } teardown)
                await teardown.Task;
            this.Ended = true;
        }
    }


    /// <summary>What happened, in order, with "the next one" awaitable whether it has happened yet or not.</summary>
    sealed class Arrivals<T>
    {
        readonly Queue<TaskCompletionSource<T>> waiting = new();
        readonly Queue<T> arrived = new();
        readonly object gate = new();

        public void Add(T value)
        {
            lock (this.gate)
            {
                if (this.waiting.Count > 0)
                    this.waiting.Dequeue().TrySetResult(value);
                else
                    this.arrived.Enqueue(value);
            }
        }

        public async Task<T> Next(string what)
        {
            Task<T> next;
            lock (this.gate)
            {
                if (this.arrived.Count > 0)
                    return this.arrived.Dequeue();
                var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
                this.waiting.Enqueue(tcs);
                next = tcs.Task;
            }
            (await Task.WhenAny(next, Task.Delay(5_000))).ShouldBe(next, what);
            return await next;
        }
    }


    sealed class RecordingHost : IWalkthroughRunHost
    {
        readonly Arrivals<string> shown = new();
        readonly Arrivals<WalkthroughEndReason> ended = new();

        public List<string> Log { get; } = [];

        public Task<string> NextShown() => this.shown.Next("no step was shown");

        public Task<WalkthroughEndReason> NextEnded() => this.ended.Next("the run never ended");

        public void OnRunStarting() => this.Record("running");

        public void OnStarted() => this.Record("started");

        public void OnStepEntering(WalkthroughStep step, int index, int count) => this.Record($"enter {step.Name} {index}/{count}");

        public void OnStepShown(WalkthroughStep step, int index, int count)
        {
            this.Record($"shown {step.Name}");
            this.shown.Add(step.Name!);
        }

        public void OnStepLeaving(WalkthroughStep step) => this.Record($"leave {step.Name}");

        public void OnEnded(WalkthroughEndReason reason)
        {
            this.Record($"ended {reason}");
            this.ended.Add(reason);
        }

        void Record(string entry)
        {
            lock (this.Log)
                this.Log.Add(entry);
        }
    }
}

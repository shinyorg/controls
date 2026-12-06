namespace Shiny.Maui.Controls;

/// <summary>
/// What a walkthrough draws on, as the run sees it: the page overlay for <see cref="Walkthrough"/>, a
/// screen-level overlay for a desktop tour. The run decides when; the surface decides how and where.
/// </summary>
interface IWalkthroughSurface
{
    /// <summary>
    /// Finds where to draw. False when there is nowhere (no page yet), which makes the start a no-op.
    /// Cheap and side-effect free beyond that: the run counts as started straight after it.
    /// </summary>
    bool Begin();

    /// <summary>Builds the chrome, once the run counts as started.</summary>
    void Prepare();

    /// <summary>Waits until the surface has a size to place things against.</summary>
    Task WaitReadyAsync();

    /// <summary>Fades the dim in or out.</summary>
    Task ShowBackdropAsync(bool visible);

    /// <summary>
    /// Brings a step on screen: finds and measures its target, moves the hole, places and animates the
    /// callout, wires "use the control to continue". False when the run was cancelled part way, in which
    /// case the step never counts as shown.
    /// </summary>
    Task<bool> ShowStepAsync(WalkthroughStep step, int index, int count, CancellationToken token);

    /// <summary>Stops listening to the step's target. Called before the step's own LeftCommand.</summary>
    void ReleaseStep();

    /// <summary>Takes the step's callout away.</summary>
    Task HideStepAsync(WalkthroughStep step);

    /// <summary>Takes everything away as the run ends: the spotlight shrinks, the dim lifts, the chrome goes.</summary>
    Task EndAsync();
}


/// <summary>
/// What the owner of a run hears from it, at the points the run reaches them. The owner keeps the
/// bindable state, the commands and the remembered flag; the run only says when.
/// </summary>
interface IWalkthroughRunHost
{
    /// <summary>The run is under way (before the surface is ready).</summary>
    void OnRunStarting();

    /// <summary>The surface is ready and the first step is about to come in.</summary>
    void OnStarted();

    /// <summary>A step is about to be shown: the moment its position is known, before anything moves.</summary>
    void OnStepEntering(WalkthroughStep step, int index, int count);

    /// <summary>A step is on screen.</summary>
    void OnStepShown(WalkthroughStep step, int index, int count);

    /// <summary>A step is being left, in whichever direction.</summary>
    void OnStepLeaving(WalkthroughStep step);

    /// <summary>The run has ended and its chrome is gone. Raised before the run stops counting as running.</summary>
    void OnEnded(WalkthroughEndReason reason);
}


/// <summary>
/// The walkthrough's run, with nothing about where it draws: start, move, end, and the rules for what
/// happens when those collide.
/// </summary>
/// <remarks>
/// Kept apart from any one surface so the page walkthrough and a desktop one run the same tour the same
/// way — the queueing of a Start behind a teardown, a Stop during start-up ending as Stopped, Back on the
/// first step staying put, steps whose IsVisible changes mid-run — and those rules are tested once.
/// </remarks>
sealed class WalkthroughRunner
{
    internal const int SignalStop = int.MinValue;
    internal const int SignalSkip = int.MinValue + 1;

    readonly IWalkthroughSurface surface;
    readonly IWalkthroughRunHost host;
    readonly Func<List<WalkthroughStep>> visibleSteps;
    readonly Func<IDispatcher?> dispatcher;

    TaskCompletionSource<int>? move;
    int? pendingSignal;
    IDispatcherTimer? dwellTimer;
    CancellationTokenSource? runCancel;
    bool running;
    bool ending;
    int? queuedStart;


    public WalkthroughRunner(IWalkthroughSurface surface, IWalkthroughRunHost host, Func<List<WalkthroughStep>> visibleSteps, Func<IDispatcher?> dispatcher)
    {
        this.surface = surface;
        this.host = host;
        this.visibleSteps = visibleSteps;
        this.dispatcher = dispatcher;
    }


    /// <summary>A run is going, including while it unwinds.</summary>
    public bool IsRunning => this.running;

    /// <summary>A run is going and not yet ending: steps can still be shown and moved between.</summary>
    public bool IsActive => this.running && !this.ending;

    /// <summary>The position of the step being shown among the visible steps; -1 between runs.</summary>
    public int CurrentIndex { get; private set; } = -1;


    /// <summary>Starts from a visible step. No-op while running, except that a Start during the teardown is queued.</summary>
    public void Start(int fromIndex = 0)
    {
        if (this.running)
        {
            // A run that has been told to end is still unwinding (shrinking the spotlight, fading the
            // scrim). A Start in that window runs once the old run is gone. It used to start straight
            // away, and the old run's teardown then dismantled the new one - leaving it "running" with
            // no chrome and IsRunning false, so every later Start was ignored.
            if (this.ending || this.runCancel?.IsCancellationRequested == true)
                this.queuedStart = fromIndex;
            return;
        }

        _ = this.RunAsync(fromIndex);
    }

    public void Stop() => this.Signal(SignalStop);

    public void Next() => this.Signal(1);

    public void Back() => this.Signal(-1);

    public void Skip() => this.Signal(SignalSkip);

    /// <summary>Jumps to a visible step, starting a run there if none is going.</summary>
    public void GoTo(int index)
    {
        if (!this.running || this.ending)
        {
            this.Start(index);
            return;
        }
        this.Signal(index - this.CurrentIndex);
    }


    /// <summary>
    /// Moves the run on, or ends it.
    /// </summary>
    /// <remarks>
    /// A signal can arrive while the run is between steps — mid-scroll, mid-spotlight-travel — when
    /// there is no waiter to hand it to. Holding it until the next wait is what stops a Stop() during
    /// an animation from being swallowed and the tour carrying on regardless.
    /// </remarks>
    void Signal(int delta)
    {
        if (!this.running)
            return;

        // Already ending: nothing left to move, but a Stop still cancels a Start queued behind it.
        if (this.ending)
        {
            if (delta is SignalStop or SignalSkip)
                this.queuedStart = null;
            return;
        }

        this.dwellTimer?.Stop();
        this.dwellTimer = null;

        if (delta is SignalStop or SignalSkip)
        {
            this.queuedStart = null;
            this.runCancel?.Cancel();
        }

        if (this.move?.TrySetResult(delta) == true)
            return;

        this.pendingSignal = delta;
    }


    async Task RunAsync(int fromIndex)
    {
        var visible = this.visibleSteps();
        if (visible.Count == 0)
            return;

        if (!this.surface.Begin())
            return;

        this.running = true;
        this.host.OnRunStarting();
        this.runCancel = new CancellationTokenSource();
        var token = this.runCancel.Token;

        // Built after the run counts as started, not before: IsRunning flips the moment a Start is
        // taken, and anything slow ahead of it is a window in which the run looks stopped.
        this.surface.Prepare();

        // Everything the tour draws is placed against the surface's size. Starting before it has one
        // puts the first callout in the corner and the first spotlight over nothing.
        await this.surface.WaitReadyAsync();

        this.host.OnStarted();

        if (!token.IsCancellationRequested)
            await this.surface.ShowBackdropAsync(true);

        var reason = WalkthroughEndReason.Completed;
        var index = Math.Clamp(fromIndex, 0, visible.Count - 1);

        try
        {
            while (true)
            {
                // Ended before (or between) steps - e.g. a Stop while the run was still starting up. The
                // signal says how; falling out of the loop as Completed recorded a Stop as a finished
                // tour, which then never auto-started again.
                if (token.IsCancellationRequested)
                {
                    reason = this.pendingSignal == SignalSkip ? WalkthroughEndReason.Skipped : WalkthroughEndReason.Stopped;
                    break;
                }

                // Re-read every iteration: a step's IsVisible can be bound, and an EnteredCommand on
                // the previous step is exactly where an app flips one.
                visible = this.visibleSteps();
                if (visible.Count == 0)
                    break;

                index = Math.Clamp(index, 0, visible.Count - 1);
                var step = visible[index];

                await this.EnterStepAsync(step, index, visible.Count, token);
                if (token.IsCancellationRequested && this.pendingSignal is null)
                {
                    reason = WalkthroughEndReason.Stopped;
                    break;
                }

                var delta = await this.WaitForMoveAsync();
                this.move = null;
                await this.LeaveStepAsync(step, token);

                if (delta == SignalStop)
                {
                    reason = WalkthroughEndReason.Stopped;
                    break;
                }

                if (delta == SignalSkip)
                {
                    reason = WalkthroughEndReason.Skipped;
                    break;
                }

                var next = index + delta;
                if (next < 0)
                {
                    // Back from the first step stays put rather than ending the run — dropping a user
                    // out of a tour because they pressed Back once is never what they meant.
                    index = 0;
                }
                else if (next >= this.visibleSteps().Count)
                {
                    reason = WalkthroughEndReason.Completed;
                    break;
                }
                else
                {
                    index = next;
                }
            }
        }
        finally
        {
            await this.EndRunAsync(reason);
        }
    }


    async Task EnterStepAsync(WalkthroughStep step, int index, int count, CancellationToken token)
    {
        this.CurrentIndex = index;
        this.host.OnStepEntering(step, index, count);

        if (!await this.surface.ShowStepAsync(step, index, count, token))
            return;

        this.host.OnStepShown(step, index, count);
        this.StartDwell(step);
    }


    async Task LeaveStepAsync(WalkthroughStep step, CancellationToken token)
    {
        this.dwellTimer?.Stop();
        this.dwellTimer = null;
        this.surface.ReleaseStep();

        this.host.OnStepLeaving(step);

        if (!token.IsCancellationRequested)
            await this.surface.HideStepAsync(step);
    }


    Task<int> WaitForMoveAsync()
    {
        // A signal that arrived while the step was arriving is taken here rather than dropped.
        if (this.pendingSignal is { } pending)
        {
            this.pendingSignal = null;
            return Task.FromResult(pending);
        }

        this.move = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        return this.move.Task;
    }


    void StartDwell(WalkthroughStep step)
    {
        if (step.Duration <= 0 || this.dispatcher() is not { } dispatcher)
            return;

        this.dwellTimer = dispatcher.CreateTimer();
        this.dwellTimer.Interval = TimeSpan.FromMilliseconds(step.Duration);
        this.dwellTimer.IsRepeating = false;
        this.dwellTimer.Tick += (_, _) => this.Next();
        this.dwellTimer.Start();
    }


    async Task EndRunAsync(WalkthroughEndReason reason)
    {
        // Still "running" until the teardown below has finished, so a Start in the meantime is queued
        // rather than racing it.
        this.ending = true;
        this.dwellTimer?.Stop();
        this.dwellTimer = null;
        this.surface.ReleaseStep();
        this.move = null;
        this.pendingSignal = null;

        await this.surface.EndAsync();

        this.CurrentIndex = -1;
        this.host.OnEnded(reason);

        this.runCancel?.Dispose();
        this.runCancel = null;
        this.running = false;
        this.ending = false;

        if (this.queuedStart is { } from)
        {
            this.queuedStart = null;
            this.Start(from);
        }
    }
}

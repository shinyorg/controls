#if !ANDROID && !IOS && !MACCATALYST
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// A guided tour of a desktop app across its windows: the display dims, a spotlight cuts around one thing
/// at a time — in any of the app's windows, or a rectangle that isn't a view — and a card beside it says
/// what it does, over the desktop if that's where there's room.
/// </summary>
/// <remarks>
/// <para>
/// The desktop counterpart of <see cref="Shiny.Maui.Controls.Walkthrough"/>, which draws inside one page.
/// This one draws in its own window above every other, so a step can point into a borderless notch, a
/// settings window and a tray popup in one tour. It runs the same engine: the same steps (with
/// <see cref="DesktopWalkthroughStep"/> adding targets found when the step starts and hooks to drive the
/// app), the same rules for Back, Skip, Stop and queued starts, the same card, and the same
/// <see cref="Shiny.Maui.Controls.Walkthrough.Store"/> for <see cref="RememberRunKey"/>.
/// </para>
/// <para>
/// Not a view: it isn't on any one page. Build it in code and call <see cref="RunAsync"/>.
/// </para>
/// <para>
/// macOS (AppKit), Windows and Linux under X11. <see cref="IsSupported"/> is false elsewhere (a Wayland
/// session, where the compositor won't let a client place a window over the others), and
/// <see cref="RunAsync"/> then ends straight away as <see cref="WalkthroughEndReason.Stopped"/>.
/// </para>
/// </remarks>
public sealed class DesktopWalkthrough : IWalkthroughRunHost
{
    readonly List<WalkthroughStep> steps = [];
    readonly WalkthroughRunner runner;
    readonly DesktopWalkthroughSurface surface;
    TaskCompletionSource<WalkthroughEndReason>? ended;


    public DesktopWalkthrough()
    {
        this.surface = new DesktopWalkthroughSurface(this);
        this.runner = new WalkthroughRunner(this.surface, this, this.VisibleSteps, () => Application.Current?.Dispatcher);
    }


    /// <summary>Whether this platform can show a desktop walkthrough.</summary>
    public static bool IsSupported => WalkthroughPlatform.IsSupported;

    /// <summary>The tour, in order. <see cref="DesktopWalkthroughStep"/>s, or plain steps with a fixed <see cref="WalkthroughStep.Target"/>.</summary>
    public IList<WalkthroughStep> Steps => this.steps;


    // ---------------------------------------------------------------------------------------------
    // Settings - the same names and defaults as the page walkthrough's
    // ---------------------------------------------------------------------------------------------

    /// <summary>Recorded once the tour completes (or is skipped, with <see cref="RememberOnSkip"/>), in <see cref="Shiny.Maui.Controls.Walkthrough.Store"/>.</summary>
    public string? RememberRunKey { get; set; }

    public bool RememberOnSkip { get; set; } = true;

    /// <summary>Dim the display. Off, the app stays fully live and only the card shows.</summary>
    public bool UseOverlay { get; set; } = true;

    public Color? OverlayColor { get; set; }

    public double OverlayOpacity { get; set; } = 0.6;

    public WalkthroughHighlight Highlight { get; set; } = WalkthroughHighlight.RoundedRectangle;

    public double HighlightPadding { get; set; } = 6;

    public double HighlightCornerRadius { get; set; } = 10;

    public Color? RingColor { get; set; }

    public double RingThickness { get; set; }

    public uint SpotlightMoveDuration { get; set; } = 320;

    public bool ShowNavigation { get; set; } = true;

    public bool ShowStepCounter { get; set; } = true;

    public bool ShowSkip { get; set; } = true;

    public bool ShowBack { get; set; } = true;

    public string NextText { get; set; } = "Next";

    public string BackText { get; set; } = "Back";

    public string SkipText { get; set; } = "Skip";

    public string FinishText { get; set; } = "Done";

    /// <summary>The format of the step counter, given the step's number and the number of steps ("{0} of {1}").</summary>
    public string StepCounterText { get; set; } = "{0} of {1}";

    /// <summary>The title of the window the tour draws in, which a screen reader or window switcher may show.</summary>
    public string WindowTitle { get; set; } = "Walkthrough";

    /// <summary>A click on the dim moves to the next step.</summary>
    public bool AdvanceOnBackdropTap { get; set; }

    public Color? CalloutColor { get; set; }

    public Color? CalloutTextColor { get; set; }

    public double CalloutCornerRadius { get; set; } = ThemeTokens.Unset;

    public double MaxCalloutWidth { get; set; } = 320;

    public double CalloutOffset { get; set; } = 14;

    public double ScreenMargin { get; set; } = 16;

    /// <summary>Right or Enter for Next, Left for Back, Escape to skip, while the tour has the keyboard.</summary>
    public bool KeyboardNavigation { get; set; } = true;

    /// <summary>
    /// Bring the app forward and give the tour the keyboard when it starts, handing focus back to whatever
    /// had it when it ends. Off for a tour that appears by itself: it then takes focus only once the card
    /// is clicked, and until then the user keeps typing where they were.
    /// </summary>
    public bool TakeFocus { get; set; } = true;


    // ---------------------------------------------------------------------------------------------
    // State
    // ---------------------------------------------------------------------------------------------

    public bool IsRunning => this.runner.IsRunning;

    /// <summary>The position of the step on screen among the visible steps; -1 between runs.</summary>
    public int CurrentStepIndex { get; private set; } = -1;

    public WalkthroughStep? CurrentStep { get; private set; }

    public int StepCount => this.VisibleSteps().Count;

    /// <summary>Whether <see cref="RememberRunKey"/> has been recorded.</summary>
    public bool HasRun => !string.IsNullOrWhiteSpace(this.RememberRunKey) && Shiny.Maui.Controls.Walkthrough.Store.HasRun(this.RememberRunKey!);


    public event EventHandler? Started;

    public event EventHandler<WalkthroughStepEventArgs>? StepChanged;

    public event EventHandler<WalkthroughEndedEventArgs>? Ended;


    // ---------------------------------------------------------------------------------------------
    // Control
    // ---------------------------------------------------------------------------------------------

    /// <summary>
    /// Runs the tour from a visible step and completes when it ends, however it ends. Called while a run is
    /// going, it returns that run's end. Cancelling stops the run.
    /// </summary>
    public Task<WalkthroughEndReason> RunAsync(CancellationToken cancellationToken = default) => this.RunAsync(0, cancellationToken);

    public async Task<WalkthroughEndReason> RunAsync(int fromIndex, CancellationToken cancellationToken = default)
    {
        if (!IsSupported || this.VisibleSteps().Count == 0)
            return WalkthroughEndReason.Stopped;

        var ended = this.ended ??= new TaskCompletionSource<WalkthroughEndReason>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!this.runner.IsRunning)
            this.runner.Start(fromIndex);

        // Nowhere to draw: the runner never started, so nothing will end it.
        if (!this.runner.IsRunning)
        {
            this.ended = null;
            return WalkthroughEndReason.Stopped;
        }

        using var registration = cancellationToken.Register(() => this.runner.Stop());
        return await ended.Task.ConfigureAwait(true);
    }

    /// <summary>Ends the run. Nothing is recorded.</summary>
    public void Stop() => this.runner.Stop();

    public void Next() => this.runner.Next();

    public void Back() => this.runner.Back();

    /// <summary>Ends the run as skipped.</summary>
    public void Skip() => this.runner.Skip();

    /// <summary>Jumps to a step by <see cref="WalkthroughStep.Name"/>.</summary>
    public void GoTo(string name)
    {
        var index = this.VisibleSteps().FindIndex(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
            this.runner.GoTo(index);
    }

    /// <summary>Forgets that the tour has run.</summary>
    public void Reset()
    {
        if (!string.IsNullOrWhiteSpace(this.RememberRunKey))
            Shiny.Maui.Controls.Walkthrough.Store.SetHasRun(this.RememberRunKey!, false);
    }


    List<WalkthroughStep> VisibleSteps() => this.steps.Where(s => s.IsVisible).ToList();


    internal WalkthroughCalloutStyle CalloutStyle() => new(
        this.UseOverlay,
        this.CalloutColor,
        this.CalloutTextColor,
        this.CalloutCornerRadius,
        this.MaxCalloutWidth,
        this.ShowNavigation,
        this.ShowStepCounter,
        this.ShowSkip,
        this.ShowBack,
        this.NextText,
        this.BackText,
        this.SkipText,
        this.FinishText,
        this.StepCounterText
    );


    // ---------------------------------------------------------------------------------------------
    // The run, as the runner reports it
    // ---------------------------------------------------------------------------------------------

    void IWalkthroughRunHost.OnRunStarting() { }

    void IWalkthroughRunHost.OnStarted() => this.Started?.Invoke(this, EventArgs.Empty);

    void IWalkthroughRunHost.OnStepEntering(WalkthroughStep step, int index, int count)
    {
        this.CurrentStepIndex = index;
        this.CurrentStep = step;

        if (step.EnteredCommand?.CanExecute(step.CommandParameter) == true)
            step.EnteredCommand.Execute(step.CommandParameter);
    }

    void IWalkthroughRunHost.OnStepShown(WalkthroughStep step, int index, int count)
        => this.StepChanged?.Invoke(this, new WalkthroughStepEventArgs(step, index, count));

    void IWalkthroughRunHost.OnStepLeaving(WalkthroughStep step)
    {
        if (step.LeftCommand?.CanExecute(step.CommandParameter) == true)
            step.LeftCommand.Execute(step.CommandParameter);
    }

    void IWalkthroughRunHost.OnEnded(WalkthroughEndReason reason)
    {
        this.CurrentStepIndex = -1;
        this.CurrentStep = null;

        var remembered = reason == WalkthroughEndReason.Completed
            || (reason == WalkthroughEndReason.Skipped && this.RememberOnSkip);
        if (remembered && !string.IsNullOrWhiteSpace(this.RememberRunKey))
            Shiny.Maui.Controls.Walkthrough.Store.SetHasRun(this.RememberRunKey!, true);

        this.Ended?.Invoke(this, new WalkthroughEndedEventArgs(reason));

        var ended = this.ended;
        this.ended = null;
        ended?.TrySetResult(reason);
    }
}
#endif

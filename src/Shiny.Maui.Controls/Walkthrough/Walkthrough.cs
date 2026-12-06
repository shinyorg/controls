using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls;

/// <summary>
/// A guided tour of a page: dim everything, cut a hole around one control at a time, and say what it
/// does.
/// </summary>
/// <remarks>
/// <para>
/// The steps are declared together, in order, on the walkthrough itself — not scattered across the
/// controls they describe as attached properties. On a real screen (nested layouts, templated cells,
/// a control that is only sometimes there) attached ordering is the thing that breaks: nothing can see
/// the sequence as a whole, so reordering means hunting through the markup and a step whose control
/// is conditionally hidden silently derails the rest. A collection reorders by moving a line.
/// </para>
/// <code>
/// &lt;shiny:Walkthrough x:Name="Tour"
///                    RememberRunKey="home-v1"
///                    AutoStart="True"
///                    UseOverlay="True"
///                    OverlayOpacity="0.8"&gt;
///     &lt;shiny:WalkthroughStep Target="{x:Reference SearchBox}"
///                            Title="Find anything"
///                            Text="Search across every project you can see."
///                            Placement="Bottom" /&gt;
///     &lt;shiny:WalkthroughStep Target="{x:Reference AddButton}"
///                            Text="Start something new here."
///                            Display="Spotlight"
///                            Highlight="Circle" /&gt;
/// &lt;/shiny:Walkthrough&gt;
/// </code>
/// <para>
/// The tour paints into a layer above the page's content, so a target inside a scroll view or a card
/// is highlighted where it actually is rather than being clipped by its container.
/// </para>
/// </remarks>
[ContentProperty(nameof(Steps))]
public partial class Walkthrough : ContentView, IWalkthroughRunHost, IWalkthroughSurface
{
    /// <summary>
    /// Appended to the walkthrough's <see cref="Element.AutomationId"/> to name the callout card. The
    /// callout lives in the page's overlay layer rather than under the walkthrough, so this is how a test
    /// finds it.
    /// </summary>
    public const string CalloutAutomationIdSuffix = "_Callout";

    /// <summary>Appended to the walkthrough's id to name the callout's title label.</summary>
    public const string TitleAutomationIdSuffix = "_Title";

    /// <summary>Appended to the walkthrough's id to name the callout's text label.</summary>
    public const string TextAutomationIdSuffix = "_Text";

    /// <summary>Appended to the walkthrough's id to name the "1 of 4" step counter.</summary>
    public const string CounterAutomationIdSuffix = "_Counter";

    /// <summary>Appended to the walkthrough's id to name the Skip link.</summary>
    public const string SkipAutomationIdSuffix = "_Skip";

    /// <summary>Appended to the walkthrough's id to name the Back link.</summary>
    public const string BackAutomationIdSuffix = "_Back";

    /// <summary>Appended to the walkthrough's id to name the Next (Finish on the last step) link.</summary>
    public const string NextAutomationIdSuffix = "_Next";

    /// <summary>
    /// Where "has this user seen it" is recorded. Replace during startup to keep the flag with the rest
    /// of your user state instead of on the device.
    /// </summary>
    public static IWalkthroughStore Store { get; set; } = new PreferencesWalkthroughStore();

    /// <summary>Forgets that a walkthrough has run, so it auto-starts again.</summary>
    public static void ClearRun(string key) => Store.SetHasRun(key, false);


    readonly ObservableCollection<WalkthroughStep> steps = new();
    readonly WalkthroughRunner runner;

    PageOverlay.ShinyOverlayRoot? root;
    PageOverlay.WalkthroughLayer? layer;
    WalkthroughScrim? scrim;
    WalkthroughCallout? callout;
    BoxView[]? shields;
    ContentPage? watchedPage;

    IDispatcherTimer? startTimer;

    View? tapTarget;
    TapGestureRecognizer? tapTargetGesture;
    Rect currentHole = Rect.Zero;
    bool suppressIsRunning;
    bool startScheduled;


    public Walkthrough()
    {
        // Renders nothing itself: everything it draws goes into the page's overlay layer. Invisible so
        // no layout reserves space for it, wherever in the markup it is declared.
        this.IsVisible = false;
        this.InputTransparent = true;

        this.steps.CollectionChanged += this.OnStepsChanged;
        this.runner = new WalkthroughRunner(this, this, this.VisibleSteps, () => this.Dispatcher);

        this.StartCommand = new Command(() => this.Start());
        this.StopCommand = new Command(() => this.Stop());
        this.NextCommand = new Command(() => this.Next());
        this.BackCommand = new Command(() => this.Back());
        this.SkipCommand = new Command(() => this.Skip());
        this.RestartCommand = new Command(() => this.Restart());

        // The chrome is built per run and torn down after, so the parts are named when they are built
        // and renamed from here if the id changes mid-run.
        AutomationIds.Track(this, this.NameChrome);

        // Last line: replays any styled property applied before the fields existed. See StyleGuard.
        StyleGuard.MarkReady(this, typeof(Walkthrough));
    }


    /// <summary>The tour, in order. The content property, so steps are just children in XAML.</summary>
    public IList<WalkthroughStep> Steps => this.steps;


    /// <summary>Raised when a run starts.</summary>
    public event EventHandler? Started;

    /// <summary>Raised on every move, including the first step.</summary>
    public event EventHandler<WalkthroughStepEventArgs>? StepChanged;

    /// <summary>Raised however the run ended.</summary>
    public event EventHandler<WalkthroughEndedEventArgs>? Ended;


    /// <summary>Starts the tour. Bind a button to it directly.</summary>
    public ICommand StartCommand { get; }

    /// <summary>Ends the tour without recording it as run.</summary>
    public ICommand StopCommand { get; }

    public ICommand NextCommand { get; }

    public ICommand BackCommand { get; }

    /// <summary>Ends the tour as skipped, which by default still counts as having run.</summary>
    public ICommand SkipCommand { get; }

    /// <summary>Clears <see cref="RememberRunKey"/> and starts again — the "show me the tour" menu item.</summary>
    public ICommand RestartCommand { get; }


    // ---------------------------------------------------------------------------------------------
    // Public control
    // ---------------------------------------------------------------------------------------------

    /// <summary>Starts the tour from the first visible step. No-op if it is already running.</summary>
    public void Start(int fromIndex = 0) => this.runner.Start(fromIndex);

    /// <summary>Ends the run. Nothing is recorded, so an auto-start will show it again next time.</summary>
    public void Stop() => this.runner.Stop();

    /// <summary>Moves to the next step, ending the run if this was the last.</summary>
    public void Next() => this.runner.Next();

    /// <summary>Moves back a step. No-op on the first.</summary>
    public void Back() => this.runner.Back();

    /// <summary>Ends the run as skipped.</summary>
    public void Skip() => this.runner.Skip();

    /// <summary>Forgets the run flag and starts again.</summary>
    public void Restart()
    {
        this.Reset();
        this.Start();
    }

    /// <summary>Forgets that this walkthrough has run, so <see cref="AutoStart"/> shows it again.</summary>
    public void Reset()
    {
        if (!string.IsNullOrWhiteSpace(this.RememberRunKey))
            Store.SetHasRun(this.RememberRunKey!, false);
    }

    /// <summary>Whether this walkthrough's <see cref="RememberRunKey"/> has already been recorded.</summary>
    public bool HasRun =>
        !string.IsNullOrWhiteSpace(this.RememberRunKey) && Store.HasRun(this.RememberRunKey!);

    /// <summary>Jumps to a step by <see cref="WalkthroughStep.Name"/>. No-op when nothing matches.</summary>
    public void GoTo(string name)
    {
        var visible = this.VisibleSteps();
        var index = visible.FindIndex(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
        if (index >= 0)
            this.GoTo(index);
    }

    /// <summary>Jumps to a step by position among the visible steps.</summary>
    public void GoTo(int index) => this.runner.GoTo(index);


    void OnIsRunningChanged(bool value)
    {
        if (this.suppressIsRunning)
            return;

        if (value)
            this.Start();
        else
            this.Stop();
    }


    // ---------------------------------------------------------------------------------------------
    // Lifecycle
    // ---------------------------------------------------------------------------------------------

    protected override void OnParentSet()
    {
        base.OnParentSet();

        this.WatchPage();

        if (this.Parent is not null)
            this.ScheduleAutoStart();
        else
            this.Stop();
    }


    protected override void OnBindingContextChanged()
    {
        base.OnBindingContextChanged();

        // Steps are BindableObjects rather than elements, so nothing hands them a binding context.
        // Seeding it is what lets a step bind Text or IsVisible to the page's view-model.
        foreach (var step in this.steps)
            SetInheritedBindingContext(step, this.BindingContext);
    }


    void WatchPage()
    {
        if (this.watchedPage is not null)
        {
            this.watchedPage.Disappearing -= this.OnPageDisappearing;
            this.watchedPage = null;
        }

        // Disappearing rather than Unloaded: this control is invisible, and an invisible element's
        // Unloaded is not something to rely on across heads. The page always announces itself.
        this.watchedPage = PageOverlay.FindPage(this);
        if (this.watchedPage is null)
            return;

        this.watchedPage.Disappearing += this.OnPageDisappearing;

        // Install the overlay wrapper now rather than when the tour starts. Wrapping re-parents the
        // page's content, which tears down and rebuilds every native view under it — harmless while
        // the page is still being set up, but mid-session that would reset scroll positions, drop
        // focus, and hand the tour a layout that has not settled to measure targets against.
        // Dispatched so XAML inflation has finished assigning Content first.
        var page = this.watchedPage;
        this.Dispatcher.Dispatch(() =>
        {
            if (ReferenceEquals(this.watchedPage, page))
                PageOverlay.GetOrCreateRoot(page);
        });
    }


    void OnPageDisappearing(object? sender, EventArgs e) => this.Stop();


    void ScheduleAutoStart()
    {
        if (!this.AutoStart || this.startScheduled || this.runner.IsRunning)
            return;

        if (this.HasRun)
            return;

        this.startScheduled = true;
        this.startTimer = this.Dispatcher.CreateTimer();
        // Never zero: the page still has to lay out, and measuring a target mid-entrance-animation
        // highlights where it was rather than where it lands.
        this.startTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, this.AutoStartDelay));
        this.startTimer.IsRepeating = false;
        this.startTimer.Tick += (_, _) =>
        {
            if (!this.runner.IsRunning && !this.HasRun)
                this.Start();
        };
        this.startTimer.Start();
    }


    void OnStepsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var step in this.steps)
            SetInheritedBindingContext(step, this.BindingContext);

        if (e.OldItems is not null)
        {
            foreach (WalkthroughStep step in e.OldItems)
                step.Changed -= this.OnStepChanged;
        }

        if (e.NewItems is not null)
        {
            foreach (WalkthroughStep step in e.NewItems)
                step.Changed += this.OnStepChanged;
        }

        this.StepCount = this.VisibleSteps().Count;
    }


    void OnStepChanged(object? sender, EventArgs e)
    {
        this.StepCount = this.VisibleSteps().Count;

        if (this.runner.IsActive)
            this.ApplyChrome();
    }


    List<WalkthroughStep> VisibleSteps() => this.steps.Where(s => s.IsVisible).ToList();


    // ---------------------------------------------------------------------------------------------
    // The run, as the runner reports it
    // ---------------------------------------------------------------------------------------------

    void IWalkthroughRunHost.OnRunStarting() => this.SetIsRunning(true);


    void IWalkthroughRunHost.OnStarted()
    {
        this.Started?.Invoke(this, EventArgs.Empty);
        if (this.StartedCommand?.CanExecute(null) == true)
            this.StartedCommand.Execute(null);
    }


    void IWalkthroughRunHost.OnStepEntering(WalkthroughStep step, int index, int count)
    {
        this.CurrentStepIndex = index;
        this.CurrentStep = step.Name;
        this.StepNumber = index + 1;
        this.StepCount = count;

        if (step.EnteredCommand?.CanExecute(step.CommandParameter) == true)
            step.EnteredCommand.Execute(step.CommandParameter);
    }


    void IWalkthroughRunHost.OnStepShown(WalkthroughStep step, int index, int count)
    {
        this.StepChanged?.Invoke(this, new WalkthroughStepEventArgs(step, index, count));
        if (this.StepChangedCommand?.CanExecute(step.Name) == true)
            this.StepChangedCommand.Execute(step.Name);
    }


    void IWalkthroughRunHost.OnStepLeaving(WalkthroughStep step)
    {
        if (step.LeftCommand?.CanExecute(step.CommandParameter) == true)
            step.LeftCommand.Execute(step.CommandParameter);
    }


    void IWalkthroughRunHost.OnEnded(WalkthroughEndReason reason)
    {
        this.CurrentStepIndex = -1;
        this.CurrentStep = null;
        this.StepNumber = 0;

        var remembered = reason == WalkthroughEndReason.Completed
            || (reason == WalkthroughEndReason.Skipped && this.RememberOnSkip);

        if (remembered && !string.IsNullOrWhiteSpace(this.RememberRunKey))
            Store.SetHasRun(this.RememberRunKey!, true);

        this.SetIsRunning(false);

        this.Ended?.Invoke(this, new WalkthroughEndedEventArgs(reason));
        if (this.EndedCommand?.CanExecute(reason) == true)
            this.EndedCommand.Execute(reason);

        switch (reason)
        {
            case WalkthroughEndReason.Completed when this.CompletedCommand?.CanExecute(null) == true:
                this.CompletedCommand.Execute(null);
                break;

            case WalkthroughEndReason.Skipped when this.SkippedCommand?.CanExecute(null) == true:
                this.SkippedCommand.Execute(null);
                break;
        }
    }


    /// <summary>Writes IsRunning without the setter turning round and calling Start/Stop again.</summary>
    void SetIsRunning(bool value)
    {
        this.suppressIsRunning = true;
        try
        {
            this.IsRunning = value;
        }
        finally
        {
            this.suppressIsRunning = false;
        }
    }


    // ---------------------------------------------------------------------------------------------
    // Targets
    // ---------------------------------------------------------------------------------------------

    View? ResolveTarget(WalkthroughStep step)
    {
        if (step.Target is not null)
            return step.Target;

        if (string.IsNullOrWhiteSpace(step.TargetName))
            return null;

        Element? current = this;
        while (current is not null)
        {
            if (current.FindByName(step.TargetName) is View found)
                return found;

            current = current.Parent;
        }
        return null;
    }


    async Task ScrollIntoViewAsync(View target, CancellationToken token)
    {
        var scroll = ViewGeometry.EnclosingScrollView(target);
        if (scroll is null)
            return;

        try
        {
            await scroll.ScrollToAsync(target, ScrollToPosition.Center, true);

            // ScrollToAsync returns when the animation is handed off, not when the layout has settled,
            // so a frame is given back before anything measures against the new position.
            await Task.Delay(60, token);
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            // A target detached mid-scroll, or a head whose scroll view rejects the request. Neither is
            // worth ending the tour over — the step just highlights wherever the target currently is.
        }
    }


    /// <summary>
    /// Wires "use the control to continue" for a step.
    /// </summary>
    /// <remarks>
    /// A button is not a tap target. <see cref="Button"/>, <see cref="ImageButton"/> and
    /// <see cref="ShinyButton"/> handle the press natively and never run their gesture recognizers, so
    /// adding a <see cref="TapGestureRecognizer"/> to one produces a step that looks wired and simply
    /// never advances — and "tap Save to continue" is the single most likely thing anyone asks this
    /// for. Their <c>Clicked</c> event is hooked instead, which also means the tour advances on the
    /// same gesture that runs the button's own command rather than racing it.
    /// </remarks>
    void WireTargetTap(WalkthroughStep step, View? target)
    {
        this.UnwireTargetTap();

        if (!step.AdvanceOnTargetTap || target is null)
            return;

        this.tapTarget = target;

        switch (target)
        {
            case Button button:
                button.Clicked += this.OnTargetActivated;
                break;

            case ImageButton imageButton:
                imageButton.Clicked += this.OnTargetActivated;
                break;

            case ShinyButton shinyButton:
                shinyButton.Clicked += this.OnTargetActivated;
                break;

            default:
                this.tapTargetGesture = new TapGestureRecognizer();
                this.tapTargetGesture.Tapped += this.OnTargetTapped;
                target.GestureRecognizers.Add(this.tapTargetGesture);
                break;
        }
    }


    void UnwireTargetTap()
    {
        switch (this.tapTarget)
        {
            case Button button:
                button.Clicked -= this.OnTargetActivated;
                break;

            case ImageButton imageButton:
                imageButton.Clicked -= this.OnTargetActivated;
                break;

            case ShinyButton shinyButton:
                shinyButton.Clicked -= this.OnTargetActivated;
                break;
        }

        if (this.tapTarget is not null && this.tapTargetGesture is not null)
        {
            this.tapTargetGesture.Tapped -= this.OnTargetTapped;
            this.tapTarget.GestureRecognizers.Remove(this.tapTargetGesture);
        }

        this.tapTarget = null;
        this.tapTargetGesture = null;
    }


    void OnTargetTapped(object? sender, TappedEventArgs e) => this.Next();

    void OnTargetActivated(object? sender, EventArgs e) => this.Next();


    /// <summary>The cut-out for a step: the target's rect grown by the padding, or nothing at all.</summary>
    Rect HoleFor(WalkthroughStep step, Rect? targetRect)
    {
        if (!this.UseOverlay || targetRect is null)
            return Rect.Zero;

        var shape = step.Highlight ?? this.Highlight;
        if (shape == WalkthroughHighlight.None)
            return Rect.Zero;

        return ViewGeometry.Inflate(targetRect.Value, step.HighlightPadding ?? this.HighlightPadding);
    }
}

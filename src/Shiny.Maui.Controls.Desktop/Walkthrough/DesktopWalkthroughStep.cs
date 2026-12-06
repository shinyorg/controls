#if !ANDROID && !IOS && !MACCATALYST
namespace Shiny.Maui.Controls.Desktop.Walkthrough;

/// <summary>
/// One step of a <see cref="DesktopWalkthrough"/>: everything a <see cref="WalkthroughStep"/> has, plus a
/// target found when the step starts (in any of the app's windows), and hooks to get the app ready for it
/// and to move on when something happens.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="WalkthroughStep.Target"/> still works for a view that outlives the tour. On a desktop app it
/// usually doesn't: a panel that rebuilds when its data changes has a different button by step 4 than it
/// had at launch, so <see cref="TargetResolver"/> is asked each time the step is measured.
/// </para>
/// <para>
/// Hooks run again when the user goes Back to a step, so they should say what to show ("open the tray
/// tab"), not toggle something.
/// </para>
/// </remarks>
public class DesktopWalkthroughStep : WalkthroughStep
{
    /// <summary>The view to point at, found when the step starts and again each time it is re-measured.</summary>
    public Func<VisualElement?>? TargetResolver { get; set; }

    /// <summary>
    /// A rectangle to point at that isn't a view: in screen points on macOS (top-left origin of the main
    /// display), physical pixels on Windows and Linux. Used when there is no view target.
    /// </summary>
    public Func<Rect?>? ScreenTarget { get; set; }

    /// <summary>Gets the app ready for the step (open a panel, switch a tab) before its target is looked for.</summary>
    public Func<CancellationToken, Task>? PrepareAsync { get; set; }

    /// <summary>Completes when the step should move on by itself (the panel opened, a setting changed).</summary>
    public Func<CancellationToken, Task>? AdvanceWhen { get; set; }

    /// <summary>Runs as the step is left, in any direction.</summary>
    public Func<Task>? LeaveAsync { get; set; }

    /// <summary>How long <see cref="PrepareAsync"/> may take before the step shows anyway.</summary>
    public TimeSpan PrepareTimeout { get; set; } = TimeSpan.FromSeconds(3);


    /// <summary>The view this step points at now, if any.</summary>
    internal VisualElement? ResolveView() => this.TargetResolver?.Invoke() ?? this.Target;
}
#endif

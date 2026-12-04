namespace Shiny.Maui.Controls.Office;

/// <summary>
/// Blinks a canvas editor's caret while the editor has focus.
/// </summary>
/// <remarks>
/// The editors paint their own caret on the canvas, so nothing blinks it for them as a native text field
/// would. <see cref="Restart"/> runs on every repaint the editor asks for (a keystroke, a caret move,
/// a click), which keeps the caret solid while the user is working and starts the blink again from
/// "on" once they stop, the way platform text fields behave.
/// </remarks>
sealed class CaretBlink(VisualElement owner, Action repaint)
{
    static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(530);

    IDispatcherTimer? timer;

    /// <summary>Whether the caret is in its visible half of the blink. Always true while not blinking.</summary>
    public bool Visible { get; private set; } = true;

    /// <summary>Starts blinking, from visible. Called when the editor gains focus.</summary>
    public void Start()
    {
        this.Visible = true;
        this.timer ??= this.CreateTimer();
        this.timer?.Stop();
        this.timer?.Start();
    }

    /// <summary>Stops blinking and leaves the caret visible for the next focus. Called on unfocus and dispose.</summary>
    public void Stop()
    {
        this.timer?.Stop();
        this.Visible = true;
    }

    /// <summary>Shows the caret and restarts the interval, if blinking.</summary>
    public void Restart()
    {
        this.Visible = true;
        if (this.timer is { IsRunning: true } running)
        {
            running.Stop();
            running.Start();
        }
    }

    IDispatcherTimer? CreateTimer()
    {
        var created = owner.Dispatcher?.CreateTimer();
        if (created is null)
            return null;

        created.Interval = Interval;
        created.IsRepeating = true;
        created.Tick += (_, _) =>
        {
            this.Visible = !this.Visible;
            repaint();
        };
        return created;
    }
}

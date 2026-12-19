namespace Shiny.Controls.AgentUI;

/// <summary>
/// The words AgentView and A2UISurfaceView put on screen or give a screen reader, English by default.
/// Set the properties you want in another language and hand the object to the view's <c>Strings</c>;
/// assign a new instance (rather than changing one already in use) to redraw a view that is showing.
/// Properties ending in <c>Format</c> are composite format strings filled with
/// <see cref="string.Format(IFormatProvider, string, object?[])"/> in the current culture.
/// </summary>
public class AgentStrings
{
    // ── composer ──────────────────────────────────────────────────────────────────

    /// <summary>The composer's send button.</summary>
    public string SendText { get; set; } = "Send";

    /// <summary>What a screen reader says for the send button.</summary>
    public string SendDescriptionText { get; set; } = "Send message";

    /// <summary>The send button while the agent works.</summary>
    public string StopText { get; set; } = "Stop";

    /// <summary>What a screen reader says for the stop button.</summary>
    public string StopDescriptionText { get; set; } = "Stop the agent";

    /// <summary>What a screen reader says for the composer (MAUI; Blazor reads the placeholder).</summary>
    public string MessageDescriptionText { get; set; } = "Message";

    /// <summary>The pill shown when the reader has scrolled up while the agent streams.</summary>
    public string JumpToLatestText { get; set; } = "Jump to latest";

    /// <summary>The name of the suggestion chips' group.</summary>
    public string SuggestionsText { get; set; } = "Suggestions";

    /// <summary>Shown when the view has no session or runner (Blazor).</summary>
    public string NoSessionText { get; set; } = "No agent session.";

    // ── conversation ──────────────────────────────────────────────────────────────

    /// <summary>The busy row while the agent works and nothing streams.</summary>
    public string WorkingText { get; set; } = "Working…";

    /// <summary>What a screen reader says for the busy row.</summary>
    public string WorkingDescriptionText { get; set; } = "The agent is working";

    /// <summary>What a screen reader says for the steps breadcrumb; {0} is the steps (MAUI).</summary>
    public string RunningStepsFormat { get; set; } = "Running: {0}";

    /// <summary>What a screen reader says for the user's bubble; {0} is the text (MAUI).</summary>
    public string YouSaidFormat { get; set; } = "You said: {0}";

    /// <summary>The reasoning row while the model thinks.</summary>
    public string ThinkingText { get; set; } = "Thinking…";

    /// <summary>The finished reasoning row; {0} is the whole seconds it took.</summary>
    public string ThoughtForFormat { get; set; } = "Thought for {0}s";

    /// <summary>The finished reasoning row when its duration isn't known.</summary>
    public string ThoughtText { get; set; } = "Thought";

    /// <summary>Added to the reasoning row's screen-reader name while it is open (MAUI).</summary>
    public string ExpandedText { get; set; } = "expanded";

    /// <summary>Added to the reasoning row's screen-reader name while it is closed (MAUI).</summary>
    public string CollapsedText { get; set; } = "collapsed";

    /// <summary>The heading over a tool call's arguments.</summary>
    public string ArgumentsText { get; set; } = "Arguments";

    /// <summary>The heading over a tool call's result.</summary>
    public string ResultText { get; set; } = "Result";

    /// <summary>The heading over a failed tool call's error (MAUI).</summary>
    public string ErrorText { get; set; } = "Error";

    /// <summary>What a screen reader says for a tool call; {0} is the tool, {1} its status word (MAUI).</summary>
    public string ToolCallDescriptionFormat { get; set; } = "Tool {0}, {1}";

    /// <summary>What a screen reader says for an error row; {0} is the message (MAUI).</summary>
    public string ErrorDescriptionFormat { get; set; } = "Error: {0}";

    /// <summary>The error row's retry button.</summary>
    public string RetryText { get; set; } = "Retry";

    /// <summary>What a screen reader says for a sub-agent's header; {0} is its name, {1} its status word (MAUI).</summary>
    public string SubagentDescriptionFormat { get; set; } = "Sub-agent {0}, {1}";

    /// <summary>Status word: a sub-agent or tool call still running.</summary>
    public string StatusWorkingText { get; set; } = "working";

    /// <summary>Status word: a tool call that hasn't started (MAUI).</summary>
    public string StatusWaitingText { get; set; } = "waiting";

    /// <summary>Status word: finished.</summary>
    public string StatusDoneText { get; set; } = "done";

    /// <summary>Status word: failed.</summary>
    public string StatusFailedText { get; set; } = "failed";

    /// <summary>Status word: a sub-agent waiting on the user.</summary>
    public string StatusWaitingForYouText { get; set; } = "waiting for you";

    // ── interrupts ────────────────────────────────────────────────────────────────

    /// <summary>The name of the interrupt card's group (Blazor).</summary>
    public string InterruptGroupText { get; set; } = "The agent is waiting for you";

    /// <summary>What an interrupt says when the agent sent neither a message nor a reason.</summary>
    public string InterruptMessageText { get; set; } = "The agent needs your input to continue.";

    /// <summary>What a screen reader says for an interrupt card; {0} is its message (MAUI).</summary>
    public string InterruptDescriptionFormat { get; set; } = "The agent needs your approval: {0}";

    /// <summary>The note on an answered interrupt.</summary>
    public string AnsweredText { get; set; } = "Answered";

    /// <summary>The note on a rejected interrupt (Blazor).</summary>
    public string RejectedText { get; set; } = "Rejected";

    /// <summary>The text interrupt's placeholder (MAUI).</summary>
    public string YourAnswerText { get; set; } = "Your answer";

    /// <summary>Submits a multiple-choice answer.</summary>
    public string SubmitText { get; set; } = "Submit";

    /// <summary>Approves an interrupt.</summary>
    public string ApproveText { get; set; } = "Approve";

    /// <summary>Rejects an interrupt.</summary>
    public string RejectText { get; set; } = "Reject";

    // ── UI tool prompts ───────────────────────────────────────────────────────────

    /// <summary>A confirm prompt's title when the agent gave none (Blazor).</summary>
    public string PleaseConfirmText { get; set; } = "Please confirm";

    /// <summary>A confirm prompt's yes button when the agent gave no <c>confirmText</c>.</summary>
    public string ConfirmText { get; set; } = "Confirm";

    /// <summary>Cancels a prompt (and a confirm prompt's no button when the agent gave no <c>cancelText</c>).</summary>
    public string CancelText { get; set; } = "Cancel";

    /// <summary>Declines a prompt or an interrupt without answering.</summary>
    public string SkipText { get; set; } = "Skip";

    /// <summary>Finishes a multiple-choice prompt (and closes the full DataGrid page on MAUI).</summary>
    public string DoneText { get; set; } = "Done";

    /// <summary>Declines a prompt the view has no layout for.</summary>
    public string DismissText { get; set; } = "Dismiss";

    /// <summary>Submits a date prompt (MAUI).</summary>
    public string UseThisDateText { get; set; } = "Use this date";

    /// <summary>Submits a date range prompt (MAUI).</summary>
    public string UseTheseDatesText { get; set; } = "Use these dates";

    /// <summary>The date range prompt's hint before a range is picked (MAUI).</summary>
    public string PickDateRangeText { get; set; } = "Tap a start and an end date";

    /// <summary>The date range prompt's summary; {0} is the start, {1} the end, {2} the number of days (MAUI).</summary>
    public string DateRangeSummaryFormat { get; set; } = "{0} – {1} ({2} days)";

    /// <summary>The date range prompt's submit button before a range is picked (Blazor).</summary>
    public string ChooseDatesText { get; set; } = "Choose dates";

    // ── A2UI surfaces ─────────────────────────────────────────────────────────────

    /// <summary>The filter box of a filterable ChoicePicker.</summary>
    public string FilterText { get; set; } = "Filter";

    /// <summary>What a screen reader says for the filter box; {0} is the picker's label, or <see cref="OptionsText"/> (Blazor).</summary>
    public string FilterLabelFormat { get; set; } = "Filter {0}";

    /// <summary>Stands in for a ChoicePicker without a label in <see cref="FilterLabelFormat"/> (Blazor).</summary>
    public string OptionsText { get; set; } = "options";

    /// <summary>A failed check with no message of its own (Blazor).</summary>
    public string InvalidValueText { get; set; } = "Invalid value";

    /// <summary>What a screen reader says for a video (MAUI).</summary>
    public string PlayVideoText { get; set; } = "Play video";

    /// <summary>An audio player without a description, and what a screen reader says for it (MAUI).</summary>
    public string PlayAudioText { get; set; } = "Play audio";

    /// <summary>What a screen reader says for a Button whose child isn't text (MAUI).</summary>
    public string ButtonText { get; set; } = "Button";

    /// <summary>What a screen reader says for a Modal's close button (MAUI).</summary>
    public string CloseText { get; set; } = "Close";

    /// <summary>The button under a long DataGrid; {0} is the row count (MAUI).</summary>
    public string ShowAllRowsFormat { get; set; } = "Show all {0} rows";

    /// <summary>The placeholder for a component type with no renderer; {0} is the type.</summary>
    public string UnsupportedComponentFormat { get; set; } = "Unsupported component: {0}";

    /// <summary>Fills one of the <c>Format</c> properties in the current culture.</summary>
    public static string Format(string format, params object?[] args)
        => string.Format(System.Globalization.CultureInfo.CurrentCulture, format, args);
}

namespace Shiny.Maui.Controls.Scheduler.Internal;

/// <summary>What the agenda asks of its built-in date pickers to put dots on the days with events.</summary>
interface IAgendaDatePicker
{
    /// <summary>The days the picker can show without being paged: from, up to (not including) to.</summary>
    (DateOnly From, DateOnly To) VisibleRange { get; }

    /// <summary>The days to dot, or null for none.</summary>
    IReadOnlySet<DateOnly>? EventDays { get; set; }
}

namespace Shiny.Blazor.Controls.Scheduler;

/// <summary>Where <see cref="SchedulerAgendaView"/> scrolls its hours to when it opens a day.</summary>
public enum AgendaInitialScroll
{
    /// <summary>Leaves the hours where they are.</summary>
    None,

    /// <summary>On today, to the current time (less <c>InitialScrollOffset</c>); other days are left where they are.</summary>
    CurrentTime,

    /// <summary>To the day's first timed event (less the offset), or to <c>InitialScrollTime</c> when it has none.</summary>
    FirstEvent,

    /// <summary>Always to <c>InitialScrollTime</c>.</summary>
    Time,

    /// <summary>The current time on today, otherwise the first timed event, otherwise <c>InitialScrollTime</c>.</summary>
    Auto
}

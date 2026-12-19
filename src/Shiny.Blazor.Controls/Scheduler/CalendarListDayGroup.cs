using System.Globalization;
using Shiny.Blazor.Controls.Infrastructure;

namespace Shiny.Blazor.Controls.Scheduler;

public class CalendarListDayGroup : List<SchedulerEvent>
{
    public CalendarListDayGroup(DateOnly date, IEnumerable<SchedulerEvent> events, TimeProvider? time = null)
        : this(date, events, time, "1 event", "{0} events") { }

    /// <summary>
    /// A day's group whose count reads <paramref name="oneEventText"/> for a single event and
    /// <paramref name="eventCountText"/> (a format, "{0} events") for any other number.
    /// The date is the current culture's long date.
    /// </summary>
    public CalendarListDayGroup(DateOnly date, IEnumerable<SchedulerEvent> events, TimeProvider? time, string oneEventText, string eventCountText) : base(events)
    {
        Date = date;
        DateDisplay = date.ToString("D", CultureInfo.CurrentCulture);
        IsToday = date == DateOnly.FromDateTime((time ?? TimeProvider.System).Today());
        EventCountDisplay = Count == 1 ? oneEventText : string.Format(CultureInfo.CurrentCulture, eventCountText, Count);
    }

    public DateOnly Date { get; }
    public string DateDisplay { get; }
    public bool IsToday { get; }
    public string EventCountDisplay { get; }
}

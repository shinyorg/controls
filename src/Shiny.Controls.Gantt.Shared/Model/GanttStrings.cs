namespace Shiny.Controls.Gantt;

/// <summary>
/// The words and short forms a Gantt chart writes on its own: the default column headers, the timeline
/// header's week and quarter labels, durations, and (Blazor) the bar tooltips and expander names.
/// English by default; give the chart a new instance for an app in another language. Both hosts and
/// the engine's formatting helpers read the same class.
/// </summary>
public class GanttStrings
{
    /// <summary>The default task-name column header.</summary>
    public string TaskHeaderText { get; set; } = "Task";

    /// <summary>The default start column header.</summary>
    public string StartHeaderText { get; set; } = "Start";

    /// <summary>The default finish column header.</summary>
    public string FinishHeaderText { get; set; } = "Finish";

    /// <summary>A summary row's expander, closed; <c>{0}</c> is the task name.</summary>
    public string ExpandText { get; set; } = "Expand {0}";

    /// <summary>A summary row's expander, open; <c>{0}</c> is the task name.</summary>
    public string CollapseText { get; set; } = "Collapse {0}";

    /// <summary>The progress line of a bar's tooltip; <c>{0}</c> is the percentage, already formatted.</summary>
    public string CompleteText { get; set; } = "{0} complete";

    /// <summary>A deadline marker's tooltip; <c>{0}</c> is the date, already formatted.</summary>
    public string DeadlineText { get; set; } = "Deadline {0}";

    /// <summary>A duration of a day or more; <c>{0}</c> is the number of days.</summary>
    public string DaysText { get; set; } = "{0}d";

    /// <summary>A duration of an hour or more; <c>{0}</c> is the number of hours.</summary>
    public string HoursText { get; set; } = "{0}h";

    /// <summary>A duration under an hour; <c>{0}</c> is the number of minutes.</summary>
    public string MinutesText { get; set; } = "{0}m";

    /// <summary>A week header cell; <c>{0}</c> is the week number.</summary>
    public string WeekText { get; set; } = "W{0}";

    /// <summary>A quarter header cell; <c>{0}</c> is the quarter (1-4) and <c>{1}</c> the year.</summary>
    public string QuarterText { get; set; } = "Q{0} {1}";

    /// <summary>The date format of hour, quarter-hour and minute header cells.</summary>
    public string HourFormat { get; set; } = "HH:mm";

    /// <summary>The date format of month header cells.</summary>
    public string MonthFormat { get; set; } = "MMM yyyy";

    /// <summary>The English defaults, used wherever no instance is passed.</summary>
    public static GanttStrings Default { get; } = new();
}

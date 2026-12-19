using System.Globalization;

namespace Shiny.Blazor.Controls.Scheduler;

/// <summary>The scheduler's date formats, taken from the current culture rather than written in English order.</summary>
static class SchedulerFormats
{
    /// <summary>A one-day heading: the culture's long date ("dddd, MMMM d, yyyy" in en-US).</summary>
    public static string DayHeader() => CultureInfo.CurrentCulture.DateTimeFormat.LongDatePattern;

    /// <summary>
    /// A narrow heading for one of several days: the short day name, then the culture's month-and-day
    /// pattern with the month abbreviated ("ddd, MMM d" in en-US, "ddd, d MMM" in fr-FR).
    /// </summary>
    public static string MultiDayHeader()
    {
        var monthDay = CultureInfo.CurrentCulture.DateTimeFormat.MonthDayPattern;
        var shortMonth = monthDay.Contains("MMMM", StringComparison.Ordinal)
            ? monthDay.Replace("MMMM", "MMM", StringComparison.Ordinal)
            : monthDay;
        return "ddd, " + shortMonth;
    }
}

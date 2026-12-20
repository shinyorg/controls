using System.Globalization;

namespace Shiny.Controls.RangePickers;

/// <summary>
/// The words the range pickers compute rather than take as a property: the built-in preset names,
/// the duration units ("1 hr 30 min"), the day count beside a date range, and the states a screen
/// reader hears on a calendar day. English unless the app sets its own on <see cref="Default"/>.
/// </summary>
/// <remarks>
/// Set it once at startup, before a picker is shown. The presets in <see cref="DateRangePresets"/>
/// read their label from it every time it is asked for, so one built before the change still
/// speaks the new language. Month and weekday names come from the picker's culture and are not here.
/// </remarks>
public class RangePickerStrings
{
    /// <summary>
    /// The strings every picker and preset uses. Never null: setting null puts the English back.
    /// </summary>
    public static RangePickerStrings Default
    {
        get => current;
        set => current = value ?? new RangePickerStrings();
    }
    static RangePickerStrings current = new();

    // ---- presets ----------------------------------------------------------------------------

    /// <summary>The <see cref="DateRangePresets.Today"/> preset.</summary>
    public string Today { get; set; } = "Today";

    /// <summary>The <see cref="DateRangePresets.Yesterday"/> preset.</summary>
    public string Yesterday { get; set; } = "Yesterday";

    /// <summary>The "last N days" presets, <c>{0}</c> the count.</summary>
    public string LastDaysFormat { get; set; } = "Last {0} days";

    /// <summary>The "next N days" presets, <c>{0}</c> the count.</summary>
    public string NextDaysFormat { get; set; } = "Next {0} days";

    /// <summary>The <see cref="DateRangePresets.ThisWeek(DayOfWeek, string?)"/> preset.</summary>
    public string ThisWeek { get; set; } = "This week";

    /// <summary>The <see cref="DateRangePresets.LastWeek"/> preset.</summary>
    public string LastWeek { get; set; } = "Last week";

    /// <summary>The rest-of-this-week preset in <see cref="DateRangePresets.Booking"/>.</summary>
    public string RestOfThisWeek { get; set; } = "Rest of this week";

    /// <summary>The <see cref="DateRangePresets.ThisMonth"/> preset.</summary>
    public string ThisMonth { get; set; } = "This month";

    /// <summary>The <see cref="DateRangePresets.LastMonth"/> preset.</summary>
    public string LastMonth { get; set; } = "Last month";

    /// <summary>The <see cref="DateRangePresets.MonthToDate"/> preset.</summary>
    public string MonthToDate { get; set; } = "Month to date";

    /// <summary>The <see cref="DateRangePresets.ThisYear"/> preset.</summary>
    public string ThisYear { get; set; } = "This year";

    /// <summary>The <see cref="DateRangePresets.LastYear"/> preset.</summary>
    public string LastYear { get; set; } = "Last year";

    /// <summary>The <see cref="DateRangePresets.YearToDate"/> preset.</summary>
    public string YearToDate { get; set; } = "Year to date";

    // ---- durations and counts ---------------------------------------------------------------

    /// <summary>One day in a duration.</summary>
    public string DurationDayFormat { get; set; } = "{0} day";

    /// <summary>Several days in a duration, <c>{0}</c> the count.</summary>
    public string DurationDaysFormat { get; set; } = "{0} days";

    /// <summary>Hours in a duration, <c>{0}</c> the count.</summary>
    public string DurationHoursFormat { get; set; } = "{0} hr";

    /// <summary>Minutes in a duration, <c>{0}</c> the count. Also the empty duration, with 0.</summary>
    public string DurationMinutesFormat { get; set; } = "{0} min";

    /// <summary>The day count a date range picker shows beside a range of more than one day.</summary>
    public string DayCountFormat { get; set; } = "{0} days";

    // ---- calendar day states (screen readers) -----------------------------------------------

    /// <summary>A day that is the whole one-day range.</summary>
    public string DaySelected { get; set; } = "selected";

    /// <summary>The first day of the range.</summary>
    public string DayRangeStart { get; set; } = "range start";

    /// <summary>The last day of the range.</summary>
    public string DayRangeEnd { get; set; } = "range end";

    /// <summary>A day inside the range.</summary>
    public string DayInRange { get; set; } = "in range";

    /// <summary>A day that cannot be picked.</summary>
    public string DayUnavailable { get; set; } = "unavailable";

    /// <summary>Today.</summary>
    public string DayToday { get; set; } = "today";

    /// <summary>Formats one of the format strings above with the current culture.</summary>
    internal static string Format(string format, int value)
        => string.Format(CultureInfo.CurrentCulture, format, value);
}

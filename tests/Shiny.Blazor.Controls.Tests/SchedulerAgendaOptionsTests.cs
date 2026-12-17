using Shiny.Blazor.Controls.Scheduler;
using Shouldly;
using Xunit;

namespace Shiny.Blazor.Controls.Tests;

/// <summary>
/// The agenda's day-heading styling and first day of the week, driven without a renderer. The shared
/// arithmetic (midnight ends, scroll targets, event days) is <see cref="AgendaGeometry"/>, tested here
/// against the Blazor copy as well as in the MAUI tests.
/// </summary>
public class SchedulerAgendaOptionsTests
{
    [Fact]
    public void DayHeadingsTakeTheirColourAndSize()
    {
        var view = new SchedulerAgendaView();
        view.DayHeaderStyle(false).ShouldBeNull("unset follows the theme");

        view.DayHeaderTextColor = "#888";
        view.CurrentDayHeaderTextColor = "red";
        view.DayHeaderFontSize = 12;
        view.DayHeaderStyle(false).ShouldBe("color:#888;font-size:12px;");
        view.DayHeaderStyle(true).ShouldBe("color:red;font-size:12px;");
    }

    [Fact]
    public void TheCalendarStartsTheWeekOnTheFirstDay()
    {
        var view = new SchedulerAgendaView { FirstDayOfWeek = DayOfWeek.Monday };
        view.OrderedDayNames().First().ShouldBe("Mon");
        view.OrderedDayNames().Last().ShouldBe("Sun");
        // 1 December 2026 is a Tuesday: one blank before it on a Monday-first grid, two on Sunday-first.
        view.LeadingBlanks(new DateOnly(2026, 12, 1)).ShouldBe(1);
        new SchedulerAgendaView().LeadingBlanks(new DateOnly(2026, 12, 1)).ShouldBe(2);
    }

    [Fact]
    public void AnEventEndingAtMidnightIsNotOnTheNextDay()
    {
        var day = new DateOnly(2026, 12, 17);
        var start = new DateTimeOffset(day.ToDateTime(new TimeOnly(22, 0)));
        var end = new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue));

        AgendaGeometry.OccursOn(start, end, day).ShouldBeTrue();
        AgendaGeometry.OccursOn(start, end, day.AddDays(1)).ShouldBeFalse();
        AgendaGeometry.DaysWithEvents([(start, end)], day, day.AddDays(2)).ShouldBe([day]);
    }

    [Fact]
    public void InitialScrollMatchesTheMauiAgenda()
    {
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.Auto, false, 600, 300, TimeSpan.FromHours(8), TimeSpan.FromHours(1)).ShouldBe(240);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.Auto, false, 600, null, TimeSpan.FromHours(8), TimeSpan.FromHours(1)).ShouldBe(480);
    }
}

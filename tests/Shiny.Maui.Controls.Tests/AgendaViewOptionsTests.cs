using Microsoft.Maui.Controls;
using Microsoft.Maui.Layouts;
using Shiny.Maui.Controls.Scheduler;
using Shiny.Maui.Controls.Scheduler.Internal;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// The agenda's layout fixes and options: overlapping events side by side, the minute timer moving
/// only the marker, properties set in any order, day headings, events ending at midnight, the
/// all-day band per day, the lazy carousel, reloading and where the hours open.
/// </summary>
/// <remarks>
/// Async for the same reason as <see cref="AgendaDragGestureTests"/>: the view starts fire-and-forget
/// work when it loads, which a synchronous xUnit test would block on.
/// </remarks>
[Collection(ApplicationResourcesCollection.Name)]
public class AgendaViewOptionsTests
{
    static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.Today);

    static SchedulerEvent Timed(DateOnly day, int startHour, int minutes, string title = "Event") => new()
    {
        Title = title,
        Start = new DateTimeOffset(day.ToDateTime(new TimeOnly(startHour, 0))),
        End = new DateTimeOffset(day.ToDateTime(new TimeOnly(startHour, 0))).AddMinutes(minutes)
    };

    static SchedulerEvent AllDay(DateOnly day, int days, string title = "All day") => new()
    {
        Title = title,
        IsAllDay = true,
        Start = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue)),
        End = new DateTimeOffset(day.AddDays(days).ToDateTime(TimeOnly.MinValue))
    };

    sealed class Provider(params SchedulerEvent[] events) : ISchedulerEventProvider
    {
        public int Asked { get; private set; }

        public Task<IReadOnlyList<SchedulerEvent>> GetEvents(DateTimeOffset start, DateTimeOffset end)
        {
            this.Asked++;
            return Task.FromResult<IReadOnlyList<SchedulerEvent>>(events.Where(e => e.Start < end && e.End > start).ToList());
        }

        public void OnEventSelected(SchedulerEvent selectedEvent) { }
        public bool CanCalendarSelect(DateOnly selectedDate) => true;
        public void OnCalendarDateSelected(DateOnly selectedDate) { }
        public void OnAgendaTimeSelected(DateTimeOffset selectedTime) { }
        public bool CanSelectAgendaTime(DateTimeOffset selectedTime) => true;
    }

    static void Setup()
    {
        TestDispatcherProvider.Install();
        _ = new Application();
    }

    static List<View> Placed(AgendaTimelinePanel panel)
        => panel.EventsLayer.Children.OfType<View>().Where(v => v is not CurrentTimeIndicator).ToList();


    // ------------- 1. overlapping events -------------

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task EachOverlappingColumnStartsAtItsShareOfTheWidth(int columns)
    {
        await Task.CompletedTask;
        const double width = 300;
        for (var c = 0; c < columns; c++)
        {
            var x = AgendaGeometry.ColumnProportionalX(c, columns);
            AgendaGeometry.ProportionalToLeft(x, columns, width).ShouldBe(c * width / columns, 0.0001);
        }
        AgendaGeometry.ColumnProportionalX(0, 1).ShouldBe(0);
    }

    [Fact]
    public async Task ThreeOverlappingEventsArePlacedSideBySide()
    {
        await Task.CompletedTask;
        Setup();
        var panel = new AgendaTimelinePanel();
        panel.Build(Today, [Timed(Today, 9, 60, "A"), Timed(Today, 9, 60, "B"), Timed(Today, 9, 60, "C")], null, showTimeMarker: false);

        var bounds = Placed(panel).Select(AbsoluteLayout.GetLayoutBounds).ToList();
        bounds.Count.ShouldBe(3);
        bounds.Select(b => b.X).ShouldBe([0, 0.5, 1]);
        bounds.ShouldAllBe(b => Math.Abs(b.Width - 1.0 / 3) < 0.0001);
        // Where the layout puts them in a 300-wide layer: 0, 100 and 200, none over another.
        bounds.Select(b => AgendaGeometry.ProportionalToLeft(b.X, 3, 300)).ShouldBe([0, 100, 200], tolerance: 0.0001);
    }


    // ------------- 2. the minute timer -------------

    [Fact]
    public async Task TheMinuteTimerOnlyMovesTheMarker()
    {
        await Task.CompletedTask;
        Setup();
        var provider = new Provider(Timed(Today, 9, 60));
        var view = new SchedulerAgendaView { SelectedDate = Today, Provider = provider, UseFeedback = false };
        var asked = provider.Asked;
        var panel = view.PanelAt(0)!;
        var placed = Placed(panel);
        var marker = view.TimeIndicator;
        marker.Parent.ShouldBe(panel.EventsLayer, "today's panel holds the marker");

        view.UpdateTimeMarker();

        provider.Asked.ShouldBe(asked, "the provider is not asked again");
        view.PanelAt(0).ShouldBeSameAs(panel, "the columns are not rebuilt");
        Placed(panel).ShouldBe(placed, "the events are not rebuilt");
        marker.Parent.ShouldBe(panel.EventsLayer);
    }

    [Fact]
    public async Task TheMarkerFindsTodayInAMultiDayView()
    {
        await Task.CompletedTask;
        Setup();
        var view = new SchedulerAgendaView { DaysToShow = 3, SelectedDate = Today.AddDays(-1), Provider = new Provider() };

        view.PanelAt(1)!.HoldsTimeIndicator(view.TimeIndicator).ShouldBeTrue("today is the second column");
        view.PanelAt(0)!.HoldsTimeIndicator(view.TimeIndicator).ShouldBeFalse();
    }

    [Fact]
    public async Task TheMarkerCanSitBehindTheEvents()
    {
        await Task.CompletedTask;
        Setup();
        var view = new SchedulerAgendaView { SelectedDate = Today, Provider = new Provider(Timed(Today, 9, 60)) };
        var layer = view.PanelAt(0)!.EventsLayer;
        layer.Children.Last().ShouldBe(view.TimeIndicator, "over the events by default");

        view.CurrentTimeMarkerBehindEvents = true;
        layer.Children.First().ShouldBe(view.TimeIndicator);

        view.ShowCurrentTimeMarker = false;
        layer.Children.ShouldNotContain(view.TimeIndicator);
    }


    // ------------- 3. properties set in any order -------------

    [Fact]
    public async Task ATemplateAndColoursSetLastStillReachTheDays()
    {
        await Task.CompletedTask;
        Setup();
        var provider = new Provider(Timed(Today, 9, 60), AllDay(Today, 1));
        var view = new SchedulerAgendaView { DaysToShow = 1, TimeSlotHeight = 40, SelectedDate = Today, Provider = provider };
        var asked = provider.Asked;

        var template = new DataTemplate(() => new Label { Text = "templated" });
        view.EventItemTemplate = template;
        view.TimezoneColor = Colors.Orange;
        view.DefaultEventColor = Colors.Green;

        var panel = view.PanelAt(0)!;
        panel.EventTemplate.ShouldBeSameAs(template);
        panel.DefaultEventColor.ShouldBe(Colors.Green);
        Placed(panel).Single().ShouldBeOfType<Label>().Text.ShouldBe("templated");
        view.AllDaySection.Row.Children.Single().ShouldBeOfType<Label>().Text.ShouldBe("templated");
        view.ColumnsGrid.Children.OfType<Label>().First().TextColor.ShouldBe(Colors.Orange);
        provider.Asked.ShouldBe(asked, "a change of look does not ask the provider again");
    }


    // ------------- 4. day headings -------------

    [Fact]
    public async Task TheDayHeadingCanBeFormattedStyledAndHidden()
    {
        await Task.CompletedTask;
        Setup();
        var view = new SchedulerAgendaView { DaysToShow = 3, SelectedDate = Today.AddDays(-1) };
        var labels = () => view.DayHeadersGrid.Children.OfType<Label>().ToList();
        labels()[0].Text.ShouldBe(Today.AddDays(-1).ToDateTime(TimeOnly.MinValue).ToString(SchedulerAgendaView.DefaultMultiDayHeaderFormat));

        view.DayHeaderFormat = "ddd d";
        view.DayHeaderTextColor = Colors.Gray;
        view.CurrentDayHeaderTextColor = Colors.Red;
        view.DayHeaderFontSize = 11;

        labels()[0].Text.ShouldBe(Today.AddDays(-1).ToDateTime(TimeOnly.MinValue).ToString("ddd d"));
        labels()[0].TextColor.ShouldBe(Colors.Gray);
        labels()[1].TextColor.ShouldBe(Colors.Red, "today's heading");
        labels().ShouldAllBe(l => l.FontSize == 11);

        view.ShowDayHeaders = false;
        view.DayHeadersGrid.IsVisible.ShouldBeFalse();
    }


    // ------------- 5. options -------------

    [Fact]
    public async Task TimelinePaddingInsetsTheHoursAndKeepsTheHeadingsOverThem()
    {
        await Task.CompletedTask;
        Setup();
        var view = new SchedulerAgendaView();
        view.ColumnsGrid.Padding.ShouldBe(SchedulerAgendaView.DefaultTimelinePadding);

        view.TimelinePadding = new Thickness(0, 10, 12, 10);
        view.ColumnsGrid.Padding.Right.ShouldBe(12);
        view.DayHeadersGrid.Padding.Right.ShouldBe(12);
    }

    [Fact]
    public async Task ReloadAsksAgainWithoutRebuildingTheColumns()
    {
        await Task.CompletedTask;
        Setup();
        var provider = new Provider(Timed(Today, 9, 60));
        var view = new SchedulerAgendaView { SelectedDate = Today, Provider = provider };
        var panel = view.PanelAt(0);
        var asked = provider.Asked;

        await view.ReloadAsync();

        provider.Asked.ShouldBe(asked + 1);
        view.PanelAt(0).ShouldBeSameAs(panel);
    }

    [Fact]
    public async Task AHiddenCarouselBuildsNoDays()
    {
        await Task.CompletedTask;
        Setup();
        var view = new SchedulerAgendaView { DatePickerMode = AgendaDatePickerMode.None, SelectedDate = Today };
        var builds = view.CarouselPicker.BuildCount;

        view.SelectedDate = Today.AddDays(1);
        view.DaysToShow = 2;
        view.CarouselPicker.BuildCount.ShouldBe(builds, "a hidden carousel builds nothing");

        view.DatePickerMode = AgendaDatePickerMode.Carousel;
        view.CarouselPicker.BuildCount.ShouldBe(builds + 1);
        ((DatePickerItemContext)view.CarouselPicker.Items[14].BindingContext).Date.ShouldBe(Today.AddDays(1));
        view.CarouselPicker.Items.Count.ShouldBe(29, "built once it shows");
    }

    [Fact]
    public async Task ThePickersDotTheDaysWithEvents()
    {
        await Task.CompletedTask;
        Setup();
        var provider = new Provider(Timed(Today.AddDays(2), 9, 60), Timed(Today.AddDays(-3), 23, 90));
        var view = new SchedulerAgendaView { SelectedDate = Today, Provider = provider, ShowDatePickerEventDots = true };

        var dotted = view.CarouselPicker.Items
            .Select(i => (DatePickerItemContext)i.BindingContext)
            .Where(c => c.HasEvents)
            .Select(c => c.Date)
            .ToList();
        dotted.ShouldBe([Today.AddDays(-3), Today.AddDays(-2), Today.AddDays(2)], ignoreOrder: true);

        view.FirstDayOfWeek = DayOfWeek.Monday;
        view.SheetPicker.FirstDayOfWeek.ShouldBe(DayOfWeek.Monday);
        view.SheetPicker.VisibleRange.From.DayOfWeek.ShouldBe(DayOfWeek.Monday);
    }

    [Fact]
    public async Task AllDayEventsGoInTheirDaysColumns()
    {
        await Task.CompletedTask;
        Setup();
        var view = new SchedulerAgendaView
        {
            DaysToShow = 3,
            SelectedDate = Today,
            Provider = new Provider(AllDay(Today, 2, "Two days"), AllDay(Today.AddDays(2), 1, "Third"))
        };

        var columns = view.AllDaySection.DayColumns;
        columns.Count.ShouldBe(3);
        columns.Select(c => c.Children.Count).ShouldBe([1, 1, 1], "an event ending at midnight isn't on the next day");
        view.AllDaySection.Row.Children.ShouldBeEmpty();
    }

    [Fact]
    public async Task InitialScrollPicksNowTheFirstEventOrTheTime()
    {
        await Task.CompletedTask;
        var eight = TimeSpan.FromHours(8);
        var hour = TimeSpan.FromHours(1);

        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.CurrentTime, true, 600, null, eight, hour).ShouldBe(540);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.CurrentTime, false, 600, 300, eight, hour).ShouldBeNull();
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.FirstEvent, true, 600, 300, eight, hour).ShouldBe(240);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.FirstEvent, false, 600, null, eight, hour).ShouldBe(480);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.Time, true, 600, 300, eight, hour).ShouldBe(480);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.Auto, true, 600, 300, eight, hour).ShouldBe(540);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.Auto, false, 600, 300, eight, hour).ShouldBe(240);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.Auto, false, 600, null, eight, hour).ShouldBe(480);
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.Auto, true, 20, null, eight, hour).ShouldBe(0, "never above midnight");
        AgendaGeometry.InitialScrollMinutes(AgendaInitialScroll.None, true, 600, 300, eight, hour).ShouldBeNull();
    }


    // ------------- 6. events ending at midnight -------------

    [Fact]
    public async Task AnEventEndingAtMidnightBelongsToTheDayBefore()
    {
        await Task.CompletedTask;
        var start = new DateTimeOffset(Today.ToDateTime(new TimeOnly(22, 0)));
        var end = new DateTimeOffset(Today.AddDays(1).ToDateTime(TimeOnly.MinValue));

        AgendaGeometry.LastDay(start, end).ShouldBe(Today);
        AgendaGeometry.OccursOn(start, end, Today).ShouldBeTrue();
        AgendaGeometry.OccursOn(start, end, Today.AddDays(1)).ShouldBeFalse();

        var overnight = end.AddMinutes(30);
        AgendaGeometry.OccursOn(start, overnight, Today.AddDays(1)).ShouldBeTrue("one running past midnight is on both days");
        AgendaGeometry.LastDay(start, start).ShouldBe(Today, "one with no length stays on its day");
        AgendaGeometry.DaysWithEvents([(start, end)], Today.AddDays(-1), Today.AddDays(3)).ShouldBe([Today]);
    }

    [Fact]
    public async Task AnEventEndingAtMidnightLeavesNoSliverOnTheNextDay()
    {
        await Task.CompletedTask;
        Setup();
        var lateNight = new SchedulerEvent
        {
            Title = "Late",
            Start = new DateTimeOffset(Today.ToDateTime(new TimeOnly(22, 0))),
            End = new DateTimeOffset(Today.AddDays(1).ToDateTime(TimeOnly.MinValue))
        };
        var view = new SchedulerAgendaView { DaysToShow = 2, SelectedDate = Today, Provider = new Provider(lateNight) };

        Placed(view.PanelAt(0)!).Count.ShouldBe(1);
        Placed(view.PanelAt(1)!).ShouldBeEmpty();
    }
}

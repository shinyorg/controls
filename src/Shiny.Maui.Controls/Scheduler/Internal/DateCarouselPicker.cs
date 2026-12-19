using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls.Scheduler.Internal;

class DateCarouselPicker : ContentView, IAgendaDatePicker
{
    /// <summary>Days either side of the selected one.</summary>
    const int DaysEitherSide = 14;

    readonly HorizontalStackLayout stack;
    readonly ScrollView scroll;
    readonly List<View> items = [];
    DateOnly selectedDate;
    int daysToShow = 1;
    DataTemplate? itemTemplate;
    bool buildPending;
    bool isActive = true;
    bool stale = true;
    IReadOnlySet<DateOnly>? eventDays;

    public Action<DateOnly>? DateSelected { get; set; }

    /// <summary>For tests: the day views built.</summary>
    internal IReadOnlyList<View> Items => items;

    public DateCarouselPicker()
    {
        stack = new HorizontalStackLayout { Spacing = 0, Padding = new Thickness(4) };
        scroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = stack,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Never
        };
        Content = scroll;

        // Named by the agenda view; the days follow this picker's id.
        AutomationIds.Track(this, NameItems);
    }

    void NameItems()
    {
        foreach (var item in items)
        {
            if (item.BindingContext is DatePickerItemContext ctx)
                AutomationIds.Set(item, SchedulerAutomationIds.For(this, SchedulerCalendarView.DayAutomationIdSuffix, SchedulerAutomationIds.DateKey(ctx.Date)));
        }
    }

    public DateOnly SelectedDate
    {
        get => selectedDate;
        set
        {
            selectedDate = value;
            QueueBuild();
        }
    }

    public int DaysToShow
    {
        get => daysToShow;
        set
        {
            daysToShow = value;
            QueueBuild();
        }
    }

    public DataTemplate? ItemTemplate
    {
        get => itemTemplate;
        set
        {
            itemTemplate = value;
            QueueBuild();
        }
    }

    /// <summary>
    /// Whether the picker shows. One that doesn't builds nothing: its days are made only once it
    /// is active again, rather than 29 views on every change to a picker no one sees.
    /// </summary>
    public bool IsActive
    {
        get => isActive;
        set
        {
            if (isActive == value) return;
            isActive = value;
            if (isActive && stale)
                QueueBuild();
        }
    }

    public (DateOnly From, DateOnly To) VisibleRange
        => (selectedDate.AddDays(-DaysEitherSide), selectedDate.AddDays(DaysEitherSide + 1));

    public IReadOnlySet<DateOnly>? EventDays
    {
        get => eventDays;
        set
        {
            eventDays = value;
            UpdateSelection();
        }
    }

    void QueueBuild()
    {
        stale = true;
        if (!isActive || buildPending) return;
        buildPending = true;
        Dispatcher.Dispatch(() =>
        {
            buildPending = false;
            // Hidden since it was queued: left stale, built when it shows.
            if (isActive)
                Build();
        });
    }

    /// <summary>For tests: how many times the days were built.</summary>
    internal int BuildCount { get; private set; }

    void Build()
    {
        BuildCount++;
        stale = false;
        stack.Children.Clear();
        items.Clear();

        var today = DateOnly.FromDateTime(ShinyTime.For(this).Today());
        var start = selectedDate.AddDays(-DaysEitherSide);

        for (var i = 0; i < DaysEitherSide * 2 + 1; i++)
        {
            var date = start.AddDays(i);
            var isSelected = date == selectedDate;
            var isToday = date == today;

            var template = itemTemplate ?? DefaultTemplates.CreateAppleCalendarDayPickerTemplate();
            var item = (View)template.CreateContent();
            item.BindingContext = new DatePickerItemContext
            {
                Date = date,
                DayNumber = date.Day.ToString(),
                DayName = date.ToString("ddd", System.Globalization.CultureInfo.CurrentCulture).ToUpper(System.Globalization.CultureInfo.CurrentCulture),
                MonthName = date.ToString("MMM", System.Globalization.CultureInfo.CurrentCulture).ToUpper(System.Globalization.CultureInfo.CurrentCulture),
                IsSelected = isSelected,
                IsToday = isToday,
                HasEvents = eventDays?.Contains(date) == true
            };

            var captured = date;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                selectedDate = captured;
                DateSelected?.Invoke(captured);
                UpdateSelection();
            };
            item.GestureRecognizers.Add(tap);

            items.Add(item);
            stack.Children.Add(item);
        }

        NameItems();
        ScrollToSelected();
    }

    void UpdateSelection()
    {
        foreach (var item in items)
        {
            if (item.BindingContext is DatePickerItemContext ctx)
            {
                ctx.IsSelected = ctx.Date == selectedDate;
                ctx.HasEvents = eventDays?.Contains(ctx.Date) == true;
                item.BindingContext = null;
                item.BindingContext = ctx;
            }
        }
    }

    async void ScrollToSelected()
    {
        await Task.Delay(50);
        var selectedIdx = DaysEitherSide;
        if (selectedIdx < items.Count)
            await scroll.ScrollToAsync(items[selectedIdx], ScrollToPosition.Center, false);
    }
}
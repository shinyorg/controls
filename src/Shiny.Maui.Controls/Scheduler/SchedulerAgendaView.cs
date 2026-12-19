using Shiny.Maui.Controls.Infrastructure;
using Shiny.Maui.Controls.Scheduler.Internal;

using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Scheduler;

public class SchedulerAgendaView : ContentView
{
    /// <summary>
    /// Appended to the view's <see cref="Element.AutomationId"/> to name the carousel date picker. Its days
    /// are named after it with <see cref="SchedulerCalendarView.DayAutomationIdSuffix"/>:
    /// <c>&lt;id&gt;_DatePicker_Day_20261019</c>.
    /// </summary>
    public const string DatePickerAutomationIdSuffix = "_DatePicker";

    /// <summary>
    /// Appended to the view's <see cref="Element.AutomationId"/> to name the calendar sheet date picker.
    /// Its days, month buttons and title follow the <see cref="SchedulerCalendarView"/> suffixes.
    /// </summary>
    public const string CalendarPickerAutomationIdSuffix = "_CalendarPicker";

    /// <summary>Appended to the calendar sheet picker's id to name the handle that expands and collapses it.</summary>
    public const string ExpandAutomationIdSuffix = "_Expand";

    /// <summary>
    /// Appended to the view's <see cref="Element.AutomationId"/> to name the all-day strip. Its events are
    /// <c>&lt;id&gt;_AllDay_Event_&lt;identifier&gt;</c>.
    /// </summary>
    public const string AllDayAutomationIdSuffix = "_AllDay";

    /// <summary>
    /// Appended to the view's <see cref="Element.AutomationId"/>, then the date as <c>yyyyMMdd</c>, to name
    /// each day's timeline (the time-slot tap target): <c>&lt;id&gt;_DayColumn_20261019</c>. Its events are
    /// <c>&lt;id&gt;_DayColumn_20261019_Event_&lt;identifier&gt;</c>.
    /// </summary>
    public const string DayColumnAutomationIdSuffix = "_DayColumn";

    /// <summary>Appended to the view's <see cref="Element.AutomationId"/>, then the date as <c>yyyyMMdd</c>, to name each day's header label.</summary>
    public const string DayHeaderAutomationIdSuffix = "_DayHeader";

    /// <summary>The default <see cref="TimelinePadding"/>: 10 over midnight and under the last hour.</summary>
    // Declared before the bindable properties: static fields initialise in order, and
    // TimelinePaddingProperty takes this as its default.
    public static readonly Thickness DefaultTimelinePadding = new(0, 10, 0, 10);

    readonly Grid rootGrid;
    readonly AllDayEventsSection allDaySection;
    readonly DateCarouselPicker datePicker;
    readonly CalendarSheetPicker calendarSheetPicker;
    readonly Grid dayHeadersGrid;
    readonly ScrollView scrollView;
    readonly Grid columnsGrid;
    readonly ContentView loaderOverlay;
    readonly CurrentTimeIndicator timeIndicator;
    readonly List<AgendaTimelinePanel> panels = [];

    readonly List<SchedulerEvent> loadedTimedEvents = [];
    readonly List<SchedulerEvent> loadedAllDayEvents = [];
    readonly AgendaDragController dragController;

    CancellationTokenSource? loadCts;
    CancellationTokenSource? dotsCts;
    bool pendingInitialScroll;
    double? pendingScrollY;
    IDispatcherTimer? timer;
    PinchGestureRecognizer? pinchGesture;
    PointerGestureRecognizer? pointerGesture;
    double startTimeSlotHeight;


    public static readonly BindableProperty ProviderProperty = BindableProperty.Create(
        nameof(Provider), typeof(ISchedulerEventProvider), typeof(SchedulerAgendaView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).OnProviderChanged();
            }));

    public static readonly BindableProperty SelectedDateProperty = BindableProperty.Create(
        nameof(SelectedDate), typeof(DateOnly), typeof(SchedulerAgendaView),
        defaultValueCreator: b => DateOnly.FromDateTime(ShinyTime.For((Element)b).Today()),
        defaultBindingMode: BindingMode.TwoWay,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).OnSelectedDateChanged();
            }));

    public static readonly BindableProperty DaysToShowProperty = BindableProperty.Create(
        nameof(DaysToShow), typeof(int), typeof(SchedulerAgendaView), 1,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).OpenDays();
            }));

    public static readonly BindableProperty ShowCarouselDatePickerProperty = BindableProperty.Create(
        nameof(ShowCarouselDatePicker), typeof(bool), typeof(SchedulerAgendaView), true,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).UpdateDatePickerVisibility();
            }));

    public static readonly BindableProperty ShowDatePickerEventDotsProperty = BindableProperty.Create(
        nameof(ShowDatePickerEventDots), typeof(bool), typeof(SchedulerAgendaView), false,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).LoadEventDays();
            }));

    public static readonly BindableProperty FirstDayOfWeekProperty = BindableProperty.Create(
        nameof(FirstDayOfWeek), typeof(DayOfWeek), typeof(SchedulerAgendaView), DayOfWeek.Sunday,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                var view = (SchedulerAgendaView)b;
                view.calendarSheetPicker.FirstDayOfWeek = (DayOfWeek)n;
                view.LoadEventDays();
            }));

    public static readonly BindableProperty ShowDayHeadersProperty = BindableProperty.Create(
        nameof(ShowDayHeaders), typeof(bool), typeof(SchedulerAgendaView), true,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).dayHeadersGrid.IsVisible = (bool)n;
            }));

    public static readonly BindableProperty DayHeaderFormatProperty = BindableProperty.Create(
        nameof(DayHeaderFormat), typeof(string), typeof(SchedulerAgendaView), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).BuildDayHeaders();
            }));

    public static readonly BindableProperty DayHeaderTextColorProperty = BindableProperty.Create(
        nameof(DayHeaderTextColor), typeof(Color), typeof(SchedulerAgendaView), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).BuildDayHeaders();
            }));

    public static readonly BindableProperty CurrentDayHeaderTextColorProperty = BindableProperty.Create(
        nameof(CurrentDayHeaderTextColor), typeof(Color), typeof(SchedulerAgendaView), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).BuildDayHeaders();
            }));

    public static readonly BindableProperty DayHeaderFontSizeProperty = BindableProperty.Create(
        nameof(DayHeaderFontSize), typeof(double), typeof(SchedulerAgendaView), -1.0,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).BuildDayHeaders();
            }));

    public static readonly BindableProperty TimelinePaddingProperty = BindableProperty.Create(
        nameof(TimelinePadding), typeof(Thickness), typeof(SchedulerAgendaView), DefaultTimelinePadding,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).ApplyTimelinePadding();
            }));

    public static readonly BindableProperty InitialScrollProperty = BindableProperty.Create(
        nameof(InitialScroll), typeof(AgendaInitialScroll), typeof(SchedulerAgendaView), AgendaInitialScroll.CurrentTime);

    public static readonly BindableProperty InitialScrollTimeProperty = BindableProperty.Create(
        nameof(InitialScrollTime), typeof(TimeSpan), typeof(SchedulerAgendaView), TimeSpan.FromHours(8));

    public static readonly BindableProperty InitialScrollOffsetProperty = BindableProperty.Create(
        nameof(InitialScrollOffset), typeof(TimeSpan), typeof(SchedulerAgendaView), TimeSpan.FromHours(1));

    public static readonly BindableProperty DatePickerModeProperty = BindableProperty.Create(
        nameof(DatePickerMode), typeof(AgendaDatePickerMode), typeof(SchedulerAgendaView),
        AgendaDatePickerMode.Carousel,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).UpdateDatePickerVisibility();
            }));

    public static readonly BindableProperty ShowCurrentTimeMarkerProperty = BindableProperty.Create(
        nameof(ShowCurrentTimeMarker), typeof(bool), typeof(SchedulerAgendaView), true,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).UpdateTimeMarker();
            }));

    public static readonly BindableProperty CurrentTimeMarkerBehindEventsProperty = BindableProperty.Create(
        nameof(CurrentTimeMarkerBehindEvents), typeof(bool), typeof(SchedulerAgendaView), false,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).UpdateTimeMarker(reorder: true);
            }));

    public static readonly BindableProperty EventItemTemplateProperty = BindableProperty.Create(
        nameof(EventItemTemplate), typeof(DataTemplate), typeof(SchedulerAgendaView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty DayPickerItemTemplateProperty = BindableProperty.Create(
        nameof(DayPickerItemTemplate), typeof(DataTemplate), typeof(SchedulerAgendaView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).datePicker.ItemTemplate =
            ((SchedulerAgendaView)b).DayPickerItemTemplate;
            }));

    public static readonly BindableProperty LoaderTemplateProperty = BindableProperty.Create(
        nameof(LoaderTemplate), typeof(DataTemplate), typeof(SchedulerAgendaView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).ResetLoader();
            }));

    public static readonly BindableProperty CurrentTimeMarkerColorProperty = BindableProperty.Create(
        nameof(CurrentTimeMarkerColor), typeof(Color), typeof(SchedulerAgendaView), null,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).timeIndicator.MarkerColor = (Color?)n;
            }));

    public static readonly BindableProperty TimezoneColorProperty = BindableProperty.Create(
        nameof(TimezoneColor), typeof(Color), typeof(SchedulerAgendaView), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty DefaultEventColorProperty = BindableProperty.Create(
        nameof(DefaultEventColor), typeof(Color), typeof(SchedulerAgendaView), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty TimeSlotHeightProperty = BindableProperty.Create(
        nameof(TimeSlotHeight), typeof(double), typeof(SchedulerAgendaView), 60.0,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty MinDateProperty = BindableProperty.Create(
        nameof(MinDate), typeof(DateOnly?), typeof(SchedulerAgendaView));

    public static readonly BindableProperty MaxDateProperty = BindableProperty.Create(
        nameof(MaxDate), typeof(DateOnly?), typeof(SchedulerAgendaView));

    public static readonly BindableProperty AllowPanProperty = BindableProperty.Create(
        nameof(AllowPan), typeof(bool), typeof(SchedulerAgendaView), true,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).scrollView.Orientation =
            (bool)n ? ScrollOrientation.Vertical : ScrollOrientation.Neither;
            }));

    public static readonly BindableProperty AllowZoomProperty = BindableProperty.Create(
        nameof(AllowZoom), typeof(bool), typeof(SchedulerAgendaView), false,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).UpdateZoomGesture();
            }));

    public static readonly BindableProperty Use24HourTimeProperty = BindableProperty.Create(
        nameof(Use24HourTime), typeof(bool), typeof(SchedulerAgendaView), true,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty SeparatorColorProperty = BindableProperty.Create(
        nameof(SeparatorColor), typeof(Color), typeof(SchedulerAgendaView), null,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty ShowAdditionalTimezonesProperty = BindableProperty.Create(
        nameof(ShowAdditionalTimezones), typeof(bool), typeof(SchedulerAgendaView), false,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty AllowEventDragProperty = BindableProperty.Create(
        nameof(AllowEventDrag), typeof(bool), typeof(SchedulerAgendaView), false,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).UpdateDragGestures();
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty AllowEventResizeProperty = BindableProperty.Create(
        nameof(AllowEventResize), typeof(bool), typeof(SchedulerAgendaView), false,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).UpdateDragGestures();
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty DragSnapMinutesProperty = BindableProperty.Create(
        nameof(DragSnapMinutes), typeof(int), typeof(SchedulerAgendaView), 15);

    public static readonly BindableProperty MinEventDurationProperty = BindableProperty.Create(
        nameof(MinEventDuration), typeof(TimeSpan), typeof(SchedulerAgendaView), TimeSpan.FromMinutes(15));

    public static readonly BindableProperty DragActivationDelayProperty = BindableProperty.Create(
        nameof(DragActivationDelay), typeof(TimeSpan), typeof(SchedulerAgendaView), TimeSpan.FromMilliseconds(350));

    public static readonly BindableProperty AllowCrossDayDragProperty = BindableProperty.Create(
        nameof(AllowCrossDayDrag), typeof(bool), typeof(SchedulerAgendaView), true);

    public static readonly BindableProperty DragSnapGuideColorProperty = BindableProperty.Create(
        nameof(DragSnapGuideColor), typeof(Color), typeof(SchedulerAgendaView), null);

    public static readonly BindableProperty ShowLockedIndicatorProperty = BindableProperty.Create(
        nameof(ShowLockedIndicator), typeof(bool), typeof(SchedulerAgendaView), true,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    public static readonly BindableProperty MinResizableEventHeightProperty = BindableProperty.Create(
        nameof(MinResizableEventHeight), typeof(double), typeof(SchedulerAgendaView), 48.0,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    internal static readonly BindablePropertyKey IsEventLockedPropertyKey = BindableProperty.CreateAttachedReadOnly(
        "IsEventLocked", typeof(bool), typeof(SchedulerAgendaView), false);

    /// <summary>
    /// Read-only, attached to the root view of each event (the <see cref="EventItemTemplate"/> content
    /// or the default block). True when <see cref="AllowEventDrag"/> or <see cref="AllowEventResize"/>
    /// is on and <see cref="ISchedulerEventProvider.CanChangeEvent"/> returned false for that event, so
    /// a custom template can show its own locked state. Always false while drag/resize is off.
    /// </summary>
    public static readonly BindableProperty IsEventLockedProperty = IsEventLockedPropertyKey.BindableProperty;

    public static bool GetIsEventLocked(BindableObject view) => (bool)view.GetValue(IsEventLockedProperty);

    public ISchedulerEventProvider? Provider
    {
        get => (ISchedulerEventProvider?)GetValue(ProviderProperty);
        set => SetValue(ProviderProperty, value);
    }

    /// <summary>The space around the hours inside the scroller: room over midnight and under the last hour, or clear of a scroll bar that is always shown. Its left and right are kept by the day headings and the all-day band too, so they stay over their columns. Defaults to 10 top and bottom.</summary>
    public Thickness TimelinePadding
    {
        get => (Thickness)GetValue(TimelinePaddingProperty);
        set => SetValue(TimelinePaddingProperty, value);
    }

    /// <summary>Where the hours scroll to when a day is opened: first shown, or a new <see cref="SelectedDate"/> or <see cref="DaysToShow"/>. Never on <see cref="ReloadAsync"/> or as the current-time marker moves. Defaults to <see cref="AgendaInitialScroll.CurrentTime"/>.</summary>
    public AgendaInitialScroll InitialScroll
    {
        get => (AgendaInitialScroll)GetValue(InitialScrollProperty);
        set => SetValue(InitialScrollProperty, value);
    }

    /// <summary>The time of day <see cref="AgendaInitialScroll.Time"/> scrolls to, and where <see cref="AgendaInitialScroll.FirstEvent"/> and <see cref="AgendaInitialScroll.Auto"/> go when the shown days have no timed event. Defaults to 08:00.</summary>
    public TimeSpan InitialScrollTime
    {
        get => (TimeSpan)GetValue(InitialScrollTimeProperty);
        set => SetValue(InitialScrollTimeProperty, value);
    }

    /// <summary>How far above the current time or the first event the hours open, so what leads up to it shows. Not applied to <see cref="InitialScrollTime"/>. Defaults to an hour.</summary>
    public TimeSpan InitialScrollOffset
    {
        get => (TimeSpan)GetValue(InitialScrollOffsetProperty);
        set => SetValue(InitialScrollOffsetProperty, value);
    }

    /// <summary>Marks the days that have events on the built-in date picker (carousel or calendar sheet) with a dot. The picker's days are asked of the provider with one extra <see cref="ISchedulerEventProvider.GetEvents"/> call for its range. Off by default.</summary>
    public bool ShowDatePickerEventDots
    {
        get => (bool)GetValue(ShowDatePickerEventDotsProperty);
        set => SetValue(ShowDatePickerEventDotsProperty, value);
    }

    /// <summary>The first day of the week on the calendar sheet date picker. Defaults to Sunday, as <see cref="SchedulerCalendarView.FirstDayOfWeek"/> does.</summary>
    public DayOfWeek FirstDayOfWeek
    {
        get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    /// <summary>Shows the heading over each day's column. On by default.</summary>
    public bool ShowDayHeaders
    {
        get => (bool)GetValue(ShowDayHeadersProperty);
        set => SetValue(ShowDayHeadersProperty, value);
    }

    /// <summary>The date format of each day's heading. Null uses <c>dddd, MMMM d, yyyy</c> for one day and <c>ddd, MMM d</c> for several.</summary>
    public string? DayHeaderFormat
    {
        get => (string?)GetValue(DayHeaderFormatProperty);
        set => SetValue(DayHeaderFormatProperty, value);
    }

    /// <summary>The colour of the day headings. Null follows the theme.</summary>
    public Color? DayHeaderTextColor
    {
        get => (Color?)GetValue(DayHeaderTextColorProperty);
        set => SetValue(DayHeaderTextColorProperty, value);
    }

    /// <summary>The colour of today's heading. Null uses <see cref="DayHeaderTextColor"/>.</summary>
    public Color? CurrentDayHeaderTextColor
    {
        get => (Color?)GetValue(CurrentDayHeaderTextColorProperty);
        set => SetValue(CurrentDayHeaderTextColorProperty, value);
    }

    /// <summary>The font size of the day headings. Zero or less (the default) uses 16 for one day and 12 for several.</summary>
    public double DayHeaderFontSize
    {
        get => (double)GetValue(DayHeaderFontSizeProperty);
        set => SetValue(DayHeaderFontSizeProperty, value);
    }

    /// <summary>Draws the current-time marker behind the events rather than over them, so it shows through washed event blocks without crossing their titles. Off by default.</summary>
    public bool CurrentTimeMarkerBehindEvents
    {
        get => (bool)GetValue(CurrentTimeMarkerBehindEventsProperty);
        set => SetValue(CurrentTimeMarkerBehindEventsProperty, value);
    }

    public DateOnly SelectedDate
    {
        get => (DateOnly)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public int DaysToShow
    {
        get => (int)GetValue(DaysToShowProperty);
        set => SetValue(DaysToShowProperty, Math.Clamp(value, 1, 7));
    }

    public bool ShowCarouselDatePicker
    {
        get => (bool)GetValue(ShowCarouselDatePickerProperty);
        set => SetValue(ShowCarouselDatePickerProperty, value);
    }

    public AgendaDatePickerMode DatePickerMode
    {
        get => (AgendaDatePickerMode)GetValue(DatePickerModeProperty);
        set => SetValue(DatePickerModeProperty, value);
    }

    public bool ShowCurrentTimeMarker
    {
        get => (bool)GetValue(ShowCurrentTimeMarkerProperty);
        set => SetValue(ShowCurrentTimeMarkerProperty, value);
    }

    public DataTemplate? EventItemTemplate
    {
        get => (DataTemplate?)GetValue(EventItemTemplateProperty);
        set => SetValue(EventItemTemplateProperty, value);
    }

    public DataTemplate? DayPickerItemTemplate
    {
        get => (DataTemplate?)GetValue(DayPickerItemTemplateProperty);
        set => SetValue(DayPickerItemTemplateProperty, value);
    }

    public DataTemplate? LoaderTemplate
    {
        get => (DataTemplate?)GetValue(LoaderTemplateProperty);
        set => SetValue(LoaderTemplateProperty, value);
    }

    public static readonly BindableProperty LoadingTextProperty = BindableProperty.Create(
        nameof(LoadingText), typeof(string), typeof(SchedulerAgendaView), "Loading…",
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).ResetLoader();
            }));

    /// <summary>The default loader's caption. Ignored by a <see cref="LoaderTemplate"/>.</summary>
    public string LoadingText
    {
        get => (string)GetValue(LoadingTextProperty);
        set => SetValue(LoadingTextProperty, value);
    }

    public static readonly BindableProperty LockedTextProperty = BindableProperty.Create(
        nameof(LockedText), typeof(string), typeof(SchedulerAgendaView), "Locked",
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () =>
            {
                ((SchedulerAgendaView)b).Relayout();
            }));

    /// <summary>What a screen reader says for the lock glyph on a locked event.</summary>
    public string LockedText
    {
        get => (string)GetValue(LockedTextProperty);
        set => SetValue(LockedTextProperty, value);
    }

    public static readonly BindableProperty PreviousMonthTextProperty = BindableProperty.Create(
        nameof(PreviousMonthText), typeof(string), typeof(SchedulerAgendaView), "Previous month",
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () => ((SchedulerAgendaView)b).calendarSheetPicker.PreviousMonthText = (string)n));

    /// <summary>What a screen reader says for the calendar date picker's previous-month arrow.</summary>
    public string PreviousMonthText
    {
        get => (string)GetValue(PreviousMonthTextProperty);
        set => SetValue(PreviousMonthTextProperty, value);
    }

    public static readonly BindableProperty NextMonthTextProperty = BindableProperty.Create(
        nameof(NextMonthText), typeof(string), typeof(SchedulerAgendaView), "Next month",
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerAgendaView), () => ((SchedulerAgendaView)b).calendarSheetPicker.NextMonthText = (string)n));

    /// <summary>What a screen reader says for the calendar date picker's next-month arrow.</summary>
    public string NextMonthText
    {
        get => (string)GetValue(NextMonthTextProperty);
        set => SetValue(NextMonthTextProperty, value);
    }

    public Color CurrentTimeMarkerColor
    {
        get => (Color)GetValue(CurrentTimeMarkerColorProperty);
        set => SetValue(CurrentTimeMarkerColorProperty, value);
    }

    public Color TimezoneColor
    {
        get => (Color)GetValue(TimezoneColorProperty);
        set => SetValue(TimezoneColorProperty, value);
    }

    public Color DefaultEventColor
    {
        get => (Color)GetValue(DefaultEventColorProperty);
        set => SetValue(DefaultEventColorProperty, value);
    }

    public double TimeSlotHeight
    {
        get => (double)GetValue(TimeSlotHeightProperty);
        set => SetValue(TimeSlotHeightProperty, value);
    }

    public DateOnly? MinDate
    {
        get => (DateOnly?)GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    public DateOnly? MaxDate
    {
        get => (DateOnly?)GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    public bool AllowPan
    {
        get => (bool)GetValue(AllowPanProperty);
        set => SetValue(AllowPanProperty, value);
    }

    public bool AllowZoom
    {
        get => (bool)GetValue(AllowZoomProperty);
        set => SetValue(AllowZoomProperty, value);
    }

    public bool Use24HourTime
    {
        get => (bool)GetValue(Use24HourTimeProperty);
        set => SetValue(Use24HourTimeProperty, value);
    }

    public Color SeparatorColor
    {
        get => (Color)GetValue(SeparatorColorProperty);
        set => SetValue(SeparatorColorProperty, value);
    }

    public bool ShowAdditionalTimezones
    {
        get => (bool)GetValue(ShowAdditionalTimezonesProperty);
        set => SetValue(ShowAdditionalTimezonesProperty, value);
    }

    public static readonly BindableProperty UseFeedbackProperty = BindableProperty.Create(
        nameof(UseFeedback), typeof(bool), typeof(SchedulerAgendaView), true);

    public bool UseFeedback
    {
        get => (bool)GetValue(UseFeedbackProperty);
        set => SetValue(UseFeedbackProperty, value);
    }

    /// <summary>Drag an event to a new time (and, when <see cref="DaysToShow"/> &gt; 1, another day).</summary>
    /// <remarks>
    /// Off by default, and the provider must also override
    /// <see cref="ISchedulerEventProvider.CanChangeEvent"/> - the opt-in is required on both sides.
    /// </remarks>
    public bool AllowEventDrag
    {
        get => (bool)GetValue(AllowEventDragProperty);
        set => SetValue(AllowEventDragProperty, value);
    }

    /// <summary>Drag the top/bottom edge of an event to change its duration.</summary>
    public bool AllowEventResize
    {
        get => (bool)GetValue(AllowEventResizeProperty);
        set => SetValue(AllowEventResizeProperty, value);
    }

    /// <summary>Snap granularity in minutes, clamped to 1-60.</summary>
    public int DragSnapMinutes
    {
        get => (int)GetValue(DragSnapMinutesProperty);
        set => SetValue(DragSnapMinutesProperty, value);
    }

    /// <summary>Resize floor. A move never changes duration, so this only gates resize.</summary>
    public TimeSpan MinEventDuration
    {
        get => (TimeSpan)GetValue(MinEventDurationProperty);
        set => SetValue(MinEventDurationProperty, value);
    }

    /// <summary>
    /// Long-press arming delay for touch - the window in which the scroller can still claim the
    /// gesture. <see cref="TimeSpan.Zero"/> arms immediately. Ignored for mouse input.
    /// </summary>
    public TimeSpan DragActivationDelay
    {
        get => (TimeSpan)GetValue(DragActivationDelayProperty);
        set => SetValue(DragActivationDelayProperty, value);
    }

    /// <summary>Only meaningful when <see cref="DaysToShow"/> &gt; 1.</summary>
    public bool AllowCrossDayDrag
    {
        get => (bool)GetValue(AllowCrossDayDragProperty);
        set => SetValue(AllowCrossDayDragProperty, value);
    }

    /// <summary>The horizontal guide line drawn at the snapped position while dragging.</summary>
    public Color? DragSnapGuideColor
    {
        get => (Color?)GetValue(DragSnapGuideColorProperty);
        set => SetValue(DragSnapGuideColorProperty, value);
    }

    /// <summary>
    /// Draws a small lock on the default event block for events the provider locks
    /// (<see cref="ISchedulerEventProvider.CanChangeEvent"/> returned false). Only applies while
    /// <see cref="AllowEventDrag"/> or <see cref="AllowEventResize"/> is on, and never to a custom
    /// <see cref="EventItemTemplate"/> - read <see cref="IsEventLockedProperty"/> there instead.
    /// </summary>
    public bool ShowLockedIndicator
    {
        get => (bool)GetValue(ShowLockedIndicatorProperty);
        set => SetValue(ShowLockedIndicatorProperty, value);
    }

    /// <summary>
    /// The shortest event block, in device-independent units, that gets resize grips. Anything shorter
    /// is move-only, so the middle of the block stays grabbable. Defaults to 48 (three 16-unit grips).
    /// </summary>
    public double MinResizableEventHeight
    {
        get => (double)GetValue(MinResizableEventHeightProperty);
        set => SetValue(MinResizableEventHeightProperty, value);
    }

    /// <summary>
    /// Raised when <see cref="ISchedulerEventProvider.OnEventChanged"/> threw. The change has
    /// already been reverted; a revert with no explanation is the worst failure mode here.
    /// </summary>
    public event EventHandler<SchedulerEventChangeFailure>? EventChangeFailed;

    public IList<TimeZoneInfo> AdditionalTimezones { get; } = new List<TimeZoneInfo>();


    public SchedulerAgendaView()
    {
        allDaySection = new AllDayEventsSection();

        datePicker = new DateCarouselPicker();
        datePicker.DateSelected = date =>
        {
            if (MinDate.HasValue && date < MinDate.Value) return;
            if (MaxDate.HasValue && date > MaxDate.Value) return;
            SelectedDate = date;
        };

        calendarSheetPicker = new CalendarSheetPicker();
        calendarSheetPicker.IsVisible = false;
        calendarSheetPicker.DateSelected = date =>
        {
            if (MinDate.HasValue && date < MinDate.Value) return;
            if (MaxDate.HasValue && date > MaxDate.Value) return;
            SelectedDate = date;
        };
        // Paging the sheet to another month shows days the dots were not asked for.
        calendarSheetPicker.RangeChanged = LoadEventDays;

        timeIndicator = new CurrentTimeIndicator();
        dayHeadersGrid = new Grid();

        columnsGrid = new Grid { Padding = DefaultTimelinePadding };
        scrollView = new ScrollView
        {
            Content = columnsGrid,
            Orientation = ScrollOrientation.Vertical
        };
        // A scroll asked for before the hours have a size waits for one.
        scrollView.SizeChanged += (_, _) => ApplyPendingScroll();
        columnsGrid.SizeChanged += (_, _) => ApplyPendingScroll();

        dragController = new AgendaDragController(this, scrollView);

        loaderOverlay = new ContentView { IsVisible = false, Opacity = 0.8 };
        loaderOverlay.SetDynamicResource(VisualElement.BackgroundColorProperty, ShinyThemeKeys.Color.Surface);

        rootGrid = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            },
            RowSpacing = 0
        };

        rootGrid.Add(allDaySection, 0, 0);
        rootGrid.Add(datePicker, 0, 1);
        rootGrid.Add(calendarSheetPicker, 0, 1);
        rootGrid.Add(dayHeadersGrid, 0, 2);

        var contentGrid = new Grid();
        contentGrid.Add(scrollView);
        contentGrid.Add(loaderOverlay);
        rootGrid.Add(contentGrid, 0, 3);

        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;
        Content = rootGrid;
        UpdateDatePickerVisibility();
        pendingInitialScroll = true;
        Rebuild();

        AutomationIds.Link(this, datePicker, DatePickerAutomationIdSuffix);
        AutomationIds.Link(this, calendarSheetPicker, CalendarPickerAutomationIdSuffix);
        AutomationIds.Link(this, allDaySection, AllDayAutomationIdSuffix);
        AutomationIds.Track(this, NameDays);

        // Last line: replays any styled property that was applied before the
        // children existed. See StyleGuard.
        StyleGuard.MarkReady(this, typeof(SchedulerAgendaView));

        // A handler is not disconnected when the view merely leaves the tree (a tab switch, a swapped
        // layout), so the repeating minute timer is tied to Loaded/Unloaded as well - left running it
        // is rooted by the platform timer and keeps the view and its page alive.
        Loaded += (_, _) =>
        {
            if (Handler != null)
                StartTimer();
            ApplyPendingScroll();
        };
        Unloaded += (_, _) => StopTimer();
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler != null)
            StartTimer();
        else
            StopTimer();
    }

    void StartTimer()
    {
        if (timer != null) return;
        timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMinutes(1);
        timer.Tick += (_, _) => UpdateTimeMarker();
        timer.Start();
    }

    void StopTimer()
    {
        timer?.Stop();
        timer = null;
    }

    /// <summary>
    /// Moves the current-time marker to the minute, in place: nothing is rebuilt, nothing is asked of
    /// the provider and the hours are not scrolled. Rebuilding every minute reloaded the events,
    /// jumped a scrolled day back to now, and on the AppKit head (which never shows a view added
    /// after the agenda is on screen) left the agenda blank.
    /// </summary>
    internal void UpdateTimeMarker(bool reorder = false)
    {
        var today = DateOnly.FromDateTime(ShinyTime.For(this).Today());
        var panel = panels.FirstOrDefault(p => p.BuildDate == today);
        if (panel is null)
        {
            if (timeIndicator.Parent is Layout holder)
                holder.Remove(timeIndicator);
            return;
        }
        if (reorder && timeIndicator.Parent is Layout parent)
            parent.Remove(timeIndicator);
        panel.PlaceTimeIndicator(timeIndicator, ShowCurrentTimeMarker, CurrentTimeMarkerBehindEvents);
    }

    void UpdateZoomGesture()
    {
        if (pinchGesture != null)
            scrollView.GestureRecognizers.Remove(pinchGesture);

        if (AllowZoom)
        {
            pinchGesture = new PinchGestureRecognizer();
            pinchGesture.PinchUpdated += OnPinchUpdated;
            scrollView.GestureRecognizers.Add(pinchGesture);
        }
    }

    /// <summary>
    /// MAUI's PanGestureRecognizer does not report the input device, so this tracks whether a mouse
    /// has ever hovered the view - PointerEntered fires for mouse and never for touch. When it has,
    /// the drag arms immediately instead of waiting out <see cref="DragActivationDelay"/>.
    /// </summary>
    internal bool HasPointerDevice { get; private set; }

    void UpdateDragGestures()
    {
        var wanted = AllowEventDrag || AllowEventResize;

        if (pointerGesture != null)
        {
            GestureRecognizers.Remove(pointerGesture);
            pointerGesture = null;
        }
        if (!wanted) return;

        pointerGesture = new PointerGestureRecognizer();
        pointerGesture.PointerEntered += (_, _) => HasPointerDevice = true;
        GestureRecognizers.Add(pointerGesture);
    }

    void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        // A two-finger pinch that starts on an event must not also drag it.
        if (dragController.IsDragging)
        {
            dragController.Cancel();
            return;
        }

        switch (e.Status)
        {
            case GestureStatus.Started:
                startTimeSlotHeight = TimeSlotHeight;
                break;
            case GestureStatus.Running:
                TimeSlotHeight = Math.Clamp(startTimeSlotHeight * e.Scale, 20.0, 200.0);
                break;
        }
    }

    void OnProviderChanged()
    {
        pendingInitialScroll = true;
        LoadEvents();
    }

    void OnSelectedDateChanged() => OpenDays();

    /// <summary>A new set of days: built again, their events asked for, and scrolled per <see cref="InitialScroll"/>.</summary>
    void OpenDays()
    {
        pendingInitialScroll = true;
        // The cached events are another range's; drawing them while the new ones load would put
        // an overnight event on the wrong day for a moment.
        loadedTimedEvents.Clear();
        loadedAllDayEvents.Clear();
        Rebuild();
    }

    void Rebuild()
    {
        // BuildColumns discards every panel, which would orphan a view the drag is holding.
        dragController.Cancel(relayout: false);
        datePicker.SelectedDate = SelectedDate;
        datePicker.DaysToShow = DaysToShow;
        calendarSheetPicker.SelectedDate = SelectedDate;
        BuildDayHeaders();
        BuildColumns();
        LayoutDays();
        ShowAllDayEvents();
        LoadEvents();
    }

    /// <summary>
    /// Builds the days again from the events already loaded, for a change to how they look (a
    /// template, a colour, the hour's height): the provider is not asked again and the hours are not
    /// scrolled.
    /// </summary>
    void Relayout()
    {
        dragController.Cancel(relayout: false);
        BuildDayHeaders();
        BuildColumns();
        LayoutDays();
        ShowAllDayEvents();
    }

    /// <summary>
    /// Asks the provider for the shown days' events again and lays them out, without swapping the
    /// provider, rebuilding the columns or scrolling: for when the events changed behind it.
    /// </summary>
    public Task ReloadAsync() => LoadEventsAsync();

    /// <summary>Scrolls the hours so <paramref name="time"/> is at the top. Asked before the agenda has a size, it scrolls once it has one.</summary>
    public Task ScrollToTimeAsync(TimeSpan time, bool animate = false)
    {
        var minutes = Math.Clamp(time.TotalMinutes, 0, AgendaGeometry.MinutesPerDay);
        var y = AgendaGeometry.MinutesToY(minutes, TimeSlotHeight);
        if (!CanScroll)
        {
            pendingScrollY = y;
            return Task.CompletedTask;
        }
        pendingScrollY = null;
        return scrollView.ScrollToAsync(0, y, animate);
    }

    bool CanScroll => scrollView.Handler != null && scrollView.Height > 0 && columnsGrid.Height > 0;

    void ApplyPendingScroll()
    {
        if (pendingScrollY is not { } y || !CanScroll)
            return;
        pendingScrollY = null;
        // Let the platform finish the layout that made it scrollable first.
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(50), () => _ = scrollView.ScrollToAsync(0, y, false));
    }

    /// <summary>Scrolls to where <see cref="InitialScroll"/> says, once per day opened.</summary>
    void ScrollToInitial()
    {
        if (!pendingInitialScroll)
            return;
        pendingInitialScroll = false;

        var time = ShinyTime.For(this);
        var isToday = SelectedDate == DateOnly.FromDateTime(time.Today());
        var last = SelectedDate.AddDays(DaysToShow - 1);
        var first = loadedTimedEvents
            .Select(e => e.Start.LocalDateTime)
            .Where(start => DateOnly.FromDateTime(start) >= SelectedDate && DateOnly.FromDateTime(start) <= last)
            .Select(start => (double?)start.TimeOfDay.TotalMinutes)
            .Min();

        var minutes = AgendaGeometry.InitialScrollMinutes(
            InitialScroll, isToday, time.LocalNow().TimeOfDay.TotalMinutes, first, InitialScrollTime, InitialScrollOffset);
        if (minutes is { } target)
            _ = ScrollToTimeAsync(TimeSpan.FromMinutes(target));
    }

    int timeColumnCount;

    void BuildDayHeaders()
    {
        dayHeadersGrid.Children.Clear();
        dayHeadersGrid.ColumnDefinitions.Clear();
        dayHeaders.Clear();
        dayHeadersGrid.IsVisible = ShowDayHeaders;
        dayHeadersGrid.Padding = new Thickness(TimelinePadding.Left, 0, TimelinePadding.Right, 0);

        var showTz = ShowAdditionalTimezones && AdditionalTimezones.Count > 0;
        var localTz = TimeZoneInfo.Local;
        var localAbbr = GetTimezoneAbbreviation(localTz);

        // Local tz header — only show label when additional timezones are visible
        dayHeadersGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(TimeColumnWidth)));
        if (showTz)
        {
            var localAbbrLabel = new Label
            {
                Text = localAbbr,
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                Padding = new Thickness(0, 4)
            };
            localAbbrLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
            dayHeadersGrid.Add(localAbbrLabel, 0);

            // Additional tz headers
            for (var t = 0; t < AdditionalTimezones.Count; t++)
            {
                dayHeadersGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(TimeColumnWidth)));
                var tz = AdditionalTimezones[t];
                var abbr = GetTimezoneAbbreviation(tz);
                var abbrLabel = new Label
                {
                    Text = abbr,
                    FontSize = 10,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                    Padding = new Thickness(0, 4)
                };
                abbrLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
                dayHeadersGrid.Add(abbrLabel, 1 + t);
            }
        }

        timeColumnCount = 1 + (showTz ? AdditionalTimezones.Count : 0);

        // Day headers
        var today = DateOnly.FromDateTime(ShinyTime.For(this).Today());
        var format = DayHeaderFormat ?? (DaysToShow > 1 ? SchedulerFormats.MultiDayHeader() : SchedulerFormats.DayHeader());
        var fontSize = DayHeaderFontSize > 0 ? DayHeaderFontSize : DaysToShow > 1 ? 12 : 16;
        for (var i = 0; i < DaysToShow; i++)
        {
            dayHeadersGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            var day = SelectedDate.AddDays(i);
            var date = day.ToDateTime(TimeOnly.MinValue);

            var headerLabel = new Label
            {
                Text = date.ToString(format, System.Globalization.CultureInfo.CurrentCulture),
                FontSize = fontSize,
                FontAttributes = FontAttributes.Bold,
                Padding = new Thickness(8, 8),
                HorizontalTextAlignment = DaysToShow > 1 ? TextAlignment.Center : TextAlignment.Start,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1
            };
            var color = day == today ? CurrentDayHeaderTextColor ?? DayHeaderTextColor : DayHeaderTextColor;
            if (color is null)
                headerLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurface);
            else
                headerLabel.TextColor = color;

            dayHeadersGrid.Add(headerLabel, timeColumnCount + i);
            dayHeaders.Add(headerLabel);
        }
        NameDays();
    }

    /// <summary>
    /// The day heading's format for one day under en-US. When <see cref="DayHeaderFormat"/> is not set the
    /// heading uses the current culture's long date, which is this in English.
    /// </summary>
    public const string DefaultDayHeaderFormat = "dddd, MMMM d, yyyy";

    /// <summary>
    /// The day headings' format for several days under en-US, short enough to fit a column. When
    /// <see cref="DayHeaderFormat"/> is not set the headings use the short day name and the current
    /// culture's month-and-day order, which is this in English.
    /// </summary>
    public const string DefaultMultiDayHeaderFormat = "ddd, MMM d";

    /// <summary>The width of the column of hours (and of each additional timezone's).</summary>
    internal const double TimeColumnWidth = 56;

    readonly List<Label> dayHeaders = [];

    /// <summary>Names the day headers and timelines by the date each shows.</summary>
    void NameDays()
    {
        for (var i = 0; i < dayHeaders.Count; i++)
            AutomationIds.Set(dayHeaders[i], SchedulerAutomationIds.For(this, DayHeaderAutomationIdSuffix, SchedulerAutomationIds.DateKey(SelectedDate.AddDays(i))));
        for (var i = 0; i < panels.Count; i++)
            AutomationIds.Set(panels[i], SchedulerAutomationIds.For(this, DayColumnAutomationIdSuffix, SchedulerAutomationIds.DateKey(SelectedDate.AddDays(i))));
    }

    void ApplyTimelinePadding()
    {
        columnsGrid.Padding = TimelinePadding;
        dayHeadersGrid.Padding = new Thickness(TimelinePadding.Left, 0, TimelinePadding.Right, 0);
        ShowAllDayEvents();
    }

    void BuildColumns()
    {
        columnsGrid.Children.Clear();
        columnsGrid.ColumnDefinitions.Clear();
        columnsGrid.RowDefinitions.Clear();
        columnsGrid.Padding = TimelinePadding;
        panels.Clear();

        var showTz = ShowAdditionalTimezones && AdditionalTimezones.Count > 0;
        var extraTzs = showTz ? AdditionalTimezones.ToList() : [];
        var localTz = TimeZoneInfo.Local;
        var timeFormat = Use24HourTime ? "HH:mm" : "h tt";

        // Match column structure: [local time] [extra tz...] [day panels...]
        columnsGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(TimeColumnWidth)));
        foreach (var _ in extraTzs)
            columnsGrid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(TimeColumnWidth)));
        for (var i = 0; i < DaysToShow; i++)
            columnsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        // 24 hour rows
        for (var hour = 0; hour < 24; hour++)
            columnsGrid.RowDefinitions.Add(new RowDefinition(new GridLength(TimeSlotHeight)));

        // Time labels
        var baseDate = SelectedDate.ToDateTime(TimeOnly.MinValue);
        for (var hour = 0; hour < 24; hour++)
        {
            var lbl = new Label
            {
                Text = new TimeOnly(hour, 0).ToString(timeFormat),
                VerticalTextAlignment = TextAlignment.Center,
                HorizontalTextAlignment = TextAlignment.End,
                Padding = new Thickness(0, 0, 8, 0),
                Margin = new Thickness(0, -8, 0, 0),
                VerticalOptions = LayoutOptions.Start,
                HeightRequest = 16
            }.WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
            // Null follows the theme, as the timeline panel's own hour labels do.
            if (TimezoneColor is null)
                lbl.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
            else
                lbl.TextColor = TimezoneColor;
            columnsGrid.Add(lbl, 0, hour);

            for (var t = 0; t < extraTzs.Count; t++)
            {
                var localDt = new DateTime(baseDate.Year, baseDate.Month, baseDate.Day, hour, 0, 0, DateTimeKind.Local);
                var converted = TimeZoneInfo.ConvertTime(localDt, localTz, extraTzs[t]);
                var tzLbl = new Label
                {
                    Text = converted.ToString(timeFormat),
                    FontSize = 10,
                    VerticalTextAlignment = TextAlignment.Center,
                    HorizontalTextAlignment = TextAlignment.End,
                    Padding = new Thickness(0, 0, 8, 0),
                    Margin = new Thickness(0, -8, 0, 0),
                    VerticalOptions = LayoutOptions.Start,
                    HeightRequest = 16
                };
                tzLbl.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
                columnsGrid.Add(tzLbl, 1 + t, hour);
            }
        }

        // Day panels (events only)
        for (var i = 0; i < DaysToShow; i++)
        {
            var panel = new AgendaTimelinePanel
            {
                TimeSlotHeight = TimeSlotHeight,
                TimezoneColor = TimezoneColor,
                DefaultEventColor = DefaultEventColor,
                Use24HourTime = Use24HourTime,
                SeparatorColor = SeparatorColor,
                ShowTimeLabels = false,
                EventTemplate = EventItemTemplate,
                EventTapped = OnEventTapped,
                TimeSlotTapped = OnTimeSlotTapped,
                DragController = dragController,
                AllowEventDrag = AllowEventDrag,
                AllowEventResize = AllowEventResize,
                // Read through the view rather than captured, so a provider swapped after the
                // panels were built is the one asked.
                CanChangeEvent = e => Provider?.CanChangeEvent(e) == true,
                ShowLockedIndicator = ShowLockedIndicator,
                LockedText = LockedText,
                MinResizableEventHeight = MinResizableEventHeight
            };
            panels.Add(panel);
            var col = timeColumnCount + i;
            columnsGrid.Add(panel, col);
            Grid.SetRowSpan(panel, 24);
        }
        NameDays();
    }

    static string GetTimezoneAbbreviation(TimeZoneInfo tz)
    {
        var offset = tz.BaseUtcOffset;
        var sign = offset >= TimeSpan.Zero ? "+" : "-";
        var abs = offset.Duration();
        var offsetStr = abs.Minutes == 0
            ? $"UTC{sign}{abs.Hours}"
            : $"UTC{sign}{abs.Hours}:{abs.Minutes:D2}";

        // Try to get a short abbreviation from the ID
        var id = tz.Id;
        if (id.Contains('/'))
            id = id[(id.LastIndexOf('/') + 1)..].Replace("_", " ");

        return id.Length <= 10 ? $"{id}\n{offsetStr}" : offsetStr;
    }

    async void LoadEvents()
    {
        // These loaders are fire-and-forget, so LoadEventsAsync never throws (see there).
        await LoadEventsAsync();
    }

    async Task LoadEventsAsync()
    {
        if (Provider == null) return;

        loadCts?.Cancel();
        loadCts = new CancellationTokenSource();
        var token = loadCts.Token;

        ShowLoader(true);

        try
        {
            var startDate = SelectedDate;
            var endDate = startDate.AddDays(DaysToShow);

            var start = new DateTimeOffset(startDate.ToDateTime(TimeOnly.MinValue));
            var end = new DateTimeOffset(endDate.ToDateTime(TimeOnly.MinValue));

            var events = await Provider.GetEvents(start, end);
            if (token.IsCancellationRequested) return;

            loadedAllDayEvents.Clear();
            loadedAllDayEvents.AddRange(events.Where(e => e.IsAllDay));
            loadedTimedEvents.Clear();
            loadedTimedEvents.AddRange(events.Where(e => !e.IsAllDay));
            ShowAllDayEvents();
            LayoutDays();

            ScrollToInitial();
            LoadEventDays();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            // The loaders run fire-and-forget (async void), so anything escaping here is posted to
            // the sync context and terminates the process - including an exception from the
            // consumer's ISchedulerEventProvider. Surface it for debugging and leave the view usable
            // rather than taking the host app down.
            System.Diagnostics.Debug.WriteLine($"[Shiny.Scheduler] load failed: {ex}");
        }
        finally
        {
            if (!token.IsCancellationRequested)
                ShowLoader(false);
        }
    }

    void ShowAllDayEvents()
        => allDaySection.SetEvents(
            loadedAllDayEvents,
            EventItemTemplate,
            OnEventTapped,
            SelectedDate,
            DaysToShow,
            TimeColumnWidth * timeColumnCount,
            TimelinePadding,
            DefaultEventColor);

    void LayoutDays()
    {
        for (var i = 0; i < DaysToShow && i < panels.Count; i++)
        {
            var date = SelectedDate.AddDays(i);
            // An event ending at exactly midnight is over before the next day starts (AgendaGeometry.LastDay).
            var dayEvents = loadedTimedEvents
                .Where(e => AgendaGeometry.OccursOn(e.Start, e.End, date))
                .ToList();

            // Every panel is offered the marker; only the one showing today takes it.
            panels[i].Build(date, dayEvents, timeIndicator, ShowCurrentTimeMarker, CurrentTimeMarkerBehindEvents);
        }
        // The marker is re-adopted only by a panel showing today: if none does, it must not stay
        // behind in a discarded panel's layer.
        if (!panels.Any(p => p.HoldsTimeIndicator(timeIndicator)) && timeIndicator.Parent is Layout stale)
            stale.Remove(timeIndicator);
    }

    /// <summary>
    /// Asks the provider which days in the built-in picker's range have events and dots them, when
    /// <see cref="ShowDatePickerEventDots"/> is on and a picker shows.
    /// </summary>
    async void LoadEventDays()
    {
        var picker = DatePickerMode switch
        {
            AgendaDatePickerMode.Carousel => (IAgendaDatePicker)datePicker,
            AgendaDatePickerMode.Calendar => calendarSheetPicker,
            _ => null
        };
        if (!ShowDatePickerEventDots || !ShowCarouselDatePicker || picker is null || Provider is null)
        {
            datePicker.EventDays = null;
            calendarSheetPicker.EventDays = null;
            return;
        }

        dotsCts?.Cancel();
        dotsCts = new CancellationTokenSource();
        var token = dotsCts.Token;
        try
        {
            var (from, to) = picker.VisibleRange;
            var events = await Provider.GetEvents(
                new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue)),
                new DateTimeOffset(to.ToDateTime(TimeOnly.MinValue)));
            if (token.IsCancellationRequested) return;
            picker.EventDays = AgendaGeometry.DaysWithEvents(events.Select(e => (e.Start, e.End)), from, to);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[Shiny.Scheduler] event days failed: {ex}");
        }
    }

    // ------------- drag/resize plumbing for AgendaDragController -------------

    internal AgendaTimelinePanel? PanelAt(int index) =>
        index >= 0 && index < panels.Count ? panels[index] : null;

    internal int IndexOfPanel(AgendaTimelinePanel panel) => panels.IndexOf(panel);

    // For tests: the parts a property is expected to reach.
    internal int PanelCount => panels.Count;
    internal Grid DayHeadersGrid => dayHeadersGrid;
    internal Grid ColumnsGrid => columnsGrid;
    internal AllDayEventsSection AllDaySection => allDaySection;
    internal DateCarouselPicker CarouselPicker => datePicker;
    internal CalendarSheetPicker SheetPicker => calendarSheetPicker;
    internal CurrentTimeIndicator TimeIndicator => timeIndicator;

    /// <summary>
    /// Re-runs the overlap clustering and rebuilds the visible days from the already-loaded events,
    /// without re-calling <see cref="ISchedulerEventProvider.GetEvents"/>. A cross-day move changes
    /// the clustering of both the source and destination day, so all visible days are relaid out.
    /// </summary>
    internal void RelayoutDays() => LayoutDays();

    internal void RaiseChangeFailed(SchedulerEventChange change, Exception ex) =>
        EventChangeFailed?.Invoke(this, new SchedulerEventChangeFailure(change, ex));

    void ShowLoader(bool show)
    {
        if (show && loaderOverlay.Content == null)
        {
            var template = LoaderTemplate ?? DefaultTemplates.CreateLoaderTemplate(LoadingText);
            loaderOverlay.Content = (View)template.CreateContent();
        }
        loaderOverlay.IsVisible = show;
    }

    /// <summary>A new <see cref="LoaderTemplate"/>: the old loader goes, and the next load builds the new one.</summary>
    void ResetLoader()
    {
        var showing = loaderOverlay.IsVisible;
        loaderOverlay.Content = null;
        if (showing)
            ShowLoader(true);
    }

    void OnEventTapped(SchedulerEvent evt)
    {
        if (UseFeedback)
            FeedbackHelper.Execute(this, "EventSelected");
        Provider?.OnEventSelected(evt);
    }

    void OnTimeSlotTapped(DateTimeOffset time)
    {
        if (Provider == null) return;
        if (!Provider.CanSelectAgendaTime(time)) return;

        if (UseFeedback)
            FeedbackHelper.Execute(this, "TimeSlotSelected");
        Provider.OnAgendaTimeSelected(time);
    }

    void UpdateDatePickerVisibility()
    {
        var show = ShowCarouselDatePicker;
        var mode = DatePickerMode;

        // A hidden carousel builds nothing: its 29 days are made only once it shows.
        datePicker.IsActive = show && mode == AgendaDatePickerMode.Carousel;
        datePicker.IsVisible = datePicker.IsActive;
        calendarSheetPicker.IsVisible = show && mode == AgendaDatePickerMode.Calendar;
        // None hides both — user controls date externally
        LoadEventDays();
    }
}

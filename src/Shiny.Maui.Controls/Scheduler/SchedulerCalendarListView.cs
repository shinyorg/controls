using System.Collections.ObjectModel;
using Shiny.Maui.Controls.Infrastructure;

using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Scheduler;

public class SchedulerCalendarListView : ContentView
{
    /// <summary>
    /// Appended to the view's <see cref="Element.AutomationId"/> to name the list of days. Its rows come
    /// from <see cref="EventItemTemplate"/> and are recycled, so they carry whatever id the template gives them.
    /// </summary>
    public const string ListAutomationIdSuffix = "_List";

    readonly CollectionView collectionView;
    readonly ContentView loaderOverlay;
    readonly ContentView stickyHeader;
    readonly ObservableCollection<CalendarListDayGroup> groups = [];

    DateOnly rangeStart;
    DateOnly rangeEnd;
    int lastFirstVisibleIndex;
    bool isLoadingMore;
    bool initialLoading;
    CancellationTokenSource? loadCts;
    PinchGestureRecognizer? pinchGesture;
    double currentScale = 1;
    double startScale = 1;


    public static readonly BindableProperty ProviderProperty = BindableProperty.Create(
        nameof(Provider), typeof(ISchedulerEventProvider), typeof(SchedulerCalendarListView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).OnProviderChanged();
            }));

    public static readonly BindableProperty SelectedDateProperty = BindableProperty.Create(
        nameof(SelectedDate), typeof(DateOnly), typeof(SchedulerCalendarListView),
        defaultValueCreator: b => DateOnly.FromDateTime(ShinyTime.For((Element)b).Today()),
        defaultBindingMode: BindingMode.TwoWay,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).LoadInitial();
            }));

    public static readonly BindableProperty EventItemTemplateProperty = BindableProperty.Create(
        nameof(EventItemTemplate), typeof(DataTemplate), typeof(SchedulerCalendarListView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).ApplyTemplates();
            }));

    public static readonly BindableProperty DayHeaderTemplateProperty = BindableProperty.Create(
        nameof(DayHeaderTemplate), typeof(DataTemplate), typeof(SchedulerCalendarListView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).ApplyTemplates();
            }));

    public static readonly BindableProperty StickyDayHeadersProperty = BindableProperty.Create(
        nameof(StickyDayHeaders), typeof(bool), typeof(SchedulerCalendarListView), true,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).UpdateStickyHeader();
            }));

    public static readonly BindableProperty LoaderTemplateProperty = BindableProperty.Create(
        nameof(LoaderTemplate), typeof(DataTemplate), typeof(SchedulerCalendarListView),
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).ResetLoader();
            }));

    public static readonly BindableProperty DaysPerPageProperty = BindableProperty.Create(
        nameof(DaysPerPage), typeof(int), typeof(SchedulerCalendarListView), 30);

    public static readonly BindableProperty DefaultEventColorProperty = BindableProperty.Create(
        nameof(DefaultEventColor), typeof(Color), typeof(SchedulerCalendarListView), null);

    public static readonly BindableProperty DayHeaderBackgroundColorProperty = BindableProperty.Create(
        nameof(DayHeaderBackgroundColor), typeof(Color), typeof(SchedulerCalendarListView), Colors.Transparent);

    public static readonly BindableProperty DayHeaderTextColorProperty = BindableProperty.Create(
        nameof(DayHeaderTextColor), typeof(Color), typeof(SchedulerCalendarListView), null);

    public static readonly BindableProperty MinDateProperty = BindableProperty.Create(
        nameof(MinDate), typeof(DateOnly?), typeof(SchedulerCalendarListView));

    public static readonly BindableProperty MaxDateProperty = BindableProperty.Create(
        nameof(MaxDate), typeof(DateOnly?), typeof(SchedulerCalendarListView));

    public static readonly BindableProperty AllowPanProperty = BindableProperty.Create(
        nameof(AllowPan), typeof(bool), typeof(SchedulerCalendarListView), true,
        propertyChanged: (b, _, n) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).collectionView.VerticalScrollBarVisibility =
            (bool)n ? ScrollBarVisibility.Default : ScrollBarVisibility.Never;
            }));

    public static readonly BindableProperty AllowZoomProperty = BindableProperty.Create(
        nameof(AllowZoom), typeof(bool), typeof(SchedulerCalendarListView), false,
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).UpdateZoomGesture();
            }));

    public ISchedulerEventProvider? Provider
    {
        get => (ISchedulerEventProvider?)GetValue(ProviderProperty);
        set => SetValue(ProviderProperty, value);
    }

    public DateOnly SelectedDate
    {
        get => (DateOnly)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public DataTemplate? EventItemTemplate
    {
        get => (DataTemplate?)GetValue(EventItemTemplateProperty);
        set => SetValue(EventItemTemplateProperty, value);
    }

    public DataTemplate? DayHeaderTemplate
    {
        get => (DataTemplate?)GetValue(DayHeaderTemplateProperty);
        set => SetValue(DayHeaderTemplateProperty, value);
    }

    public DataTemplate? LoaderTemplate
    {
        get => (DataTemplate?)GetValue(LoaderTemplateProperty);
        set => SetValue(LoaderTemplateProperty, value);
    }

    public static readonly BindableProperty LoadingTextProperty = BindableProperty.Create(
        nameof(LoadingText), typeof(string), typeof(SchedulerCalendarListView), "Loading…",
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).ResetLoader();
            }));

    /// <summary>The default loader's caption. Ignored by a <see cref="LoaderTemplate"/>.</summary>
    public string LoadingText
    {
        get => (string)GetValue(LoadingTextProperty);
        set => SetValue(LoadingTextProperty, value);
    }

    public static readonly BindableProperty AllDayTextProperty = BindableProperty.Create(
        nameof(AllDayText), typeof(string), typeof(SchedulerCalendarListView), "All day",
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).ApplyTemplates();
            }));

    /// <summary>What the default event row says in place of the times of an all-day event.</summary>
    public string AllDayText
    {
        get => (string)GetValue(AllDayTextProperty);
        set => SetValue(AllDayTextProperty, value);
    }

    public static readonly BindableProperty OneEventTextProperty = BindableProperty.Create(
        nameof(OneEventText), typeof(string), typeof(SchedulerCalendarListView), "1 event",
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).LoadInitial();
            }));

    /// <summary>A day heading's count when the day has one event.</summary>
    public string OneEventText
    {
        get => (string)GetValue(OneEventTextProperty);
        set => SetValue(OneEventTextProperty, value);
    }

    public static readonly BindableProperty EventCountTextProperty = BindableProperty.Create(
        nameof(EventCountText), typeof(string), typeof(SchedulerCalendarListView), "{0} events",
        propertyChanged: (b, _, _) => StyleGuard.WhenReady(b, typeof(SchedulerCalendarListView), () =>
            {
                ((SchedulerCalendarListView)b).LoadInitial();
            }));

    /// <summary>The format of a day heading's count for any other number of events ("{0} events").</summary>
    public string EventCountText
    {
        get => (string)GetValue(EventCountTextProperty);
        set => SetValue(EventCountTextProperty, value);
    }

    public bool StickyDayHeaders
    {
        get => (bool)GetValue(StickyDayHeadersProperty);
        set => SetValue(StickyDayHeadersProperty, value);
    }

    public int DaysPerPage
    {
        get => (int)GetValue(DaysPerPageProperty);
        set => SetValue(DaysPerPageProperty, value);
    }

    public Color DefaultEventColor
    {
        get => (Color)GetValue(DefaultEventColorProperty);
        set => SetValue(DefaultEventColorProperty, value);
    }

    public Color DayHeaderBackgroundColor
    {
        get => (Color)GetValue(DayHeaderBackgroundColorProperty);
        set => SetValue(DayHeaderBackgroundColorProperty, value);
    }

    public Color DayHeaderTextColor
    {
        get => (Color)GetValue(DayHeaderTextColorProperty);
        set => SetValue(DayHeaderTextColorProperty, value);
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


    public SchedulerCalendarListView()
    {
        collectionView = new CollectionView
        {
            IsGrouped = true,
            ItemsSource = groups,
            RemainingItemsThreshold = 5,
            SelectionMode = SelectionMode.Single,
            GroupHeaderTemplate = new DataTemplate(() =>
            {
                var cv = new ContentView();
                cv.SetBinding(ContentView.BindingContextProperty, static (object o) => o);
                cv.ControlTemplate = new ControlTemplate(() =>
                {
                    var presenter = new ContentPresenter();
                    return presenter;
                });
                return cv;
            })
        };

        collectionView.RemainingItemsThresholdReached += OnRemainingItemsThresholdReached;
        collectionView.Scrolled += OnScrolled;
        collectionView.SelectionChanged += OnSelectionChanged;

        loaderOverlay = new ContentView
        {
            Opacity = 0.8,
            IsVisible = false
        };
        loaderOverlay.SetDynamicResource(VisualElement.BackgroundColorProperty, ShinyThemeKeys.Color.Surface);

        // input-transparent so pan/scroll gestures over the pinned header reach the list
        stickyHeader = new ContentView
        {
            VerticalOptions = LayoutOptions.Start,
            InputTransparent = true,
            CascadeInputTransparent = true,
            IsVisible = false
        };

        var rootGrid = new Grid();
        rootGrid.Add(collectionView);
        rootGrid.Add(stickyHeader);
        rootGrid.Add(loaderOverlay);

        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Fill;
        Content = rootGrid;
        ApplyTemplates();
        AutomationIds.Link(this, collectionView, ListAutomationIdSuffix);

        // Last line: replays any styled property that was applied before the
        // children existed. See StyleGuard.
        StyleGuard.MarkReady(this, typeof(SchedulerCalendarListView));
    }

    void ApplyTemplates()
    {
        var headerTemplate = DayHeaderTemplate
            ?? DefaultTemplates.CreateCalendarListDayHeaderTemplate();

        collectionView.GroupHeaderTemplate = headerTemplate;
        collectionView.ItemTemplate = EventItemTemplate
            ?? DefaultTemplates.CreateCalendarListEventItemTemplate(AllDayText);

        stickyHeader.Content = (View)headerTemplate.CreateContent();
        UpdateStickyHeader();
    }

    void UpdateStickyHeader(CalendarListDayGroup? group = null)
    {
        group ??= GroupAtScrollIndex(lastFirstVisibleIndex);
        if (stickyHeader.Content is not null)
            stickyHeader.Content.BindingContext = group;
        stickyHeader.IsVisible = StickyDayHeaders && group is not null;
    }

    CalendarListDayGroup? GroupAtScrollIndex(int index)
    {
        if (groups.Count == 0)
            return null;
        if (index <= 0)
            return groups[0];

        // Android reports adapter positions (group headers occupy a slot);
        // other platforms report item-only indexes
        var headerSlot = DeviceInfo.Platform == DevicePlatform.Android ? 1 : 0;
        var pos = 0;
        foreach (var g in groups)
        {
            pos += g.Count + headerSlot;
            if (index < pos)
                return g;
        }
        return groups[^1];
    }

    void UpdateZoomGesture()
    {
        if (pinchGesture != null)
            collectionView.GestureRecognizers.Remove(pinchGesture);

        if (AllowZoom)
        {
            pinchGesture = new PinchGestureRecognizer();
            pinchGesture.PinchUpdated += OnPinchUpdated;
            collectionView.GestureRecognizers.Add(pinchGesture);
        }
        else
        {
            collectionView.Scale = 1;
            currentScale = 1;
        }
    }

    void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        switch (e.Status)
        {
            case GestureStatus.Started:
                startScale = currentScale;
                break;
            case GestureStatus.Running:
                currentScale = Math.Clamp(startScale * e.Scale, 0.5, 3.0);
                collectionView.Scale = currentScale;
                break;
        }
    }

    void OnProviderChanged() => LoadInitial();

    async void LoadInitial()
    {
        if (Provider == null) return;

        loadCts?.Cancel();
        loadCts = new CancellationTokenSource();
        var token = loadCts.Token;

        groups.Clear();
        var halfPage = DaysPerPage / 2;
        rangeStart = SelectedDate.AddDays(-halfPage);
        rangeEnd = SelectedDate.AddDays(halfPage);

        if (MinDate.HasValue && rangeStart < MinDate.Value)
            rangeStart = MinDate.Value;
        if (MaxDate.HasValue && rangeEnd > MaxDate.Value)
            rangeEnd = MaxDate.Value;

        ShowLoader(true);
        initialLoading = true;

        try
        {
            var loadedGroups = await LoadRange(rangeStart, rangeEnd, token);
            if (token.IsCancellationRequested) return;

            foreach (var g in loadedGroups)
                groups.Add(g);

            UpdateStickyHeader(groups.FirstOrDefault(g => g.Date == SelectedDate) ?? groups.FirstOrDefault());
            ScrollToSelectedDate();
        }
        catch (TaskCanceledException) { }
        catch (Exception ex)
        {
            // These loaders are `async void`, so anything escaping here is posted to the sync
            // context and terminates the process - including an exception from the consumer's
            // ISchedulerEventProvider. Surface it for debugging and leave the view usable rather
            // than taking the host app down.
            System.Diagnostics.Debug.WriteLine($"[Shiny.Scheduler] load failed: {ex}");
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                initialLoading = false;
                ShowLoader(false);
            }
        }
    }

    async void OnRemainingItemsThresholdReached(object? sender, EventArgs e)
    {
        if (isLoadingMore || Provider == null) return;
        if (MaxDate.HasValue && rangeEnd >= MaxDate.Value) return;
        if (initialLoading) return;
        isLoadingMore = true;

        // Tied to the current load: a SelectedDate change while this is in flight re-centres the
        // list, and this page belongs to the range that was just thrown away.
        var token = loadCts?.Token ?? CancellationToken.None;

        try
        {
            var newEnd = rangeEnd.AddDays(DaysPerPage);
            if (MaxDate.HasValue && newEnd > MaxDate.Value)
                newEnd = MaxDate.Value;
            var loadedGroups = await LoadRange(rangeEnd, newEnd, token);
            if (token.IsCancellationRequested)
                return;

            rangeEnd = newEnd;

            foreach (var g in loadedGroups)
                groups.Add(g);
        }
        catch (TaskCanceledException) { }
        catch (Exception ex)
        {
            // These loaders are `async void`, so anything escaping here is posted to the sync
            // context and terminates the process - including an exception from the consumer's
            // ISchedulerEventProvider. Surface it for debugging and leave the view usable rather
            // than taking the host app down.
            System.Diagnostics.Debug.WriteLine($"[Shiny.Scheduler] load failed: {ex}");
        }
        finally
        {
            isLoadingMore = false;
        }
    }

    async void OnScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        lastFirstVisibleIndex = e.FirstVisibleItemIndex;
        if (StickyDayHeaders)
            UpdateStickyHeader();

        if (isLoadingMore || Provider == null) return;
        if (e.FirstVisibleItemIndex > 3) return;
        if (MinDate.HasValue && rangeStart <= MinDate.Value) return;

        // Android raises Scrolled (index 0) when LoadInitial clears the list; paging backwards from
        // a range that is still loading would put days ahead of it.
        if (initialLoading) return;

        isLoadingMore = true;

        // Tied to the current load. Unfixed, a page that finished after a SelectedDate jump
        // inserted the old range's days at the top and reset rangeStart to them, so the list kept
        // paging backwards through the old year and the new date was never shown.
        var token = loadCts?.Token ?? CancellationToken.None;

        try
        {
            var newStart = rangeStart.AddDays(-DaysPerPage);
            if (MinDate.HasValue && newStart < MinDate.Value)
                newStart = MinDate.Value;
            var loadedGroups = await LoadRange(newStart, rangeStart, token);
            if (token.IsCancellationRequested)
                return;

            rangeStart = newStart;

            for (var i = loadedGroups.Count - 1; i >= 0; i--)
                groups.Insert(0, loadedGroups[i]);
        }
        catch (TaskCanceledException) { }
        catch (Exception ex)
        {
            // These loaders are `async void`, so anything escaping here is posted to the sync
            // context and terminates the process - including an exception from the consumer's
            // ISchedulerEventProvider. Surface it for debugging and leave the view usable rather
            // than taking the host app down.
            System.Diagnostics.Debug.WriteLine($"[Shiny.Scheduler] load failed: {ex}");
        }
        finally
        {
            isLoadingMore = false;
        }
    }

    void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is SchedulerEvent evt)
        {
            Provider?.OnEventSelected(evt);
            collectionView.SelectedItem = null;
        }
    }

    async Task<List<CalendarListDayGroup>> LoadRange(DateOnly start, DateOnly end, CancellationToken token)
    {
        var startDto = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue));
        var endDto = new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue));

        var events = await Provider!.GetEvents(startDto, endDto);
        if (token.IsCancellationRequested) return [];

        var result = new List<CalendarListDayGroup>();
        var time = ShinyTime.For(this);
        for (var date = start; date < end; date = date.AddDays(1))
        {
            var dayEvents = events
                .Where(e =>
                {
                    var eventStart = DateOnly.FromDateTime(e.Start.LocalDateTime);
                    var eventEnd = e.End.LocalDateTime.TimeOfDay == TimeSpan.Zero
                        ? DateOnly.FromDateTime(e.End.LocalDateTime.AddDays(-1))
                        : DateOnly.FromDateTime(e.End.LocalDateTime);
                    return eventStart <= date && eventEnd >= date;
                })
                .OrderBy(e => !e.IsAllDay)
                .ThenBy(e => e.Start)
                .ToList();

            if (dayEvents.Count > 0)
                result.Add(new CalendarListDayGroup(date, dayEvents, time, OneEventText, EventCountText));
        }

        return result;
    }

    async void ScrollToSelectedDate()
    {
        await Task.Delay(100);
        var targetGroup = groups.FirstOrDefault(g => g.Date == SelectedDate);
        if (targetGroup != null)
            collectionView.ScrollTo(targetGroup, position: ScrollToPosition.Start, animate: false);
    }

    /// <summary>A new <see cref="LoaderTemplate"/>: the old loader goes, and the next load builds the new one.</summary>
    void ResetLoader()
    {
        var showing = loaderOverlay.IsVisible;
        loaderOverlay.Content = null;
        if (showing)
            ShowLoader(true);
    }

    void ShowLoader(bool show)
    {
        if (show && loaderOverlay.Content == null)
        {
            var template = LoaderTemplate ?? DefaultTemplates.CreateLoaderTemplate(LoadingText);
            loaderOverlay.Content = (View)template.CreateContent();
        }
        loaderOverlay.IsVisible = show;
    }
}
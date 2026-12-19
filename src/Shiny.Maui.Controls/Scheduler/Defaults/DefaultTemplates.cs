using System.Globalization;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Scheduler;

public static class DefaultTemplates
{
    public static DataTemplate CreateEventItemTemplate() => new(() =>
    {
        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(4)),
                new ColumnDefinition(GridLength.Star)
            },
            Padding = new Thickness(2),
            ColumnSpacing = 4
        };

        var colorBar = new BoxView { CornerRadius = 2 };
        colorBar.SetDynamicResource(BoxView.ColorProperty, ShinyThemeKeys.Color.Primary);
        colorBar.SetBinding(BoxView.ColorProperty, static (SchedulerEvent e) => e.Color);

        var titleLabel = new Label
        {
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1
        }.WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
        titleLabel.SetBinding(Label.TextProperty, static (SchedulerEvent e) => e.Title);

        grid.Add(colorBar, 0);
        grid.Add(titleLabel, 1);

        return grid;
    });

    public static DataTemplate CreateOverflowTemplate() => CreateOverflowTemplate("+{0} more");

    /// <summary>The overflow label, with <paramref name="moreText"/> as its format ("+{0} more").</summary>
    public static DataTemplate CreateOverflowTemplate(string moreText) => new(() =>
    {
        var label = new Label
        {
            FontSize = 10,
            Padding = new Thickness(6, 0)
        };
        label.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        label.SetBinding(Label.TextProperty, static (CalendarOverflowContext c) => c.EventCount, stringFormat: moreText);
        return label;
    });

    public static DataTemplate CreateLoaderTemplate() => CreateLoaderTemplate("Loading…");

    /// <summary>The loader, captioned <paramref name="loadingText"/>.</summary>
    public static DataTemplate CreateLoaderTemplate(string loadingText) => new(() =>
    {
        var spinner = new ActivityIndicator { IsRunning = true };
        spinner.SetDynamicResource(ActivityIndicator.ColorProperty, ShinyThemeKeys.Color.Primary);

        var caption = new Label
        {
            Text = loadingText,
            HorizontalTextAlignment = TextAlignment.Center
        }.WithFontSize(ShinyThemeKeys.Type.BodySmallSize);
        caption.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);

        return new VerticalStackLayout
        {
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Spacing = 8,
            Children = { spinner, caption }
        };
    });

    public static DataTemplate CreateCalendarListDayHeaderTemplate() => new(() =>
    {
        var accentBar = new BoxView { WidthRequest = 4 };
        accentBar.SetDynamicResource(BoxView.ColorProperty, ShinyThemeKeys.Color.Primary);
        accentBar.SetBinding(VisualElement.IsVisibleProperty, static (CalendarListDayGroup g) => g.IsToday);

        var dot = new BoxView
        {
            WidthRequest = 8,
            HeightRequest = 8,
            CornerRadius = 4,
            VerticalOptions = LayoutOptions.Center
        };
        dot.SetDynamicResource(BoxView.ColorProperty, ShinyThemeKeys.Color.Primary);
        dot.SetBinding(VisualElement.IsVisibleProperty, static (CalendarListDayGroup g) => g.IsToday);

        var dateLabel = new Label
        {
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center
        }.WithFontSize(ShinyThemeKeys.Type.BodyMediumSize);
        dateLabel.SetBinding(Label.TextProperty, static (CalendarListDayGroup g) => g.DateDisplay);

        var countLabel = new Label
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.End
        }.WithFontSize(ShinyThemeKeys.Type.BodySmallSize);
        countLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        countLabel.SetBinding(Label.TextProperty, static (CalendarListDayGroup g) => g.EventCountDisplay);

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            Padding = new Thickness(0, 0, 12, 0),
            ColumnSpacing = 8,
            MinimumHeightRequest = 36
        };
        grid.SetDynamicResource(VisualElement.BackgroundColorProperty, ShinyThemeKeys.Color.SurfaceContainerHigh);

        grid.Add(accentBar, 0);
        grid.Add(dot, 1);
        grid.Add(dateLabel, 2);
        grid.Add(countLabel, 3);

        return grid;
    });

    public static DataTemplate CreateCalendarListEventItemTemplate() => CreateCalendarListEventItemTemplate("All day");

    /// <summary>The list's event row, saying <paramref name="allDayText"/> for an all-day event.</summary>
    public static DataTemplate CreateCalendarListEventItemTemplate(string allDayText) => new(() =>
    {
        var colorBar = new BoxView
        {
            WidthRequest = 4,
            CornerRadius = 2
        };
        colorBar.SetDynamicResource(BoxView.ColorProperty, ShinyThemeKeys.Color.Primary);
        colorBar.SetBinding(BoxView.ColorProperty, static (SchedulerEvent e) => e.Color);

        var titleLabel = new Label
        {
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1
        }.WithFontSize(ShinyThemeKeys.Type.BodyMediumSize);
        titleLabel.SetBinding(Label.TextProperty, static (SchedulerEvent e) => e.Title);

        var descLabel = new Label
        {
            LineBreakMode = LineBreakMode.TailTruncation,
            MaxLines = 1
        }.WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
        descLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        descLabel.SetBinding(Label.TextProperty, static (SchedulerEvent e) => e.Description);

        var startLabel = new Label().WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
        startLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        startLabel.SetBinding(Label.TextProperty, static (SchedulerEvent e) => e.Start, stringFormat: "{0:t}");

        var endLabel = new Label().WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
        endLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        endLabel.SetBinding(Label.TextProperty, static (SchedulerEvent e) => e.End, stringFormat: "{0:t}");

        var allDayLabel = new Label
        {
            Text = allDayText
        }.WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
        allDayLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        allDayLabel.SetBinding(VisualElement.IsVisibleProperty, static (SchedulerEvent e) => e.IsAllDay);

        var dash = new Label { Text = " – "}.WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
        dash.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);

        var timeRange = new HorizontalStackLayout
        {
            Spacing = 0,
            Children = { startLabel, dash, endLabel }
        };
        timeRange.SetBinding(VisualElement.IsVisibleProperty, static (SchedulerEvent e) => e.IsAllDay,
            converter: new InverseBoolConverter());

        var timeStack = new VerticalStackLayout
        {
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Children = { timeRange, allDayLabel }
        };

        var textStack = new VerticalStackLayout
        {
            Spacing = 2,
            Children = { titleLabel, descLabel }
        };

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(4)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            Padding = new Thickness(12, 8),
            ColumnSpacing = 8
        };

        grid.Add(colorBar, 0);
        grid.Add(textStack, 1);
        grid.Add(timeStack, 2);

        var border = new Border
        {
            Content = grid,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerSmallRadius),
            Margin = new Thickness(12, 2)
        }.WithStrokeThickness(ShinyThemeKeys.Border.Thin);
        border.SetDynamicResource(Border.StrokeProperty, ShinyThemeKeys.Brush.OutlineVariant);
        border.SetDynamicResource(VisualElement.BackgroundColorProperty, ShinyThemeKeys.Color.Surface);

        return border;
    });

    public static DataTemplate CreateAppleCalendarDayPickerTemplate() => new(() =>
    {
        var dayName = new Label
        {
            FontSize = 10,
            HorizontalTextAlignment = TextAlignment.Center
        };
        dayName.SetBinding(Label.TextProperty, static (DatePickerItemContext c) => c.DayName);

        var dayNumber = new Label
        {
            FontSize = 17,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center
        };
        dayNumber.SetBinding(Label.TextProperty, static (DatePickerItemContext c) => c.DayNumber);

        // The day has events (the agenda's ShowDatePickerEventDots). Always there, hidden when not
        // wanted, so the pill doesn't change height from day to day.
        var eventDot = new BoxView
        {
            WidthRequest = 4,
            HeightRequest = 4,
            CornerRadius = 2,
            HorizontalOptions = LayoutOptions.Center,
            Opacity = 0
        };

        var stack = new VerticalStackLayout
        {
            Spacing = 2,
            HorizontalOptions = LayoutOptions.Center,
            Children = { dayName, dayNumber, eventDot }
        };

        var circle = new Border
        {
            Content = stack,
            Padding = new Thickness(4, 6),
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerExtraLargeRadius),
            WidthRequest = 48,
            HeightRequest = 56,
            BackgroundColor = Colors.Transparent
        };

        // Use property-changed handler to update colors based on context
        circle.BindingContextChanged += (s, _) =>
        {
            if (s is not Border b || b.BindingContext is not DatePickerItemContext ctx) return;

            var selected = ctx.IsSelected;
            var today = ctx.IsToday;

            // Themed via dynamic resources rather than literal colours so the picker follows the
            // active theme pack. The unselected pill has no token (it is deliberately transparent),
            // so that branch clears the dynamic resource before assigning.
            if (selected)
            {
                b.SetDynamicResource(VisualElement.BackgroundColorProperty, ShinyThemeKeys.Color.Primary);
            }
            else
            {
                b.RemoveDynamicResource(VisualElement.BackgroundColorProperty);
                b.BackgroundColor = Colors.Transparent;
            }

            dayName.SetDynamicResource(Label.TextColorProperty,
                today && !selected ? ShinyThemeKeys.Color.Primary
                : selected ? ShinyThemeKeys.Color.OnPrimary
                : ShinyThemeKeys.Color.OnSurfaceVariant);

            dayNumber.SetDynamicResource(Label.TextColorProperty,
                today && !selected ? ShinyThemeKeys.Color.Primary
                : selected ? ShinyThemeKeys.Color.OnPrimary
                : ShinyThemeKeys.Color.OnSurface);

            eventDot.Opacity = ctx.HasEvents ? 1 : 0;
            eventDot.SetDynamicResource(BoxView.ColorProperty,
                selected ? ShinyThemeKeys.Color.OnPrimary : ShinyThemeKeys.Color.OnSurfaceVariant);
        };

        return circle;
    });

    sealed class InverseBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool b ? !b : value!;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => value is bool b ? !b : value!;
    }
}
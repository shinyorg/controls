using Shiny.Maui.Controls.Infrastructure;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Scheduler.Internal;

/// <summary>
/// The band of all-day events over the hours. One day is a single row that scrolls sideways; several
/// days are a column per day under that day's heading, an event running over several days showing in
/// each one it covers.
/// </summary>
class AllDayEventsSection : ContentView
{
    const double RowHeight = 32;

    readonly HorizontalStackLayout stack;
    readonly ScrollView scroll;
    readonly Grid columns;
    readonly List<(View View, SchedulerEvent Event)> eventViews = [];

    /// <summary>For tests: each day's column of chips when several days show (empty for one day).</summary>
    internal IReadOnlyList<VerticalStackLayout> DayColumns => columns.Children.OfType<VerticalStackLayout>().ToList();

    /// <summary>For tests: the single row of chips when one day shows.</summary>
    internal HorizontalStackLayout Row => stack;

    public AllDayEventsSection()
    {
        stack = new HorizontalStackLayout { Spacing = 4, Padding = new Thickness(60, 4, 4, 4) };
        scroll = new ScrollView
        {
            Orientation = ScrollOrientation.Horizontal,
            Content = stack,
            HeightRequest = RowHeight
        };
        columns = new Grid { ColumnSpacing = 0, Padding = new Thickness(0, 4), IsVisible = false };
        Content = new Grid { Children = { scroll, columns } };
        IsVisible = false;

        // Named by the agenda view; the chips follow this section's id.
        AutomationIds.Track(this, () => SchedulerAutomationIds.NameEvents(this, eventViews));
    }

    /// <param name="firstDay">The first day shown.</param>
    /// <param name="days">How many days are shown side by side.</param>
    /// <param name="timeColumnsWidth">The width of the hours' column(s) the day columns sit past.</param>
    /// <param name="inset">The timeline's padding, whose left and right the columns keep to stay over their days.</param>
    public void SetEvents(
        IReadOnlyList<SchedulerEvent> events,
        DataTemplate? template,
        Action<SchedulerEvent>? onTapped,
        DateOnly firstDay,
        int days,
        double timeColumnsWidth,
        Thickness inset,
        Color? defaultColor = null)
    {
        stack.Children.Clear();
        columns.Children.Clear();
        columns.ColumnDefinitions.Clear();
        eventViews.Clear();
        IsVisible = events.Count > 0;

        var multi = days > 1;
        scroll.IsVisible = !multi;
        columns.IsVisible = multi;

        if (multi)
        {
            columns.Padding = new Thickness(inset.Left, 4, inset.Right, 4);
            columns.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(timeColumnsWidth)));
            for (var i = 0; i < days; i++)
            {
                columns.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                var date = firstDay.AddDays(i);
                var day = new VerticalStackLayout { Spacing = 2, Padding = new Thickness(1, 0) };
                foreach (var evt in events.Where(e => AgendaGeometry.OccursOn(e.Start, e.End, date)))
                {
                    var view = CreateView(evt, template, onTapped, defaultColor);
                    day.Children.Add(view);
                    // Named once, on the first day it shows, so its id stays unique.
                    if (!eventViews.Any(v => ReferenceEquals(v.Event, evt)))
                        eventViews.Add((view, evt));
                }
                columns.Add(day, 1 + i);
            }
        }
        else
        {
            stack.Padding = new Thickness(inset.Left + timeColumnsWidth + 4, 4, inset.Right + 4, 4);
            foreach (var evt in events)
            {
                var view = CreateView(evt, template, onTapped, defaultColor);
                stack.Children.Add(view);
                eventViews.Add((view, evt));
            }
        }
        SchedulerAutomationIds.NameEvents(this, eventViews);
    }

    static View CreateView(SchedulerEvent evt, DataTemplate? template, Action<SchedulerEvent>? onTapped, Color? defaultColor)
    {
        View view;
        if (template != null)
        {
            view = (View)template.CreateContent();
            view.BindingContext = evt;
        }
        else
        {
            var chipLabel = new Label
            {
                Text = evt.Title,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1
            }.WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);
            var chip = new Border
            {
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle().WithCornerRadius(ShinyThemeKeys.Shape.CornerExtraSmallRadius),
                Stroke = Colors.Transparent,
                Padding = new Thickness(8, 2),
                Content = chipLabel
            };

            // The event's own colour wins, then the agenda's default; otherwise the chip follows the theme accent.
            if ((evt.Color ?? defaultColor) is { } chipColor)
            {
                chip.BackgroundColor = chipColor;
                chipLabel.TextColor = Colors.White;
            }
            else
            {
                chip.SetDynamicResource(VisualElement.BackgroundColorProperty, ShinyThemeKeys.Color.Primary);
                chipLabel.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnPrimary);
            }

            view = chip;
        }

        if (onTapped != null)
        {
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => onTapped(evt);
            view.GestureRecognizers.Add(tap);
        }
        return view;
    }
}

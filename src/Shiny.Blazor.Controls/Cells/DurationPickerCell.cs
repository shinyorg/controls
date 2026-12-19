using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace Shiny.Blazor.Controls.Cells;

/// <summary>
/// Cell that edits a TimeSpan as hours+minutes via two number inputs.
/// </summary>
public class DurationPickerCell : CellBase
{
    protected override bool AccessoryHandlesClicks => true;

    [Parameter] public TimeSpan Duration { get; set; }
    [Parameter] public EventCallback<TimeSpan> DurationChanged { get; set; }
    [Parameter] public int MinHours { get; set; }
    [Parameter] public int MaxHours { get; set; } = 999;

    /// <summary>The hour box's accessible name.</summary>
    [Parameter] public string HoursText { get; set; } = "Hours";

    /// <summary>The minute box's accessible name.</summary>
    [Parameter] public string MinutesText { get; set; } = "Minutes";

    /// <summary>The unit after the hour box.</summary>
    [Parameter] public string HourUnitText { get; set; } = "hr";

    /// <summary>The unit after the minute box.</summary>
    [Parameter] public string MinuteUnitText { get; set; } = "min";

    /// <summary>The "hrs"/"min" suffixes. Tokenised so the theme's palette and type scale reach them.</summary>
    const string UnitLabelStyle =
        "color:var(--shiny-color-on-surface-variant, #3B475B);font-size:var(--shiny-type-body-medium-size, 14px);";

    protected override Task OnTapped() => Task.CompletedTask;

    async Task SetHours(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value as string, out var h))
        {
            h = Math.Clamp(h, MinHours, MaxHours);
            Duration = new TimeSpan(h, Duration.Minutes, 0);
            if (DurationChanged.HasDelegate)
                await DurationChanged.InvokeAsync(Duration);
        }
    }

    async Task SetMinutes(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value as string, out var m))
        {
            m = Math.Clamp(m, 0, 59);
            Duration = new TimeSpan((int)Duration.TotalHours, m, 0);
            if (DurationChanged.HasDelegate)
                await DurationChanged.InvokeAsync(Duration);
        }
    }

    protected override void BuildAccessory(RenderTreeBuilder builder, int sequence)
    {
        builder.OpenElement(sequence + 1, "input");
        builder.AddAttribute(sequence + 2, "type", "number");
        builder.AddAttribute(sequence + 3, "class", "shiny-tv-input");
        builder.AddAttribute(sequence + 4, "style", "width:64px;");
        builder.AddAttribute(sequence + 5, "min", MinHours);
        builder.AddAttribute(sequence + 6, "max", MaxHours);
        builder.AddAttribute(sequence + 7, "value", ((int)Duration.TotalHours).ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.AddAttribute(sequence + 8, "oninput", EventCallback.Factory.Create<ChangeEventArgs>(this, SetHours));
        builder.AddAttribute(sequence + 9, "aria-label", HoursText);
        builder.CloseElement();

        builder.OpenElement(sequence + 10, "span");
        builder.AddAttribute(sequence + 11, "style", UnitLabelStyle);
        builder.AddContent(sequence + 12, HourUnitText);
        builder.CloseElement();

        builder.OpenElement(sequence + 13, "input");
        builder.AddAttribute(sequence + 14, "type", "number");
        builder.AddAttribute(sequence + 15, "class", "shiny-tv-input");
        builder.AddAttribute(sequence + 16, "style", "width:64px;");
        builder.AddAttribute(sequence + 17, "min", 0);
        builder.AddAttribute(sequence + 18, "max", 59);
        builder.AddAttribute(sequence + 19, "value", Duration.Minutes.ToString("D2", System.Globalization.CultureInfo.InvariantCulture));
        builder.AddAttribute(sequence + 20, "oninput", EventCallback.Factory.Create<ChangeEventArgs>(this, SetMinutes));
        builder.AddAttribute(sequence + 21, "aria-label", MinutesText);
        builder.CloseElement();

        builder.OpenElement(sequence + 22, "span");
        builder.AddAttribute(sequence + 23, "style", UnitLabelStyle);
        builder.AddContent(sequence + 24, MinuteUnitText);
        builder.CloseElement();
    }
}

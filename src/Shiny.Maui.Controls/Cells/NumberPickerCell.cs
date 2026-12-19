using System.Windows.Input;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls.Cells;

public class NumberPickerCell : CellBase
{
    /// <summary>
    /// Children are built by CellBase's constructor (BuildLayout -> the virtual
    /// CreateAccessoryView override above), so by the time this body runs they exist.
    /// Marking ready here replays any property an implicit Style applied before
    /// construction - see StyleGuard.
    /// </summary>
    public NumberPickerCell()
    {
        AutomationIds.Link(this, valueLabel, ValueAutomationIdSuffix);
        StyleGuard.MarkReady(this, typeof(NumberPickerCell));
    }

    Label valueLabel = default!;

    public static readonly BindableProperty NumberProperty = BindableProperty.Create(
        nameof(Number), typeof(int?), typeof(NumberPickerCell), null,
        BindingMode.TwoWay,
        propertyChanged: (b, o, n) => StyleGuard.WhenReady(b, typeof(NumberPickerCell), () =>
            {
                ((NumberPickerCell)b).UpdateDisplayText();
            }));

    public static readonly BindableProperty MinProperty = BindableProperty.Create(
        nameof(Min), typeof(int), typeof(NumberPickerCell), 0);

    public static readonly BindableProperty MaxProperty = BindableProperty.Create(
        nameof(Max), typeof(int), typeof(NumberPickerCell), 9999);

    public static readonly BindableProperty UnitProperty = BindableProperty.Create(
        nameof(Unit), typeof(string), typeof(NumberPickerCell), string.Empty,
        propertyChanged: (b, o, n) => StyleGuard.WhenReady(b, typeof(NumberPickerCell), () =>
            {
                ((NumberPickerCell)b).UpdateDisplayText();
            }));

    public static readonly BindableProperty PickerTitleProperty = BindableProperty.Create(
        nameof(PickerTitle), typeof(string), typeof(NumberPickerCell), "Enter a number");

    public static readonly BindableProperty PromptTextProperty = BindableProperty.Create(
        nameof(PromptText), typeof(string), typeof(NumberPickerCell), "Enter a number between {0} and {1}");

    public static readonly BindableProperty AcceptTextProperty = BindableProperty.Create(
        nameof(AcceptText), typeof(string), typeof(NumberPickerCell), "OK");

    public static readonly BindableProperty CancelTextProperty = BindableProperty.Create(
        nameof(CancelText), typeof(string), typeof(NumberPickerCell), "Cancel");

    /// <summary>The message in the number prompt; <c>{0}</c> is <see cref="Min"/>, <c>{1}</c> is <see cref="Max"/>.</summary>
    public string PromptText
    {
        get => (string)GetValue(PromptTextProperty);
        set => SetValue(PromptTextProperty, value);
    }

    /// <summary>The number prompt's accept button.</summary>
    public string AcceptText
    {
        get => (string)GetValue(AcceptTextProperty);
        set => SetValue(AcceptTextProperty, value);
    }

    /// <summary>The number prompt's cancel button.</summary>
    public string CancelText
    {
        get => (string)GetValue(CancelTextProperty);
        set => SetValue(CancelTextProperty, value);
    }

    public static readonly BindableProperty SelectedCommandProperty = BindableProperty.Create(
        nameof(SelectedCommand), typeof(ICommand), typeof(NumberPickerCell), null);

    public static readonly BindableProperty ValueTextColorProperty = BindableProperty.Create(
        nameof(ValueTextColor), typeof(Color), typeof(NumberPickerCell), null,
        propertyChanged: (b, o, n) => StyleGuard.WhenReady(b, typeof(NumberPickerCell), () =>
            {
                ((NumberPickerCell)b).UpdateValueColor();
            }));

    public int? Number
    {
        get => (int?)GetValue(NumberProperty);
        set => SetValue(NumberProperty, value);
    }

    public int Min
    {
        get => (int)GetValue(MinProperty);
        set => SetValue(MinProperty, value);
    }

    public int Max
    {
        get => (int)GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public string PickerTitle
    {
        get => (string)GetValue(PickerTitleProperty);
        set => SetValue(PickerTitleProperty, value);
    }

    public ICommand? SelectedCommand
    {
        get => (ICommand?)GetValue(SelectedCommandProperty);
        set => SetValue(SelectedCommandProperty, value);
    }

    public Color? ValueTextColor
    {
        get => (Color?)GetValue(ValueTextColorProperty);
        set => SetValue(ValueTextColorProperty, value);
    }

    protected override View? CreateAccessoryView()
    {
        valueLabel = new Label
        {
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.End
        };
        UpdateDisplayText();
        return valueLabel;
    }

    void UpdateDisplayText()
    {
        if (valueLabel == null) return;

        if (Number.HasValue)
            valueLabel.Text = string.IsNullOrEmpty(Unit) ? Number.Value.ToString() : $"{Number.Value} {Unit}";
        else
            valueLabel.Text = string.Empty;
    }

    protected override void ApplyValueTextStyles() => UpdateValueColor();

    void UpdateValueColor()
    {
        var color = ValueTextColor ?? ParentTableView?.CellValueTextColor;
        if (color != null)
            valueLabel.TextColor = color;
        else
            valueLabel.ClearValue(Label.TextColorProperty);
    }

    protected override bool ShouldKeepSelection() => true;

    protected override async void OnTapped()
    {
        var page = GetParentPage();
        if (page == null) return;

        var result = await page.DisplayPromptAsync(
            PickerTitle,
            string.Format(System.Globalization.CultureInfo.CurrentCulture, PromptText, Min, Max),
            accept: AcceptText,
            cancel: CancelText,
            keyboard: Keyboard.Numeric,
            initialValue: Number?.ToString() ?? string.Empty);

        ClearSelectionHighlight();

        if (result != null && int.TryParse(result, out var value))
        {
            value = Math.Clamp(value, Min, Max);
            Number = value;

            if (SelectedCommand?.CanExecute(Number) == true)
                SelectedCommand.Execute(Number);
        }
    }
}
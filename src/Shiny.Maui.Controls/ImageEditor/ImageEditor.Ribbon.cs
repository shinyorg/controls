using Shiny.Maui.Controls.Infrastructure;
using Shiny.Maui.Controls.Ribbons;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.ImageEditor;

/// <summary>
/// The ribbon presentation of the editor's toolbar.
/// </summary>
/// <remarks>
/// <para>
/// The tools were already grouped the way a ribbon wants them - a tool picker, a per-tool options
/// row that appears and disappears, and a row of history and view commands - so this is mostly a
/// change of container. What it buys is the part the hand-rolled bar never had: the options row is a
/// <b>contextual tab</b> now, captioned with the tool it belongs to, rather than an unlabelled strip
/// that silently changes shape under the buttons that caused it.
/// </para>
/// <para>
/// The bar is rebuilt wholesale on every change, as the previous toolbar was. That loses the ribbon's
/// selected tab, so the key is captured first and restored afterwards - otherwise picking a colour
/// would throw you back to Home on every click.
/// </para>
/// </remarks>
public partial class ImageEditor
{
    const string HomeTabKey = "home";
    const string ViewTabKey = "view";
    const string ToolTabKey = "tool";

    /// <summary>
    /// Below this width the ribbon runs in <see cref="RibbonDisplayMode.Simplified"/> - one dense row,
    /// every item small, group titles dropped.
    /// </summary>
    /// <remarks>
    /// An expanded ribbon is about a quarter of a phone screen, and this control's whole job is to
    /// show the picture underneath it. 600 is the usual phone/tablet break, and it is measured against
    /// the editor rather than the window so the same rule holds for an editor in a side panel.
    /// </remarks>
    const double SimplifiedBreakpoint = 600;

    /// <summary>
    /// Every item is <see cref="RibbonItemSize.Small"/>, deliberately, rather than the ribbon's Large
    /// default.
    /// </summary>
    /// <remarks>
    /// Two reasons. Expanded, a dozen large buttons is not a palette - Small stacks them three to a
    /// column and the whole tool set reads at a glance. Simplified, the ribbon keeps a label only on
    /// items that were declared Small, so a mix of sizes produced a row where some tools were labelled
    /// and some were bare icons with no rule a user could see. All Small is uniform in both modes.
    /// </remarks>

    Ribbon? ribbon;

    /// <summary>
    /// Set once the user has collapsed the bar, so a rebuild does not throw their choice away.
    /// </summary>
    /// <remarks>
    /// The toolbar is rebuilt on every tool change and every property change, and each rebuild makes a
    /// fresh <see cref="Ribbon"/> starting at its default - so without this, collapsing the bar and
    /// then picking a tool simply opened it again. The Expanded/Simplified choice needs no help here:
    /// the ribbon makes it itself from <see cref="Ribbon.SimplifyBelowWidth"/>.
    /// </remarks>
    RibbonDisplayMode? userDisplayMode;

    void OnRibbonPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(Ribbon.DisplayMode) || sender is not Ribbon bar)
            return;

        // Collapsed only ever comes from the user - the width rule never asks for it.
        this.userDisplayMode = bar.DisplayMode == RibbonDisplayMode.Collapsed
            ? RibbonDisplayMode.Collapsed
            : null;
    }

    View BuildRibbonToolbar()
    {
        // Captured before the rebuild replaces the instance.
        var previousKey = this.ribbon?.SelectedTab?.Key;

        var bar = new Ribbon
        {
            AllowCollapse = true,
            AllowGroupCollapse = true,

            // Two rows, not the ribbon's three. A shorter bar matters more here than in a document
            // app - the picture is the point of the control - and the editor's groups divide more
            // evenly over two, so the columns come out square instead of leaving one item stranded in
            // a column of its own.
            SmallItemRows = 2,

            // The ribbon applies this itself on every resize - an expanded bar is about a quarter of a
            // phone screen, and this control's whole job is to show the picture underneath it.
            SimplifyBelowWidth = SimplifiedBreakpoint,
            DisplayMode = this.userDisplayMode ?? RibbonDisplayMode.Expanded
        };

        // Named after the editor, so the ribbon's own parts are too, rather than falling back to the
        // fixed ids a standalone ribbon uses.
        AutomationIds.Set(bar, AutomationIds.For(this, RibbonAutomationIdSuffix));

        // Undo, redo and reset live in the quick access strip rather than a group: they apply to every
        // tool, so they should not move or disappear when the tab does.
        bar.QuickAccessItems.Add(QuickCommand(ImageEditorIcon.Undo, this.Strings.UndoText, UndoAutomationIdSuffix, this.CanUndo, this.Undo));
        bar.QuickAccessItems.Add(QuickCommand(ImageEditorIcon.Redo, this.Strings.RedoText, RedoAutomationIdSuffix, this.CanRedo, this.Redo));
        bar.QuickAccessItems.Add(QuickCommand(ImageEditorIcon.Reset, this.Strings.ResetText, ResetAutomationIdSuffix, this.CanUndo, this.Reset));

        bar.Tabs.Add(this.BuildHomeTab());

        if (this.AllowZoom && this.ShowZoomControls)
            bar.Tabs.Add(this.BuildViewTab());

        if (this.BuildToolTab() is { } toolTab)
            bar.Tabs.Add(toolTab);

        // DisplayMode is TwoWay-bindable but has no event of its own, so the collapse chevron is heard
        // through PropertyChanged.
        bar.PropertyChanged += this.OnRibbonPropertyChanged;
        this.ribbon = bar;

        // A contextual tab that has just appeared is the one the user's last action created, so it is
        // the one to show. Otherwise stay where they were.
        if (toolTabIsNew && bar.SelectTab(ToolTabKey))
            toolTabIsNew = false;
        else if (previousKey is not null)
            bar.SelectTab(previousKey);

        return bar;
    }

    // Set when the tool changes, so the rebuild that follows knows to reveal the contextual tab once
    // rather than yanking the selection back to it on every unrelated redraw.
    bool toolTabIsNew;

    RibbonTab BuildHomeTab()
    {
        var tab = new RibbonTab { Title = this.Strings.HomeTabText, Key = HomeTabKey };

        var tools = new RibbonGroup { Title = this.Strings.ToolsGroupText, Priority = 100 };

        if (this.AllowZoom)
            tools.Items.Add(this.ToolToggle(ImageEditorIcon.Move, this.Strings.MoveText, ImageEditorToolMode.Move));

        if (this.AllowCrop)
            tools.Items.Add(this.ToolToggle(ImageEditorIcon.Crop, this.Strings.CropText, ImageEditorToolMode.Crop));

        if (this.AllowDraw)
            tools.Items.Add(this.ToolToggle(ImageEditorIcon.Draw, this.Strings.DrawText, ImageEditorToolMode.Draw));

        if (this.AllowTextAnnotation)
            tools.Items.Add(this.ToolToggle(ImageEditorIcon.Text, this.Strings.TextToolText, ImageEditorToolMode.Text));

        if (tools.Items.Count > 0)
            tab.Groups.Add(tools);

        var shapes = new RibbonGroup { Title = this.Strings.ShapesGroupText, Priority = 60 };

        if (this.AllowLine)
            shapes.Items.Add(this.ToolToggle(ImageEditorIcon.Line, this.Strings.LineText, ImageEditorToolMode.Line));

        if (this.AllowArrow)
            shapes.Items.Add(this.ToolToggle(ImageEditorIcon.Arrow, this.Strings.ArrowText, ImageEditorToolMode.Arrow));

        if (this.AllowRectangle)
            shapes.Items.Add(this.ToolToggle(ImageEditorIcon.Rectangle, this.Strings.RectangleText, ImageEditorToolMode.Rectangle));

        if (this.AllowEllipse)
            shapes.Items.Add(this.ToolToggle(ImageEditorIcon.Ellipse, this.Strings.EllipseText, ImageEditorToolMode.Ellipse));

        if (this.AllowCircle)
            shapes.Items.Add(this.ToolToggle(ImageEditorIcon.Circle, this.Strings.CircleText, ImageEditorToolMode.Circle));

        if (shapes.Items.Count > 0)
            tab.Groups.Add(shapes);

        // Rotate and Save share a group rather than taking one each. A ribbon group costs a divider
        // and a title whatever is in it, so two one-item groups spent more width on chrome than on
        // commands and left the bar looking sparse and arbitrary. CanCollapse is off because Save is
        // in here: it is the one command that must never fold into an overflow button.
        var image = new RibbonGroup { Title = this.Strings.ImageGroupText, Priority = 200, CanCollapse = false };

        if (this.AllowRotate)
            image.Items.Add(this.Command(ImageEditorIcon.Rotate, this.Strings.RotateText, RotateAutomationIdSuffix, true, () => this.Rotate(90)));

        if (this.SaveCommand is not null)
        {
            // Check, not a save glyph: the icon set is the editor's own and has no disk. It reads as
            // "commit what you have done", which is what saving is here.
            image.Items.Add(this.Command(ImageEditorIcon.Check, this.SaveText, SaveAutomationIdSuffix, true, this.ExecuteSave));
        }

        if (image.Items.Count > 0)
            tab.Groups.Add(image);

        return tab;
    }

    RibbonTab BuildViewTab()
    {
        var tab = new RibbonTab { Title = this.Strings.ViewTabText, Key = ViewTabKey };
        var zoom = new RibbonGroup { Title = this.Strings.ZoomGroupText };

        zoom.Items.Add(this.Command(ImageEditorIcon.ZoomOut, this.Strings.ZoomOutText, ZoomOutAutomationIdSuffix, true, this.ZoomOut));
        zoom.Items.Add(this.Command(ImageEditorIcon.ZoomIn, this.Strings.ZoomInText, ZoomInAutomationIdSuffix, true, this.ZoomIn));
        zoom.Items.Add(this.Command(ImageEditorIcon.ZoomFit, this.Strings.FitText, ZoomFitAutomationIdSuffix, true, this.ZoomToFit));

        // The readout is a value, not a command, so it is hosted rather than made into a button.
        this.zoomReadout = new Label
        {
            Text = this.FormatZoom(this.zoomScale),
            WidthRequest = 46,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        }.WithFontSize(ShinyThemeKeys.Type.LabelSmallSize);

        AutomationIds.Set(this.zoomReadout, AutomationIds.For(this, ZoomReadoutAutomationIdSuffix));
        this.zoomReadout.SetDynamicResource(Label.TextColorProperty, ShinyThemeKeys.Color.OnSurfaceVariant);
        zoom.Items.Add(new RibbonContentItem { Content = this.zoomReadout });

        tab.Groups.Add(zoom);
        return tab;
    }

    /// <summary>
    /// The options for the tool in hand, as a contextual tab. Null when the current tool has none -
    /// Move and Crop carry no options, so no tab appears for them.
    /// </summary>
    RibbonTab? BuildToolTab()
    {
        var mode = this.CurrentToolMode;
        var isInk = mode is ImageEditorToolMode.Draw or ImageEditorToolMode.Line or ImageEditorToolMode.Arrow;
        var isText = mode == ImageEditorToolMode.Text;
        var isShape = ImageEditorDrawable.IsShapeMode(mode);

        if (!isInk && !isText && !isShape)
            return null;

        var tab = new RibbonTab
        {
            Key = ToolTabKey,
            Title = isText ? this.Strings.TextToolText : isShape ? this.Strings.ShapeTabText : this.Strings.DrawText,
            // The band above the strip is what marks a tab contextual, and it is what tells you these
            // options belong to the tool you just picked rather than to the picture.
            ContextTitle = isText ? this.Strings.TextToolsText : isShape ? this.Strings.ShapeToolsText : this.Strings.DrawingToolsText
        };

        var appearance = new RibbonGroup { Title = isShape ? this.Strings.BorderGroupText : this.Strings.ColourText, Priority = 100 };
        appearance.Items.Add(new RibbonContentItem { Content = this.Named(this.CreateDrawColorButton(), StrokeColorAutomationIdSuffix) });

        if ((isInk || isShape) && this.ShowStrokeWidthPicker)
        {
            var i = 0;
            foreach (var width in this.StrokeWidthPresets)
            {
                var button = this.CreateStrokeWidthButton(width);
                AutomationIds.Set(button, AutomationIds.For(this, StrokeWidthAutomationIdSuffix, i++));
                appearance.Items.Add(new RibbonContentItem { Content = button });
            }
        }

        tab.Groups.Add(appearance);

        if (isShape && this.ShowShapeFillPicker)
        {
            var fill = new RibbonGroup { Title = this.Strings.FillText, Priority = 80 };
            fill.Items.Add(new RibbonContentItem { Content = this.Named(this.CreateShapeFillButton(), FillColorAutomationIdSuffix) });
            fill.Items.Add(new RibbonContentItem { Content = this.Named(this.CreateShapeFillToggle(), FillToggleAutomationIdSuffix) });
            tab.Groups.Add(fill);
        }

        if (isText)
        {
            var font = new RibbonGroup { Title = this.Strings.FontText, Priority = 80 };

            if (this.AllowFontSelection && this.AvailableFonts is { Count: > 0 })
                font.Items.Add(new RibbonContentItem { Content = this.Named(this.CreateFontPickerButton(), FontAutomationIdSuffix) });

            if (this.AllowFontSizeSelection && this.AvailableFontSizes is { Count: > 0 })
                font.Items.Add(new RibbonContentItem { Content = this.Named(this.CreateFontSizePickerButton(), FontSizeAutomationIdSuffix) });

            if (font.Items.Count > 0)
                tab.Groups.Add(font);
        }

        return tab;
    }

    // ---------------------------------------------------------------------------------------------
    // Item factories
    // ---------------------------------------------------------------------------------------------

    RibbonToggleButton ToolToggle(ImageEditorIcon icon, string text, ImageEditorToolMode mode, RibbonItemSize size = RibbonItemSize.Small)
    {
        var selected = this.CurrentToolMode == mode;

        var item = new RibbonToggleButton
        {
            Text = text,
            Tooltip = text,
            Size = size,
            IsChecked = selected,
            IconTemplate = IconTemplateFor(icon)
        };

        // Keyed by the tool, not its position: which tools appear depends on the Allow* flags, so an
        // index would shift under a test. ImageEditorTool{mode} shipped before owner-derived ids did.
        item.SetValue(RibbonItem.AutomationIdProperty, AutomationIds.For(this, ToolAutomationIdSuffix) is { } prefix
            ? $"{prefix}_{mode}"
            : $"ImageEditorTool{mode}");

        // Pressing the tool you are already using returns to Move, which is how the previous bar
        // behaved - there is otherwise no way to put a tool down.
        item.Command = new Command(() => this.CurrentToolMode = selected ? ImageEditorToolMode.Move : mode);
        return item;
    }

    RibbonButton Command(ImageEditorIcon icon, string text, string automationSuffix, bool enabled, Action action, RibbonItemSize size = RibbonItemSize.Small)
    {
        var button = new RibbonButton
        {
            Text = text,
            Tooltip = text,
            Size = size,
            IsEnabled = enabled,
            IconTemplate = IconTemplateFor(icon),
            Command = new Command(action)
        };
        button.SetValue(RibbonItem.AutomationIdProperty, AutomationIds.For(this, automationSuffix));
        return button;
    }

    RibbonButton QuickCommand(ImageEditorIcon icon, string tooltip, string automationSuffix, bool enabled, Action action)
    {
        var button = new RibbonButton
        {
            Tooltip = tooltip,
            IsEnabled = enabled,
            IconTemplate = IconTemplateFor(icon),
            Command = new Command(action)
        };

        // ImageEditorQuick{icon} shipped first, so it stays the id while the editor has none of its own.
        button.SetValue(RibbonItem.AutomationIdProperty, AutomationIds.For(this, automationSuffix) ?? $"ImageEditorQuick{icon}");
        return button;
    }

    /// <summary>Names a hosted option view after the editor and hands it back.</summary>
    T Named<T>(T view, string suffix) where T : View
    {
        AutomationIds.Set(view, AutomationIds.For(this, suffix));
        return view;
    }

    /// <summary>
    /// Wraps one of the editor's vector icons as a ribbon icon.
    /// </summary>
    /// <remarks>
    /// These are drawn, not loaded, so they cannot go through <see cref="RibbonItem.Icon"/>, which
    /// takes an <see cref="ImageSource"/>. The template is instantiated per button - it has to be, a
    /// shared view cannot be in two places.
    /// <para>
    /// The ribbon draws on a themed surface rather than the old dark scrim, so the icons take the
    /// theme's on-surface-variant ink. They used to copy it out of <c>Application.Current.Resources</c>
    /// once, at inflation, so a light/dark flip - or a palette scoped over the editor - left them drawn in
    /// the old ink (dark on a dark ribbon). <see cref="ThemedIconView"/> follows the token instead.
    /// </para>
    /// </remarks>
    static DataTemplate IconTemplateFor(ImageEditorIcon icon)
        => new(() =>
        {
            var drawable = new ImageEditorIconDrawable { Icon = icon };
            return new ThemedIconView(drawable, c => drawable.Color = c, 20);
        });
}

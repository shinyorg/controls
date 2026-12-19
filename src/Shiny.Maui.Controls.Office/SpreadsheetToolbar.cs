using Shiny.Controls.Office.Icons;
using Shiny.Controls.Office.Spreadsheet.Calc;
using Shiny.Controls.Office.Spreadsheet.Commands;
using Shiny.Maui.Controls.ColorPicker;
using Shiny.Maui.Controls.FontPicker;
using Shiny.Maui.Controls.Ribbons;
using Shiny.Maui.Controls.Themes;

namespace Shiny.Maui.Controls.Office;

/// <summary>
/// The ribbon above a <see cref="SpreadsheetView"/>, laid out the way Excel's is.
/// </summary>
/// <remarks>
/// <para>
/// Excel's tabs, in Excel's order: <b>File</b> (a hook — <see cref="FileMenuRequested"/>; the backstage
/// belongs to the app), <b>Home</b>, <b>Insert</b>, <b>Formulas</b>, <b>Data</b>, <b>Review</b> and
/// <b>View</b>. The groups inside each are Excel's too — Home carries Clipboard, Font, Alignment, Number,
/// Styles, Cells and Editing — because the point of a spreadsheet that looks like Excel is that a hand
/// that knows where Excel keeps a command finds it here without looking.
/// </para>
/// <para>
/// Everything goes through <see cref="SpreadsheetController"/>, so a button is the same undoable command
/// a keyboard shortcut or a context-menu line would raise. A command that needs input — Format Cells, a
/// conditional-format value, the name manager — asks the controller for its dialog, and the
/// <see cref="SpreadsheetView"/> renders it; the bar itself never opens a window.
/// </para>
/// <para>
/// The icons come from the shared Office set, so this bar and the Blazor one draw the same mark for the
/// same command.
/// </para>
/// </remarks>
public class SpreadsheetToolbar : ContentView
{
    readonly Ribbon ribbon;

    RibbonToggleButton bold = null!;
    RibbonToggleButton italic = null!;
    RibbonToggleButton underline = null!;
    RibbonToggleButton strike = null!;
    RibbonToggleButton alignLeft = null!;
    RibbonToggleButton alignCenter = null!;
    RibbonToggleButton alignRight = null!;
    RibbonToggleButton alignTop = null!;
    RibbonToggleButton alignMiddle = null!;
    RibbonToggleButton alignBottom = null!;
    RibbonToggleButton wrap = null!;
    RibbonToggleButton currency = null!;
    RibbonToggleButton percent = null!;
    RibbonButton decimalDecrease = null!;
    RibbonButton decimalIncrease = null!;
    RibbonMenuButton numberFormats = null!;
    RibbonButton watermark = null!;
    RibbonSplitButton sum = null!;
    RibbonSplitButton formulaSum = null!;
    RibbonButton paste = null!;
    RibbonButton cut = null!;
    RibbonButton copy = null!;
    RibbonButton outdent = null!;
    RibbonButton indent = null!;
    RibbonSplitButton borders = null!;
    RibbonSplitButton merge = null!;
    RibbonMenuButton conditional = null!;
    RibbonMenuButton formatAsTable = null!;
    RibbonMenuButton cellStyles = null!;
    RibbonMenuButton insertCells = null!;
    RibbonMenuButton deleteCells = null!;
    RibbonMenuButton formatCells = null!;
    RibbonMenuButton fillMenu = null!;
    RibbonMenuButton clearMenu = null!;
    RibbonMenuButton sortFilterMenu = null!;
    RibbonButton goTo = null!;
    readonly OfficeFindBar findBar = new();
    RibbonButton undo = null!;
    RibbonButton redo = null!;

    // Insert
    RibbonButton insertTable = null!;
    RibbonButton[] chartButtons = null!;
    RibbonButton insertLink = null!;
    RibbonButton insertNote = null!;

    // Formulas
    RibbonButton insertFunction = null!;
    RibbonMenuButton[] libraryMenus = null!;
    RibbonButton nameManager = null!;
    RibbonButton defineName = null!;
    RibbonMenuButton useInFormula = null!;
    RibbonButton calculateNow = null!;
    RibbonToggleButton showFormulas = null!;

    // Data
    RibbonButton sortAscending = null!;
    RibbonButton sortDescending = null!;
    RibbonButton customSort = null!;
    RibbonToggleButton filter = null!;
    RibbonButton clearFilter = null!;
    RibbonButton reapplyFilter = null!;
    RibbonButton dataValidation = null!;
    RibbonButton clearValidation = null!;

    // Review
    RibbonButton newNote = null!;
    RibbonButton deleteNote = null!;
    RibbonButton previousNote = null!;
    RibbonButton nextNote = null!;
    RibbonToggleButton showAllNotes = null!;

    // View
    RibbonToggleButton gridlines = null!;
    RibbonToggleButton headings = null!;
    RibbonToggleButton formulaBar = null!;
    RibbonToggleButton viewFormulas = null!;
    RibbonButton zoomDialog = null!;
    RibbonButton zoom100 = null!;
    RibbonButton zoomSelection = null!;
    RibbonMenuButton freeze = null!;

    RibbonMenuEntry filterEntry = null!;
    RibbonMenuEntry convertToRange = null!;

    OfficeToolbarButton fill = null!;
    ColorPickerButton textColor = null!;

    /// <summary>Items that change nothing, so a read-only workbook still has them.</summary>
    readonly HashSet<RibbonItem> readOnlySafe = [];

    /// <summary>Every command item, for the enabled pass.</summary>
    readonly List<RibbonItem> items = [];

    FontPickerButton? fontPicker;
    FontSizePickerButton? sizePicker;
    SpreadsheetController? controller;
    bool suppressPickerEvents;
    string namesShown = "\u0000";

    public SpreadsheetToolbar()
        : this(null)
    {
    }

    /// <summary>Starts in <paramref name="strings"/>' words, so the view's bar is built once rather than twice.</summary>
    internal SpreadsheetToolbar(SpreadsheetStrings? strings)
    {
        if (strings is not null)
            this.Strings = strings;

        this.findBar.Strings = this.Strings;
        this.CreateItems();

        this.ribbon = new Ribbon
        {
            // Two rows rather than three: this is a bar above a grid, and the groups divide evenly.
            SmallItemRows = 2,
            SmallItemRowHeight = 32,
            AllowGroupCollapse = true,

            // Below this the bar runs dense instead of folding its groups away.
            SimplifyBelowWidth = 600,

            // Excel's File tab. The backstage is the app's; the bar only says it was asked for.
            ApplicationButtonText = S.File,
            ApplicationButtonCommand = new Command(() => this.FileMenuRequested?.Invoke(this, EventArgs.Empty))
        };

        // Explicitly, because a BindableProperty's propertyChanged does not fire for its default.
        this.ApplyAccent();

        this.Content = this.ribbon;
        this.BuildBar();

        // An unset Theme tracks the app's appearance, so a flip has to redraw.
        this.FollowAppTheme(static v => v.Refresh());
    }

    BorderPreset lastBorder = BorderPreset.Bottom;

    /// <summary>
    /// Builds every command item in <see cref="Strings"/>' words. Run again when the strings change: the
    /// items carry their text, so a new language is a new set of items (with the same AutomationIds).
    /// </summary>
    void CreateItems()
    {
        this.items.Clear();
        this.readOnlySafe.Clear();
        this.ids.Clear();
        this.namesShown = "\u0000";

        this.bold = this.Toggle(OfficeIcon.Bold, $"{S.Bold} (Ctrl+B)", c => c.ToggleBold());
        this.italic = this.Toggle(OfficeIcon.Italic, $"{S.Italic} (Ctrl+I)", c => c.ToggleItalic());
        this.underline = this.Toggle(OfficeIcon.Underline, $"{S.Underline} (Ctrl+U)", c => c.ToggleUnderline());
        this.strike = this.Toggle(OfficeIcon.Strikethrough, $"{S.Strikethrough} (Ctrl+5)", c => c.ToggleStrikethrough());

        this.alignLeft = this.Toggle(OfficeIcon.AlignLeft, S.AlignLeft, c => c.SetAlignment(CellHorizontalAlignment.Left));
        this.alignCenter = this.Toggle(OfficeIcon.AlignCenter, S.Center, c => c.SetAlignment(CellHorizontalAlignment.Center));
        this.alignRight = this.Toggle(OfficeIcon.AlignRight, S.AlignRight, c => c.SetAlignment(CellHorizontalAlignment.Right));

        this.alignTop = this.Toggle(OfficeIcon.AlignTop, S.TopAlign, c => c.SetVerticalAlignment(CellVerticalAlignment.Top));
        this.alignMiddle = this.Toggle(OfficeIcon.AlignMiddle, S.MiddleAlign, c => c.SetVerticalAlignment(CellVerticalAlignment.Center));
        this.alignBottom = this.Toggle(OfficeIcon.AlignBottom, S.BottomAlign, c => c.SetVerticalAlignment(CellVerticalAlignment.Bottom));

        this.wrap = this.Toggle(OfficeIcon.WrapText, S.WrapText, c => c.ToggleWrapText());
        this.outdent = this.Command(OfficeIcon.Outdent, S.DecreaseIndent, c => c.AdjustIndent(-1));
        this.indent = this.Command(OfficeIcon.Indent, S.IncreaseIndent, c => c.AdjustIndent(1));

        // Merge & Center: the face merges and centres - or unmerges a merged cell, which is how Excel's
        // own button behaves - and the chevron offers the other three.
        this.merge = this.Split(OfficeIcon.MergeCells, "Merge & Center", S.MergeAndCenter, S.MergeAndCenter, c => c.ToggleMergeAndCenter(), RibbonItemSize.Small);
        this.merge.Menu.Add(this.Entry(S.MergeAndCenter, c => c.MergeCells(MergeMode.MergeAndCenter)));
        this.merge.Menu.Add(this.Entry(S.MergeAcross, c => c.MergeCells(MergeMode.MergeAcross)));
        this.merge.Menu.Add(this.Entry(S.MergeCells, c => c.MergeCells(MergeMode.MergeCells)));
        this.merge.Menu.Add(this.Entry(S.UnmergeCells, c => c.UnmergeCells()));

        this.currency = this.Toggle(OfficeIcon.Currency, S.Currency, c => c.SetNumberFormat(NumberFormatPreset.Currency));
        this.percent = this.Toggle(OfficeIcon.Percent, $"{S.PercentStyle} (Ctrl+Shift+%)", c => c.SetNumberFormat(NumberFormatPreset.Percent));
        this.decimalDecrease = this.Command(OfficeIcon.DecimalDecrease, S.DecreaseDecimal, c => c.AdjustDecimals(-1));
        this.decimalIncrease = this.Command(OfficeIcon.DecimalIncrease, S.IncreaseDecimal, c => c.AdjustDecimals(1));

        // No icon, deliberately: the only mark that fits is the currency one beside it in the group.
        this.numberFormats = new RibbonMenuButton
        {
            Text = S.Formats,
            Tooltip = S.NumberFormat,
            Size = RibbonItemSize.Small,
            AutomationId = "SheetToolbarNumberFormats"
        };

        this.sum = this.AutoSum("SheetToolbarAutoSum");
        this.formulaSum = this.AutoSum("SheetToolbarFormulaAutoSum");

        this.paste = this.Command(OfficeIcon.Paste, $"{S.Paste} (Ctrl+V)", c => c.Paste(), S.Paste);
        this.cut = this.Command(OfficeIcon.Cut, $"{S.Cut} (Ctrl+X)", c => c.Cut());
        this.copy = this.Command(OfficeIcon.Copy, $"{S.Copy} (Ctrl+C)", c => c.Copy());

        // Borders: the face draws the last preset picked, bottom to begin with, as Excel's does.
        this.borders = this.Split(OfficeIcon.BorderBottom, "Borders", S.Borders, S.GalleryName(BorderPresets.NameOf(BorderPreset.Bottom)), c => c.ApplyBorders(this.lastBorder), RibbonItemSize.Small);
        this.BuildBordersMenu();

        this.conditional = this.MenuButton(OfficeIcon.ConditionalFormat, "Conditional Formatting", S.ConditionalFormatting, S.ConditionalFormatting);
        this.BuildConditionalMenu();

        this.formatAsTable = this.MenuButton(OfficeIcon.FormatAsTable, "Format as Table", S.FormatAsTable, S.FormatAsTable);
        foreach (var style in SheetTables.GalleryStyles)
        {
            var captured = style;
            this.formatAsTable.Menu.Add(this.Entry(S.TableStyle(captured), c => this.FormatAsTable(c, captured)));
        }

        this.convertToRange = this.Entry(S.ConvertToRange, c => c.ConvertTableToRange());
        this.formatAsTable.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.formatAsTable.Menu.Add(this.convertToRange);

        this.cellStyles = this.MenuButton(OfficeIcon.CellStyles, "Cell Styles", S.CellStyles, S.CellStyles);
        foreach (var group in CellStylePresets.All.GroupBy(x => x.Group))
        {
            var parent = new RibbonMenuEntry { Text = S.GalleryName(group.Key) };
            foreach (var preset in group)
            {
                var captured = preset;
                parent.Children.Add(this.Entry(S.GalleryName(captured.Name), c => c.ApplyCellStyle(captured)));
            }

            this.cellStyles.Menu.Add(parent);
        }

        this.insertCells = this.MenuButton(OfficeIcon.InsertRow, "Insert", S.Insert, S.InsertCells);
        this.insertCells.Menu.Add(this.Entry(S.InsertSheetRows, c => c.InsertRows(Math.Clamp(c.Selection.Range.RowCount, 1, 1000))));
        this.insertCells.Menu.Add(this.Entry(S.InsertSheetColumns, c => c.InsertColumns(Math.Clamp(c.Selection.Range.ColumnCount, 1, 1000))));
        this.insertCells.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.insertCells.Menu.Add(this.Entry(S.InsertSheet, c => c.AddSheet()));

        this.deleteCells = this.MenuButton(OfficeIcon.DeleteRow, "Delete", S.Delete, S.DeleteCells);
        this.deleteCells.Menu.Add(this.Entry(S.DeleteSheetRows, c => c.DeleteRows(Math.Clamp(c.Selection.Range.RowCount, 1, 1000))));
        this.deleteCells.Menu.Add(this.Entry(S.DeleteSheetColumns, c => c.DeleteColumns(Math.Clamp(c.Selection.Range.ColumnCount, 1, 1000))));
        this.deleteCells.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.deleteCells.Menu.Add(this.Entry(S.DeleteSheet, c =>
        {
            if (c.CanRemoveFromView(c.Sheet))
                c.DeleteSheet(c.Sheet);
        }));

        this.formatCells = this.MenuButton(OfficeIcon.FormatCells, "Format", S.Format, S.Format);
        this.formatCells.Menu.Add(this.Entry(S.RowHeightEllipsis, c => c.ShowDialog(SpreadsheetDialogs.RowHeight(c))));
        this.formatCells.Menu.Add(this.Entry(S.AutoFitColumnWidth, c => c.AutoFitColumns()));
        this.formatCells.Menu.Add(this.Entry(S.ColumnWidthEllipsis, c => c.ShowDialog(SpreadsheetDialogs.ColumnWidth(c))));

        var widths = new RibbonMenuEntry { Text = S.DefaultWidth };
        foreach (var (name, characters) in ColumnWidthPresets.All)
        {
            var width = ColumnWidthPresets.PixelsOf(characters);
            widths.Children.Add(this.Entry(OfficeStrings.Fill(S.ColumnWidthPreset, S.GalleryName(name), Math.Round(width)), c => c.SetColumnWidth(width)));
        }

        this.formatCells.Menu.Add(widths);
        this.formatCells.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.formatCells.Menu.Add(this.Entry(S.HideRows, c => c.SetRowsHidden(true)));
        this.formatCells.Menu.Add(this.Entry(S.HideColumns, c => c.SetColumnsHidden(true)));
        this.formatCells.Menu.Add(this.Entry(S.UnhideRows, c => c.SetRowsHidden(false)));
        this.formatCells.Menu.Add(this.Entry(S.UnhideColumns, c => c.SetColumnsHidden(false)));
        this.formatCells.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.formatCells.Menu.Add(this.Entry(S.FormatCellsEllipsis, c => c.ShowDialog(SpreadsheetDialogs.FormatCells(c))));

        this.fillMenu = this.MenuButton(OfficeIcon.FillDown, "Fill", S.FillLabel, S.FillLabel);
        this.fillMenu.Menu.Add(this.Entry($"{S.FillDown} (Ctrl+D)", c => c.FillDown()));
        this.fillMenu.Menu.Add(this.Entry($"{S.FillRight} (Ctrl+R)", c => c.FillRight()));

        this.clearMenu = this.MenuButton(OfficeIcon.ClearFormat, "Clear", S.Clear, S.Clear);
        this.clearMenu.Menu.Add(this.Entry(S.ClearAll, c => c.ClearAll()));
        this.clearMenu.Menu.Add(this.Entry(S.ClearFormats, c => c.ClearFormatting()));
        this.clearMenu.Menu.Add(this.Entry(S.ClearContents, c => c.ClearSelection()));
        this.clearMenu.Menu.Add(this.Entry(S.ClearNotes, c => c.ClearNotes()));
        this.clearMenu.Menu.Add(this.Entry(S.ClearHyperlinks, c => c.ClearHyperlinks()));

        this.filterEntry = this.Entry($"{S.Filter} (Ctrl+Shift+L)", c => c.ToggleAutoFilter());
        this.sortFilterMenu = this.MenuButton(OfficeIcon.SortAscending, "Sort & Filter", S.SortAndFilter, S.SortAndFilter);
        this.sortFilterMenu.Menu.Add(this.Entry(S.SortAToZ, c => c.SortAscending()));
        this.sortFilterMenu.Menu.Add(this.Entry(S.SortZToA, c => c.SortDescending()));
        this.sortFilterMenu.Menu.Add(this.Entry(S.CustomSortEllipsis, c => c.ShowDialog(SpreadsheetDialogs.CustomSort(c))));
        this.sortFilterMenu.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.sortFilterMenu.Menu.Add(this.filterEntry);
        this.sortFilterMenu.Menu.Add(this.Entry(S.Clear, c => c.ClearFilters()));
        this.sortFilterMenu.Menu.Add(this.Entry(S.Reapply, c => c.ReapplyFilters()));

        this.goTo = this.Command(OfficeIcon.GoTo, $"{S.GoTo} (Ctrl+G)", c => c.ShowDialog(SpreadsheetDialogs.GoTo(c)));
        this.readOnlySafe.Add(this.goTo);

        this.undo = this.Command(OfficeIcon.Undo, $"{S.Undo} (Ctrl+Z)", c => c.Undo());
        this.redo = this.Command(OfficeIcon.Redo, $"{S.Redo} (Ctrl+Y)", c => c.Redo());

        // ---- Insert ----

        this.insertTable = this.Large(OfficeIcon.FormatAsTable, S.Table, S.CreateTableTooltip, c => c.ShowDialog(SpreadsheetDialogs.CreateTable(c, "TableStyleMedium2")));
        this.chartButtons = SheetCharts.Gallery
            .Select(x => this.Command(ChartIcon(x.Kind), OfficeStrings.Fill(S.InsertChartOf, S.ChartName(x.Kind)), c => c.InsertChart(x.Kind), x.Kind.ToString()))
            .ToArray();

        this.insertLink = this.Large(OfficeIcon.Hyperlink, S.Link, $"{S.InsertLink} (Ctrl+K)", c => c.ShowDialog(SpreadsheetDialogs.Hyperlink(c)));
        this.insertNote = this.Large(OfficeIcon.NewNote, S.Note, $"{S.NewNote} (Shift+F2)", c => c.ShowDialog(SpreadsheetDialogs.Note(c)));

        // Not through the Command helper: a watermark is drawn by the view, not stored in the workbook.
        this.watermark = OfficeRibbonItems.Command(
            OfficeIcon.Watermark,
            S.Watermark,
            () => _ = this.PickWatermarkAsync(),
            automationId: "SheetToolbarWatermark");

        // ---- Formulas ----

        this.insertFunction = this.Large(OfficeIcon.Function, S.InsertFunction, $"{S.InsertFunction} (Shift+F3)", c => c.ShowDialog(SpreadsheetDialogs.InsertFunction(c)));

        var menus = new List<RibbonMenuButton>();
        foreach (var category in new[] { FunctionCatalog.Financial, FunctionCatalog.Logical, FunctionCatalog.Text, FunctionCatalog.DateTime, FunctionCatalog.Lookup, FunctionCatalog.Math })
            menus.Add(this.LibraryMenu(S.FunctionCategory(category), category));

        var more = this.MenuButton(OfficeIcon.Function, "More Functions", S.MoreFunctions, S.MoreFunctions);
        foreach (var category in new[] { FunctionCatalog.Statistical, FunctionCatalog.Information })
        {
            var parent = new RibbonMenuEntry { Text = S.FunctionCategory(category) };
            foreach (var info in FunctionCatalog.InCategory(category))
                parent.Children.Add(this.FunctionEntry(info));

            more.Menu.Add(parent);
        }

        menus.Add(more);
        this.libraryMenus = menus.ToArray();

        this.nameManager = this.Large(OfficeIcon.NameManager, S.NameManager, $"{S.NameManager} (Ctrl+F3)", c => c.ShowDialog(SpreadsheetDialogs.NameManager(c)));
        this.defineName = this.Command(OfficeIcon.DefineName, S.DefineName, c => c.ShowDialog(SpreadsheetDialogs.DefineName(c, null)), S.DefineName);
        this.useInFormula = this.MenuButton(OfficeIcon.Function, "Use in Formula", S.UseInFormula, S.UseInFormulaTooltip);
        this.calculateNow = this.Large(OfficeIcon.Calculate, S.CalculateNow, $"{S.CalculateNow} (F9)", c => c.CalculateNow());
        this.showFormulas = this.Toggle(OfficeIcon.ShowFormulas, $"{S.ShowFormulas} (Ctrl+`)", c => c.ToggleShowFormulas());
        this.readOnlySafe.Add(this.showFormulas);
        this.readOnlySafe.Add(this.calculateNow);

        // ---- Data ----

        this.sortAscending = this.Command(OfficeIcon.SortAscending, S.SortAToZ, c => c.SortAscending(), S.AToZ);
        this.sortDescending = this.Command(OfficeIcon.SortDescending, S.SortZToA, c => c.SortDescending(), S.ZToA);
        this.customSort = this.Large(OfficeIcon.CustomSort, S.Sort, S.CustomSort, c => c.ShowDialog(SpreadsheetDialogs.CustomSort(c)));
        this.filter = this.LargeToggle(OfficeIcon.Filter, S.Filter, $"{S.Filter} (Ctrl+Shift+L)", c => c.ToggleAutoFilter());
        this.clearFilter = this.Command(OfficeIcon.FilterClear, S.ClearFilters, c => c.ClearFilters(), S.Clear);
        this.reapplyFilter = this.Command(OfficeIcon.Filter, S.ReapplyFilters, c => c.ReapplyFilters(), S.Reapply);
        this.dataValidation = this.Large(OfficeIcon.DataValidation, S.DataValidation, S.DataValidation, c => c.ShowDialog(SpreadsheetDialogs.DataValidation(c)));
        this.clearValidation = this.Command(OfficeIcon.Delete, S.ClearValidation, c => c.SetValidation(null), S.ClearValidation);

        // ---- Review ----

        this.newNote = this.Large(OfficeIcon.NewNote, S.NewNote, $"{S.NewNote} (Shift+F2)", c => c.ShowDialog(SpreadsheetDialogs.Note(c)));
        this.deleteNote = this.Command(OfficeIcon.DeleteNote, S.DeleteNote, c => c.DeleteNote(), S.Delete);
        this.previousNote = this.Command(OfficeIcon.Previous, S.PreviousNote, c => c.NextNote(backwards: true), S.Previous);
        this.nextNote = this.Command(OfficeIcon.Next, S.NextNote, c => c.NextNote(), S.Next);
        this.showAllNotes = this.Toggle(OfficeIcon.ShowNotes, S.ShowAllNotes, c =>
        {
            c.ShowAllNotes = !c.ShowAllNotes;
            this.Changed?.Invoke(this, EventArgs.Empty);
        });

        foreach (var item in new RibbonItem[] { this.previousNote, this.nextNote, this.showAllNotes })
            this.readOnlySafe.Add(item);

        // ---- View ----

        this.gridlines = this.Toggle(OfficeIcon.Gridlines, S.Gridlines, c => c.ShowGridlines = !c.ShowGridlines);
        this.headings = this.Toggle(OfficeIcon.Headings, S.Headings, c => c.ShowHeadings = !c.ShowHeadings);
        this.formulaBar = OfficeRibbonItems.Toggle(OfficeIcon.FormulaBar, S.FormulaBar, () =>
        {
            this.IsFormulaBarVisible = !this.IsFormulaBarVisible;
            this.FormulaBarToggled?.Invoke(this, this.IsFormulaBarVisible);
            this.Refresh();
        }, "SheetToolbarFormulaBarToggle");

        this.viewFormulas = this.Toggle(OfficeIcon.ShowFormulas, $"{S.ShowFormulas} (Ctrl+`)", c => c.ToggleShowFormulas());
        this.zoomDialog = this.Large(OfficeIcon.ZoomIn, S.Zoom, S.Zoom, c => c.ShowDialog(SpreadsheetDialogs.Zoom(c, c.Viewport.Width * c.Zoom, c.Viewport.Height * c.Zoom)));
        this.zoom100 = this.Command(OfficeIcon.Zoom100, S.ZoomTo100, c => c.Zoom = 1, (1d).ToString("0%", System.Globalization.CultureInfo.CurrentCulture));
        this.zoomSelection = this.Command(OfficeIcon.ZoomIn, S.ZoomToSelection, this.ZoomToSelection, S.ZoomToSelection);

        this.freeze = this.MenuButton(OfficeIcon.FreezePanes, "Freeze Panes", S.FreezePanes, S.FreezePanes);
        this.freeze.Size = RibbonItemSize.Large;
        this.freeze.Menu.Add(this.Entry(S.FreezePanes, c => c.FreezePanes()));
        this.freeze.Menu.Add(this.Entry(S.FreezeTopRow, c => c.FreezeTopRow()));
        this.freeze.Menu.Add(this.Entry(S.FreezeFirstColumn, c => c.FreezeFirstColumn()));
        this.freeze.Menu.Add(this.Entry(S.UnfreezePanes, c => c.UnfreezePanes()));

        foreach (var item in new RibbonItem[] { this.gridlines, this.headings, this.formulaBar, this.viewFormulas, this.zoomDialog, this.zoom100, this.zoomSelection, this.freeze })
            this.readOnlySafe.Add(item);

        // The fill button keeps its own popup - it is a colour surface, which a ribbon button cannot be.
        this.fill = new OfficeToolbarButton(OfficeIcon.FillColor, S.FillColor);
        this.fill.Clicked += async (_, _) => await this.PickFillAsync();

        this.textColor = this.CreateColorPicker();
    }


    /// <summary>
    /// The words the ribbon shows — tabs, groups, buttons, tooltips and menus. English by default;
    /// <see cref="SpreadsheetView"/> pushes its own down here. Setting it rebuilds the bar.
    /// </summary>
    public static readonly BindableProperty StringsProperty = BindableProperty.Create(
        nameof(Strings),
        typeof(SpreadsheetStrings),
        typeof(SpreadsheetToolbar),
        defaultValueCreator: _ => new SpreadsheetStrings(),
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).OnStringsChanged());

    /// <inheritdoc cref="StringsProperty"/>
    public SpreadsheetStrings Strings
    {
        get => (SpreadsheetStrings)this.GetValue(StringsProperty);
        set => this.SetValue(StringsProperty, value);
    }

    SpreadsheetStrings S => this.Strings;

    void OnStringsChanged()
    {
        this.findBar.Strings = this.Strings;

        // A Style can set it before the constructor has built anything; the constructor reads it then.
        if (this.ribbon is null)
            return;

        this.CreateItems();
        if (this.ribbon.ApplicationButtonText is not null)
            this.ribbon.ApplicationButtonText = S.File;

        this.BuildBar();
        this.Refresh();
    }

    public static readonly BindableProperty ThemeProperty = BindableProperty.Create(
        nameof(Theme),
        typeof(SpreadsheetTheme),
        typeof(SpreadsheetToolbar),
        null,
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).OnThemeChanged());

    public static readonly BindableProperty IsReadOnlyProperty = BindableProperty.Create(
        nameof(IsReadOnly),
        typeof(bool),
        typeof(SpreadsheetToolbar),
        false,
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).Refresh());

    public static readonly BindableProperty FontFamiliesProperty = BindableProperty.Create(
        nameof(FontFamilies),
        typeof(IList<string>),
        typeof(SpreadsheetToolbar),
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).BuildBar());

    public static readonly BindableProperty FontSizesProperty = BindableProperty.Create(
        nameof(FontSizes),
        typeof(IList<double>),
        typeof(SpreadsheetToolbar),
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).BuildBar());

    public static readonly BindableProperty ShowTooltipsProperty = BindableProperty.Create(
        nameof(ShowTooltips),
        typeof(bool),
        typeof(SpreadsheetToolbar),
        OfficeToolbarButton.TooltipsByDefault,
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).Refresh());

    /// <summary>
    /// Chrome colours. Left unset the bar follows the app's light/dark appearance; setting it pins
    /// the choice. <see cref="SpreadsheetView"/> pushes its own value down here.
    /// </summary>
    public SpreadsheetTheme? Theme
    {
        get => (SpreadsheetTheme?)this.GetValue(ThemeProperty);
        set => this.SetValue(ThemeProperty, value);
    }

    SpreadsheetTheme EffectiveTheme => this.Theme ?? OfficeScheme.Default;

    /// <summary>Shows the current formatting but refuses to change it.</summary>
    public bool IsReadOnly
    {
        get => (bool)this.GetValue(IsReadOnlyProperty);
        set => this.SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>Font families offered by the picker. Defaults to the set Excel ships with.</summary>
    public IList<string>? FontFamilies
    {
        get => (IList<string>?)this.GetValue(FontFamiliesProperty);
        set => this.SetValue(FontFamiliesProperty, value);
    }

    public IList<double>? FontSizes
    {
        get => (IList<double>?)this.GetValue(FontSizesProperty);
        set => this.SetValue(FontSizesProperty, value);
    }

    /// <summary>Whether the buttons show a hover tooltip. On everywhere but phones by default.</summary>
    public bool ShowTooltips
    {
        get => (bool)this.GetValue(ShowTooltipsProperty);
        set => this.SetValue(ShowTooltipsProperty, value);
    }

    /// <summary>The grid this bar drives. Set by <see cref="SpreadsheetView"/>.</summary>
    public SpreadsheetController? Controller
    {
        get => this.controller;
        set
        {
            if (ReferenceEquals(this.controller, value))
                return;

            if (this.controller is not null)
                this.controller.Changed -= this.OnControllerChanged;

            this.controller = value;

            if (this.controller is not null)
                this.controller.Changed += this.OnControllerChanged;

            this.findBar.Find = this.controller?.Find;
            this.Refresh();
        }
    }

    /// <summary>Raised after a command runs, so a host can repaint and track the dirty state.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised when the watermark button picks a picture, or clears the one already set.</summary>
    public event EventHandler<OfficeWatermark?>? WatermarkPicked;

    /// <summary>
    /// Raised when the ribbon's File button is pressed. The bar has no backstage of its own: what File
    /// opens — save, export, recent files — belongs to the app.
    /// </summary>
    public event EventHandler? FileMenuRequested;

    /// <summary>
    /// Raised when View ▸ Formula Bar is toggled, with the new state. The formula bar is the host's
    /// chrome rather than the workbook's, so the bar reports the choice and the view acts on it.
    /// </summary>
    public event EventHandler<bool>? FormulaBarToggled;

    /// <summary>Whether the host is showing its formula bar — what the View tab's toggle reflects.</summary>
    public bool IsFormulaBarVisible { get; set; } = true;

    /// <summary>Whether a mark is currently set, so the button can offer to take it off.</summary>
    public bool HasWatermark { get; set; }

    /// <summary>Extra views appended after the built-in controls.</summary>
    public IList<View> ToolbarItems { get; } = new List<View>();

    /// <summary>Group title for <see cref="ToolbarItems"/>.</summary>
    public static readonly BindableProperty ToolbarItemsTitleProperty = BindableProperty.Create(
        nameof(ToolbarItemsTitle), typeof(string), typeof(SpreadsheetToolbar), "Actions",
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).BuildBar());

    /// <inheritdoc cref="ToolbarItemsTitleProperty" />
    public string ToolbarItemsTitle
    {
        get => (string)this.GetValue(ToolbarItemsTitleProperty);
        set => this.SetValue(ToolbarItemsTitleProperty, value);
    }

    /// <summary>The preset the active cell's number format matches, if any.</summary>
    NumberFormatPreset? ActivePreset
        => NumberFormats.PresetOf((this.controller?.ActiveFormat ?? ResolvedFormat.Default).NumberFormatCode);

    /// <summary>What a preset does to a number, so the menu shows the format rather than naming it.</summary>
    string SampleOf(NumberFormatPreset preset)
    {
        if (this.controller?.Workbook.Styles is not { } styles)
            return string.Empty;

        var value = preset switch
        {
            NumberFormatPreset.Percent => 0.256,
            NumberFormatPreset.ShortDate or NumberFormatPreset.Time => ExcelDate.FromDateTime(this.controller.Workbook.Time.GetLocalNow().DateTime),
            _ => 1234.5
        };

        var format = ResolvedFormat.Default with { NumberFormatCode = NumberFormats.CodeOf(preset) };
        return styles.Format(CellValue.FromNumber(value), format);
    }

    /// <summary>Detaches from the controller. Called by the hosting view when it is disposed.</summary>
    public void Detach() => this.Controller = null;

    void BuildBar()
    {
        // A propertyChanged from a Style can arrive before the constructor has built the items.
        if (this.ribbon is null)
            return;

        // Clearing and re-adding tabs and quick-access items is a ribbon rebuild per change; do one.
        using var _ = this.ribbon.DeferRebuild();

        this.ribbon.Tabs.Clear();

        this.fontPicker = this.CreateFontPicker();
        this.sizePicker = this.CreateSizePicker();

        // In an Office shell the title bar carries Undo/Redo; a second pair on the ribbon is noise.
        this.ribbon.QuickAccessItems.Clear();
        if (!this.isInShell)
        {
            this.ribbon.QuickAccessItems.Add(this.undo);
            this.ribbon.QuickAccessItems.Add(this.redo);
        }

        this.ribbon.Tabs.Add(this.HomeTab());
        this.ribbon.Tabs.Add(this.InsertTab());
        this.ribbon.Tabs.Add(this.FormulasTab());
        this.ribbon.Tabs.Add(this.DataTab());
        this.ribbon.Tabs.Add(this.ReviewTab());
        this.ribbon.Tabs.Add(this.ViewTab());

        this.RebuildMenus();
        this.Refresh();
    }

    // ---- tabs ----

    RibbonTab HomeTab()
    {
        var home = new RibbonTab { Title = S.Home, Key = "home" };

        // Paste is large and the other two stack beside it - Excel's own arrangement.
        var clipboard = new RibbonGroup { Title = S.Clipboard, Priority = 110 };
        this.paste.Size = RibbonItemSize.Large;
        this.paste.Text = S.Paste;
        clipboard.Items.Add(this.paste);
        clipboard.Items.Add(this.cut);
        clipboard.Items.Add(this.copy);
        home.Groups.Add(clipboard);

        // Excel's Font group: the two boxes on top, the marks underneath with the border, text colour and
        // fill at the end of the row.
        var font = new RibbonGroup { Title = S.Font, Priority = 100 };
        font.Items.Add(OfficeRibbonItems.Row(
            OfficeRibbonItems.Host(this.fontPicker!),
            OfficeRibbonItems.Host(this.sizePicker!)));
        font.Items.Add(OfficeRibbonItems.Row(
            this.bold,
            this.italic,
            this.underline,
            this.strike,
            new RibbonSeparator(),
            this.borders,
            OfficeRibbonItems.Host(this.textColor),
            OfficeRibbonItems.Host(this.fill)));
        home.Groups.Add(font);

        // How the text sits top-to-bottom on one row, left-to-right on the other, with wrap and merge -
        // the two things that change the box the text sits in - at the ends.
        var alignment = new RibbonGroup { Title = S.Alignment, Priority = 90 };
        alignment.Items.Add(OfficeRibbonItems.Row(
            this.alignTop,
            this.alignMiddle,
            this.alignBottom,
            new RibbonSeparator(),
            this.wrap));
        alignment.Items.Add(OfficeRibbonItems.Row(
            this.alignLeft,
            this.alignCenter,
            this.alignRight,
            new RibbonSeparator(),
            this.outdent,
            this.indent,
            this.merge));
        home.Groups.Add(alignment);

        var number = new RibbonGroup { Title = S.Number, Priority = 80 };
        number.Items.Add(OfficeRibbonItems.Row(this.numberFormats));
        number.Items.Add(OfficeRibbonItems.Row(this.currency, this.percent, this.decimalDecrease, this.decimalIncrease));
        home.Groups.Add(number);

        // Styles: the three galleries, one column each, as Excel's Styles group has them.
        var styles = new RibbonGroup { Title = S.Styles, Priority = 75 };
        styles.Items.Add(this.conditional);
        styles.Items.Add(this.formatAsTable);
        styles.Items.Add(this.cellStyles);
        home.Groups.Add(styles);

        var cells = new RibbonGroup { Title = S.Cells, Priority = 72 };
        cells.Items.Add(this.insertCells);
        cells.Items.Add(this.deleteCells);
        cells.Items.Add(this.formatCells);
        home.Groups.Add(cells);

        // AutoSum heads Editing, as in Excel, with fill, clear, sort-and-filter and go-to beside it.
        var editing = new RibbonGroup { Title = S.Editing, Priority = 70 };
        this.sum.Size = RibbonItemSize.Large;
        editing.Items.Add(this.sum);
        editing.Items.Add(this.fillMenu);
        editing.Items.Add(this.clearMenu);
        editing.Items.Add(this.sortFilterMenu);
        editing.Items.Add(this.goTo);
        home.Groups.Add(editing);

        // Its own group: finding changes nothing, and the box is as wide as three buttons.
        var finding = new RibbonGroup { Title = S.Find, Priority = 65 };
        finding.Items.Add(OfficeRibbonItems.HostLarge(this.findBar));
        home.Groups.Add(finding);

        if (this.ToolbarItems.Count > 0)
        {
            // Never folds into an overflow: whatever the host added is theirs.
            var extras = new RibbonGroup { Title = this.ToolbarItemsTitle, Priority = 200, CanCollapse = false };
            foreach (var item in this.ToolbarItems)
                extras.Items.Add(OfficeRibbonItems.Host(item));

            home.Groups.Add(extras);
        }

        return home;
    }

    RibbonTab InsertTab()
    {
        var insert = new RibbonTab { Title = S.Insert, Key = "insert" };

        var tables = new RibbonGroup { Title = S.Tables, Priority = 100 };
        tables.Items.Add(this.insertTable);
        insert.Groups.Add(tables);

        var charts = new RibbonGroup { Title = S.Charts, Priority = 90 };
        foreach (var button in this.chartButtons)
            charts.Items.Add(button);

        insert.Groups.Add(charts);

        var links = new RibbonGroup { Title = S.Links, Priority = 80 };
        links.Items.Add(this.insertLink);
        insert.Groups.Add(links);

        var notes = new RibbonGroup { Title = S.Notes, Priority = 70 };
        notes.Items.Add(this.insertNote);
        insert.Groups.Add(notes);

        // A display watermark is not an Excel feature, so it sits with the other things placed on the
        // sheet rather than in a tab Excel users would search for it on.
        var sheet = new RibbonGroup { Title = S.Sheet, Priority = 60 };
        this.watermark.Size = RibbonItemSize.Large;
        this.watermark.Text = S.Watermark;
        sheet.Items.Add(this.watermark);
        insert.Groups.Add(sheet);

        return insert;
    }

    RibbonTab FormulasTab()
    {
        var formulas = new RibbonTab { Title = S.Formulas, Key = "formulas" };

        var library = new RibbonGroup { Title = S.FunctionLibrary, Priority = 100 };
        library.Items.Add(this.insertFunction);
        this.formulaSum.Size = RibbonItemSize.Small;
        library.Items.Add(this.formulaSum);

        foreach (var menu in this.libraryMenus)
            library.Items.Add(menu);

        formulas.Groups.Add(library);

        var names = new RibbonGroup { Title = S.DefinedNames, Priority = 90 };
        names.Items.Add(this.nameManager);
        names.Items.Add(this.defineName);
        names.Items.Add(this.useInFormula);
        formulas.Groups.Add(names);

        var calculation = new RibbonGroup { Title = S.Calculation, Priority = 80 };
        calculation.Items.Add(this.calculateNow);
        calculation.Items.Add(this.showFormulas);
        formulas.Groups.Add(calculation);

        return formulas;
    }

    RibbonTab DataTab()
    {
        var data = new RibbonTab { Title = S.Data, Key = "data" };

        var sort = new RibbonGroup { Title = S.SortAndFilter, Priority = 100 };
        sort.Items.Add(this.sortAscending);
        sort.Items.Add(this.sortDescending);
        sort.Items.Add(this.customSort);
        sort.Items.Add(this.filter);
        sort.Items.Add(this.clearFilter);
        sort.Items.Add(this.reapplyFilter);
        data.Groups.Add(sort);

        var tools = new RibbonGroup { Title = S.DataTools, Priority = 90 };
        tools.Items.Add(this.dataValidation);
        tools.Items.Add(this.clearValidation);
        data.Groups.Add(tools);

        return data;
    }

    RibbonTab ReviewTab()
    {
        var review = new RibbonTab { Title = S.Review, Key = "review" };

        var notes = new RibbonGroup { Title = S.Notes, Priority = 100 };
        notes.Items.Add(this.newNote);
        notes.Items.Add(this.deleteNote);
        notes.Items.Add(this.previousNote);
        notes.Items.Add(this.nextNote);
        notes.Items.Add(this.showAllNotes);
        review.Groups.Add(notes);

        return review;
    }

    RibbonTab ViewTab()
    {
        var view = new RibbonTab { Title = S.View, Key = "view" };

        var show = new RibbonGroup { Title = S.Show, Priority = 100 };
        show.Items.Add(OfficeRibbonItems.Row(this.gridlines, this.headings));
        show.Items.Add(OfficeRibbonItems.Row(this.formulaBar, this.viewFormulas));
        view.Groups.Add(show);

        var zoom = new RibbonGroup { Title = S.Zoom, Priority = 90 };
        zoom.Items.Add(this.zoomDialog);
        zoom.Items.Add(this.zoom100);
        zoom.Items.Add(this.zoomSelection);
        view.Groups.Add(zoom);

        var window = new RibbonGroup { Title = S.Window, Priority = 80 };
        window.Items.Add(this.freeze);
        view.Groups.Add(window);

        return view;
    }

    // ---- menus ----

    void BuildBordersMenu()
    {
        void Add(BorderPreset preset)
            => this.borders.Menu.Add(this.Entry(S.GalleryName(BorderPresets.NameOf(preset)), c =>
            {
                this.lastBorder = preset;
                this.borders.Tooltip = S.GalleryName(BorderPresets.NameOf(preset));
                c.ApplyBorders(preset);
            }));

        Add(BorderPreset.Bottom);
        Add(BorderPreset.Top);
        Add(BorderPreset.Left);
        Add(BorderPreset.Right);
        this.borders.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        Add(BorderPreset.None);
        Add(BorderPreset.All);
        Add(BorderPreset.Outside);
        Add(BorderPreset.ThickOutside);
        this.borders.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        Add(BorderPreset.DoubleBottom);
        Add(BorderPreset.ThickBottom);
        Add(BorderPreset.TopAndBottom);
        this.borders.Menu.Add(new RibbonMenuEntry { IsSeparator = true });

        var style = new RibbonMenuEntry { Text = S.LineStyle };
        foreach (var (name, value) in new[]
                 {
                     (S.LineThin, CellBorderStyle.Thin), (S.LineMedium, CellBorderStyle.Medium), (S.LineThick, CellBorderStyle.Thick),
                     (S.LineDashed, CellBorderStyle.Dashed), (S.LineDotted, CellBorderStyle.Dotted), (S.LineDouble, CellBorderStyle.Double)
                 })
        {
            var captured = value;
            style.Children.Add(this.Entry(name, c => c.BorderLine = c.BorderLine with { Style = captured }));
        }

        var color = new RibbonMenuEntry { Text = S.LineColor };
        color.Children.Add(this.Entry(S.Automatic, c => c.BorderLine = c.BorderLine with { Color = ArgbColor.Transparent }));
        foreach (var (name, value) in SheetField.Palette)
        {
            var captured = value;
            color.Children.Add(this.Entry(S.GalleryName(name), c => c.BorderLine = c.BorderLine with { Color = captured }));
        }

        this.borders.Menu.Add(style);
        this.borders.Menu.Add(color);
    }

    void BuildConditionalMenu()
    {
        RibbonMenuEntry Dialog(ConditionalDialogKind kind)
            => this.Entry(S.ConditionalTitle(kind) + "...", c => c.ShowDialog(SpreadsheetDialogs.Conditional(c, kind)));

        var highlight = new RibbonMenuEntry { Text = S.HighlightCellsRules };
        highlight.Children.Add(Dialog(ConditionalDialogKind.GreaterThan));
        highlight.Children.Add(Dialog(ConditionalDialogKind.LessThan));
        highlight.Children.Add(Dialog(ConditionalDialogKind.Between));
        highlight.Children.Add(Dialog(ConditionalDialogKind.EqualTo));
        highlight.Children.Add(Dialog(ConditionalDialogKind.TextContains));
        highlight.Children.Add(Dialog(ConditionalDialogKind.DuplicateValues));

        var topBottom = new RibbonMenuEntry { Text = S.TopBottomRules };
        topBottom.Children.Add(Dialog(ConditionalDialogKind.Top10Items));
        topBottom.Children.Add(Dialog(ConditionalDialogKind.Top10Percent));
        topBottom.Children.Add(Dialog(ConditionalDialogKind.Bottom10Items));
        topBottom.Children.Add(Dialog(ConditionalDialogKind.Bottom10Percent));
        topBottom.Children.Add(Dialog(ConditionalDialogKind.AboveAverage));
        topBottom.Children.Add(Dialog(ConditionalDialogKind.BelowAverage));

        var bars = new RibbonMenuEntry { Text = S.DataBars };
        foreach (var (name, color) in ConditionalPresets.DataBars)
        {
            var captured = color;
            bars.Children.Add(this.Entry(S.GalleryName(name), c => c.AddConditionalFormat(ConditionalFormatRule.Bar(captured))));
        }

        var scales = new RibbonMenuEntry { Text = S.ColorScales };
        foreach (var (name, rule) in ConditionalPresets.ColorScales)
        {
            var captured = rule;
            scales.Children.Add(this.Entry(S.GalleryName(name), c => c.AddConditionalFormat(captured)));
        }

        var clear = new RibbonMenuEntry { Text = S.ClearRules };
        clear.Children.Add(this.Entry(S.ClearRulesFromSelection, c => c.ClearConditionalFormats()));
        clear.Children.Add(this.Entry(S.ClearRulesFromSheet, c => c.ClearConditionalFormats(entireSheet: true)));

        this.conditional.Menu.Add(highlight);
        this.conditional.Menu.Add(topBottom);
        this.conditional.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.conditional.Menu.Add(bars);
        this.conditional.Menu.Add(scales);
        this.conditional.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.conditional.Menu.Add(clear);
    }

    RibbonMenuButton LibraryMenu(string text, string category)
    {
        var menu = this.MenuButton(CategoryIcon(category), category, text, OfficeStrings.Fill(S.CategoryFunctions, text));
        foreach (var info in FunctionCatalog.InCategory(category))
            menu.Menu.Add(this.FunctionEntry(info));

        return menu;
    }

    RibbonMenuEntry FunctionEntry(FunctionInfo info)
    {
        var name = info.Name;
        return this.Entry(name, c => c.InsertFunction(name));
    }

    /// <summary>
    /// Refreshes the menus whose contents follow the workbook: the number formats (whose ticks and
    /// samples follow the active cell) and Use in Formula (which lists the names).
    /// </summary>
    void RebuildMenus()
    {
        this.numberFormats.Menu.Clear();
        foreach (var preset in SpreadsheetMenus.Formats)
        {
            var captured = preset;
            this.numberFormats.Menu.Add(new RibbonMenuEntry
            {
                Text = $"{S.NumberFormatName(captured)}   {this.SampleOf(captured)}",
                IsChecked = this.ActivePreset == captured,
                Command = new Command(() => this.RunCommand(c => c.SetNumberFormat(captured)))
            });
        }

        this.numberFormats.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.numberFormats.Menu.Add(this.Entry(S.MoreNumberFormats, c => c.ShowDialog(SpreadsheetDialogs.FormatCells(c))));

        // Only rebuilt when the names actually change: this runs on every selection move.
        var names = this.controller?.Workbook.VisibleNames.Select(x => x.Name).ToList() ?? [];
        var key = string.Join('\u0001', names);
        if (key == this.namesShown)
            return;

        this.namesShown = key;
        this.useInFormula.Menu.Clear();

        if (names.Count == 0)
        {
            this.useInFormula.Menu.Add(new RibbonMenuEntry { Text = S.NoNamesDefined, IsEnabled = false });
        }
        else
        {
            foreach (var name in names)
            {
                var captured = name;
                this.useInFormula.Menu.Add(this.Entry(captured, c => UseName(c, captured)));
            }
        }

        this.useInFormula.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        this.useInFormula.Menu.Add(this.Entry(S.PasteNames, c => c.ShowDialog(SpreadsheetDialogs.NameManager(c))));
    }

    /// <summary>Puts a name into the formula being written, or starts one with it.</summary>
    static void UseName(SpreadsheetController controller, string name)
    {
        if (controller.EditingCell is not null)
        {
            var text = controller.EditingText;
            controller.CancelEdit();
            controller.BeginEdit(text + name);
            return;
        }

        controller.BeginEdit("=" + name);
    }

    static void FormatAsTableFor(SpreadsheetController controller, string style)
    {
        if (controller.ActiveTable is not null)
            controller.FormatAsTable(style);
        else
            controller.ShowDialog(SpreadsheetDialogs.CreateTable(controller, style));
    }

    void FormatAsTable(SpreadsheetController controller, string style) => FormatAsTableFor(controller, style);

    void ZoomToSelection(SpreadsheetController controller)
    {
        var rect = controller.Viewport.RangeRect(controller.Selection.Range);
        var width = controller.Viewport.Width * controller.Zoom - controller.Metrics.RowHeaderWidth * controller.Zoom;
        var height = controller.Viewport.Height * controller.Zoom - controller.Metrics.ColumnHeaderHeight * controller.Zoom;
        controller.Zoom = Math.Min(width / Math.Max(1, rect.Width), height / Math.Max(1, rect.Height));
        controller.GoTo(controller.Selection.Range.TopLeft);
    }

    static OfficeIcon ChartIcon(ChartKind kind) => kind switch
    {
        ChartKind.Bar => OfficeIcon.ChartBar,
        ChartKind.Line => OfficeIcon.ChartLine,
        ChartKind.Pie => OfficeIcon.ChartPie,
        ChartKind.Area => OfficeIcon.ChartArea,
        _ => OfficeIcon.ChartColumn
    };

    static OfficeIcon CategoryIcon(string category) => category switch
    {
        FunctionCatalog.Financial => OfficeIcon.Currency,
        FunctionCatalog.Logical => OfficeIcon.DataValidation,
        FunctionCatalog.Text => OfficeIcon.TextBox,
        FunctionCatalog.DateTime => OfficeIcon.Calculate,
        FunctionCatalog.Lookup => OfficeIcon.Find,
        FunctionCatalog.Math => OfficeIcon.Sum,
        _ => OfficeIcon.Function
    };

    // ---- item factories ----

    RibbonToggleButton Toggle(OfficeIcon icon, string hint, Action<SpreadsheetController> action)
        => this.Track(OfficeRibbonItems.Toggle(icon, hint, () => this.RunCommand(action), this.IdFor(icon)));

    RibbonToggleButton LargeToggle(OfficeIcon icon, string text, string hint, Action<SpreadsheetController> action)
    {
        var toggle = this.Toggle(icon, hint, action);
        toggle.Size = RibbonItemSize.Large;
        toggle.Text = text;
        return toggle;
    }

    RibbonButton Command(OfficeIcon icon, string hint, Action<SpreadsheetController> action, string? text = null)
        => this.Track(OfficeRibbonItems.Command(icon, hint, () => this.RunCommand(action), text, this.IdFor(icon)));

    RibbonButton Large(OfficeIcon icon, string text, string hint, Action<SpreadsheetController> action)
        => this.Track(OfficeRibbonItems.LargeCommand(icon, text, hint, () => this.RunCommand(action), this.IdFor(icon)));

    /// <param name="id">The English name the AutomationId is made from, so it stays the same in every language.</param>
    RibbonMenuButton MenuButton(OfficeIcon icon, string id, string text, string tooltip)
        => this.Track(new RibbonMenuButton
        {
            Text = text,
            Tooltip = tooltip,
            Size = RibbonItemSize.Small,
            AutomationId = $"SheetToolbar{id.Replace(" ", string.Empty, StringComparison.Ordinal)}",
            IconTemplate = OfficeRibbonItems.IconTemplateFor(icon)
        });

    /// <param name="id">The English name the AutomationId is made from, so it stays the same in every language.</param>
    RibbonSplitButton Split(OfficeIcon icon, string id, string text, string tooltip, Action<SpreadsheetController> face, RibbonItemSize size)
        => this.Track(new RibbonSplitButton
        {
            Text = size == RibbonItemSize.Large ? text : null,
            Tooltip = tooltip,
            Size = size,
            AutomationId = $"SheetToolbar{id.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("&", string.Empty, StringComparison.Ordinal)}",
            IconTemplate = OfficeRibbonItems.IconTemplateFor(icon),
            Command = new Command(() => this.RunCommand(face))
        });

    RibbonSplitButton AutoSum(string automationId)
    {
        var split = this.Track(new RibbonSplitButton
        {
            Text = S.AutoSum,
            Tooltip = $"{S.AutoSum} (Alt+=)",
            Size = RibbonItemSize.Small,
            AutomationId = automationId,
            IconTemplate = OfficeRibbonItems.IconTemplateFor(OfficeIcon.Sum),
            Command = new Command(() => this.RunCommand(c => c.ApplyAutoFunction(AutoFunction.Sum)))
        });

        foreach (var function in SpreadsheetMenus.Functions)
        {
            var captured = function;
            split.Menu.Add(new RibbonMenuEntry
            {
                Text = OfficeStrings.Fill(S.AutoFunctionEntry, S.AutoFunctionName(captured), AutoFunctions.NameOf(captured)),
                Command = new Command(() => this.RunCommand(c => c.ApplyAutoFunction(captured)))
            });
        }

        split.Menu.Add(new RibbonMenuEntry { IsSeparator = true });
        split.Menu.Add(this.Entry(S.MoreFunctionsEllipsis, c => c.ShowDialog(SpreadsheetDialogs.InsertFunction(c))));
        return split;
    }

    RibbonMenuEntry Entry(string text, Action<SpreadsheetController> action)
        => new() { Text = text, Command = new Command(() => this.RunCommand(action)) };

    readonly HashSet<string> ids = [];

    /// <summary>
    /// Named off the icon, the way the bar always has been — the item models are not in the visual tree,
    /// so the rendered view's id is a UI test's only handle — with a suffix for the icons used twice.
    /// </summary>
    string IdFor(OfficeIcon icon)
    {
        var id = $"SheetToolbar{icon}";
        for (var n = 2; !this.ids.Add(id); n++)
            id = $"SheetToolbar{icon}{n}";

        return id;
    }

    T Track<T>(T item) where T : RibbonItem
    {
        MoveShortcut(item);
        this.items.Add(item);
        return item;
    }

    static readonly System.Text.RegularExpressions.Regex ShortcutSuffix =
        new(@"^(?<hint>.+?) \((?<keys>(?:Ctrl|Alt|Shift|F\d)[^)]*)\)$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// "Bold (Ctrl+B)" becomes Tooltip "Bold" + Shortcut "Ctrl+B": the ribbon still shows both in the
    /// tooltip, and the Office shell's command search lists the shortcut beside the label.
    /// </summary>
    static void MoveShortcut(RibbonItem item)
    {
        if (item.Shortcut is not null || item.Tooltip is not { } tip)
            return;

        var match = ShortcutSuffix.Match(tip);
        if (!match.Success)
            return;

        item.Tooltip = match.Groups["hint"].Value;
        item.Shortcut = match.Groups["keys"].Value;
    }

    void RunCommand(Action<SpreadsheetController> action)
    {
        if (this.controller is not { } current)
            return;

        action(current);
        this.AfterCommand();
    }

    ColorPickerButton CreateColorPicker()
    {
        var picker = new ColorPickerButton
        {
            Text = string.Empty,
            ShowOpacity = false,
            WidthRequest = 44,
            HeightRequest = OfficeToolbarButton.ItemHeight,
            VerticalOptions = LayoutOptions.Center
        };

        picker.ColorChanged += (_, color) =>
        {
            if (this.suppressPickerEvents || this.controller is not { } current || this.IsReadOnly)
                return;

            current.SetTextColor(ToArgb(color));
            this.AfterCommand();
        };

        return picker;
    }

    FontPickerButton CreateFontPicker()
    {
        var picker = new FontPickerButton
        {
            AvailableFonts = (this.FontFamilies ?? DefaultFontFamilies).ToList(),
            Placeholder = S.Font,
            WidthRequest = 150,
            HeightRequest = OfficeToolbarButton.ItemHeight,
            VerticalOptions = LayoutOptions.Center
        };

        picker.FontChanged += (_, family) =>
        {
            if (this.suppressPickerEvents || this.controller is not { } current || this.IsReadOnly)
                return;

            current.SetFontFamily(family);
            this.AfterCommand();
        };

        return picker;
    }

    FontSizePickerButton CreateSizePicker()
    {
        var picker = new FontSizePickerButton
        {
            AvailableFontSizes = (this.FontSizes ?? DefaultFontSizes).ToList(),
            WidthRequest = 84,
            HeightRequest = OfficeToolbarButton.ItemHeight,
            VerticalOptions = LayoutOptions.Center
        };

        picker.FontSizeChanged += (_, size) =>
        {
            if (this.suppressPickerEvents || this.controller is not { } current || this.IsReadOnly)
                return;

            current.SetFontSize(size);
            this.AfterCommand();
        };

        return picker;
    }

    async Task PickFillAsync()
    {
        if (this.controller is not { } current || this.IsReadOnly)
            return;

        var (chosen, color) = await OfficeMenus.PickHighlightAsync(OfficeMenus.PageOf(this), this.Strings);
        if (!chosen)
            return;

        current.SetFillColor(color);
        this.AfterCommand();
    }

    void OnControllerChanged(object? sender, EventArgs e) => this.Refresh();

    void AfterCommand()
    {
        this.Refresh();
        this.Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Puts the ribbon on the same appearance as a pinned <see cref="Theme"/>.</summary>
    void OnThemeChanged()
    {
        OfficeScheme.ScopeTokens(this, this.Theme);
        this.Refresh();
    }

    /// <summary>Reflects the active cell's formatting and the sheet's state back into the bar.</summary>
    void Refresh()
    {
        if (this.ribbon is null)
            return;

        var current = this.controller;
        var format = current?.ActiveFormat ?? ResolvedFormat.Default;
        var enabled = current is not null && !this.IsReadOnly;

        this.IsVisible = current is not null;

        this.bold.IsChecked = format.Bold;
        this.italic.IsChecked = format.Italic;
        this.underline.IsChecked = format.Underline;
        this.strike.IsChecked = format.Strike;
        this.wrap.IsChecked = format.WrapText;

        this.alignLeft.IsChecked = format.HorizontalAlignment == CellHorizontalAlignment.Left;
        this.alignCenter.IsChecked = format.HorizontalAlignment == CellHorizontalAlignment.Center;
        this.alignRight.IsChecked = format.HorizontalAlignment == CellHorizontalAlignment.Right;

        this.alignTop.IsChecked = format.VerticalAlignment == CellVerticalAlignment.Top;
        this.alignMiddle.IsChecked = format.VerticalAlignment == CellVerticalAlignment.Center;
        this.alignBottom.IsChecked = format.VerticalAlignment == CellVerticalAlignment.Bottom;

        var preset = NumberFormats.PresetOf(format.NumberFormatCode);
        this.currency.IsChecked = preset == NumberFormatPreset.Currency;
        this.percent.IsChecked = preset == NumberFormatPreset.Percent;

        this.merge.Tooltip = current?.IsActiveCellMerged == true ? S.UnmergeCells : S.MergeAndCenter;

        this.filter.IsChecked = current?.HasAutoFilter ?? false;
        this.filterEntry.IsChecked = current?.HasAutoFilter ?? false;
        this.convertToRange.IsVisible = current?.ActiveTable is not null;
        this.showFormulas.IsChecked = current?.ShowFormulas ?? false;
        this.viewFormulas.IsChecked = current?.ShowFormulas ?? false;
        this.gridlines.IsChecked = current?.ShowGridlines ?? true;
        this.headings.IsChecked = current?.ShowHeadings ?? true;
        this.formulaBar.IsChecked = this.IsFormulaBarVisible;
        this.showAllNotes.IsChecked = current?.ShowAllNotes ?? false;
        this.deleteNote.IsEnabled = enabled && current?.ActiveNote is not null;
        this.newNote.Text = current?.ActiveNote is null ? S.NewNote : S.EditNote;

        this.fill.IsActive = !format.Background.IsTransparent;
        this.fill.SetEnabled(enabled);
        this.fill.SetTooltipEnabled(this.ShowTooltips);

        foreach (var item in this.items)
        {
            if (item == this.deleteNote)
                continue;

            item.IsEnabled = current is not null && (enabled || this.readOnlySafe.Contains(item));
        }

        this.formulaBar.IsEnabled = true;
        this.watermark.IsEnabled = current is not null && !this.IsReadOnly;

        // Paste has a precondition of its own: there has to be something held.
        this.paste.IsEnabled = enabled && (current?.CanPaste ?? false);
        this.undo.IsEnabled = enabled && (current?.CanUndo ?? false);
        this.redo.IsEnabled = enabled && (current?.CanRedo ?? false);

        this.RebuildMenus();

        // Writing a picker's selection raises its change event, which would re-apply the format being shown.
        this.suppressPickerEvents = true;

        if (this.fontPicker is not null)
        {
            this.fontPicker.SelectedFont = format.FontName;
            this.fontPicker.IsEnabled = enabled;
        }

        if (this.sizePicker is not null)
        {
            var sizes = this.FontSizes ?? DefaultFontSizes;
            this.sizePicker.SelectedFontSize = sizes.OrderBy(x => Math.Abs(x - format.FontSize)).FirstOrDefault();
            this.sizePicker.IsEnabled = enabled;
        }

        this.textColor.SelectedColor = Color.FromRgba(format.Foreground.R, format.Foreground.G, format.Foreground.B, format.Foreground.A);
        this.textColor.IsEnabled = enabled;

        this.suppressPickerEvents = false;

        this.findBar.IsEnabled = current is not null;
        this.findBar.SetTooltipsEnabled(this.ShowTooltips);
    }

    /// <summary>MAUI colours are floats in 0..1; the spreadsheet kernel stores bytes.</summary>
    static ArgbColor ToArgb(Color color) => new(
        (byte)Math.Round(color.Alpha * 255),
        (byte)Math.Round(color.Red * 255),
        (byte)Math.Round(color.Green * 255),
        (byte)Math.Round(color.Blue * 255));

    /// <summary>Excel's own default plus the faces most workbooks actually use.</summary>
    static readonly IList<string> DefaultFontFamilies =
        ["Calibri", "Cambria", "Arial", "Times New Roman", "Georgia", "Verdana", "Courier New"];

    static readonly IList<double> DefaultFontSizes =
        [8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 36, 48, 72];

    /// <summary>
    /// The colour this control wears: its ribbon's header band and tab underline.
    /// </summary>
    /// <remarks>
    /// Defaults to <see cref="OfficeAccent.Spreadsheet"/> — Excel green. Set it to take on the app's own
    /// brand instead, or to <c>null</c> to leave the bar on the theme's neutrals.
    /// </remarks>
    public static readonly BindableProperty AccentProperty = BindableProperty.Create(
        nameof(Accent),
        typeof(OfficeAccent),
        typeof(SpreadsheetToolbar),
        OfficeAccent.Spreadsheet,
        propertyChanged: (b, _, _) => ((SpreadsheetToolbar)b).ApplyAccent());

    /// <inheritdoc cref="AccentProperty"/>
    public OfficeAccent? Accent
    {
        get => (OfficeAccent?)this.GetValue(AccentProperty);
        set => this.SetValue(AccentProperty, value);
    }

    bool isInShell;

    /// <summary>
    /// Dresses the bar for an Office shell: no header band (the title bar above is the accent band), the
    /// accent on the selected tab and File button only, and no Undo/Redo (the title bar has them).
    /// </summary>
    public bool IsInShell
    {
        get => this.isInShell;
        set
        {
            if (this.isInShell == value)
                return;

            this.isInShell = value;
            using var _ = this.ribbon.DeferRebuild();
            this.ApplyAccent();
            this.BuildBar();
        }
    }

    /// <summary>The ribbon inside the bar — for <c>OfficeCommandIndex.AddRibbon</c> and its header-end slot.</summary>
    public Ribbon Ribbon => this.ribbon;

    /// <summary>Paints the ribbon in the accent, or puts it back on the theme when there is none.</summary>
    void ApplyAccent()
    {
        if (this.ribbon is null)
            return;

        if (this.isInShell)
        {
            this.ribbon.HeaderBackgroundColor = null;
            this.ribbon.HeaderForegroundColor = null;
            this.ribbon.AccentColor = this.Accent is { } a ? ToColor(a.Color) : null;
            return;
        }

        if (this.Accent is not { } accent)
        {
            this.ribbon.HeaderBackgroundColor = null;
            this.ribbon.HeaderForegroundColor = null;
            this.ribbon.AccentColor = null;
            return;
        }

        this.ribbon.HeaderBackgroundColor = ToColor(accent.Color);
        this.ribbon.HeaderForegroundColor = ToColor(accent.Ink);

        // The underline is the ink rather than the accent: on a band already painted the accent, an
        // accent-coloured underline is invisible.
        this.ribbon.AccentColor = ToColor(accent.Ink);
    }

    static Color ToColor(ArgbColor value)
        => Color.FromRgba(value.R / 255f, value.G / 255f, value.B / 255f, value.A / 255f);

    /// <summary>Picks a picture for the watermark, or clears one already there.</summary>
    async Task PickWatermarkAsync()
    {
        if (this.HasWatermark)
        {
            this.WatermarkPicked?.Invoke(this, null);
            return;
        }

        var (image, rejected) = await OfficeMenus.PickImageAsync(OfficeMenus.PageOf(this), this.Strings);

        if (rejected is not null || image is null)
            return;

        this.WatermarkPicked?.Invoke(this, new OfficeWatermark
        {
            Image = image.Data,
            RotationDegrees = 315
        });
    }
}

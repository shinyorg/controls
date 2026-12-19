using System.Globalization;
using Shiny.Controls.Office.Spreadsheet;
using Shiny.Controls.Office.Spreadsheet.Calc;
using Shiny.Controls.Office.Spreadsheet.Commands;
using Shiny.Controls.Office.Spreadsheet.View;

namespace Shiny.Controls.Office;

/// <summary>
/// The words the Excel editor (SpreadsheetView and its toolbar, formula bar and sheet tabs) shows on top of the shared <see cref="OfficeStrings"/> — its ribbon, menus, dialogs and the text its engine writes, such as a new sheet's name. English by default; set any of them to show it in another language.
/// </summary>
/// <remarks>
/// The galleries' item names (cell styles, border presets, data bars, colour scales, palette colours,
/// conditional-format styles, column-width presets) are translated through <see cref="GalleryNames"/>, keyed
/// by their English name, and the functions' one-line descriptions through <see cref="FunctionDescriptions"/>,
/// keyed by function name. A name missing from either shows in English.
/// </remarks>
public class SpreadsheetStrings : OfficeStrings
{
    /// <summary>
    /// Display names for the built-in gallery items — cell styles ("Good", "Heading 1"), border presets
    /// ("Bottom Border"), data bars, colour scales, palette colours ("Dark Red"), conditional-format styles
    /// and column-width presets — keyed by their English name.
    /// </summary>
    public IDictionary<string, string> GalleryNames { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Each function's one-line description, keyed by function name (<c>SUM</c>). Missing ones use the English.</summary>
    public IDictionary<string, string> FunctionDescriptions { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>A gallery item's display name: its entry in <see cref="GalleryNames"/>, or the English.</summary>
    public string GalleryName(string englishName)
        => englishName is not null && this.GalleryNames.TryGetValue(englishName, out var name) ? name : englishName!;

    /// <summary>A function's description: its entry in <see cref="FunctionDescriptions"/>, or the catalogue's English.</summary>
    public string FunctionDescription(FunctionInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        return this.FunctionDescriptions.TryGetValue(info.Name, out var text) ? text : info.Description;
    }

    /// <summary>What the formula autocomplete says about a suggestion.</summary>
    public string SuggestionDescription(FormulaSuggestion suggestion)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        if (!suggestion.IsFunction)
            return this.DefinedName;

        return FunctionCatalog.Find(suggestion.Name) is { } info ? this.FunctionDescription(info) : suggestion.Description;
    }

    /// <summary>A function category's display name; <paramref name="category"/> is one of <see cref="FunctionCatalog"/>'s keys.</summary>
    public string FunctionCategory(string category) => category switch
    {
        FunctionCatalog.Financial => this.CategoryFinancial,
        FunctionCatalog.Logical => this.CategoryLogical,
        FunctionCatalog.Text => this.Text,
        FunctionCatalog.DateTime => this.CategoryDateTime,
        FunctionCatalog.Lookup => this.CategoryLookup,
        FunctionCatalog.Math => this.CategoryMath,
        FunctionCatalog.Statistical => this.CategoryStatistical,
        FunctionCatalog.Information => this.CategoryInformation,
        _ => category
    };

    /// <summary>A number-format preset's name.</summary>
    public string NumberFormatName(NumberFormatPreset preset) => preset switch
    {
        NumberFormatPreset.Number => this.Number,
        NumberFormatPreset.Currency => this.Currency,
        NumberFormatPreset.Percent => this.PercentFormat,
        NumberFormatPreset.Scientific => this.Scientific,
        NumberFormatPreset.ShortDate => this.Date,
        NumberFormatPreset.Time => this.Time,
        NumberFormatPreset.Text => this.Text,
        _ => this.General
    };

    /// <summary>An AutoSum function's name.</summary>
    public string AutoFunctionName(AutoFunction function) => function switch
    {
        AutoFunction.Average => this.Average,
        AutoFunction.Count => this.CountNumbers,
        AutoFunction.Min => this.Minimum,
        AutoFunction.Max => this.Maximum,
        _ => this.Sum
    };

    /// <summary>A chart type's short name — Column, Bar, Line.</summary>
    public string ChartShortName(ChartKind kind) => kind switch
    {
        ChartKind.Column => this.ChartColumn,
        ChartKind.Bar => this.ChartBar,
        ChartKind.Line => this.ChartLine,
        ChartKind.Pie => this.ChartPie,
        ChartKind.Area => this.ChartArea,
        _ => kind.ToString()
    };

    /// <summary>A chart type's full name, as the Charts gallery calls it — Clustered Column.</summary>
    public string ChartName(ChartKind kind) => kind switch
    {
        ChartKind.Column => this.ChartClusteredColumn,
        ChartKind.Bar => this.ChartClusteredBar,
        _ => this.ChartShortName(kind)
    };

    /// <summary>A conditional-format dialog's title.</summary>
    public string ConditionalTitle(ConditionalDialogKind kind) => kind switch
    {
        ConditionalDialogKind.GreaterThan => this.GreaterThan,
        ConditionalDialogKind.LessThan => this.LessThan,
        ConditionalDialogKind.Between => this.Between,
        ConditionalDialogKind.EqualTo => this.EqualTo,
        ConditionalDialogKind.TextContains => this.TextThatContains,
        ConditionalDialogKind.DuplicateValues => this.DuplicateValues,
        ConditionalDialogKind.Top10Items => this.Top10Items,
        ConditionalDialogKind.Top10Percent => this.Top10Percent,
        ConditionalDialogKind.Bottom10Items => this.Bottom10Items,
        ConditionalDialogKind.Bottom10Percent => this.Bottom10Percent,
        ConditionalDialogKind.AboveAverage => this.AboveAverage,
        _ => this.BelowAverage
    };

    /// <summary>A built-in table style's name — "Table Style Medium 2" for <c>TableStyleMedium2</c>.</summary>
    public string TableStyle(string style)
    {
        ArgumentNullException.ThrowIfNull(style);
        foreach (var (family, name) in new[] { ("Light", this.TableStyleLight), ("Medium", this.TableStyleMedium), ("Dark", this.TableStyleDark) })
        {
            var prefix = "TableStyle" + family;
            if (style.StartsWith(prefix, StringComparison.Ordinal))
                return Fill(this.TableStyleName, name, style[prefix.Length..]);
        }

        return style;
    }

    /// <summary>The status bar's word for an edit mode.</summary>
    public string ModeText(SheetEditMode mode) => mode switch
    {
        SheetEditMode.Enter => this.ModeEnter,
        SheetEditMode.Edit => this.ModeEdit,
        _ => this.ModeReady
    };

    // ---- tabs and groups ----
    /// <summary>The Formulas tab and the Show Formulas toggle's short label.</summary>
    public string Formulas { get; set; } = "Formulas";
    /// <summary>The Data tab, and the Data field of the Data Validation dialog.</summary>
    public string Data { get; set; } = "Data";
    /// <summary>The Alignment group and the Format Cells tab.</summary>
    public string Alignment { get; set; } = "Alignment";
    /// <summary>The Number group, the Format Cells tab and the number category.</summary>
    public string Number { get; set; } = "Number";
    /// <summary>The Cells group.</summary>
    public string Cells { get; set; } = "Cells";
    /// <summary>The Tables group.</summary>
    public string Tables { get; set; } = "Tables";
    /// <summary>The Charts group.</summary>
    public string Charts { get; set; } = "Charts";
    /// <summary>The Links group.</summary>
    public string Links { get; set; } = "Links";
    /// <summary>The Notes group, and the Notes count in the document info.</summary>
    public string Notes { get; set; } = "Notes";
    /// <summary>The Sheet group, and the Sheet field of the hyperlink dialog.</summary>
    public string Sheet { get; set; } = "Sheet";
    /// <summary>The Function Library group.</summary>
    public string FunctionLibrary { get; set; } = "Function Library";
    /// <summary>The Defined Names group.</summary>
    public string DefinedNames { get; set; } = "Defined Names";
    /// <summary>The Calculation group.</summary>
    public string Calculation { get; set; } = "Calculation";
    /// <summary>The Sort &amp; Filter group and menu.</summary>
    public string SortAndFilter { get; set; } = "Sort & Filter";
    /// <summary>The Data Tools group.</summary>
    public string DataTools { get; set; } = "Data Tools";
    /// <summary>The Show group.</summary>
    public string Show { get; set; } = "Show";
    /// <summary>The Window group.</summary>
    public string Window { get; set; } = "Window";

    // ---- ribbon commands ----
    /// <summary>The text colour picker.</summary>
    public string TextColor { get; set; } = "Text colour";
    /// <summary>The fill colour button.</summary>
    public string FillColor { get; set; } = "Fill colour";
    /// <summary>The fill colour button with the colour it applies; {0} is the colour's name.</summary>
    public string FillColorOf { get; set; } = "Fill colour ({0})";
    /// <summary>The fill colour palette.</summary>
    public string FillColors { get; set; } = "Fill colours";
    /// <summary>Takes a cell's fill off.</summary>
    public string NoFill { get; set; } = "No fill";
    /// <summary>Aligns text to the top of the cell.</summary>
    public string TopAlign { get; set; } = "Top Align";
    /// <summary>Centres text between the top and bottom of the cell.</summary>
    public string MiddleAlign { get; set; } = "Middle Align";
    /// <summary>Aligns text to the bottom of the cell.</summary>
    public string BottomAlign { get; set; } = "Bottom Align";
    /// <summary>Wraps text in the cell.</summary>
    public string WrapText { get; set; } = "Wrap Text";
    /// <summary>Decrease Indent.</summary>
    public string DecreaseIndent { get; set; } = "Decrease Indent";
    /// <summary>Increase Indent.</summary>
    public string IncreaseIndent { get; set; } = "Increase Indent";
    /// <summary>The merge button's short label.</summary>
    public string Merge { get; set; } = "Merge";

    /// <summary>The borders split button's tooltip, before a preset has been picked.</summary>
    public string Borders { get; set; } = "Borders";
    /// <summary>Merge &amp; Center.</summary>
    public string MergeAndCenter { get; set; } = "Merge & Center";
    /// <summary>Merge Across.</summary>
    public string MergeAcross { get; set; } = "Merge Across";
    /// <summary>Merge Cells.</summary>
    public string MergeCells { get; set; } = "Merge Cells";
    /// <summary>Unmerge Cells.</summary>
    public string UnmergeCells { get; set; } = "Unmerge Cells";
    /// <summary>The number-format menu's label.</summary>
    public string Formats { get; set; } = "Formats";
    /// <summary>The number-format menu's tooltip and the phone's number-format sheet.</summary>
    public string NumberFormat { get; set; } = "Number Format";
    /// <summary>Percent Style.</summary>
    public string PercentStyle { get; set; } = "Percent Style";
    /// <summary>Decrease Decimal.</summary>
    public string DecreaseDecimal { get; set; } = "Decrease Decimal";
    /// <summary>Increase Decimal.</summary>
    public string IncreaseDecimal { get; set; } = "Increase Decimal";
    /// <summary>Opens Format Cells from the number-format menu.</summary>
    public string MoreNumberFormats { get; set; } = "More Number Formats...";
    /// <summary>Conditional Formatting.</summary>
    public string ConditionalFormatting { get; set; } = "Conditional Formatting";
    /// <summary>Format as Table.</summary>
    public string FormatAsTable { get; set; } = "Format as Table";
    /// <summary>Cell Styles.</summary>
    public string CellStyles { get; set; } = "Cell Styles";
    /// <summary>The Insert menu's tooltip in the Cells group.</summary>
    public string InsertCells { get; set; } = "Insert Cells";
    /// <summary>The Delete menu's tooltip in the Cells group.</summary>
    public string DeleteCells { get; set; } = "Delete Cells";
    /// <summary>The Format menu in the Cells group.</summary>
    public string Format { get; set; } = "Format";
    /// <summary>AutoSum.</summary>
    public string AutoSum { get; set; } = "AutoSum";
    /// <summary>The phone's AutoSum function sheet.</summary>
    public string AutoFunctionTitle { get; set; } = "Auto function";
    /// <summary>Opens Insert Function from the AutoSum menu.</summary>
    public string MoreFunctionsEllipsis { get; set; } = "More Functions...";
    /// <summary>The Fill menu, and the Format Cells tab and alignment.</summary>
    public string FillLabel { get; set; } = "Fill";
    /// <summary>The Clear menu and the clear-filter button.</summary>
    public string Clear { get; set; } = "Clear";
    /// <summary>Go To, and the Go To dialog.</summary>
    public string GoTo { get; set; } = "Go To";
    /// <summary>The Insert ▸ Table button's tooltip.</summary>
    public string CreateTableTooltip { get; set; } = "Create a table";
    /// <summary>An Insert ▸ Charts button's tooltip; {0} is the chart type.</summary>
    public string InsertChartOf { get; set; } = "Insert {0} Chart";
    /// <summary>Inserts a hyperlink.</summary>
    public string Link { get; set; } = "Link";
    /// <summary>The Insert ▸ Link button's tooltip.</summary>
    public string InsertLink { get; set; } = "Insert Link";
    /// <summary>Inserts a note; also the note dialog's text field.</summary>
    public string Note { get; set; } = "Note";
    /// <summary>New Note.</summary>
    public string NewNote { get; set; } = "New Note";
    /// <summary>Edit Note.</summary>
    public string EditNote { get; set; } = "Edit Note";
    /// <summary>Delete Note.</summary>
    public string DeleteNote { get; set; } = "Delete Note";
    /// <summary>Previous (note).</summary>
    public string Previous { get; set; } = "Previous";
    /// <summary>Previous Note.</summary>
    public string PreviousNote { get; set; } = "Previous Note";
    /// <summary>Next (note).</summary>
    public string Next { get; set; } = "Next";
    /// <summary>Next Note.</summary>
    public string NextNote { get; set; } = "Next Note";
    /// <summary>Show All Notes.</summary>
    public string ShowAllNotes { get; set; } = "Show All Notes";
    /// <summary>Insert Function, and its dialog.</summary>
    public string InsertFunction { get; set; } = "Insert Function";
    /// <summary>The More Functions menu.</summary>
    public string MoreFunctions { get; set; } = "More Functions";
    /// <summary>A function-category menu's tooltip; {0} is the category.</summary>
    public string CategoryFunctions { get; set; } = "{0} functions";
    /// <summary>Name Manager, and its dialog.</summary>
    public string NameManager { get; set; } = "Name Manager";
    /// <summary>Define Name.</summary>
    public string DefineName { get; set; } = "Define Name";
    /// <summary>The context menu's Define Name.</summary>
    public string DefineNameEllipsis { get; set; } = "Define Name...";
    /// <summary>Use in Formula.</summary>
    public string UseInFormula { get; set; } = "Use in Formula";
    /// <summary>The Use in Formula menu's tooltip.</summary>
    public string UseInFormulaTooltip { get; set; } = "Use a defined name in a formula";
    /// <summary>Use in Formula with no names in the workbook.</summary>
    public string NoNamesDefined { get; set; } = "(no names defined)";
    /// <summary>Opens the Name Manager from Use in Formula.</summary>
    public string PasteNames { get; set; } = "Paste Names...";
    /// <summary>Calculate Now.</summary>
    public string CalculateNow { get; set; } = "Calculate Now";
    /// <summary>Show Formulas.</summary>
    public string ShowFormulas { get; set; } = "Show Formulas";
    /// <summary>The Sort button and dialog.</summary>
    public string Sort { get; set; } = "Sort";
    /// <summary>Custom Sort.</summary>
    public string CustomSort { get; set; } = "Custom Sort";
    /// <summary>Opens the Sort dialog from a menu.</summary>
    public string CustomSortEllipsis { get; set; } = "Custom Sort...";
    /// <summary>Sort A to Z.</summary>
    public string SortAToZ { get; set; } = "Sort A to Z";
    /// <summary>Sort Z to A.</summary>
    public string SortZToA { get; set; } = "Sort Z to A";
    /// <summary>The Sort A to Z button's short label.</summary>
    public string AToZ { get; set; } = "A to Z";
    /// <summary>The Sort Z to A button's short label.</summary>
    public string ZToA { get; set; } = "Z to A";
    /// <summary>Filter, and the filter dialog's title.</summary>
    public string Filter { get; set; } = "Filter";
    /// <summary>Clear Filters.</summary>
    public string ClearFilters { get; set; } = "Clear Filters";
    /// <summary>Reapply (filters).</summary>
    public string Reapply { get; set; } = "Reapply";
    /// <summary>Reapply Filters.</summary>
    public string ReapplyFilters { get; set; } = "Reapply Filters";
    /// <summary>Data Validation, and its dialog.</summary>
    public string DataValidation { get; set; } = "Data Validation";
    /// <summary>Clear Validation.</summary>
    public string ClearValidation { get; set; } = "Clear Validation";
    /// <summary>The Gridlines toggle.</summary>
    public string Gridlines { get; set; } = "Gridlines";
    /// <summary>The Formula Bar toggle.</summary>
    public string FormulaBar { get; set; } = "Formula Bar";
    /// <summary>Zoom to 100%.</summary>
    public string ZoomTo100 { get; set; } = "Zoom to 100%";
    /// <summary>Zoom to Selection.</summary>
    public string ZoomToSelection { get; set; } = "Zoom to Selection";
    /// <summary>Freeze Panes.</summary>
    public string FreezePanes { get; set; } = "Freeze Panes";
    /// <summary>Freeze Top Row.</summary>
    public string FreezeTopRow { get; set; } = "Freeze Top Row";
    /// <summary>Freeze First Column.</summary>
    public string FreezeFirstColumn { get; set; } = "Freeze First Column";
    /// <summary>Unfreeze Panes.</summary>
    public string UnfreezePanes { get; set; } = "Unfreeze Panes";
    /// <summary>Format Cells, and its dialog.</summary>
    public string FormatCells { get; set; } = "Format Cells";
    /// <summary>Opens Format Cells from a menu.</summary>
    public string FormatCellsEllipsis { get; set; } = "Format Cells...";
    /// <summary>A group's dialog launcher; {0} is the Format Cells tab it opens.</summary>
    public string FormatCellsTab { get; set; } = "Format Cells: {0}";

    // ---- menus ----
    /// <summary>The borders menu's line-style submenu.</summary>
    public string LineStyle { get; set; } = "Line Style";
    /// <summary>The borders menu's line-colour submenu.</summary>
    public string LineColor { get; set; } = "Line Color";
    /// <summary>The automatic (theme) colour.</summary>
    public string Automatic { get; set; } = "Automatic";
    /// <summary>A dialog colour field's no-colour swatch.</summary>
    public string AutomaticOrNone { get; set; } = "Automatic / None";
    /// <summary>Conditional Formatting ▸ Highlight Cells Rules.</summary>
    public string HighlightCellsRules { get; set; } = "Highlight Cells Rules";
    /// <summary>Conditional Formatting ▸ Top/Bottom Rules.</summary>
    public string TopBottomRules { get; set; } = "Top/Bottom Rules";
    /// <summary>Conditional Formatting ▸ Data Bars.</summary>
    public string DataBars { get; set; } = "Data Bars";
    /// <summary>Conditional Formatting ▸ Color Scales.</summary>
    public string ColorScales { get; set; } = "Color Scales";
    /// <summary>Conditional Formatting ▸ Clear Rules.</summary>
    public string ClearRules { get; set; } = "Clear Rules";
    /// <summary>Clear Rules from Selected Cells.</summary>
    public string ClearRulesFromSelection { get; set; } = "Clear Rules from Selected Cells";
    /// <summary>Clear Rules from Entire Sheet.</summary>
    public string ClearRulesFromSheet { get; set; } = "Clear Rules from Entire Sheet";
    /// <summary>The light table styles.</summary>
    public string TableStyleLight { get; set; } = "Light";
    /// <summary>The medium table styles.</summary>
    public string TableStyleMedium { get; set; } = "Medium";
    /// <summary>The dark table styles.</summary>
    public string TableStyleDark { get; set; } = "Dark";
    /// <summary>A table style's name; {0} is its family (Light, Medium, Dark), {1} its number.</summary>
    public string TableStyleName { get; set; } = "Table Style {0} {1}";
    /// <summary>Convert to Range.</summary>
    public string ConvertToRange { get; set; } = "Convert to Range";
    /// <summary>Insert Sheet Rows.</summary>
    public string InsertSheetRows { get; set; } = "Insert Sheet Rows";
    /// <summary>Insert Sheet Columns.</summary>
    public string InsertSheetColumns { get; set; } = "Insert Sheet Columns";
    /// <summary>Insert Sheet.</summary>
    public string InsertSheet { get; set; } = "Insert Sheet";
    /// <summary>Delete Sheet Rows.</summary>
    public string DeleteSheetRows { get; set; } = "Delete Sheet Rows";
    /// <summary>Delete Sheet Columns.</summary>
    public string DeleteSheetColumns { get; set; } = "Delete Sheet Columns";
    /// <summary>Delete Sheet.</summary>
    public string DeleteSheet { get; set; } = "Delete Sheet";
    /// <summary>Opens the Row Height dialog.</summary>
    public string RowHeightEllipsis { get; set; } = "Row Height...";
    /// <summary>Opens the Column Width dialog.</summary>
    public string ColumnWidthEllipsis { get; set; } = "Column Width...";
    /// <summary>AutoFit Column Width.</summary>
    public string AutoFitColumnWidth { get; set; } = "AutoFit Column Width";
    /// <summary>The column-width presets submenu.</summary>
    public string DefaultWidth { get; set; } = "Default Width";
    /// <summary>A column-width preset; {0} is its name, {1} its width in pixels.</summary>
    public string ColumnWidthPreset { get; set; } = "{0}   {1} px";
    /// <summary>Hide Rows.</summary>
    public string HideRows { get; set; } = "Hide Rows";
    /// <summary>Hide Columns.</summary>
    public string HideColumns { get; set; } = "Hide Columns";
    /// <summary>Unhide Rows.</summary>
    public string UnhideRows { get; set; } = "Unhide Rows";
    /// <summary>Unhide Columns.</summary>
    public string UnhideColumns { get; set; } = "Unhide Columns";
    /// <summary>Fill ▸ Down.</summary>
    public string FillDown { get; set; } = "Down";
    /// <summary>Fill ▸ Right.</summary>
    public string FillRight { get; set; } = "Right";
    /// <summary>Clear All, and the Data Validation dialog's Clear All.</summary>
    public string ClearAll { get; set; } = "Clear All";
    /// <summary>Clear Formats.</summary>
    public string ClearFormats { get; set; } = "Clear Formats";
    /// <summary>Clear Contents.</summary>
    public string ClearContents { get; set; } = "Clear Contents";
    /// <summary>Clear Notes.</summary>
    public string ClearNotes { get; set; } = "Clear Notes";
    /// <summary>Clear Hyperlinks.</summary>
    public string ClearHyperlinks { get; set; } = "Clear Hyperlinks";
    /// <summary>The context menu's Insert submenu.</summary>
    public string InsertEllipsis { get; set; } = "Insert...";
    /// <summary>The context menu's Delete submenu.</summary>
    public string DeleteEllipsis { get; set; } = "Delete...";
    /// <summary>Hide (rows, columns or a sheet).</summary>
    public string Hide { get; set; } = "Hide";
    /// <summary>Unhide (rows or columns).</summary>
    public string Unhide { get; set; } = "Unhide";
    /// <summary>Filter by Selected Cell's Value.</summary>
    public string FilterBySelectedValue { get; set; } = "Filter by Selected Cell's Value";
    /// <summary>Delete Chart.</summary>
    public string DeleteChart { get; set; } = "Delete Chart";
    /// <summary>The context menu's Link.</summary>
    public string LinkEllipsis { get; set; } = "Link...";
    /// <summary>The context menu's Edit Hyperlink.</summary>
    public string EditHyperlinkEllipsis { get; set; } = "Edit Hyperlink...";
    /// <summary>Open Hyperlink.</summary>
    public string OpenHyperlink { get; set; } = "Open Hyperlink";
    /// <summary>Remove Hyperlink.</summary>
    public string RemoveHyperlink { get; set; } = "Remove Hyperlink";
    /// <summary>Opens a validated cell's list.</summary>
    public string PickFromList { get; set; } = "Pick From Drop-down List...";
    /// <summary>Leaves a submenu on a phone.</summary>
    public string BackItem { get; set; } = "< Back";

    // ---- sheet tabs ----
    /// <summary>The sheet tabs, and the sheet count in the document info.</summary>
    public string Sheets { get; set; } = "Sheets";
    /// <summary>The rename box on a sheet tab.</summary>
    public string SheetName { get; set; } = "Sheet name";
    /// <summary>The add-sheet button.</summary>
    public string AddSheet { get; set; } = "Add a sheet";
    /// <summary>The sheet menu button.</summary>
    public string SheetActions { get; set; } = "Sheet actions";
    /// <summary>The rename prompt's title.</summary>
    public string RenameSheet { get; set; } = "Rename sheet";
    /// <summary>Renames a sheet; {0} is its name.</summary>
    public string RenameSheetOf { get; set; } = "Rename “{0}”";
    /// <summary>Confirms deleting a sheet; {0} is its name.</summary>
    public string DeleteSheetConfirm { get; set; } = "Delete “{0}” and everything on it?";
    /// <summary>Moves a sheet left.</summary>
    public string MoveLeft { get; set; } = "Move left";
    /// <summary>Moves a sheet right.</summary>
    public string MoveRight { get; set; } = "Move right";
    /// <summary>The hidden sheets heading.</summary>
    public string HiddenSheets { get; set; } = "Hidden";
    /// <summary>Unhides a sheet; {0} is its name.</summary>
    public string ShowSheetOf { get; set; } = "Show “{0}”";

    // ---- formula bar and panes ----
    /// <summary>The name box's accessible name.</summary>
    public string NameBox { get; set; } = "Name box";

    /// <summary>The tag beside a defined name in the formula autocomplete list.</summary>
    public string NameTag { get; set; } = "name";
    /// <summary>The name box's tooltip.</summary>
    public string NameBoxHint { get; set; } = "Name box: a cell, a range or a name";
    /// <summary>The formula box, and the custom validation formula field.</summary>
    public string Formula { get; set; } = "Formula";
    /// <summary>A defined name in the formula autocomplete list.</summary>
    public string DefinedName { get; set; } = "Defined name";
    /// <summary>The formula hint; {0} is the function's signature, {1} the argument being typed.</summary>
    public string ArgumentOf { get; set; } = "{0}   (argument {1})";
    /// <summary>The comments pane with no notes.</summary>
    public string NoNotes { get; set; } = "No notes in this workbook. Add one from Review ▸ New Note or the right-click menu.";
    /// <summary>A note in the comments pane; {0} is its cell.</summary>
    public string GoToAddress { get; set; } = "Go to {0}";
    /// <summary>A note's accessible name; {0} is its cell, {1} its text.</summary>
    public string NoteAt { get; set; } = "Note at {0}: {1}";

    // ---- status bar, commands and info ----
    /// <summary>The status bar's mode when nothing is being typed.</summary>
    public string ModeReady { get; set; } = "Ready";
    /// <summary>The status bar's mode while a new value is typed.</summary>
    public string ModeEnter { get; set; } = "Enter";
    /// <summary>The status bar's mode while a cell's value is edited.</summary>
    public string ModeEdit { get; set; } = "Edit";
    /// <summary>The command search's New Workbook.</summary>
    public string NewWorkbook { get; set; } = "New Workbook";
    /// <summary>The command search's Export to PDF.</summary>
    public string ExportToPdf { get; set; } = "Export to PDF";
    /// <summary>The command search's Export to CSV.</summary>
    public string ExportToCsv { get; set; } = "Export to CSV";
    /// <summary>The command search's category for exports.</summary>
    public string FileExportCategory { get; set; } = "File › Export";
    /// <summary>The command search's Normal View.</summary>
    public string NormalViewCommand { get; set; } = "Normal View";
    /// <summary>A new workbook's name; {0} counts up from 1.</summary>
    public string NewWorkbookNameFormat { get; set; } = "Book{0}";
    /// <summary>The document info's count of populated cells.</summary>
    public string CellsWithData { get; set; } = "Cells with data";
    /// <summary>The document info's count of formulas.</summary>
    public string FormulasCount { get; set; } = "Formulas";

    // ---- engine defaults ----
    /// <summary>A new sheet's name; {0} is the first free number. Written into the file.</summary>
    public string DefaultSheetName { get; set; } = "Sheet{0}";
    /// <summary>A new table's name; {0} is the first free number. Written into the file, and used by formulas.</summary>
    public string TableNameFormat { get; set; } = "Table{0}";
    /// <summary>A new chart's name; {0} is its number. Written into the file.</summary>
    public string ChartNameFormat { get; set; } = "Chart {0}";
    /// <summary>A note's author when the device has no user name.</summary>
    public string DefaultNoteAuthor { get; set; } = "Author";
    /// <summary>Format as Table over an existing table.</summary>
    public string TableOverlap { get; set; } = "A table cannot overlap another table.";
    /// <summary>The title of Insert Chart's message.</summary>
    public string InsertChart { get; set; } = "Insert Chart";
    /// <summary>Insert Chart with nothing to chart.</summary>
    public string SelectDataToChart { get; set; } = "Select the data to chart first — a block of numbers, with labels in its first row or column if it has them.";
    /// <summary>A chart type the grid cannot draw.</summary>
    public string ChartNotPreviewable { get; set; } = "Chart (not previewable)";
    /// <summary>A chart with nothing to plot.</summary>
    public string NoChartData { get; set; } = "No data";
    /// <summary>Renaming a sheet to nothing.</summary>
    public string SheetNameRequired { get; set; } = "A sheet needs a name.";
    /// <summary>A sheet name past the limit; {0} is the limit.</summary>
    public string SheetNameTooLong { get; set; } = "A sheet name cannot be longer than {0} characters.";
    /// <summary>A sheet name with a reserved character; {0} lists them.</summary>
    public string SheetNameInvalidCharacters { get; set; } = "A sheet name cannot contain {0}";
    /// <summary>A sheet name with an apostrophe at an end.</summary>
    public string SheetNameApostrophe { get; set; } = "A sheet name cannot start or end with an apostrophe.";
    /// <summary>A reserved sheet name; {0} is the name.</summary>
    public string SheetNameReserved { get; set; } = "'{0}' is reserved by Excel.";
    /// <summary>A sheet name already used; {0} is the name.</summary>
    public string SheetNameTaken { get; set; } = "There is already a sheet called '{0}'.";

    // ---- number formats and functions ----
    /// <summary>The General number format and alignment.</summary>
    public string General { get; set; } = "General";
    /// <summary>The Currency number format.</summary>
    public string Currency { get; set; } = "Currency";
    /// <summary>The Percent number format.</summary>
    public string PercentFormat { get; set; } = "Percent";
    /// <summary>The Scientific number format.</summary>
    public string Scientific { get; set; } = "Scientific";
    /// <summary>The Date number format and validation type.</summary>
    public string Date { get; set; } = "Date";
    /// <summary>The Time number format and validation type.</summary>
    public string Time { get; set; } = "Time";
    /// <summary>The Text number format, validation's text field and the Text function category.</summary>
    public string Text { get; set; } = "Text";
    /// <summary>Format Cells' Percentage category.</summary>
    public string Percentage { get; set; } = "Percentage";
    /// <summary>Format Cells' Fraction category.</summary>
    public string Fraction { get; set; } = "Fraction";
    /// <summary>Custom (number format, zoom, validation).</summary>
    public string Custom { get; set; } = "Custom";
    /// <summary>AutoSum ▸ Sum.</summary>
    public string Sum { get; set; } = "Sum";
    /// <summary>AutoSum ▸ Average.</summary>
    public string Average { get; set; } = "Average";
    /// <summary>AutoSum ▸ Count numbers.</summary>
    public string CountNumbers { get; set; } = "Count numbers";
    /// <summary>AutoSum ▸ Minimum, and a validation range's lower bound.</summary>
    public string Minimum { get; set; } = "Minimum";
    /// <summary>AutoSum ▸ Maximum, and a validation range's upper bound.</summary>
    public string Maximum { get; set; } = "Maximum";
    /// <summary>An AutoSum menu line; {0} is the function's display name, {1} its formula name.</summary>
    public string AutoFunctionEntry { get; set; } = "{0}   {1}";
    /// <summary>The Financial function category.</summary>
    public string CategoryFinancial { get; set; } = "Financial";
    /// <summary>The Logical function category.</summary>
    public string CategoryLogical { get; set; } = "Logical";
    /// <summary>The Date &amp; Time function category.</summary>
    public string CategoryDateTime { get; set; } = "Date & Time";
    /// <summary>The Lookup &amp; Reference function category.</summary>
    public string CategoryLookup { get; set; } = "Lookup & Reference";
    /// <summary>The Math &amp; Trig function category.</summary>
    public string CategoryMath { get; set; } = "Math & Trig";
    /// <summary>The Statistical function category.</summary>
    public string CategoryStatistical { get; set; } = "Statistical";
    /// <summary>The Information function category, and the Information error style.</summary>
    public string CategoryInformation { get; set; } = "Information";
    /// <summary>The column chart's short name.</summary>
    public string ChartColumn { get; set; } = "Column";
    /// <summary>The bar chart's short name.</summary>
    public string ChartBar { get; set; } = "Bar";
    /// <summary>The line chart's short name.</summary>
    public string ChartLine { get; set; } = "Line";
    /// <summary>The pie chart's short name.</summary>
    public string ChartPie { get; set; } = "Pie";
    /// <summary>The area chart's short name.</summary>
    public string ChartArea { get; set; } = "Area";
    /// <summary>The column chart's full name.</summary>
    public string ChartClusteredColumn { get; set; } = "Clustered Column";
    /// <summary>The bar chart's full name.</summary>
    public string ChartClusteredBar { get; set; } = "Clustered Bar";

    // ---- dialogs: filter ----
    /// <summary>A choice that picks nothing.</summary>
    public string NoneOption { get; set; } = "(none)";
    /// <summary>Filter condition.</summary>
    public string FilterEquals { get; set; } = "equals";
    /// <summary>Filter condition.</summary>
    public string FilterDoesNotEqual { get; set; } = "does not equal";
    /// <summary>Filter condition.</summary>
    public string FilterContains { get; set; } = "contains";
    /// <summary>Filter condition.</summary>
    public string FilterDoesNotContain { get; set; } = "does not contain";
    /// <summary>Filter condition.</summary>
    public string FilterBeginsWith { get; set; } = "begins with";
    /// <summary>Filter condition.</summary>
    public string FilterEndsWith { get; set; } = "ends with";
    /// <summary>Filter condition.</summary>
    public string FilterGreaterThan { get; set; } = "is greater than";
    /// <summary>Filter condition.</summary>
    public string FilterGreaterThanOrEqual { get; set; } = "is greater than or equal to";
    /// <summary>Filter condition.</summary>
    public string FilterLessThan { get; set; } = "is less than";
    /// <summary>Filter condition.</summary>
    public string FilterLessThanOrEqual { get; set; } = "is less than or equal to";
    /// <summary>The blank cells in a filter's checklist.</summary>
    public string FilterBlanks { get; set; } = "(Blanks)";
    /// <summary>Ticks every value in a filter's checklist.</summary>
    public string FilterSelectAll { get; set; } = "(Select All)";
    /// <summary>The filter's checklist.</summary>
    public string FilterValues { get; set; } = "Values";
    /// <summary>The filter's condition field.</summary>
    public string FilterCondition { get; set; } = "Or show rows where the value";
    /// <summary>A value field.</summary>
    public string Value { get; set; } = "Value";
    /// <summary>The filter dialog's title; {0} is the column's header.</summary>
    public string FilterOf { get; set; } = "Filter: {0}";
    /// <summary>Clears a column's filter.</summary>
    public string ClearFilter { get; set; } = "Clear Filter";
    /// <summary>A filter with nothing ticked.</summary>
    public string SelectAtLeastOneValue { get; set; } = "Select at least one value.";

    // ---- dialogs: conditional formatting ----
    /// <summary>Greater Than.</summary>
    public string GreaterThan { get; set; } = "Greater Than";
    /// <summary>Less Than.</summary>
    public string LessThan { get; set; } = "Less Than";
    /// <summary>Between.</summary>
    public string Between { get; set; } = "Between";
    /// <summary>Equal To.</summary>
    public string EqualTo { get; set; } = "Equal To";
    /// <summary>Text That Contains.</summary>
    public string TextThatContains { get; set; } = "Text That Contains";
    /// <summary>Duplicate Values.</summary>
    public string DuplicateValues { get; set; } = "Duplicate Values";
    /// <summary>Top 10 Items.</summary>
    public string Top10Items { get; set; } = "Top 10 Items";
    /// <summary>Top 10%.</summary>
    public string Top10Percent { get; set; } = "Top 10%";
    /// <summary>Bottom 10 Items.</summary>
    public string Bottom10Items { get; set; } = "Bottom 10 Items";
    /// <summary>Bottom 10%.</summary>
    public string Bottom10Percent { get; set; } = "Bottom 10%";
    /// <summary>Above Average.</summary>
    public string AboveAverage { get; set; } = "Above Average";
    /// <summary>Below Average.</summary>
    public string BelowAverage { get; set; } = "Below Average";
    /// <summary>Greater Than's prompt.</summary>
    public string FormatGreaterThan { get; set; } = "Format cells that are GREATER THAN:";
    /// <summary>Less Than's prompt.</summary>
    public string FormatLessThan { get; set; } = "Format cells that are LESS THAN:";
    /// <summary>Equal To's prompt.</summary>
    public string FormatEqualTo { get; set; } = "Format cells that are EQUAL TO:";
    /// <summary>Between's prompt.</summary>
    public string FormatBetween { get; set; } = "Format cells that are BETWEEN:";
    /// <summary>Text That Contains' prompt.</summary>
    public string FormatTextContains { get; set; } = "Format cells that contain the text:";
    /// <summary>Duplicate Values' prompt.</summary>
    public string FormatThatContain { get; set; } = "Format cells that contain";
    /// <summary>The Duplicate Values rule's duplicate choice.</summary>
    public string DuplicateValue { get; set; } = "Duplicate";
    /// <summary>Unique (values).</summary>
    public string Unique { get; set; } = "Unique";
    /// <summary>Top 10's prompt.</summary>
    public string FormatRankTop { get; set; } = "Format cells that rank in the TOP:";
    /// <summary>Bottom 10's prompt.</summary>
    public string FormatRankBottom { get; set; } = "Format cells that rank in the BOTTOM:";
    /// <summary>The number of items in a Top/Bottom rule.</summary>
    public string Items { get; set; } = "Items";
    /// <summary>The percentage in a Top/Bottom rule.</summary>
    public string PercentLabel { get; set; } = "Percent";
    /// <summary>Above Average's prompt.</summary>
    public string FormatAboveAverage { get; set; } = "Format cells that are ABOVE AVERAGE for the selected range.";
    /// <summary>Below Average's prompt.</summary>
    public string FormatBelowAverage { get; set; } = "Format cells that are BELOW AVERAGE for the selected range.";
    /// <summary>The lower value of Between.</summary>
    public string From { get; set; } = "From";
    /// <summary>The upper value of Between.</summary>
    public string To { get; set; } = "To";
    /// <summary>The format a conditional rule applies.</summary>
    public string With { get; set; } = "with";
    /// <summary>A Top/Bottom rank out of range.</summary>
    public string EnterRank { get; set; } = "Enter a whole number between 1 and 1000.";
    /// <summary>A required value left empty.</summary>
    public string EnterValue { get; set; } = "Enter a value.";

    // ---- dialogs: data validation ----
    /// <summary>Validation type.</summary>
    public string AllowAnyValue { get; set; } = "Any value";
    /// <summary>Validation type.</summary>
    public string AllowWholeNumber { get; set; } = "Whole number";
    /// <summary>Validation type.</summary>
    public string AllowDecimal { get; set; } = "Decimal";
    /// <summary>Validation type.</summary>
    public string AllowList { get; set; } = "List";
    /// <summary>Validation type.</summary>
    public string AllowTextLength { get; set; } = "Text length";
    /// <summary>Validation operator.</summary>
    public string OpBetween { get; set; } = "between";
    /// <summary>Validation operator.</summary>
    public string OpNotBetween { get; set; } = "not between";
    /// <summary>Validation operator.</summary>
    public string OpEqualTo { get; set; } = "equal to";
    /// <summary>Validation operator.</summary>
    public string OpNotEqualTo { get; set; } = "not equal to";
    /// <summary>Validation operator.</summary>
    public string OpGreaterThan { get; set; } = "greater than";
    /// <summary>Validation operator.</summary>
    public string OpLessThan { get; set; } = "less than";
    /// <summary>Validation operator.</summary>
    public string OpGreaterThanOrEqual { get; set; } = "greater than or equal to";
    /// <summary>Validation operator.</summary>
    public string OpLessThanOrEqual { get; set; } = "less than or equal to";
    /// <summary>What a validation rule allows.</summary>
    public string Allow { get; set; } = "Allow";
    /// <summary>A list rule's items.</summary>
    public string Source { get; set; } = "Source";
    /// <summary>A list rule's example.</summary>
    public string SourcePlaceholder { get; set; } = "Red,Green,Blue or =$A$1:$A$5";
    /// <summary>Ignore blank.</summary>
    public string IgnoreBlank { get; set; } = "Ignore blank";
    /// <summary>In-cell dropdown.</summary>
    public string InCellDropdown { get; set; } = "In-cell dropdown";
    /// <summary>Show input message when cell is selected.</summary>
    public string ShowInputMessage { get; set; } = "Show input message when cell is selected";
    /// <summary>A title field.</summary>
    public string Title { get; set; } = "Title";
    /// <summary>The input message field.</summary>
    public string InputMessage { get; set; } = "Input message";
    /// <summary>Show error alert after invalid data is entered.</summary>
    public string ShowErrorAlert { get; set; } = "Show error alert after invalid data is entered";
    /// <summary>The error alert's style.</summary>
    public string Style { get; set; } = "Style";
    /// <summary>Error style.</summary>
    public string ErrorStop { get; set; } = "Stop";
    /// <summary>Error style.</summary>
    public string ErrorWarning { get; set; } = "Warning";
    /// <summary>The error message field.</summary>
    public string ErrorMessage { get; set; } = "Error message";
    /// <summary>The Settings tab.</summary>
    public string Settings { get; set; } = "Settings";
    /// <summary>The Input Message tab.</summary>
    public string InputMessageTab { get; set; } = "Input Message";
    /// <summary>The Error Alert tab.</summary>
    public string ErrorAlertTab { get; set; } = "Error Alert";
    /// <summary>A list rule with no items.</summary>
    public string EnterListItems { get; set; } = "Enter the list's items, separated by commas, or a reference to them.";
    /// <summary>A custom rule with no formula.</summary>
    public string EnterFormula { get; set; } = "Enter a formula.";
    /// <summary>A range rule with no upper bound.</summary>
    public string EnterMaximum { get; set; } = "Enter a maximum.";

    // ---- dialogs: hyperlink, note, names ----
    /// <summary>Link kind.</summary>
    public string LinkToFile { get; set; } = "Existing web page or file";
    /// <summary>Link kind.</summary>
    public string LinkToPlace { get; set; } = "Place in this document";
    /// <summary>Link kind, and the e-mail field.</summary>
    public string LinkToEmail { get; set; } = "E-mail address";
    /// <summary>The link kind field.</summary>
    public string LinkTo { get; set; } = "Link to";
    /// <summary>Text to display.</summary>
    public string TextToDisplay { get; set; } = "Text to display";
    /// <summary>Address.</summary>
    public string Address { get; set; } = "Address";
    /// <summary>Cell reference.</summary>
    public string CellReference { get; set; } = "Cell reference";
    /// <summary>The e-mail field's example.</summary>
    public string EmailPlaceholder { get; set; } = "someone@example.com";
    /// <summary>ScreenTip.</summary>
    public string ScreenTip { get; set; } = "ScreenTip";
    /// <summary>Remove Link.</summary>
    public string RemoveLink { get; set; } = "Remove Link";
    /// <summary>A link to an invalid place.</summary>
    public string EnterCellOrName { get; set; } = "Enter a cell reference or a defined name.";
    /// <summary>An e-mail link with no address.</summary>
    public string EnterEmail { get; set; } = "Enter an e-mail address.";
    /// <summary>A web link with no address.</summary>
    public string EnterAddress { get; set; } = "Enter an address.";
    /// <summary>The hyperlink dialog's title for a new link.</summary>
    public string InsertHyperlink { get; set; } = "Insert Hyperlink";
    /// <summary>The hyperlink dialog's title for an existing link.</summary>
    public string EditHyperlink { get; set; } = "Edit Hyperlink";
    /// <summary>Every function category.</summary>
    public string AllCategories { get; set; } = "All";
    /// <summary>The function list.</summary>
    public string SelectAFunction { get; set; } = "Select a function";
    /// <summary>The category field.</summary>
    public string OrSelectCategory { get; set; } = "Or select a category";
    /// <summary>The function search field.</summary>
    public string SearchForFunction { get; set; } = "Search for a function";
    /// <summary>The function search field's hint.</summary>
    public string SearchForFunctionPlaceholder { get; set; } = "Type a brief description of what you want to do";
    /// <summary>Insert Function with nothing picked.</summary>
    public string SelectFunctionError { get; set; } = "Select a function.";
    /// <summary>The Name Manager's list.</summary>
    public string Names { get; set; } = "Names";
    /// <summary>A name's workbook-wide scope.</summary>
    public string WorkbookScope { get; set; } = "Workbook";
    /// <summary>Name Manager ▸ New.</summary>
    public string NewEllipsis { get; set; } = "New...";
    /// <summary>Name Manager ▸ Edit.</summary>
    public string EditEllipsis { get; set; } = "Edit...";
    /// <summary>Edit with nothing picked.</summary>
    public string SelectNameToEdit { get; set; } = "Select a name to edit.";
    /// <summary>Delete with nothing picked.</summary>
    public string SelectNameToDelete { get; set; } = "Select a name to delete.";
    /// <summary>The define-name dialog's title.</summary>
    public string NewName { get; set; } = "New Name";
    /// <summary>The edit-name dialog's title.</summary>
    public string EditName { get; set; } = "Edit Name";
    /// <summary>A name field.</summary>
    public string Name { get; set; } = "Name";
    /// <summary>A name's scope.</summary>
    public string Scope { get; set; } = "Scope";
    /// <summary>A name's comment.</summary>
    public string Comment { get; set; } = "Comment";
    /// <summary>What a name refers to.</summary>
    public string RefersTo { get; set; } = "Refers to";
    /// <summary>A reference that does not parse.</summary>
    public string ReferenceNotValid { get; set; } = "The reference isn't valid.";
    /// <summary>A duplicate name; {0} is the name.</summary>
    public string NameExists { get; set; } = "The name '{0}' already exists. Enter a unique name.";

    // ---- dialogs: sizes, sort, table, go to, zoom ----
    /// <summary>The Row Height dialog.</summary>
    public string RowHeight { get; set; } = "Row Height";
    /// <summary>The row height field.</summary>
    public string RowHeightField { get; set; } = "Row height";
    /// <summary>A row height out of range.</summary>
    public string RowHeightRange { get; set; } = "Enter a height between 0 and 409 points.";
    /// <summary>The Column Width dialog.</summary>
    public string ColumnWidth { get; set; } = "Column Width";
    /// <summary>The column width field.</summary>
    public string ColumnWidthField { get; set; } = "Column width";
    /// <summary>A column width out of range.</summary>
    public string ColumnWidthRange { get; set; } = "Enter a width between 0 and 255 characters.";
    /// <summary>A column with no header; {0} is its letter.</summary>
    public string ColumnOf { get; set; } = "Column {0}";
    /// <summary>Sort order.</summary>
    public string SortAscendingOrder { get; set; } = "A to Z (Smallest to Largest)";
    /// <summary>Sort order.</summary>
    public string SortDescendingOrder { get; set; } = "Z to A (Largest to Smallest)";
    /// <summary>My data has headers.</summary>
    public string MyDataHasHeaders { get; set; } = "My data has headers";
    /// <summary>Sort by.</summary>
    public string SortBy { get; set; } = "Sort by";
    /// <summary>Order.</summary>
    public string Order { get; set; } = "Order";
    /// <summary>Then by.</summary>
    public string ThenBy { get; set; } = "Then by";
    /// <summary>The Create Table dialog.</summary>
    public string CreateTable { get; set; } = "Create Table";
    /// <summary>Create Table's range field.</summary>
    public string TableDataRange { get; set; } = "Where is the data for your table?";
    /// <summary>My table has headers.</summary>
    public string MyTableHasHeaders { get; set; } = "My table has headers";
    /// <summary>Go To's list of names.</summary>
    public string GoToField { get; set; } = "Go to";
    /// <summary>Go To's reference field.</summary>
    public string Reference { get; set; } = "Reference";
    /// <summary>Go To's reference example.</summary>
    public string ReferencePlaceholder { get; set; } = "A1, Sheet2!B5 or a name";
    /// <summary>Go To to a reference that does not exist.</summary>
    public string ReferenceInvalid { get; set; } = "Reference isn't valid.";
    /// <summary>Zoom ▸ Fit selection.</summary>
    public string FitSelection { get; set; } = "Fit selection";
    /// <summary>Zoom's magnification.</summary>
    public string Magnification { get; set; } = "Magnification";
    /// <summary>Zoom's custom percentage.</summary>
    public string CustomPercent { get; set; } = "Custom (%)";
    /// <summary>A zoom out of range.</summary>
    public string ZoomRange { get; set; } = "Enter a whole number between 10 and 400.";

    // ---- dialogs: format cells ----
    /// <summary>Horizontal alignment.</summary>
    public string Left { get; set; } = "Left";
    /// <summary>Horizontal alignment.</summary>
    public string Right { get; set; } = "Right";
    /// <summary>Horizontal alignment.</summary>
    public string CenterAcrossSelection { get; set; } = "Center Across Selection";
    /// <summary>Alignment.</summary>
    public string Distributed { get; set; } = "Distributed";
    /// <summary>Vertical alignment.</summary>
    public string Top { get; set; } = "Top";
    /// <summary>Vertical alignment.</summary>
    public string Bottom { get; set; } = "Bottom";
    /// <summary>A border preset that leaves the borders alone.</summary>
    public string Unchanged { get; set; } = "(unchanged)";
    /// <summary>No borders.</summary>
    public string NoneBorder { get; set; } = "None";
    /// <summary>Outline borders.</summary>
    public string Outline { get; set; } = "Outline";
    /// <summary>Inside borders.</summary>
    public string Inside { get; set; } = "Inside";
    /// <summary>Outline and inside borders.</summary>
    public string OutlineAndInside { get; set; } = "Outline and Inside";
    /// <summary>Line style.</summary>
    public string LineThin { get; set; } = "Thin";
    /// <summary>Line style.</summary>
    public string LineMedium { get; set; } = "Medium";
    /// <summary>Line style.</summary>
    public string LineThick { get; set; } = "Thick";
    /// <summary>Line style.</summary>
    public string LineDashed { get; set; } = "Dashed";
    /// <summary>Line style.</summary>
    public string LineDotted { get; set; } = "Dotted";
    /// <summary>Line style.</summary>
    public string LineDouble { get; set; } = "Double";
    /// <summary>Line style.</summary>
    public string LineHair { get; set; } = "Hair";
    /// <summary>The number category.</summary>
    public string Category { get; set; } = "Category";
    /// <summary>Decimal places.</summary>
    public string DecimalPlaces { get; set; } = "Decimal places";
    /// <summary>Use 1000 separator.</summary>
    public string UseThousandsSeparator { get; set; } = "Use 1000 separator (,)";
    /// <summary>A format's type.</summary>
    public string Type { get; set; } = "Type";
    /// <summary>Horizontal alignment.</summary>
    public string Horizontal { get; set; } = "Horizontal";
    /// <summary>Vertical alignment.</summary>
    public string Vertical { get; set; } = "Vertical";
    /// <summary>Indent.</summary>
    public string Indent { get; set; } = "Indent";
    /// <summary>Wrap text.</summary>
    public string WrapTextField { get; set; } = "Wrap text";
    /// <summary>Merge cells.</summary>
    public string MergeCellsField { get; set; } = "Merge cells";
    /// <summary>Font size.</summary>
    public string Size { get; set; } = "Size";
    /// <summary>A colour field.</summary>
    public string Color { get; set; } = "Color";
    /// <summary>Border presets.</summary>
    public string Presets { get; set; } = "Presets";
    /// <summary>Line style.</summary>
    public string LineStyleField { get; set; } = "Line style";
    /// <summary>Background color.</summary>
    public string BackgroundColor { get; set; } = "Background color";
    /// <summary>The Border tab.</summary>
    public string Border { get; set; } = "Border";
    /// <summary>A font size out of range.</summary>
    public string FontSizeRange { get; set; } = "Enter a font size between 1 and 409.";
    /// <summary>Format Cells' preview; {0} is the formatted value.</summary>
    public string Sample { get; set; } = "Sample: {0}";

    // ---- templates ----

    /// <summary>The Monthly budget template's name.</summary>
    public string TemplateBudget { get; set; } = "Monthly budget";
    /// <summary>The Monthly budget template's description.</summary>
    public string TemplateBudgetDescription { get; set; } = "Planned against actual spending, with the differences totalled";
    /// <summary>The Invoice template's name.</summary>
    public string TemplateInvoice { get; set; } = "Invoice";
    /// <summary>The Invoice template's description.</summary>
    public string TemplateInvoiceDescription { get; set; } = "Line items, subtotal, tax and amount due";
    /// <summary>The Weekly schedule template's name.</summary>
    public string TemplateSchedule { get; set; } = "Weekly schedule";
    /// <summary>The Weekly schedule template's description.</summary>
    public string TemplateScheduleDescription { get; set; } = "Half-hour slots from 8:00 to 17:00, Monday to Friday";
    /// <summary>The Personal template category.</summary>
    public string TemplateCategoryPersonal { get; set; } = "Personal";
    /// <summary>The Business template category.</summary>
    public string TemplateCategoryBusiness { get; set; } = "Business";
    /// <summary>The Planning template category.</summary>
    public string TemplateCategoryPlanning { get; set; } = "Planning";
}

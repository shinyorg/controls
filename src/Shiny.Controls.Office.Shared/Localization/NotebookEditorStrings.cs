namespace Shiny.Controls.Office;

/// <summary>
/// The words the OneNote-style editor (NotebookEditor, NotebookEditorView) shows on top of the shared <see cref="OfficeStrings"/> — its ribbon, menus, panes and the text its engine writes. English by default; set any of them to show it in another language.
/// </summary>
public class NotebookEditorStrings : OfficeStrings
{
    // ---- names written into a notebook ----

    /// <summary>The title of a notebook created from these strings.</summary>
    public string NewNotebookTitle { get; set; } = "Notebook";
    /// <summary>The first section of a new notebook, and the one that refills a notebook whose last section was deleted.</summary>
    public string FirstSectionTitle { get; set; } = "Section 1";
    /// <summary>A section added from the ribbon.</summary>
    public string NewSectionTitle { get; set; } = "New section";
    /// <summary>A page added from the ribbon, the page a new section starts with, and the name shown for a page without a title.</summary>
    public string UntitledPage { get; set; } = "Untitled page";

    // ---- ribbon tabs and groups ----

    /// <summary>The Draw tab.</summary>
    public string Draw { get; set; } = "Draw";
    /// <summary>The Arrange group.</summary>
    public string Arrange { get; set; } = "Arrange";
    /// <summary>The Tools group on the Draw tab.</summary>
    public string Tools { get; set; } = "Tools";
    /// <summary>The Pen group, and the pen tool.</summary>
    public string Pen { get; set; } = "Pen";
    /// <summary>The Eraser group, and the eraser tool.</summary>
    public string Eraser { get; set; } = "Eraser";
    /// <summary>The Show group on the View tab.</summary>
    public string Show { get; set; } = "Show";

    // ---- Home ----

    /// <summary>The text colour picker.</summary>
    public string TextColor { get; set; } = "Text colour";
    /// <summary>The highlight button.</summary>
    public string HighlightText { get; set; } = "Highlight text";
    /// <summary>Bulleted list.</summary>
    public string BulletedList { get; set; } = "Bulleted list";
    /// <summary>Numbered list.</summary>
    public string NumberedList { get; set; } = "Numbered list";
    /// <summary>Outdent.</summary>
    public string Outdent { get; set; } = "Outdent";
    /// <summary>Indent.</summary>
    public string Indent { get; set; } = "Indent";
    /// <summary>Bring to front.</summary>
    public string BringToFront { get; set; } = "Bring to front";
    /// <summary>Send to back.</summary>
    public string SendToBack { get; set; } = "Send to back";
    /// <summary>The Delete button's tooltip.</summary>
    public string DeleteSelection { get; set; } = "Delete the selection";

    // ---- Draw ----

    /// <summary>The select tool.</summary>
    public string Select { get; set; } = "Select";
    /// <summary>The lasso tool.</summary>
    public string LassoSelect { get; set; } = "Lasso select";
    /// <summary>The pan tool.</summary>
    public string Pan { get; set; } = "Pan";
    /// <summary>The highlighter tool.</summary>
    public string Highlighter { get; set; } = "Highlighter";
    /// <summary>The pen colour picker.</summary>
    public string PenColor { get; set; } = "Pen colour";
    /// <summary>The pen width picker's name.</summary>
    public string PenWidth { get; set; } = "Pen width";
    /// <summary>The finest pen width.</summary>
    public string NibFine { get; set; } = "Fine";
    /// <summary>The medium pen width.</summary>
    public string NibMedium { get; set; } = "Medium";
    /// <summary>The bold pen width.</summary>
    public string NibBold { get; set; } = "Bold";
    /// <summary>The widest pen width.</summary>
    public string NibMarker { get; set; } = "Marker";
    /// <summary>The eraser that removes whole strokes.</summary>
    public string EraseWholeStrokes { get; set; } = "Erase whole strokes";
    /// <summary>The eraser that cuts through a stroke.</summary>
    public string EraseThroughStroke { get; set; } = "Erase through a stroke";

    // ---- Insert ----

    /// <summary>The text box button's tooltip.</summary>
    public string AddTextContainer { get; set; } = "Add a text container";
    /// <summary>The text box button's label.</summary>
    public string TextBox { get; set; } = "Text box";
    /// <summary>The new page button's tooltip.</summary>
    public string AddPage { get; set; } = "Add a page";
    /// <summary>The new section button's tooltip.</summary>
    public string AddSection { get; set; } = "Add a section";
    /// <summary>The new page button's label.</summary>
    public string Page { get; set; } = "Page";
    /// <summary>The new section button's label.</summary>
    public string Section { get; set; } = "Section";

    // ---- View ----

    /// <summary>The actual size (100%) button.</summary>
    public string ActualSize { get; set; } = "Actual size";
    /// <summary>The page rule button; {0} is the current rule's name.</summary>
    public string PageRuleFormat { get; set; } = "Page rule — {0}";
    /// <summary>A page with no rule.</summary>
    public string RuleBlank { get; set; } = "blank";
    /// <summary>A lined page.</summary>
    public string RuleLined { get; set; } = "lined";
    /// <summary>A squared page.</summary>
    public string RuleGrid { get; set; } = "grid";
    /// <summary>A dotted page.</summary>
    public string RuleDots { get; set; } = "dots";
    /// <summary>The page list toggle.</summary>
    public string PageList { get; set; } = "Page list";
    /// <summary>How a page's last-modified date is written in the page list, a .NET date format under the current culture.</summary>
    public string PageDateFormat { get; set; } = "d MMM";

    // ---- status line ----

    /// <summary>The status line: {0} the page title, {1} the zoom percentage, {2} what the tool does, {3} the selection (empty, or <see cref="StatusSelection"/>).</summary>
    public string StatusFormat { get; set; } = "{0}  ·  {1}%  ·  {2}{3}";
    /// <summary>Appended to the status line when something is selected; {0} is the selection text.</summary>
    public string StatusSelection { get; set; } = "  ·  {0}";
    /// <summary>One item selected.</summary>
    public string OneItemSelected { get; set; } = "1 item selected";
    /// <summary>Several items selected; {0} is the count.</summary>
    public string ItemsSelected { get; set; } = "{0} items selected";
    /// <summary>The status hint for the pen.</summary>
    public string HintPen { get; set; } = "Pen — drag to draw";
    /// <summary>The status hint for the highlighter.</summary>
    public string HintHighlighter { get; set; } = "Highlighter — drag to mark";
    /// <summary>The status hint for the eraser.</summary>
    public string HintEraser { get; set; } = "Eraser — drag over ink to remove it";
    /// <summary>The status hint for the lasso.</summary>
    public string HintLasso { get; set; } = "Lasso — circle what you want to select";
    /// <summary>The status hint for panning.</summary>
    public string HintPan { get; set; } = "Pan — drag to move the page";
    /// <summary>The status hint for the text tool.</summary>
    public string HintText { get; set; } = "Text — click to start writing";
    /// <summary>The status hint for the shape tool.</summary>
    public string HintShape { get; set; } = "Shape — drag out the shape";
    /// <summary>The status hint while typing in a container.</summary>
    public string HintTyping { get; set; } = "Typing — Esc leaves the container";
    /// <summary>The status hint for the select tool.</summary>
    public string HintSelect { get; set; } = "Select — click to pick, double-click to write, drag empty space to marquee";

    // ---- rejected files ----

    /// <summary>Why a dropped file was not inserted: not an image.</summary>
    public string OnlyImagesOnPage { get; set; } = "Only images can be dropped onto a page.";
    /// <summary>Why a picked file was not inserted: not an image.</summary>
    public string NotAnEmbeddableImage { get; set; } = "That file is not an image the editor can embed.";
}

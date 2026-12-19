namespace Shiny.Controls.Office;

/// <summary>
/// The words the Office editors show that every one of them shares — the File button, the common
/// commands, dialog buttons and the window chrome (title bar, backstage, status bar, find bar).
/// English by default; set any of them to show the editors in another language. Each editor takes a
/// subclass of this (<c>DocumentEditorStrings</c>, <c>SpreadsheetStrings</c>, <c>SlideEditorStrings</c>,
/// <c>NotebookEditorStrings</c>) through its <c>Strings</c> property, which carries these plus its own.
/// </summary>
/// <remarks>
/// A value with <c>{0}</c> in it is a format string, filled with <see cref="string.Format(System.IFormatProvider, string, object[])"/>
/// under the current culture. Keyboard shortcuts (Ctrl+C) are not part of the text.
/// </remarks>
public partial class OfficeStrings
{
    // ---- dialog buttons ----

    /// <summary>A dialog's accept button.</summary>
    public string Ok { get; set; } = "OK";
    /// <summary>A dialog's cancel button.</summary>
    public string Cancel { get; set; } = "Cancel";
    /// <summary>Closes a dialog, pane or popup.</summary>
    public string Close { get; set; } = "Close";
    /// <summary>A dialog's apply button.</summary>
    public string Apply { get; set; } = "Apply";

    // ---- the ribbon's File button and the common tabs ----

    /// <summary>The ribbon's File (application) button.</summary>
    public string File { get; set; } = "File";
    /// <summary>The Home tab.</summary>
    public string Home { get; set; } = "Home";
    /// <summary>The Insert tab.</summary>
    public string Insert { get; set; } = "Insert";
    /// <summary>The Review tab.</summary>
    public string Review { get; set; } = "Review";
    /// <summary>The View tab.</summary>
    public string View { get; set; } = "View";
    /// <summary>The Shapes tab and the shapes gallery.</summary>
    public string Shapes { get; set; } = "Shapes";

    // ---- common commands ----

    /// <summary>Undo.</summary>
    public string Undo { get; set; } = "Undo";
    /// <summary>Redo.</summary>
    public string Redo { get; set; } = "Redo";
    /// <summary>Cut.</summary>
    public string Cut { get; set; } = "Cut";
    /// <summary>Copy.</summary>
    public string Copy { get; set; } = "Copy";
    /// <summary>Paste.</summary>
    public string Paste { get; set; } = "Paste";
    /// <summary>Delete.</summary>
    public string Delete { get; set; } = "Delete";
    /// <summary>Duplicate.</summary>
    public string Duplicate { get; set; } = "Duplicate";
    /// <summary>Select All.</summary>
    public string SelectAll { get; set; } = "Select All";
    /// <summary>Find.</summary>
    public string Find { get; set; } = "Find";
    /// <summary>Replace.</summary>
    public string Replace { get; set; } = "Replace";
    /// <summary>Bold.</summary>
    public string Bold { get; set; } = "Bold";
    /// <summary>Italic.</summary>
    public string Italic { get; set; } = "Italic";
    /// <summary>Underline.</summary>
    public string Underline { get; set; } = "Underline";
    /// <summary>Strikethrough.</summary>
    public string Strikethrough { get; set; } = "Strikethrough";
    /// <summary>Align Left.</summary>
    public string AlignLeft { get; set; } = "Align Left";
    /// <summary>Center.</summary>
    public string Center { get; set; } = "Center";
    /// <summary>Align Right.</summary>
    public string AlignRight { get; set; } = "Align Right";
    /// <summary>Justify.</summary>
    public string Justify { get; set; } = "Justify";
    /// <summary>Save.</summary>
    public string Save { get; set; } = "Save";
    /// <summary>Print.</summary>
    public string Print { get; set; } = "Print";
    /// <summary>Zoom.</summary>
    public string Zoom { get; set; } = "Zoom";
    /// <summary>Zoom in.</summary>
    public string ZoomIn { get; set; } = "Zoom in";
    /// <summary>Zoom out.</summary>
    public string ZoomOut { get; set; } = "Zoom out";

    // ---- common groups ----

    /// <summary>The Clipboard group.</summary>
    public string Clipboard { get; set; } = "Clipboard";
    /// <summary>The Font group.</summary>
    public string Font { get; set; } = "Font";
    /// <summary>The Paragraph group.</summary>
    public string Paragraph { get; set; } = "Paragraph";
    /// <summary>The Editing group.</summary>
    public string Editing { get; set; } = "Editing";

    // ---- the title bar ----
    /// <summary>The AutoSave switch's label.</summary>
    public string AutoSave { get; set; } = "AutoSave";
    /// <summary>The AutoSave switch's tooltip while on.</summary>
    public string AutoSaveOn { get; set; } = "AutoSave is on";
    /// <summary>The AutoSave switch's tooltip while off.</summary>
    public string AutoSaveOff { get; set; } = "AutoSave is off";
    /// <summary>The word inside a switch that is on.</summary>
    public string On { get; set; } = "On";
    /// <summary>The word inside a switch that is off.</summary>
    public string Off { get; set; } = "Off";
    /// <summary>The quick access toolbar's accessible name.</summary>
    public string QuickAccessToolbar { get; set; } = "Quick Access Toolbar";
    /// <summary>The document name button's accessible name and the rename dropdown's.</summary>
    public string DocumentNameAndLocation { get; set; } = "Document name and location";
    /// <summary>The rename box's label.</summary>
    public string FileName { get; set; } = "File name";
    /// <summary>The rename button.</summary>
    public string Rename { get; set; } = "Rename";
    /// <summary>Opens the folder the document is in.</summary>
    public string OpenFileLocation { get; set; } = "Open file location";
    /// <summary>Where a document that was never saved lives.</summary>
    public string NotSavedYet { get; set; } = "Not saved yet";
    /// <summary>The search button in the compact title bar.</summary>
    public string Search { get; set; } = "Search";
    /// <summary>The title bar's command search placeholder.</summary>
    public string SearchPlaceholder { get; set; } = "Search for tools, help, and more (Alt + Q)";
    /// <summary>The title bar's command search accessible name.</summary>
    public string SearchLabel { get; set; } = "Search for tools, help, and more";
    /// <summary>Shown when no command matches the search; {0} is the document noun (see DocumentNoun).</summary>
    public string NoCommandsMatch { get; set; } = "No commands match. Press Enter to search the {0}.";
    /// <summary>The help button.</summary>
    public string Help { get; set; } = "Help";
    /// <summary>The account (avatar) button.</summary>
    public string Account { get; set; } = "Account";

    // ---- what each app calls its file ----
    /// <summary>Word's file, inside a sentence.</summary>
    public string DocumentNoun { get; set; } = "document";
    /// <summary>Excel's file, inside a sentence.</summary>
    public string WorkbookNoun { get; set; } = "workbook";
    /// <summary>PowerPoint's file, inside a sentence.</summary>
    public string PresentationNoun { get; set; } = "presentation";
    /// <summary>OneNote's file, inside a sentence.</summary>
    public string NotebookNoun { get; set; } = "notebook";
    /// <summary>What an unsaved Word document is called.</summary>
    public string NewDocumentName { get; set; } = "Document1";
    /// <summary>What an unsaved workbook is called.</summary>
    public string NewWorkbookName { get; set; } = "Book1";
    /// <summary>What an unsaved presentation is called.</summary>
    public string NewPresentationName { get; set; } = "Presentation1";
    /// <summary>What an unsaved notebook is called.</summary>
    public string NewNotebookName { get; set; } = "Notebook1";
    /// <summary>The file name used when a document has no name.</summary>
    public string UntitledFileName { get; set; } = "Document";
    /// <summary>Where a file kept in the browser's own storage lives (Blazor).</summary>
    public string ThisBrowser { get; set; } = "This browser";

    // ---- save state ----
    /// <summary>The save status after a save.</summary>
    public string Saved { get; set; } = "Saved";
    /// <summary>The save status after a save to this device only.</summary>
    public string SavedLocally { get; set; } = "Saved locally";
    /// <summary>The save status while saving.</summary>
    public string Saving { get; set; } = "Saving…";
    /// <summary>The save status after an edit.</summary>
    public string UnsavedChanges { get; set; } = "Unsaved changes";
    /// <summary>The save status after a failed save.</summary>
    public string CouldNotSave { get; set; } = "Couldn't save";

    // ---- the backstage ----
    /// <summary>The backstage's back button.</summary>
    public string Back { get; set; } = "Back";
    /// <summary>The New page.</summary>
    public string New { get; set; } = "New";
    /// <summary>The Open page.</summary>
    public string Open { get; set; } = "Open";
    /// <summary>The Info page.</summary>
    public string Info { get; set; } = "Info";
    /// <summary>The Save As page.</summary>
    public string SaveAs { get; set; } = "Save As";
    /// <summary>The Export page.</summary>
    public string Export { get; set; } = "Export";
    /// <summary>The History page.</summary>
    public string History { get; set; } = "History";
    /// <summary>The Options page.</summary>
    public string Options { get; set; } = "Options";
    /// <summary>The Home page greeting before noon.</summary>
    public string GoodMorning { get; set; } = "Good morning";
    /// <summary>The Home page greeting in the afternoon.</summary>
    public string GoodAfternoon { get; set; } = "Good afternoon";
    /// <summary>The Home page greeting in the evening.</summary>
    public string GoodEvening { get; set; } = "Good evening";
    /// <summary>The Home page headline for Word.</summary>
    public string WordHeadline { get; set; } = "Good writing starts here.";
    /// <summary>The Home page headline for Excel.</summary>
    public string ExcelHeadline { get; set; } = "Good analysis starts here.";
    /// <summary>The Home page headline for PowerPoint.</summary>
    public string PowerPointHeadline { get; set; } = "Good storytelling starts here.";
    /// <summary>The Home page headline for OneNote.</summary>
    public string OneNoteHeadline { get; set; } = "Good note-taking starts here.";
    /// <summary>Word's blank template.</summary>
    public string BlankDocument { get; set; } = "Blank document";
    /// <summary>Excel's blank template.</summary>
    public string BlankWorkbook { get; set; } = "Blank workbook";
    /// <summary>PowerPoint's blank template.</summary>
    public string BlankPresentation { get; set; } = "Blank presentation";
    /// <summary>OneNote's blank template.</summary>
    public string BlankNotebook { get; set; } = "Blank notebook";
    /// <summary>The link from Home to the New page.</summary>
    public string MoreTemplates { get; set; } = "More templates";
    /// <summary>The recent files heading.</summary>
    public string Recent { get; set; } = "Recent";
    /// <summary>Shown when there are no recent files.</summary>
    public string NoRecentFiles { get; set; } = "No recent files yet. Files you open will show up here.";
    /// <summary>The Open page's browse card.</summary>
    public string Browse { get; set; } = "Browse";
    /// <summary>The browse card's second line; {0} is the document noun.</summary>
    public string BrowseDescription { get; set; } = "Open a {0} from this device";
    /// <summary>The file picker's title; {0} is the document noun.</summary>
    public string OpenPickerTitle { get; set; } = "Open a {0}";
    /// <summary>The Info page's protect card; {0} is the document noun, capitalised.</summary>
    public string ProtectTitle { get; set; } = "Protect {0}";
    /// <summary>The protect card's second line; {0} is the document noun.</summary>
    public string ProtectDescription { get; set; } = "Control what types of changes people can make to this {0}.";
    /// <summary>The Info page's inspect card; {0} is the document noun, capitalised.</summary>
    public string InspectTitle { get; set; } = "Inspect {0}";
    /// <summary>The inspect card's second line.</summary>
    public string InspectDescription { get; set; } = "Before publishing this file, be aware that it contains document properties and author's name.";
    /// <summary>The Info page's properties heading.</summary>
    public string Properties { get; set; } = "Properties";
    /// <summary>Shown when there are no document properties.</summary>
    public string NoProperties { get; set; } = "No properties yet.";
    /// <summary>The file size property.</summary>
    public string PropertySize { get; set; } = "Size";
    /// <summary>The title property.</summary>
    public string PropertyTitle { get; set; } = "Title";
    /// <summary>The created date property.</summary>
    public string PropertyCreated { get; set; } = "Created";
    /// <summary>The last modified date property.</summary>
    public string PropertyLastModified { get; set; } = "Last modified";
    /// <summary>The author property.</summary>
    public string PropertyAuthor { get; set; } = "Author";
    /// <summary>The location property.</summary>
    public string PropertyLocation { get; set; } = "Location";
    /// <summary>The Print card's second line; {0} is the document noun.</summary>
    public string PrintDescription { get; set; } = "Send the {0} to a printer";
    /// <summary>Shown on the Print page when there is no preview.</summary>
    public string NoPreview { get; set; } = "No preview available.";
    /// <summary>Shown on the History page when there are none; {0} is the document noun.</summary>
    public string NoHistory { get; set; } = "No earlier versions of this {0}.";
    /// <summary>The Options page's heading.</summary>
    public string PersonalizeOffice { get; set; } = "Personalize your copy of Office";
    /// <summary>The user name field.</summary>
    public string UserName { get; set; } = "User name";
    /// <summary>The user name field's placeholder.</summary>
    public string YourName { get; set; } = "Your name";
    /// <summary>The initials field.</summary>
    public string Initials { get; set; } = "Initials";
    /// <summary>The theme choice heading.</summary>
    public string OfficeTheme { get; set; } = "Office Theme";
    /// <summary>The theme choice that follows the system.</summary>
    public string UseSystemSetting { get; set; } = "Use system setting";
    /// <summary>The light theme choice.</summary>
    public string LightTheme { get; set; } = "Light";
    /// <summary>The dark theme choice.</summary>
    public string DarkTheme { get; set; } = "Dark";
    /// <summary>The AutoSave option.</summary>
    public string AutoSaveByDefault { get; set; } = "AutoSave files by default";
    /// <summary>When a recent file was opened less than a minute ago.</summary>
    public string JustNow { get; set; } = "Just now";
    /// <summary>When a recent file was opened minutes ago.</summary>
    public string MinutesAgo { get; set; } = "{0}m ago";
    /// <summary>When a recent file was opened hours ago today.</summary>
    public string HoursAgo { get; set; } = "{0}h ago";
    /// <summary>When a recent file was opened yesterday.</summary>
    public string Yesterday { get; set; } = "Yesterday";
    /// <summary>A file size in bytes.</summary>
    public string SizeBytes { get; set; } = "{0} bytes";
    /// <summary>A file size in kilobytes.</summary>
    public string SizeKilobytes { get; set; } = "{0} KB";
    /// <summary>A file size in megabytes.</summary>
    public string SizeMegabytes { get; set; } = "{0} MB";
    /// <summary>A file size in gigabytes.</summary>
    public string SizeGigabytes { get; set; } = "{0} GB";

    // ---- file formats (Save As and Export) ----
    /// <summary>The .docx format.</summary>
    public string WordDocumentFormat { get; set; } = "Word Document";
    /// <summary>.docx's description.</summary>
    public string WordDocumentFormatDescription { get; set; } = "The standard Word format, editable anywhere.";
    /// <summary>The .xlsx format.</summary>
    public string ExcelWorkbookFormat { get; set; } = "Excel Workbook";
    /// <summary>.xlsx's description.</summary>
    public string ExcelWorkbookFormatDescription { get; set; } = "The standard Excel format, with every sheet and formula.";
    /// <summary>The .pptx format.</summary>
    public string PowerPointFormat { get; set; } = "PowerPoint Presentation";
    /// <summary>.pptx's description.</summary>
    public string PowerPointFormatDescription { get; set; } = "The standard PowerPoint format, with every slide.";
    /// <summary>The notebook's own format.</summary>
    public string NotebookFormat { get; set; } = "Notebook";
    /// <summary>The notebook format's description.</summary>
    public string NotebookFormatDescription { get; set; } = "The notebook's own format.";
    /// <summary>The PDF format.</summary>
    public string PdfFormat { get; set; } = "PDF";
    /// <summary>PDF's description.</summary>
    public string PdfFormatDescription { get; set; } = "Fixed layout that looks the same everywhere and cannot be edited easily.";
    /// <summary>The .txt format.</summary>
    public string PlainTextFormat { get; set; } = "Plain Text";
    /// <summary>.txt's description.</summary>
    public string PlainTextFormatDescription { get; set; } = "Just the words, with no formatting.";
    /// <summary>The .html format.</summary>
    public string WebPageFormat { get; set; } = "Web Page";
    /// <summary>.html's description.</summary>
    public string WebPageFormatDescription { get; set; } = "A page that opens in any browser.";
    /// <summary>The .csv format.</summary>
    public string CsvFormat { get; set; } = "CSV (Comma delimited)";
    /// <summary>.csv's description.</summary>
    public string CsvFormatDescription { get; set; } = "The current sheet's values, one row per line.";
    /// <summary>The .png format.</summary>
    public string PngFormat { get; set; } = "PNG Image";
    /// <summary>.png's description.</summary>
    public string PngFormatDescription { get; set; } = "The current slide as a picture.";
    /// <summary>The .jpg format.</summary>
    public string JpegFormat { get; set; } = "JPEG Image";
    /// <summary>.jpg's description.</summary>
    public string JpegFormatDescription { get; set; } = "The current slide as a compressed picture.";

    // ---- the status bar and ribbon actions ----
    /// <summary>The status bar's focus mode button.</summary>
    public string Focus { get; set; } = "Focus";
    /// <summary>The button that leaves focus mode.</summary>
    public string ExitFocus { get; set; } = "Exit Focus";
    /// <summary>The view mode buttons' accessible name.</summary>
    public string Views { get; set; } = "Views";
    /// <summary>The zoom percentage button's accessible name.</summary>
    public string ZoomLevel { get; set; } = "Zoom level";
    /// <summary>PowerPoint's fit-to-window button.</summary>
    public string FitSlideToWindow { get; set; } = "Fit slide to current window";
    /// <summary>Word's read mode view.</summary>
    public string ReadMode { get; set; } = "Read Mode";
    /// <summary>Word's print layout view.</summary>
    public string PrintLayout { get; set; } = "Print Layout";
    /// <summary>Word's web layout view.</summary>
    public string WebLayout { get; set; } = "Web Layout";
    /// <summary>Excel's and PowerPoint's normal view.</summary>
    public string NormalView { get; set; } = "Normal";
    /// <summary>Excel's page layout view.</summary>
    public string PageLayout { get; set; } = "Page Layout";
    /// <summary>Excel's page break preview.</summary>
    public string PageBreakPreview { get; set; } = "Page Break Preview";
    /// <summary>PowerPoint's slide sorter view.</summary>
    public string SlideSorter { get; set; } = "Slide Sorter";
    /// <summary>PowerPoint's reading view.</summary>
    public string ReadingView { get; set; } = "Reading View";
    /// <summary>The page segment.</summary>
    public string PageOfPages { get; set; } = "Page {0} of {1}";
    /// <summary>The slide segment.</summary>
    public string SlideOfSlides { get; set; } = "Slide {0} of {1}";
    /// <summary>The word count for one word.</summary>
    public string OneWord { get; set; } = "1 word";
    /// <summary>The word count.</summary>
    public string WordCount { get; set; } = "{0} words";
    /// <summary>The word count while text is selected.</summary>
    public string SelectedWordCount { get; set; } = "{0} of {1} words";
    /// <summary>The character count for one character.</summary>
    public string OneCharacter { get; set; } = "1 character";
    /// <summary>The character count.</summary>
    public string CharacterCount { get; set; } = "{0} characters";
    /// <summary>Excel's selection summary when nothing is a number.</summary>
    public string CountAggregate { get; set; } = "Count: {0}";
    /// <summary>Excel's selection summary.</summary>
    public string Aggregates { get; set; } = "Average: {0}  Count: {1}  Sum: {2}";
    /// <summary>The comments button.</summary>
    public string Comments { get; set; } = "Comments";
    /// <summary>The share button.</summary>
    public string Share { get; set; } = "Share";
    /// <summary>The mode dropdown's accessible name.</summary>
    public string EditingMode { get; set; } = "Editing mode";
    /// <summary>The editing mode.</summary>
    public string ModeEditing { get; set; } = "Editing";
    /// <summary>The reviewing mode.</summary>
    public string ModeReviewing { get; set; } = "Reviewing";
    /// <summary>The viewing mode.</summary>
    public string ModeViewing { get; set; } = "Viewing";
    /// <summary>The editing mode's description.</summary>
    public string ModeEditingDescription { get; set; } = "Edit document directly";
    /// <summary>The reviewing mode's description.</summary>
    public string ModeReviewingDescription { get; set; } = "Edits become suggestions";
    /// <summary>The viewing mode's description.</summary>
    public string ModeViewingDescription { get; set; } = "Read or print final document";

    // ---- the zoom dialog ----
    /// <summary>The presets' accessible name.</summary>
    public string ZoomTo { get; set; } = "Zoom to";
    /// <summary>The custom percentage label.</summary>
    public string Percent { get; set; } = "Percent:";
    /// <summary>Before the preview percentage.</summary>
    public string ZoomWillBe { get; set; } = "Zoom will be";
    /// <summary>Fit the page's width.</summary>
    public string PageWidth { get; set; } = "Page width";
    /// <summary>Fit the text's width.</summary>
    public string TextWidth { get; set; } = "Text width";
    /// <summary>Fit the whole page.</summary>
    public string WholePage { get; set; } = "Whole page";

    // ---- the navigation pane ----
    /// <summary>The navigation pane's title.</summary>
    public string Navigation { get; set; } = "Navigation";
    /// <summary>The navigation pane's search placeholder.</summary>
    public string SearchDocument { get; set; } = "Search document";
    /// <summary>The headings tab.</summary>
    public string Headings { get; set; } = "Headings";
    /// <summary>The pages tab.</summary>
    public string Pages { get; set; } = "Pages";
    /// <summary>The results tab.</summary>
    public string Results { get; set; } = "Results";
    /// <summary>Expands a heading.</summary>
    public string Expand { get; set; } = "Expand";
    /// <summary>Collapses a heading.</summary>
    public string Collapse { get; set; } = "Collapse";
    /// <summary>Expands or collapses a heading.</summary>
    public string ExpandOrCollapse { get; set; } = "Expand or collapse";
    /// <summary>Shown on the results tab before a search.</summary>
    public string SearchHint { get; set; } = "Search for text in your document.";
    /// <summary>Shown on the headings tab when the document has no headings.</summary>
    public string NoHeadings { get; set; } = "Create an interactive outline of your document. Apply heading styles to the headings in your document and they will appear here.";
    /// <summary>No search results.</summary>
    public string NoResults { get; set; } = "No results";
    /// <summary>One search result.</summary>
    public string OneResult { get; set; } = "1 result";
    /// <summary>The search result count.</summary>
    public string ResultCount { get; set; } = "{0} results";
    /// <summary>The page a result is on.</summary>
    public string PageNumber { get; set; } = "Page {0}";

    // ---- the ruler ----
    /// <summary>The horizontal ruler's accessible name.</summary>
    public string Ruler { get; set; } = "Ruler";
    /// <summary>The vertical ruler's accessible name.</summary>
    public string VerticalRuler { get; set; } = "Vertical ruler";
    /// <summary>The vertical ruler's description.</summary>
    public string RulerMargins { get; set; } = "Top margin {0}, bottom margin {1}";
    /// <summary>The horizontal ruler's description.</summary>
    public string RulerIndents { get; set; } = "Left indent {0}, first line {1}, right indent {2}";
    /// <summary>A length in centimetres.</summary>
    public string Centimeters { get; set; } = "{0} cm";
    /// <summary>A length in inches.</summary>
    public string Inches { get; set; } = "{0}\"";
    /// <summary>The left tab stop.</summary>
    public string LeftTab { get; set; } = "Left Tab";
    /// <summary>The centre tab stop.</summary>
    public string CenterTab { get; set; } = "Center Tab";
    /// <summary>The right tab stop.</summary>
    public string RightTab { get; set; } = "Right Tab";
    /// <summary>The decimal tab stop.</summary>
    public string DecimalTab { get; set; } = "Decimal Tab";
    /// <summary>The tab stop selector's tooltip; {0} is the tab stop's name.</summary>
    public string ClickToChange { get; set; } = "{0} — click to change";

    // ---- the style gallery ----
    /// <summary>The style gallery's button.</summary>
    public string Styles { get; set; } = "Styles";
    /// <summary>Opens the full style gallery.</summary>
    public string MoreStyles { get; set; } = "More styles";
    /// <summary>The Normal style.</summary>
    public string StyleNormal { get; set; } = "Normal";
    /// <summary>The No Spacing style.</summary>
    public string StyleNoSpacing { get; set; } = "No Spacing";
    /// <summary>The Heading 1 style.</summary>
    public string StyleHeading1 { get; set; } = "Heading 1";
    /// <summary>The Heading 2 style.</summary>
    public string StyleHeading2 { get; set; } = "Heading 2";
    /// <summary>The Heading 3 style.</summary>
    public string StyleHeading3 { get; set; } = "Heading 3";
    /// <summary>The Title style.</summary>
    public string StyleTitle { get; set; } = "Title";
    /// <summary>The Subtitle style.</summary>
    public string StyleSubtitle { get; set; } = "Subtitle";
    /// <summary>The Subtle Emphasis style.</summary>
    public string StyleSubtleEmphasis { get; set; } = "Subtle Em...";
    /// <summary>The Emphasis style.</summary>
    public string StyleEmphasis { get; set; } = "Emphasis";
    /// <summary>The Intense Emphasis style.</summary>
    public string StyleIntenseEmphasis { get; set; } = "Intense E...";
    /// <summary>The Strong style.</summary>
    public string StyleStrong { get; set; } = "Strong";
    /// <summary>The Quote style.</summary>
    public string StyleQuote { get; set; } = "Quote";
    /// <summary>The Intense Quote style.</summary>
    public string StyleIntenseQuote { get; set; } = "Intense Q...";
    /// <summary>The List Paragraph style.</summary>
    public string StyleListParagraph { get; set; } = "List Para...";

    // ---- the find bar ----
    /// <summary>Steps back to the previous match.</summary>
    public string PreviousMatch { get; set; } = "Previous match";
    /// <summary>Steps on to the next match.</summary>
    public string NextMatch { get; set; } = "Next match";
    /// <summary>The match count's spoken text before a search.</summary>
    public string NoSearch { get; set; } = "No search";
    /// <summary>The match count's spoken text when nothing matched.</summary>
    public string NoMatches { get; set; } = "No matches";
    /// <summary>The match count's spoken text.</summary>
    public string MatchOf { get; set; } = "Match {0} of {1}";

    // ---- insert menus, shapes, highlight, watermark and margins ----
    /// <summary>The shape picker's title.</summary>
    public string Shape { get; set; } = "Shape";
    /// <summary>Insert a table.</summary>
    public string Table { get; set; } = "Table";
    /// <summary>Insert a picture.</summary>
    public string Picture { get; set; } = "Picture";
    /// <summary>The table size picker's title.</summary>
    public string TableSize { get; set; } = "Table size";
    /// <summary>The table grid's caption before a size is hovered.</summary>
    public string InsertTable { get; set; } = "Insert table";
    /// <summary>A table size, rows by columns.</summary>
    public string TableDimensions { get; set; } = "{0} × {1}";
    /// <summary>The Shapes tab's rectangles group.</summary>
    public string ShapeGroupRectangles { get; set; } = "Rectangles";
    /// <summary>The Shapes tab's basic shapes group.</summary>
    public string ShapeGroupBasic { get; set; } = "Basic";
    /// <summary>The Shapes tab's arrows group.</summary>
    public string ShapeGroupArrows { get; set; } = "Arrows";
    /// <summary>A shape name.</summary>
    public string ShapeRectangle { get; set; } = "Rectangle";
    /// <summary>A shape name.</summary>
    public string ShapeRoundedRectangle { get; set; } = "Rounded rectangle";
    /// <summary>A shape name.</summary>
    public string ShapeEllipse { get; set; } = "Ellipse";
    /// <summary>A shape name.</summary>
    public string ShapeTriangle { get; set; } = "Triangle";
    /// <summary>A shape name.</summary>
    public string ShapeRightTriangle { get; set; } = "Right triangle";
    /// <summary>A shape name.</summary>
    public string ShapeDiamond { get; set; } = "Diamond";
    /// <summary>A shape name.</summary>
    public string ShapePentagon { get; set; } = "Pentagon";
    /// <summary>A shape name.</summary>
    public string ShapeHexagon { get; set; } = "Hexagon";
    /// <summary>A shape name.</summary>
    public string ShapeStar { get; set; } = "Star";
    /// <summary>A shape name.</summary>
    public string ShapeRightArrow { get; set; } = "Right arrow";
    /// <summary>A shape name.</summary>
    public string ShapeLeftArrow { get; set; } = "Left arrow";
    /// <summary>A shape name.</summary>
    public string ShapeUpArrow { get; set; } = "Up arrow";
    /// <summary>A shape name.</summary>
    public string ShapeDownArrow { get; set; } = "Down arrow";
    /// <summary>A shape name.</summary>
    public string ShapeChevron { get; set; } = "Chevron";
    /// <summary>A shape name.</summary>
    public string ShapeParallelogram { get; set; } = "Parallelogram";
    /// <summary>A shape name.</summary>
    public string ShapeTrapezoid { get; set; } = "Trapezoid";
    /// <summary>A shape name.</summary>
    public string ShapePlus { get; set; } = "Plus";
    /// <summary>A shape name.</summary>
    public string ShapeCylinder { get; set; } = "Cylinder";
    /// <summary>A shape name.</summary>
    public string ShapeCloud { get; set; } = "Cloud";
    /// <summary>A shape name.</summary>
    public string ShapeLine { get; set; } = "Line";
    /// <summary>The highlight button.</summary>
    public string Highlight { get; set; } = "Highlight";
    /// <summary>The highlight button with its colour's name.</summary>
    public string HighlightWithColor { get; set; } = "Highlight ({0})";
    /// <summary>The highlight colour menu.</summary>
    public string HighlightColors { get; set; } = "Highlight colours";
    /// <summary>Removes the highlight.</summary>
    public string NoColor { get; set; } = "No colour";
    /// <summary>A colour that is not in the palette.</summary>
    public string CustomColor { get; set; } = "Custom";
    /// <summary>A highlight colour.</summary>
    public string HighlightYellow { get; set; } = "Yellow";
    /// <summary>A highlight colour.</summary>
    public string HighlightBrightGreen { get; set; } = "Bright Green";
    /// <summary>A highlight colour.</summary>
    public string HighlightTurquoise { get; set; } = "Turquoise";
    /// <summary>A highlight colour.</summary>
    public string HighlightPink { get; set; } = "Pink";
    /// <summary>A highlight colour.</summary>
    public string HighlightBlue { get; set; } = "Blue";
    /// <summary>A highlight colour.</summary>
    public string HighlightRed { get; set; } = "Red";
    /// <summary>A highlight colour.</summary>
    public string HighlightDarkBlue { get; set; } = "Dark Blue";
    /// <summary>A highlight colour.</summary>
    public string HighlightTeal { get; set; } = "Teal";
    /// <summary>A highlight colour.</summary>
    public string HighlightGreen { get; set; } = "Green";
    /// <summary>A highlight colour.</summary>
    public string HighlightViolet { get; set; } = "Violet";
    /// <summary>A highlight colour.</summary>
    public string HighlightDarkRed { get; set; } = "Dark Red";
    /// <summary>A highlight colour.</summary>
    public string HighlightDarkYellow { get; set; } = "Dark Yellow";
    /// <summary>A highlight colour.</summary>
    public string HighlightGray50 { get; set; } = "Grey 50%";
    /// <summary>A highlight colour.</summary>
    public string HighlightGray25 { get; set; } = "Grey 25%";
    /// <summary>A highlight colour.</summary>
    public string HighlightBlack { get; set; } = "Black";
    /// <summary>A highlight colour.</summary>
    public string HighlightWhite { get; set; } = "White";
    /// <summary>The watermark button.</summary>
    public string Watermark { get; set; } = "Watermark";
    /// <summary>Removes the watermark.</summary>
    public string RemoveWatermark { get; set; } = "Remove watermark";
    /// <summary>The page margins menu.</summary>
    public string PageMargins { get; set; } = "Page margins";
    /// <summary>The Normal margins preset.</summary>
    public string MarginsNormal { get; set; } = "Normal";
    /// <summary>The Normal margins preset's measurements.</summary>
    public string MarginsNormalDescription { get; set; } = "1\" all round";
    /// <summary>The Narrow margins preset.</summary>
    public string MarginsNarrow { get; set; } = "Narrow";
    /// <summary>The Narrow margins preset's measurements.</summary>
    public string MarginsNarrowDescription { get; set; } = "0.5\" all round";
    /// <summary>The Moderate margins preset.</summary>
    public string MarginsModerate { get; set; } = "Moderate";
    /// <summary>The Moderate margins preset's measurements.</summary>
    public string MarginsModerateDescription { get; set; } = "1\" top and bottom, 0.75\" sides";
    /// <summary>The Wide margins preset.</summary>
    public string MarginsWide { get; set; } = "Wide";
    /// <summary>The Wide margins preset's measurements.</summary>
    public string MarginsWideDescription { get; set; } = "1\" top and bottom, 2\" sides";

    // ---- picking and dropping pictures ----
    /// <summary>The picture source sheet's title (MAUI).</summary>
    public string AddAPicture { get; set; } = "Add a picture";
    /// <summary>Takes a photo for a picture (MAUI).</summary>
    public string TakePhoto { get; set; } = "Take Photo";
    /// <summary>Picks a picture from the photo library (MAUI).</summary>
    public string PhotoLibrary { get; set; } = "Photo Library";
    /// <summary>Picks a picture file (MAUI).</summary>
    public string BrowseFiles { get; set; } = "Browse Files";
    /// <summary>The picture file picker's title (MAUI).</summary>
    public string ChooseAPicture { get; set; } = "Choose a picture";
    /// <summary>A dropped or picked file that is not an image.</summary>
    public string NotAnImageToInsert { get; set; } = "That file is not an image the editor can insert.";
    /// <summary>A watermark file that is not an image.</summary>
    public string NotAnImageToUse { get; set; } = "That file is not an image the editor can use.";
    /// <summary>A picture in a format OOXML cannot hold.</summary>
    public string UnsupportedPictureFormat { get; set; } = "That picture is in a format a document cannot store.";
    /// <summary>A picture over the size limit.</summary>
    public string FileTooLargeToEmbed { get; set; } = "The file is too large to embed.";
    /// <summary>A watermark picture over the size limit.</summary>
    public string FileTooLargeToUse { get; set; } = "The file is too large to use.";
}

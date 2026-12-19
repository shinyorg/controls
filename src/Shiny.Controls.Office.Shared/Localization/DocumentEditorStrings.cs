namespace Shiny.Controls.Office;

/// <summary>
/// The words the Word editor (DocumentEditor, DocumentEditorView) shows on top of the shared
/// <see cref="OfficeStrings"/> — its ribbon, menus, dialogs, panes and the text its engine writes into a
/// document (a page number's "Page 1 of 3", a table of contents' heading). English by default; set any of
/// them to show it in another language.
/// </summary>
/// <remarks>
/// A value with <c>{0}</c> in it is a format string, filled under the current culture. Some members are
/// used by one host only, where the MAUI and Blazor ribbons word a button differently (a short label on a
/// small MAUI button, say).
/// </remarks>
public class DocumentEditorStrings : OfficeStrings
{
    // ---- tabs ----

    /// <summary>The Design tab.</summary>
    public string Design { get; set; } = "Design";
    /// <summary>The Layout tab.</summary>
    public string Layout { get; set; } = "Layout";
    /// <summary>The References tab.</summary>
    public string References { get; set; } = "References";
    /// <summary>The heading over the contextual Table tab.</summary>
    public string TableTools { get; set; } = "Table Tools";

    // ---- groups ----

    /// <summary>The Tables &amp; Illustrations group.</summary>
    public string TablesAndIllustrations { get; set; } = "Tables & Illustrations";
    /// <summary>The Tables group.</summary>
    public string Tables { get; set; } = "Tables";
    /// <summary>The Illustrations group.</summary>
    public string Illustrations { get; set; } = "Illustrations";
    /// <summary>The Links group.</summary>
    public string Links { get; set; } = "Links";
    /// <summary>The Header &amp; Footer group.</summary>
    public string HeaderAndFooter { get; set; } = "Header & Footer";
    /// <summary>The Text group.</summary>
    public string TextGroup { get; set; } = "Text";
    /// <summary>The Symbols group.</summary>
    public string Symbols { get; set; } = "Symbols";
    /// <summary>The Page Background group.</summary>
    public string PageBackground { get; set; } = "Page Background";
    /// <summary>The Page Setup group.</summary>
    public string PageSetup { get; set; } = "Page Setup";
    /// <summary>The Table of Contents group and button.</summary>
    public string TableOfContents { get; set; } = "Table of Contents";
    /// <summary>The Footnotes group.</summary>
    public string Footnotes { get; set; } = "Footnotes";
    /// <summary>The Proofing group.</summary>
    public string Proofing { get; set; } = "Proofing";
    /// <summary>The Tracking group.</summary>
    public string Tracking { get; set; } = "Tracking";
    /// <summary>The Changes group.</summary>
    public string Changes { get; set; } = "Changes";
    /// <summary>The Show group, and the short Show Comments label.</summary>
    public string Show { get; set; } = "Show";
    /// <summary>The Rows &amp; Columns group.</summary>
    public string RowsAndColumns { get; set; } = "Rows & Columns";
    /// <summary>The Merge group.</summary>
    public string Merge { get; set; } = "Merge";

    // ---- Home ----

    /// <summary>Format Painter.</summary>
    public string FormatPainter { get; set; } = "Format Painter";
    /// <summary>The Format Painter button while the brush is loaded.</summary>
    public string FormatPainterPainting { get; set; } = "Painting…";
    /// <summary>What Format Painter does.</summary>
    public string FormatPainterDescription { get; set; } = "Pick up the formatting here, then select text to paint it. Esc stops.";
    /// <summary>Paste's menu: keep the source formatting.</summary>
    public string PasteKeepSourceFormatting { get; set; } = "Paste (Keep Source Formatting)";
    /// <summary>Paste's menu: text only.</summary>
    public string PasteTextOnly { get; set; } = "Paste Text Only";
    /// <summary>Paste's menu on MAUI: keep the source formatting.</summary>
    public string KeepSourceFormatting { get; set; } = "Keep Source Formatting";
    /// <summary>Paste's menu on MAUI: text only.</summary>
    public string KeepTextOnly { get; set; } = "Keep Text Only";
    /// <summary>Format Painter's menu: paint once.</summary>
    public string PaintOnce { get; set; } = "Paint Once";
    /// <summary>Format Painter's menu: keep the brush loaded.</summary>
    public string KeepPainting { get; set; } = "Keep Painting";
    /// <summary>Format Painter's menu: put the brush down.</summary>
    public string StopPainting { get; set; } = "Stop Painting";
    /// <summary>Increase Font Size.</summary>
    public string IncreaseFontSize { get; set; } = "Increase Font Size";
    /// <summary>Decrease Font Size.</summary>
    public string DecreaseFontSize { get; set; } = "Decrease Font Size";
    /// <summary>Change Case.</summary>
    public string ChangeCase { get; set; } = "Change Case";
    /// <summary>Change Case: Sentence case.</summary>
    public string CaseSentence { get; set; } = "Sentence case.";
    /// <summary>Change Case: lowercase.</summary>
    public string CaseLower { get; set; } = "lowercase";
    /// <summary>Change Case: UPPERCASE.</summary>
    public string CaseUpper { get; set; } = "UPPERCASE";
    /// <summary>Change Case: Capitalize Each Word.</summary>
    public string CaseCapitalize { get; set; } = "Capitalize Each Word";
    /// <summary>Change Case: tOGGLE cASE.</summary>
    public string CaseToggle { get; set; } = "tOGGLE cASE";
    /// <summary>Clear All Formatting.</summary>
    public string ClearAllFormatting { get; set; } = "Clear All Formatting";
    /// <summary>Subscript.</summary>
    public string Subscript { get; set; } = "Subscript";
    /// <summary>Superscript.</summary>
    public string Superscript { get; set; } = "Superscript";
    /// <summary>The text colour picker.</summary>
    public string TextColor { get; set; } = "Text colour";
    /// <summary>The highlight button.</summary>
    public string TextHighlightColor { get; set; } = "Text Highlight Color";
    /// <summary>Bullets.</summary>
    public string Bullets { get; set; } = "Bullets";
    /// <summary>Numbering.</summary>
    public string Numbering { get; set; } = "Numbering";
    /// <summary>Multilevel List.</summary>
    public string MultilevelList { get; set; } = "Multilevel List";
    /// <summary>What Multilevel List does.</summary>
    public string MultilevelListDescription { get; set; } = "Tab and Shift+Tab change an item's level";
    /// <summary>Decrease Indent.</summary>
    public string DecreaseIndent { get; set; } = "Decrease Indent";
    /// <summary>Increase Indent.</summary>
    public string IncreaseIndent { get; set; } = "Increase Indent";
    /// <summary>Show/Hide formatting marks.</summary>
    public string ShowHideMarks { get; set; } = "Show/Hide ¶";
    /// <summary>Line and Paragraph Spacing.</summary>
    public string LineAndParagraphSpacing { get; set; } = "Line and Paragraph Spacing";
    /// <summary>Spacing menu: add space before.</summary>
    public string AddSpaceBefore { get; set; } = "Add Space Before Paragraph";
    /// <summary>Spacing menu: remove space before.</summary>
    public string RemoveSpaceBefore { get; set; } = "Remove Space Before Paragraph";
    /// <summary>Spacing menu: add space after.</summary>
    public string AddSpaceAfter { get; set; } = "Add Space After Paragraph";
    /// <summary>Spacing menu: remove space after.</summary>
    public string RemoveSpaceAfter { get; set; } = "Remove Space After Paragraph";
    /// <summary>Spacing menu on MAUI: toggle space before.</summary>
    public string AddRemoveSpaceBefore { get; set; } = "Add/Remove Space Before Paragraph";
    /// <summary>Spacing menu on MAUI: toggle space after.</summary>
    public string AddRemoveSpaceAfter { get; set; } = "Add/Remove Space After Paragraph";
    /// <summary>Shading.</summary>
    public string Shading { get; set; } = "Shading";
    /// <summary>Borders.</summary>
    public string Borders { get; set; } = "Borders";
    /// <summary>Borders: bottom.</summary>
    public string BottomBorder { get; set; } = "Bottom Border";
    /// <summary>Borders: top.</summary>
    public string TopBorder { get; set; } = "Top Border";
    /// <summary>Borders: outside.</summary>
    public string OutsideBorders { get; set; } = "Outside Borders";
    /// <summary>Borders: none.</summary>
    public string NoBorder { get; set; } = "No Border";
    /// <summary>A colour menu's "no colour" entry.</summary>
    public string ColorNone { get; set; } = "No Color";
    /// <summary>The short Select All label on MAUI.</summary>
    public string Select { get; set; } = "Select";

    // ---- colour names (shading and page colour menus) ----

    /// <summary>Colour name.</summary>
    public string ColorYellow { get; set; } = "Yellow";
    /// <summary>Colour name.</summary>
    public string ColorLightBlue { get; set; } = "Light Blue";
    /// <summary>Colour name.</summary>
    public string ColorLightGreen { get; set; } = "Light Green";
    /// <summary>Colour name.</summary>
    public string ColorLightOrange { get; set; } = "Light Orange";
    /// <summary>Colour name.</summary>
    public string ColorLightGray { get; set; } = "Light Gray";
    /// <summary>Colour name.</summary>
    public string ColorGray { get; set; } = "Gray";
    /// <summary>Colour name.</summary>
    public string ColorBlue { get; set; } = "Blue";
    /// <summary>Colour name.</summary>
    public string ColorRose { get; set; } = "Rose";
    /// <summary>Colour name.</summary>
    public string ColorCream { get; set; } = "Cream";
    /// <summary>Colour name.</summary>
    public string ColorPaleYellow { get; set; } = "Pale Yellow";
    /// <summary>Colour name.</summary>
    public string ColorPaleBlue { get; set; } = "Pale Blue";
    /// <summary>Colour name.</summary>
    public string ColorPaleGreen { get; set; } = "Pale Green";
    /// <summary>Colour name.</summary>
    public string ColorPaleRose { get; set; } = "Pale Rose";
    /// <summary>Colour name.</summary>
    public string ColorLavender { get; set; } = "Lavender";
    /// <summary>Colour name.</summary>
    public string ColorMint { get; set; } = "Mint";

    // ---- Insert ----

    /// <summary>Blank Page.</summary>
    public string BlankPage { get; set; } = "Blank Page";
    /// <summary>Page Break.</summary>
    public string PageBreak { get; set; } = "Page Break";
    /// <summary>Section Break.</summary>
    public string SectionBreak { get; set; } = "Section Break";
    /// <summary>The disabled heading over the section breaks in the Breaks menu.</summary>
    public string SectionBreaks { get; set; } = "Section Breaks";
    /// <summary>Section break: next page.</summary>
    public string NextPage { get; set; } = "Next Page";
    /// <summary>Section break: continuous.</summary>
    public string Continuous { get; set; } = "Continuous";
    /// <summary>Breaks: a page break.</summary>
    public string Page { get; set; } = "Page";
    /// <summary>"Section Break — Next Page": {0} is <see cref="SectionBreak"/>, {1} the kind.</summary>
    public string SectionBreakKind { get; set; } = "{0} — {1}";
    /// <summary>Link.</summary>
    public string Link { get; set; } = "Link";
    /// <summary>Bookmark.</summary>
    public string Bookmark { get; set; } = "Bookmark";
    /// <summary>Remove Link.</summary>
    public string RemoveLink { get; set; } = "Remove Link";
    /// <summary>Open Link.</summary>
    public string OpenLink { get; set; } = "Open Link";
    /// <summary>The short Comment button.</summary>
    public string Comment { get; set; } = "Comment";
    /// <summary>New Comment.</summary>
    public string NewComment { get; set; } = "New Comment";
    /// <summary>Header.</summary>
    public string Header { get; set; } = "Header";
    /// <summary>Footer.</summary>
    public string Footer { get; set; } = "Footer";
    /// <summary>Page Number.</summary>
    public string PageNumberMenu { get; set; } = "Page Number";
    /// <summary>Page number placement: the header.</summary>
    public string TopOfPage { get; set; } = "Top of Page";
    /// <summary>Page number placement: the footer.</summary>
    public string BottomOfPage { get; set; } = "Bottom of Page";
    /// <summary>A page number position: left.</summary>
    public string Left { get; set; } = "Left";
    /// <summary>A page number position: right.</summary>
    public string Right { get; set; } = "Right";
    /// <summary>"Top of Page — Left": {0} the placement, {1} the position.</summary>
    public string PageNumberPlacement { get; set; } = "{0} — {1}";
    /// <summary>Page Number: at the caret.</summary>
    public string CurrentPosition { get; set; } = "Current Position";
    /// <summary>Date &amp; Time.</summary>
    public string DateAndTime { get; set; } = "Date & Time";
    /// <summary>Page Field.</summary>
    public string PageField { get; set; } = "Page Field";
    /// <summary>What Page Field does.</summary>
    public string PageFieldDescription { get; set; } = "Insert the page number here";
    /// <summary>Symbol.</summary>
    public string Symbol { get; set; } = "Symbol";
    /// <summary>Horizontal Line.</summary>
    public string HorizontalLine { get; set; } = "Horizontal Line";
    /// <summary>The short Horizontal Line label on MAUI.</summary>
    public string Line { get; set; } = "Line";

    // ---- Design ----

    /// <summary>Custom Watermark… (menu entry).</summary>
    public string CustomWatermarkEllipsis { get; set; } = "Custom Watermark…";
    /// <summary>Picture Watermark… (menu entry).</summary>
    public string PictureWatermarkEllipsis { get; set; } = "Picture Watermark…";
    /// <summary>Remove Watermark.</summary>
    public string RemoveWatermarkMenu { get; set; } = "Remove Watermark";
    /// <summary>A ready-made watermark.</summary>
    public string WatermarkConfidential { get; set; } = "CONFIDENTIAL";
    /// <summary>A ready-made watermark.</summary>
    public string WatermarkDraft { get; set; } = "DRAFT";
    /// <summary>A ready-made watermark.</summary>
    public string WatermarkDoNotCopy { get; set; } = "DO NOT COPY";
    /// <summary>A ready-made watermark.</summary>
    public string WatermarkAsap { get; set; } = "ASAP";
    /// <summary>A ready-made watermark.</summary>
    public string WatermarkSample { get; set; } = "SAMPLE";
    /// <summary>A ready-made watermark.</summary>
    public string WatermarkUrgent { get; set; } = "URGENT";
    /// <summary>Page Color.</summary>
    public string PageColor { get; set; } = "Page Color";
    /// <summary>No Page Color.</summary>
    public string NoPageColor { get; set; } = "No Page Color";

    // ---- Layout ----

    /// <summary>Margins.</summary>
    public string Margins { get; set; } = "Margins";
    /// <summary>"Normal — 1" all round": {0} the preset, {1} its description. Also paper sizes.</summary>
    public string PresetWithDescription { get; set; } = "{0} — {1}";
    /// <summary>Orientation.</summary>
    public string Orientation { get; set; } = "Orientation";
    /// <summary>Portrait.</summary>
    public string Portrait { get; set; } = "Portrait";
    /// <summary>Landscape.</summary>
    public string Landscape { get; set; } = "Landscape";
    /// <summary>Size (paper size).</summary>
    public string Size { get; set; } = "Size";
    /// <summary>Columns.</summary>
    public string Columns { get; set; } = "Columns";
    /// <summary>Columns: one.</summary>
    public string ColumnsOne { get; set; } = "One";
    /// <summary>Columns: two.</summary>
    public string ColumnsTwo { get; set; } = "Two";
    /// <summary>Columns: three.</summary>
    public string ColumnsThree { get; set; } = "Three";
    /// <summary>Breaks.</summary>
    public string Breaks { get; set; } = "Breaks";
    /// <summary>Indentation.</summary>
    public string Indentation { get; set; } = "Indentation";
    /// <summary>The short Decrease Indent label on MAUI.</summary>
    public string IndentLess { get; set; } = "Indent −";
    /// <summary>The short Increase Indent label on MAUI.</summary>
    public string IndentMore { get; set; } = "Indent +";
    /// <summary>Special Indent.</summary>
    public string SpecialIndent { get; set; } = "Special Indent";
    /// <summary>The indent button with no special indent.</summary>
    public string Special { get; set; } = "Special";
    /// <summary>The indent button with a first-line indent.</summary>
    public string FirstLine { get; set; } = "First line";
    /// <summary>The indent button with a hanging indent.</summary>
    public string Hanging { get; set; } = "Hanging";
    /// <summary>Indent menu: none.</summary>
    public string IndentNone { get; set; } = "None";
    /// <summary>Indent menu: a first-line indent.</summary>
    public string FirstLineIndent { get; set; } = "First Line (0.5\")";
    /// <summary>Indent menu: a hanging indent.</summary>
    public string HangingIndent { get; set; } = "Hanging (0.5\")";
    /// <summary>Indent menu: no right indent.</summary>
    public string RightIndentNone { get; set; } = "Right Indent 0\"";
    /// <summary>Indent menu: a half-inch right indent.</summary>
    public string RightIndentHalf { get; set; } = "Right Indent 0.5\"";
    /// <summary>Spacing Before.</summary>
    public string SpacingBefore { get; set; } = "Spacing Before";
    /// <summary>Spacing After.</summary>
    public string SpacingAfter { get; set; } = "Spacing After";
    /// <summary>The Spacing Before button: {0} the points.</summary>
    public string SpacingBeforeValue { get; set; } = "Before {0:0.#} pt";
    /// <summary>The Spacing After button: {0} the points.</summary>
    public string SpacingAfterValue { get; set; } = "After {0:0.#} pt";
    /// <summary>The short Spacing Before label on MAUI.</summary>
    public string Before { get; set; } = "Before";
    /// <summary>The short Spacing After label on MAUI.</summary>
    public string After { get; set; } = "After";
    /// <summary>A spacing menu entry: {0} the points.</summary>
    public string Points { get; set; } = "{0} pt";

    // ---- References ----

    /// <summary>What Table of Contents does.</summary>
    public string TableOfContentsDescription { get; set; } = "Insert a table of contents from Heading 1–3";
    /// <summary>Update Table.</summary>
    public string UpdateTable { get; set; } = "Update Table";
    /// <summary>Insert Footnote.</summary>
    public string InsertFootnote { get; set; } = "Insert Footnote";
    /// <summary>Next Footnote.</summary>
    public string NextFootnote { get; set; } = "Next Footnote";

    // ---- Review ----

    /// <summary>Spelling.</summary>
    public string Spelling { get; set; } = "Spelling";
    /// <summary>Check spelling.</summary>
    public string CheckSpelling { get; set; } = "Check spelling";
    /// <summary>Previous misspelling.</summary>
    public string PreviousMisspelling { get; set; } = "Previous misspelling";
    /// <summary>Next misspelling.</summary>
    public string NextMisspelling { get; set; } = "Next misspelling";
    /// <summary>Word Count.</summary>
    public string WordCountCommand { get; set; } = "Word Count";
    /// <summary>Delete Comment.</summary>
    public string DeleteComment { get; set; } = "Delete Comment";
    /// <summary>The comments pane's per-comment delete button.</summary>
    public string DeleteThisComment { get; set; } = "Delete comment";
    /// <summary>Delete All Comments in Document.</summary>
    public string DeleteAllComments { get; set; } = "Delete All Comments in Document";
    /// <summary>The short Previous label.</summary>
    public string Previous { get; set; } = "Previous";
    /// <summary>The short Next label.</summary>
    public string Next { get; set; } = "Next";
    /// <summary>Previous Comment.</summary>
    public string PreviousComment { get; set; } = "Previous Comment";
    /// <summary>Next Comment.</summary>
    public string NextComment { get; set; } = "Next Comment";
    /// <summary>Show Comments.</summary>
    public string ShowComments { get; set; } = "Show Comments";
    /// <summary>Track Changes.</summary>
    public string TrackChanges { get; set; } = "Track Changes";
    /// <summary>Accept.</summary>
    public string Accept { get; set; } = "Accept";
    /// <summary>Reject.</summary>
    public string Reject { get; set; } = "Reject";
    /// <summary>Accept and Move to Next.</summary>
    public string AcceptAndMoveToNext { get; set; } = "Accept and Move to Next";
    /// <summary>Accept All Changes.</summary>
    public string AcceptAllChanges { get; set; } = "Accept All Changes";
    /// <summary>Reject and Move to Next.</summary>
    public string RejectAndMoveToNext { get; set; } = "Reject and Move to Next";
    /// <summary>Reject All Changes.</summary>
    public string RejectAllChanges { get; set; } = "Reject All Changes";
    /// <summary>Previous Change.</summary>
    public string PreviousChange { get; set; } = "Previous Change";
    /// <summary>Next Change.</summary>
    public string NextChange { get; set; } = "Next Change";

    // ---- View ----

    /// <summary>The button that leaves read mode.</summary>
    public string ExitReadMode { get; set; } = "Exit Read Mode";
    /// <summary>What Web Layout does.</summary>
    public string WebLayoutDescription { get; set; } = "one continuous column";
    /// <summary>Navigation Pane.</summary>
    public string NavigationPane { get; set; } = "Navigation Pane";
    /// <summary>Formatting Marks.</summary>
    public string FormattingMarks { get; set; } = "Formatting Marks";
    /// <summary>Zoom to 100%.</summary>
    public string ZoomTo100 { get; set; } = "Zoom to 100%";
    /// <summary>The 100% zoom button.</summary>
    public string Zoom100Percent { get; set; } = "100%";
    /// <summary>The command search's Zoom 100% entry.</summary>
    public string Zoom100 { get; set; } = "Zoom 100%";
    /// <summary>Fit width.</summary>
    public string FitWidth { get; set; } = "Fit width";
    /// <summary>The fit-width button on MAUI.</summary>
    public string FitPageWidth { get; set; } = "Page Width";
    /// <summary>What fit width does.</summary>
    public string FitPageToWindow { get; set; } = "Fit the page to the window";

    // ---- Table ----

    /// <summary>Insert Row Above.</summary>
    public string InsertRowAbove { get; set; } = "Insert Row Above";
    /// <summary>Insert Row Below.</summary>
    public string InsertRowBelow { get; set; } = "Insert Row Below";
    /// <summary>Insert Column Left.</summary>
    public string InsertColumnLeft { get; set; } = "Insert Column Left";
    /// <summary>Insert Column Right.</summary>
    public string InsertColumnRight { get; set; } = "Insert Column Right";
    /// <summary>Insert Above.</summary>
    public string InsertAbove { get; set; } = "Insert Above";
    /// <summary>Insert Below.</summary>
    public string InsertBelow { get; set; } = "Insert Below";
    /// <summary>Insert Left.</summary>
    public string InsertLeft { get; set; } = "Insert Left";
    /// <summary>Insert Right.</summary>
    public string InsertRight { get; set; } = "Insert Right";
    /// <summary>The short Insert Above label on MAUI.</summary>
    public string Above { get; set; } = "Above";
    /// <summary>The short Insert Below label on MAUI.</summary>
    public string Below { get; set; } = "Below";
    /// <summary>The table Delete menu's tooltip.</summary>
    public string DeleteTableParts { get; set; } = "Delete Rows, Columns or the Table";
    /// <summary>Delete Rows.</summary>
    public string DeleteRows { get; set; } = "Delete Rows";
    /// <summary>Delete Columns.</summary>
    public string DeleteColumns { get; set; } = "Delete Columns";
    /// <summary>Delete Table.</summary>
    public string DeleteTable { get; set; } = "Delete Table";
    /// <summary>Merge Cells.</summary>
    public string MergeCells { get; set; } = "Merge Cells";
    /// <summary>What Merge Cells does.</summary>
    public string MergeCellsDescription { get; set; } = "Merge the selected cells";
    /// <summary>Split Cells.</summary>
    public string SplitCells { get; set; } = "Split Cells";

    // ---- dialogs ----

    /// <summary>Find and Replace.</summary>
    public string FindAndReplace { get; set; } = "Find and Replace";
    /// <summary>Find what.</summary>
    public string FindWhat { get; set; } = "Find what";
    /// <summary>Replace with.</summary>
    public string ReplaceWith { get; set; } = "Replace with";
    /// <summary>Match case.</summary>
    public string MatchCase { get; set; } = "Match case";
    /// <summary>Find whole words only.</summary>
    public string FindWholeWordsOnly { get; set; } = "Find whole words only";
    /// <summary>Find Next.</summary>
    public string FindNext { get; set; } = "Find Next";
    /// <summary>Replace All.</summary>
    public string ReplaceAll { get; set; } = "Replace All";
    /// <summary>The replace status with no match.</summary>
    public string NoMatchesFound { get; set; } = "No matches.";
    /// <summary>The replace status once every match is visited.</summary>
    public string AllDone { get; set; } = "All done.";
    /// <summary>The replace status on a match: {0} is "3 of 7".</summary>
    public string MatchStatus { get; set; } = "Match {0}";
    /// <summary>The replace status after Replace All: {0} the count.</summary>
    public string ReplacedCount { get; set; } = "{0} replaced.";
    /// <summary>Insert Link.</summary>
    public string InsertLink { get; set; } = "Insert Link";
    /// <summary>Edit Link.</summary>
    public string EditLink { get; set; } = "Edit Link";
    /// <summary>Text to display.</summary>
    public string TextToDisplay { get; set; } = "Text to display";
    /// <summary>Address.</summary>
    public string Address { get; set; } = "Address";
    /// <summary>The address box's placeholder.</summary>
    public string AddressPlaceholder { get; set; } = "https://… or #bookmark";
    /// <summary>The address prompt on MAUI.</summary>
    public string AddressPrompt { get; set; } = "Address — a web address, or #bookmark for a place in this document";
    /// <summary>The bookmark list under the address.</summary>
    public string PlaceInThisDocument { get; set; } = "Or a place in this document";
    /// <summary>The comment box's label: {0} the author.</summary>
    public string CommentBy { get; set; } = "Comment by {0}";
    /// <summary>Post (a comment).</summary>
    public string Post { get; set; } = "Post";
    /// <summary>Add.</summary>
    public string Add { get; set; } = "Add";
    /// <summary>Set.</summary>
    public string Set { get; set; } = "Set";
    /// <summary>Bookmark name.</summary>
    public string BookmarkName { get; set; } = "Bookmark name";
    /// <summary>The rule a bookmark name breaks.</summary>
    public string BookmarkNameRule { get; set; } = "Start with a letter; letters, digits and _ only; 40 characters at most.";
    /// <summary>A bookmark list entry: {0} the bookmark.</summary>
    public string GoToBookmark { get; set; } = "Go to {0}";
    /// <summary>The bookmark sheet's entry that adds one.</summary>
    public string AddBookmarkHere { get; set; } = "Add a bookmark here…";
    /// <summary>The alert for an invalid bookmark name: {0} the name.</summary>
    public string InvalidBookmarkName { get; set; } = "\"{0}\" is not a valid bookmark name.";
    /// <summary>The bookmark name prompt on MAUI.</summary>
    public string BookmarkNamePrompt { get; set; } = "A name — starts with a letter; letters, digits and underscores only";
    /// <summary>The footnote prompt on MAUI.</summary>
    public string FootnotePrompt { get; set; } = "The note's text";
    /// <summary>The custom watermark prompt on MAUI.</summary>
    public string WatermarkPrompt { get; set; } = "Text drawn diagonally across every page";
    /// <summary>Whole words only (the MAUI replace panel).</summary>
    public string WholeWordsOnly { get; set; } = "Whole words only";
    /// <summary>The MAUI replace panel after replacing one.</summary>
    public string OneReplacement { get; set; } = "1 replacement";
    /// <summary>The MAUI replace panel after Replace All: {0} the count.</summary>
    public string ReplacementsCount { get; set; } = "{0} replacements";
    /// <summary>Footnote text.</summary>
    public string FootnoteText { get; set; } = "Footnote text";
    /// <summary>Custom Watermark (dialog title).</summary>
    public string CustomWatermark { get; set; } = "Custom Watermark";
    /// <summary>Watermark text.</summary>
    public string WatermarkText { get; set; } = "Watermark text";
    /// <summary>The header dialog's hint.</summary>
    public string HeaderHint { get; set; } = "Shown at the top of every page";
    /// <summary>The footer dialog's hint.</summary>
    public string FooterHint { get; set; } = "Shown at the bottom of every page";
    /// <summary>A symbol's accessible name: {0} the symbol.</summary>
    public string InsertSymbol { get; set; } = "Insert {0}";

    // ---- statistics ----

    /// <summary>Statistic: pages.</summary>
    public string StatPages { get; set; } = "Pages";
    /// <summary>Statistic: words.</summary>
    public string StatWords { get; set; } = "Words";
    /// <summary>Statistic: characters.</summary>
    public string StatCharacters { get; set; } = "Characters";
    /// <summary>Statistic: characters without spaces.</summary>
    public string StatCharactersNoSpaces { get; set; } = "Characters (no spaces)";
    /// <summary>Statistic: characters with spaces.</summary>
    public string StatCharactersWithSpaces { get; set; } = "Characters (with spaces)";
    /// <summary>Statistic: paragraphs.</summary>
    public string StatParagraphs { get; set; } = "Paragraphs";
    /// <summary>Statistic: lines.</summary>
    public string StatLines { get; set; } = "Lines";
    /// <summary>Statistic: selected words.</summary>
    public string StatWordsSelected { get; set; } = "Words selected";
    /// <summary>A statistic on its own line: {0} the name, {1} the value.</summary>
    public string StatLine { get; set; } = "{0}: {1}";

    // ---- panes ----

    /// <summary>Closes the navigation pane.</summary>
    public string CloseNavigationPane { get; set; } = "Close navigation pane";
    /// <summary>The navigation list with no headings (outside the shell's navigation pane).</summary>
    public string NavigationEmpty { get; set; } = "Headings you add to the document appear here.";
    /// <summary>The comments pane with no comments.</summary>
    public string NoComments { get; set; } = "No comments yet. Select some text and choose New to start a conversation.";

    // ---- status bar ----

    /// <summary>The page item's tooltip.</summary>
    public string PageItemTooltip { get; set; } = "Go to a heading or search the document";
    /// <summary>The language item's tooltip.</summary>
    public string ProofingLanguage { get; set; } = "Proofing language";

    // ---- command search categories ----

    /// <summary>A command search category: {0} the tab, {1} the group — "Insert › Tables".</summary>
    public string CommandCategory { get; set; } = "{0} › {1}";
    /// <summary>The command search's entry that opens the comments pane.</summary>
    public string CommentsPane { get; set; } = "Comments Pane";
    /// <summary>The command search's Export to PDF.</summary>
    public string ExportToPdf { get; set; } = "Export to PDF";

    // ---- the editor surface ----

    /// <summary>The spelling menu with nothing to suggest.</summary>
    public string NoSuggestions { get; set; } = "No suggestions";
    /// <summary>The spelling menu's Ignore.</summary>
    public string Ignore { get; set; } = "Ignore";
    /// <summary>The spelling menu's Add to dictionary.</summary>
    public string AddToDictionary { get; set; } = "Add to dictionary";
    /// <summary>Why a dropped file was refused: not an image.</summary>
    public string DropNotImage { get; set; } = "Only images can be dropped into a document.";
    /// <summary>The print preview image's description.</summary>
    public string PrintPreviewDescription { get; set; } = "Print preview of the first page";
    /// <summary>The built-in templates' group on the backstage New page.</summary>
    public string TemplateCategoryFeatured { get; set; } = "Featured";
    /// <summary>The built-in Report template's name.</summary>
    public string TemplateReport { get; set; } = "Report";
    /// <summary>The built-in Report template's description.</summary>
    public string TemplateReportDescription { get; set; } = "Title, headings and body text ready to fill in";
    /// <summary>The built-in Letter template's name.</summary>
    public string TemplateLetter { get; set; } = "Letter";
    /// <summary>The built-in Letter template's description.</summary>
    public string TemplateLetterDescription { get; set; } = "A block-style business letter";
    /// <summary>A new document's name: {0} its number.</summary>
    public string UntitledDocument { get; set; } = "Document{0}";

    // ---- written into the document ----

    /// <summary>A page number with the count, as Insert › Page Number writes it: {0} the page, {1} the count.</summary>
    public string PageNumberOfCount { get; set; } = "Page {0} of {1}";
    /// <summary>The heading of an inserted table of contents.</summary>
    public string TableOfContentsTitle { get; set; } = "Contents";
    /// <summary>What an inserted table of contents says when the document has no headings.</summary>
    public string TableOfContentsEmpty { get; set; } = "No table of contents entries found.";

    /// <summary>
    /// The .NET date and time formats Insert › Date &amp; Time offers, rendered under the current culture —
    /// by default the culture's own short, long, month-day and year-month dates, times, and ISO 8601.
    /// </summary>
    public IReadOnlyList<string> DateTimeFormats { get; set; } =
        ["d", "D", "M", "Y", "yyyy-MM-dd", "t", "T", "g", "G", "yyyy-MM-dd HH:mm"];
}

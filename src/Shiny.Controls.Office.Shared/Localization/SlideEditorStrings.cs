using System.Globalization;
using Shiny.Controls.Office.Presentation;

namespace Shiny.Controls.Office;

/// <summary>
/// The words the PowerPoint editor (SlideEditor, SlideEditorView, SlideRail) shows on top of
/// <see cref="SlideViewStrings"/> — its ribbon, menus, dialogs, panes and the text its engine writes, such
/// as a new section's or chart's default names. English by default; set any of them to show it in another
/// language. A value with <c>{0}</c> in it is a format string.
/// </summary>
public class SlideEditorStrings : SlideViewStrings
{
    /// <summary>Paste the copied shapes</summary>
    public string PasteTheCopiedShapes { get; set; } = "Paste the copied shapes";

    /// <summary>Slides</summary>
    public string Slides { get; set; } = "Slides";

    /// <summary>New Slide</summary>
    public string NewSlide { get; set; } = "New Slide";

    /// <summary>Add a slide after this one</summary>
    public string AddASlideAfterThisOne { get; set; } = "Add a slide after this one";

    /// <summary>Layout</summary>
    public string Layout { get; set; } = "Layout";

    /// <summary>Change this slide's layout, or add a slide with one</summary>
    public string ChangeThisSlideSLayoutOrAdd { get; set; } = "Change this slide's layout, or add a slide with one";

    /// <summary>Reset</summary>
    public string Reset { get; set; } = "Reset";

    /// <summary>Reset the background to the layout's</summary>
    public string ResetTheBackgroundToTheLayoutS { get; set; } = "Reset the background to the layout's";

    /// <summary>Section</summary>
    public string Section { get; set; } = "Section";

    /// <summary>Organize slides into sections</summary>
    public string OrganizeSlidesIntoSections { get; set; } = "Organize slides into sections";

    /// <summary>Duplicate this slide</summary>
    public string DuplicateThisSlide { get; set; } = "Duplicate this slide";

    /// <summary>Delete this slide</summary>
    public string DeleteThisSlide { get; set; } = "Delete this slide";

    /// <summary>Move this slide earlier</summary>
    public string MoveThisSlideEarlier { get; set; } = "Move this slide earlier";

    /// <summary>Move this slide later</summary>
    public string MoveThisSlideLater { get; set; } = "Move this slide later";

    /// <summary>Increase font size</summary>
    public string IncreaseFontSize { get; set; } = "Increase font size";

    /// <summary>Decrease font size</summary>
    public string DecreaseFontSize { get; set; } = "Decrease font size";

    /// <summary>Clear all formatting</summary>
    public string ClearAllFormatting { get; set; } = "Clear all formatting";

    /// <summary>Subscript</summary>
    public string Subscript { get; set; } = "Subscript";

    /// <summary>Superscript</summary>
    public string Superscript { get; set; } = "Superscript";

    /// <summary>Change case</summary>
    public string ChangeCase { get; set; } = "Change case";

    /// <summary>Character spacing</summary>
    public string CharacterSpacing { get; set; } = "Character spacing";

    /// <summary>Font color</summary>
    public string FontColor { get; set; } = "Font color";

    /// <summary>Bullets</summary>
    public string Bullets { get; set; } = "Bullets";

    /// <summary>Numbering</summary>
    public string Numbering { get; set; } = "Numbering";

    /// <summary>Decrease list level</summary>
    public string DecreaseListLevel { get; set; } = "Decrease list level";

    /// <summary>Increase list level</summary>
    public string IncreaseListLevel { get; set; } = "Increase list level";

    /// <summary>Line spacing</summary>
    public string LineSpacing { get; set; } = "Line spacing";

    /// <summary>Text direction</summary>
    public string TextDirection { get; set; } = "Text direction";

    /// <summary>Align text (vertical) and autofit</summary>
    public string AlignTextVerticalAndAutofit { get; set; } = "Align text (vertical) and autofit";

    /// <summary>Drawing</summary>
    public string Drawing { get; set; } = "Drawing";

    /// <summary>Insert a shape</summary>
    public string InsertAShape { get; set; } = "Insert a shape";

    /// <summary>Arrange</summary>
    public string Arrange { get; set; } = "Arrange";

    /// <summary>Order, group, align and rotate</summary>
    public string OrderGroupAlignAndRotate { get; set; } = "Order, group, align and rotate";

    /// <summary>Quick Styles</summary>
    public string QuickStyles { get; set; } = "Quick Styles";

    /// <summary>Shape styles</summary>
    public string ShapeStyles { get; set; } = "Shape styles";

    /// <summary>Fill</summary>
    public string FillLabel { get; set; } = "Fill";

    /// <summary>Shape fill</summary>
    public string ShapeFill { get; set; } = "Shape fill";

    /// <summary>Outline</summary>
    public string Outline { get; set; } = "Outline";

    /// <summary>Shape outline</summary>
    public string ShapeOutline { get; set; } = "Shape outline";

    /// <summary>Replace text</summary>
    public string ReplaceText { get; set; } = "Replace text";

    /// <summary>Select</summary>
    public string Select { get; set; } = "Select";

    /// <summary>Select shapes</summary>
    public string SelectShapes { get; set; } = "Select shapes";

    /// <summary>Replace with</summary>
    public string ReplaceWith { get; set; } = "Replace with";

    /// <summary>All</summary>
    public string All { get; set; } = "All";

    /// <summary>Add a slide</summary>
    public string AddASlide { get; set; } = "Add a slide";

    /// <summary>Tables &amp; Images</summary>
    public string TablesAndImages { get; set; } = "Tables & Images";

    /// <summary>Illustrations</summary>
    public string Illustrations { get; set; } = "Illustrations";

    /// <summary>Icons</summary>
    public string Icons { get; set; } = "Icons";

    /// <summary>Chart</summary>
    public string Chart { get; set; } = "Chart";

    /// <summary>Links</summary>
    public string Links { get; set; } = "Links";

    /// <summary>Link</summary>
    public string Link { get; set; } = "Link";

    /// <summary>Insert a link</summary>
    public string InsertALink { get; set; } = "Insert a link";

    /// <summary>Text</summary>
    public string Text { get; set; } = "Text";

    /// <summary>Text Box</summary>
    public string TextBox { get; set; } = "Text Box";

    /// <summary>Header &amp; Footer</summary>
    public string HeaderAndFooter { get; set; } = "Header & Footer";

    /// <summary>Date</summary>
    public string Date { get; set; } = "Date";

    /// <summary>Insert date and time</summary>
    public string InsertDateAndTime { get; set; } = "Insert date and time";

    /// <summary>Number</summary>
    public string Number { get; set; } = "Number";

    /// <summary>Insert slide number</summary>
    public string InsertSlideNumber { get; set; } = "Insert slide number";

    /// <summary>Media</summary>
    public string Media { get; set; } = "Media";

    /// <summary>Insert a video</summary>
    public string InsertAVideo { get; set; } = "Insert a video";

    /// <summary>Video</summary>
    public string Video { get; set; } = "Video";

    /// <summary>Insert audio</summary>
    public string InsertAudio { get; set; } = "Insert audio";

    /// <summary>Audio</summary>
    public string Audio { get; set; } = "Audio";

    /// <summary>Design</summary>
    public string Design { get; set; } = "Design";

    /// <summary>Themes</summary>
    public string Themes { get; set; } = "Themes";

    /// <summary>Variants</summary>
    public string Variants { get; set; } = "Variants";

    /// <summary>Customize</summary>
    public string Customize { get; set; } = "Customize";

    /// <summary>Slide Size</summary>
    public string SlideSize { get; set; } = "Slide Size";

    /// <summary>Format Background</summary>
    public string FormatBackground { get; set; } = "Format Background";

    /// <summary>Transitions</summary>
    public string Transitions { get; set; } = "Transitions";

    /// <summary>Preview</summary>
    public string Preview { get; set; } = "Preview";

    /// <summary>Transition to This Slide</summary>
    public string TransitionToThisSlide { get; set; } = "Transition to This Slide";

    /// <summary>Effect Options</summary>
    public string EffectOptions { get; set; } = "Effect Options";

    /// <summary>Timing</summary>
    public string Timing { get; set; } = "Timing";

    /// <summary>Apply To All</summary>
    public string ApplyToAll { get; set; } = "Apply To All";

    /// <summary>On Mouse Click</summary>
    public string OnMouseClick { get; set; } = "On Mouse Click";

    /// <summary>Animations</summary>
    public string Animations { get; set; } = "Animations";

    /// <summary>Animation</summary>
    public string Animation { get; set; } = "Animation";

    /// <summary>None</summary>
    public string None { get; set; } = "None";

    /// <summary>Advanced Animation</summary>
    public string AdvancedAnimation { get; set; } = "Advanced Animation";

    /// <summary>Add Animation</summary>
    public string AddAnimation { get; set; } = "Add Animation";

    /// <summary>Animation Pane</summary>
    public string AnimationPane { get; set; } = "Animation Pane";

    /// <summary>On Click</summary>
    public string OnClick { get; set; } = "On Click";

    /// <summary>With Previous</summary>
    public string WithPrevious { get; set; } = "With Previous";

    /// <summary>After Previous</summary>
    public string AfterPrevious { get; set; } = "After Previous";

    /// <summary>Move Earlier</summary>
    public string MoveEarlier { get; set; } = "Move Earlier";

    /// <summary>Move Later</summary>
    public string MoveLater { get; set; } = "Move Later";

    /// <summary>Slide Show</summary>
    public string SlideShow { get; set; } = "Slide Show";

    /// <summary>Start Slide Show</summary>
    public string StartSlideShow { get; set; } = "Start Slide Show";

    /// <summary>From Beginning</summary>
    public string FromBeginning { get; set; } = "From Beginning";

    /// <summary>Start the show from the first slide</summary>
    public string StartTheShowFromTheFirstSlide { get; set; } = "Start the show from the first slide";

    /// <summary>From Current Slide</summary>
    public string FromCurrentSlide { get; set; } = "From Current Slide";

    /// <summary>Start the show from this slide</summary>
    public string StartTheShowFromThisSlide { get; set; } = "Start the show from this slide";

    /// <summary>Presenter View</summary>
    public string PresenterView { get; set; } = "Presenter View";

    /// <summary>Present with the next slide, notes and a timer</summary>
    public string PresentWithTheNextSlideNotesAnd { get; set; } = "Present with the next slide, notes and a timer";

    /// <summary>Set Up</summary>
    public string SetUp { get; set; } = "Set Up";

    /// <summary>Hide Slide</summary>
    public string HideSlide { get; set; } = "Hide Slide";

    /// <summary>PDF</summary>
    public string PDF { get; set; } = "PDF";

    /// <summary>Export the deck as a PDF, a page per slide</summary>
    public string ExportTheDeckAsAPDFA { get; set; } = "Export the deck as a PDF, a page per slide";

    /// <summary>Pictures</summary>
    public string Pictures { get; set; } = "Pictures";

    /// <summary>Export slides as pictures</summary>
    public string ExportSlidesAsPictures { get; set; } = "Export slides as pictures";

    /// <summary>Presentation Views</summary>
    public string PresentationViews { get; set; } = "Presentation Views";

    /// <summary>Normal</summary>
    public string Normal { get; set; } = "Normal";

    /// <summary>Outline View</summary>
    public string OutlineView { get; set; } = "Outline View";

    /// <summary>Notes Page</summary>
    public string NotesPage { get; set; } = "Notes Page";

    /// <summary>Master Views</summary>
    public string MasterViews { get; set; } = "Master Views";

    /// <summary>Show</summary>
    public string Show { get; set; } = "Show";

    /// <summary>Gridlines</summary>
    public string Gridlines { get; set; } = "Gridlines";

    /// <summary>Guides</summary>
    public string Guides { get; set; } = "Guides";

    /// <summary>Fit to Window</summary>
    public string FitToWindow { get; set; } = "Fit to Window";

    /// <summary>Shape Format</summary>
    public string ShapeFormat { get; set; } = "Shape Format";

    /// <summary>Drawing Tools</summary>
    public string DrawingTools { get; set; } = "Drawing Tools";

    /// <summary>Insert Shapes</summary>
    public string InsertShapes { get; set; } = "Insert Shapes";

    /// <summary>Shape Effects</summary>
    public string ShapeEffects { get; set; } = "Shape Effects";

    /// <summary>Bring Forward</summary>
    public string BringForward { get; set; } = "Bring Forward";

    /// <summary>Align</summary>
    public string Align { get; set; } = "Align";

    /// <summary>Send Backward</summary>
    public string SendBackward { get; set; } = "Send Backward";

    /// <summary>Group</summary>
    public string Group { get; set; } = "Group";

    /// <summary>Rotate</summary>
    public string Rotate { get; set; } = "Rotate";

    /// <summary>Size</summary>
    public string Size { get; set; } = "Size";

    /// <summary>Table Design</summary>
    public string TableDesign { get; set; } = "Table Design";

    /// <summary>Table Tools</summary>
    public string TableTools { get; set; } = "Table Tools";

    /// <summary>Table Style Options</summary>
    public string TableStyleOptions { get; set; } = "Table Style Options";

    /// <summary>Header Row</summary>
    public string HeaderRow { get; set; } = "Header Row";

    /// <summary>First Column</summary>
    public string FirstColumn { get; set; } = "First Column";

    /// <summary>Banded Rows</summary>
    public string BandedRows { get; set; } = "Banded Rows";

    /// <summary>Total Row</summary>
    public string TotalRow { get; set; } = "Total Row";

    /// <summary>Table Styles</summary>
    public string TableStyles { get; set; } = "Table Styles";

    /// <summary>Shading</summary>
    public string Shading { get; set; } = "Shading";

    /// <summary>Table Layout</summary>
    public string TableLayout { get; set; } = "Table Layout";

    /// <summary>Rows &amp; Columns</summary>
    public string RowsAndColumns { get; set; } = "Rows & Columns";

    /// <summary>Insert Above</summary>
    public string InsertAbove { get; set; } = "Insert Above";

    /// <summary>Insert Below</summary>
    public string InsertBelow { get; set; } = "Insert Below";

    /// <summary>Delete Row</summary>
    public string DeleteRow { get; set; } = "Delete Row";

    /// <summary>Insert Left</summary>
    public string InsertLeft { get; set; } = "Insert Left";

    /// <summary>Insert Right</summary>
    public string InsertRight { get; set; } = "Insert Right";

    /// <summary>Delete Column</summary>
    public string DeleteColumn { get; set; } = "Delete Column";

    /// <summary>Merge</summary>
    public string Merge { get; set; } = "Merge";

    /// <summary>Merge Cells</summary>
    public string MergeCells { get; set; } = "Merge Cells";

    /// <summary>Split Cells</summary>
    public string SplitCells { get; set; } = "Split Cells";

    /// <summary>Chart Design</summary>
    public string ChartDesign { get; set; } = "Chart Design";

    /// <summary>Chart Tools</summary>
    public string ChartTools { get; set; } = "Chart Tools";

    /// <summary>Data</summary>
    public string Data { get; set; } = "Data";

    /// <summary>Edit Data</summary>
    public string EditData { get; set; } = "Edit Data";

    /// <summary>Type</summary>
    public string Type { get; set; } = "Type";

    /// <summary>Change Chart Type</summary>
    public string ChangeChartType { get; set; } = "Change Chart Type";

    /// <summary>Master View</summary>
    public string MasterView { get; set; } = "Master View";

    /// <summary>Background</summary>
    public string Background { get; set; } = "Background";

    /// <summary>Background Styles</summary>
    public string BackgroundStyles { get; set; } = "Background Styles";

    /// <summary>Text Styles</summary>
    public string TextStyles { get; set; } = "Text Styles";

    /// <summary>Colour</summary>
    public string Colour { get; set; } = "Colour";

    /// <summary>Close Master View</summary>
    public string CloseMasterView { get; set; } = "Close Master View";

    /// <summary>Start from beginning</summary>
    public string StartFromBeginning { get; set; } = "Start from beginning";

    /// <summary>Insert Chart</summary>
    public string InsertChart { get; set; } = "Insert Chart";

    /// <summary>Edit Chart Data</summary>
    public string EditChartData { get; set; } = "Edit Chart Data";

    /// <summary>Title</summary>
    public string Title { get; set; } = "Title";

    /// <summary>Series name</summary>
    public string SeriesName { get; set; } = "Series name";

    /// <summary>Remove series</summary>
    public string RemoveSeries { get; set; } = "Remove series";

    /// <summary>Category</summary>
    public string Category { get; set; } = "Category";

    /// <summary>Remove row</summary>
    public string RemoveRow { get; set; } = "Remove row";

    /// <summary>Date and time</summary>
    public string DateAndTime { get; set; } = "Date and time";

    /// <summary>Update automatically</summary>
    public string UpdateAutomatically { get; set; } = "Update automatically";

    /// <summary>Fixed</summary>
    public string Fixed { get; set; } = "Fixed";

    /// <summary>Slide number</summary>
    public string SlideNumber { get; set; } = "Slide number";

    /// <summary>Footer</summary>
    public string Footer { get; set; } = "Footer";

    /// <summary>Don't show on title slide</summary>
    public string DonTShowOnTitleSlide { get; set; } = "Don't show on title slide";

    /// <summary>Insert Link</summary>
    public string InsertLink { get; set; } = "Insert Link";

    /// <summary>First Slide</summary>
    public string FirstSlide { get; set; } = "First Slide";

    /// <summary>Last Slide</summary>
    public string LastSlide { get; set; } = "Last Slide";

    /// <summary>Text to display</summary>
    public string TextToDisplay { get; set; } = "Text to display";

    /// <summary>Remove Link</summary>
    public string RemoveLink { get; set; } = "Remove Link";

    /// <summary>To</summary>
    public string To { get; set; } = "To";

    /// <summary>Reset Background</summary>
    public string ResetBackground { get; set; } = "Reset Background";

    /// <summary>Add Section</summary>
    public string AddSection { get; set; } = "Add Section";

    /// <summary>Rename Section</summary>
    public string RenameSection { get; set; } = "Rename Section";

    /// <summary>Section name</summary>
    public string SectionName { get; set; } = "Section name";

    /// <summary>Add</summary>
    public string Add { get; set; } = "Add";

    /// <summary>Speaker notes</summary>
    public string SpeakerNotes { get; set; } = "Speaker notes";

    /// <summary>Click to add notes</summary>
    public string ClickToAddNotes { get; set; } = "Click to add notes";

    /// <summary>Remove</summary>
    public string Remove { get; set; } = "Remove";

    /// <summary>No slides</summary>
    public string NoSlides { get; set; } = "No slides";

    /// <summary>Show the speaker notes under the slide</summary>
    public string ShowTheSpeakerNotesUnderTheSlide { get; set; } = "Show the speaker notes under the slide";

    /// <summary>Slide Show (from current)</summary>
    public string SlideShowFromCurrent { get; set; } = "Slide Show (from current)";

    /// <summary>Print preview of the current slide</summary>
    public string PrintPreviewOfTheCurrentSlide { get; set; } = "Print preview of the current slide";

    /// <summary>Slide Master — changes here apply to every slide using this layout</summary>
    public string SlideMasterChangesHereApplyToEvery { get; set; } = "Slide Master — changes here apply to every slide using this layout";

    /// <summary>Drag a slide to move it; double-click to open it</summary>
    public string DragASlideToMoveItDouble { get; set; } = "Drag a slide to move it; double-click to open it";

    /// <summary>Editing a cell — Tab moves on, Shift+click selects a block</summary>
    public string EditingACellTabMovesOnShift { get; set; } = "Editing a cell — Tab moves on, Shift+click selects a block";

    /// <summary>Editing text — Shift+Enter for a line break, Esc to leave</summary>
    public string EditingTextShiftEnterForALine { get; set; } = "Editing text — Shift+Enter for a line break, Esc to leave";

    /// <summary>Shapes selected — Ctrl+G groups them, the arrows nudge them</summary>
    public string ShapesSelectedCtrlGGroupsThemThe { get; set; } = "Shapes selected — Ctrl+G groups them, the arrows nudge them";

    /// <summary>Group selected — double-click to select a shape inside it</summary>
    public string GroupSelectedDoubleClickToSelectA { get; set; } = "Group selected — double-click to select a shape inside it";

    /// <summary>Shape selected — drag the round handle to rotate (Shift for 15°), double-click to edit its text</summary>
    public string ShapeSelectedDragTheRoundHandleTo { get; set; } = "Shape selected — drag the round handle to rotate (Shift for 15°), double-click to edit its text";

    /// <summary>Click a shape to select it; drag on the slide to select several.</summary>
    public string ClickAShapeToSelectItDrag { get; set; } = "Click a shape to select it; drag on the slide to select several.";

    /// <summary>Fit</summary>
    public string Fit { get; set; } = "Fit";

    /// <summary>This slide and everything on it</summary>
    public string ThisSlideAndEverythingOnIt { get; set; } = "This slide and everything on it";

    /// <summary>New slide with layout</summary>
    public string NewSlideWithLayout { get; set; } = "New slide with layout";

    /// <summary>Remove Section</summary>
    public string RemoveSection { get; set; } = "Remove Section";

    /// <summary>Remove Section &amp; Slides</summary>
    public string RemoveSectionAndSlides { get; set; } = "Remove Section & Slides";

    /// <summary>Move Section Up</summary>
    public string MoveSectionUp { get; set; } = "Move Section Up";

    /// <summary>Move Section Down</summary>
    public string MoveSectionDown { get; set; } = "Move Section Down";

    /// <summary>Sentence case.</summary>
    public string SentenceCase { get; set; } = "Sentence case.";

    /// <summary>UPPERCASE</summary>
    public string UPPERCASE { get; set; } = "UPPERCASE";

    /// <summary>Capitalize Each Word</summary>
    public string CapitalizeEachWord { get; set; } = "Capitalize Each Word";

    /// <summary>Very Tight</summary>
    public string VeryTight { get; set; } = "Very Tight";

    /// <summary>Tight</summary>
    public string Tight { get; set; } = "Tight";

    /// <summary>Loose</summary>
    public string Loose { get; set; } = "Loose";

    /// <summary>Very Loose</summary>
    public string VeryLoose { get; set; } = "Very Loose";

    /// <summary>Horizontal</summary>
    public string Horizontal { get; set; } = "Horizontal";

    /// <summary>Rotate all text 90°</summary>
    public string RotateAllText90 { get; set; } = "Rotate all text 90°";

    /// <summary>Rotate all text 270°</summary>
    public string RotateAllText270 { get; set; } = "Rotate all text 270°";

    /// <summary>Top</summary>
    public string Top { get; set; } = "Top";

    /// <summary>Middle</summary>
    public string Middle { get; set; } = "Middle";

    /// <summary>Bottom</summary>
    public string Bottom { get; set; } = "Bottom";

    /// <summary>Do Not Autofit</summary>
    public string DoNotAutofit { get; set; } = "Do Not Autofit";

    /// <summary>Shrink Text on Overflow</summary>
    public string ShrinkTextOnOverflow { get; set; } = "Shrink Text on Overflow";

    /// <summary>Resize Shape to Fit Text</summary>
    public string ResizeShapeToFitText { get; set; } = "Resize Shape to Fit Text";

    /// <summary>Clustered Column</summary>
    public string ClusteredColumn { get; set; } = "Clustered Column";

    /// <summary>Bring to Front</summary>
    public string BringToFront { get; set; } = "Bring to Front";

    /// <summary>Send to Back</summary>
    public string SendToBack { get; set; } = "Send to Back";

    /// <summary>Ungroup</summary>
    public string Ungroup { get; set; } = "Ungroup";

    /// <summary>Align Center</summary>
    public string AlignCenter { get; set; } = "Align Center";

    /// <summary>Align Top</summary>
    public string AlignTop { get; set; } = "Align Top";

    /// <summary>Align Middle</summary>
    public string AlignMiddle { get; set; } = "Align Middle";

    /// <summary>Align Bottom</summary>
    public string AlignBottom { get; set; } = "Align Bottom";

    /// <summary>Distribute Horizontally</summary>
    public string DistributeHorizontally { get; set; } = "Distribute Horizontally";

    /// <summary>Distribute Vertically</summary>
    public string DistributeVertically { get; set; } = "Distribute Vertically";

    /// <summary>Align to Slide</summary>
    public string AlignToSlide { get; set; } = "Align to Slide";

    /// <summary>Align Selected Objects</summary>
    public string AlignSelectedObjects { get; set; } = "Align Selected Objects";

    /// <summary>Rotate Right 90°</summary>
    public string RotateRight90 { get; set; } = "Rotate Right 90°";

    /// <summary>Rotate Left 90°</summary>
    public string RotateLeft90 { get; set; } = "Rotate Left 90°";

    /// <summary>Flip Vertical</summary>
    public string FlipVertical { get; set; } = "Flip Vertical";

    /// <summary>Flip Horizontal</summary>
    public string FlipHorizontal { get; set; } = "Flip Horizontal";

    /// <summary>Background 1</summary>
    public string Background1 { get; set; } = "Background 1";

    /// <summary>Text 1</summary>
    public string Text1 { get; set; } = "Text 1";

    /// <summary>Background 2</summary>
    public string Background2 { get; set; } = "Background 2";

    /// <summary>Text 2</summary>
    public string Text2 { get; set; } = "Text 2";

    /// <summary>Theme Colors</summary>
    public string ThemeColors { get; set; } = "Theme Colors";

    /// <summary>No Fill</summary>
    public string NoFill { get; set; } = "No Fill";

    /// <summary>Gradient</summary>
    public string Gradient { get; set; } = "Gradient";

    /// <summary>Light Linear Down</summary>
    public string LightLinearDown { get; set; } = "Light Linear Down";

    /// <summary>Dark Linear Down</summary>
    public string DarkLinearDown { get; set; } = "Dark Linear Down";

    /// <summary>Linear Right</summary>
    public string LinearRight { get; set; } = "Linear Right";

    /// <summary>Linear Diagonal</summary>
    public string LinearDiagonal { get; set; } = "Linear Diagonal";

    /// <summary>Two Accents</summary>
    public string TwoAccents { get; set; } = "Two Accents";

    /// <summary>No Outline</summary>
    public string NoOutline { get; set; } = "No Outline";

    /// <summary>Weight</summary>
    public string Weight { get; set; } = "Weight";

    /// <summary>Dashes</summary>
    public string Dashes { get; set; } = "Dashes";

    /// <summary>Solid</summary>
    public string Solid { get; set; } = "Solid";

    /// <summary>Round Dot</summary>
    public string RoundDot { get; set; } = "Round Dot";

    /// <summary>Square Dot</summary>
    public string SquareDot { get; set; } = "Square Dot";

    /// <summary>Dash</summary>
    public string Dash { get; set; } = "Dash";

    /// <summary>Dash Dot</summary>
    public string DashDot { get; set; } = "Dash Dot";

    /// <summary>Long Dash</summary>
    public string LongDash { get; set; } = "Long Dash";

    /// <summary>Long Dash Dot</summary>
    public string LongDashDot { get; set; } = "Long Dash Dot";

    /// <summary>Long Dash Dot Dot</summary>
    public string LongDashDotDot { get; set; } = "Long Dash Dot Dot";

    /// <summary>Shadow</summary>
    public string Shadow { get; set; } = "Shadow";

    /// <summary>No Shadow</summary>
    public string NoShadow { get; set; } = "No Shadow";

    /// <summary>Select None</summary>
    public string SelectNone { get; set; } = "Select None";

    /// <summary>Header &amp; Footer…</summary>
    public string HeaderAndFooterEllipsis { get; set; } = "Header & Footer…";

    /// <summary>Standard (4:3)</summary>
    public string Standard43 { get; set; } = "Standard (4:3)";

    /// <summary>Widescreen (16:9)</summary>
    public string Widescreen169 { get; set; } = "Widescreen (16:9)";

    /// <summary>Custom Slide Size…</summary>
    public string CustomSlideSizeEllipsis { get; set; } = "Custom Slide Size…";

    /// <summary>Untitled Section</summary>
    public string UntitledSection { get; set; } = "Untitled Section";

    /// <summary>The slide being edited</summary>
    public string TheSlideBeingEdited { get; set; } = "The slide being edited";

    /// <summary>Proofing language</summary>
    public string ProofingLanguage { get; set; } = "Proofing language";

    /// <summary>Hide the speaker notes</summary>
    public string HideTheSpeakerNotes { get; set; } = "Hide the speaker notes";

    /// <summary>This slide as PNG</summary>
    public string ThisSlideAsPNG { get; set; } = "This slide as PNG";

    /// <summary>This slide as JPEG</summary>
    public string ThisSlideAsJPEG { get; set; } = "This slide as JPEG";

    /// <summary>All slides as PNG (.zip)</summary>
    public string AllSlidesAsPNGZip { get; set; } = "All slides as PNG (.zip)";

    /// <summary>Only images can be dropped onto a slide.</summary>
    public string OnlyImagesCanBeDroppedOntoA { get; set; } = "Only images can be dropped onto a slide.";

    /// <summary>Play the deck full screen, from this slide</summary>
    public string PlayTheDeckFullScreenFromThis { get; set; } = "Play the deck full screen, from this slide";

    /// <summary>Paste the copied shape</summary>
    public string PasteTheCopiedShape { get; set; } = "Paste the copied shape";

    /// <summary>Cut the selected shape</summary>
    public string CutTheSelectedShape { get; set; } = "Cut the selected shape";

    /// <summary>Copy the selected shape</summary>
    public string CopyTheSelectedShape { get; set; } = "Copy the selected shape";

    /// <summary>Duplicate the selected shape</summary>
    public string DuplicateTheSelectedShape { get; set; } = "Duplicate the selected shape";

    /// <summary>To front</summary>
    public string ToFront { get; set; } = "To front";

    /// <summary>Forward</summary>
    public string Forward { get; set; } = "Forward";

    /// <summary>Backward</summary>
    public string Backward { get; set; } = "Backward";

    /// <summary>To back</summary>
    public string ToBack { get; set; } = "To back";

    /// <summary>Tap to add notes</summary>
    public string TapToAddNotes { get; set; } = "Tap to add notes";

    /// <summary>Bulleted list</summary>
    public string BulletedList { get; set; } = "Bulleted list";

    /// <summary>Numbered list</summary>
    public string NumberedList { get; set; } = "Numbered list";

    /// <summary>Outdent</summary>
    public string Outdent { get; set; } = "Outdent";

    /// <summary>Indent</summary>
    public string Indent { get; set; } = "Indent";

    /// <summary>Add a text box</summary>
    public string AddATextBox { get; set; } = "Add a text box";

    /// <summary>Delete the selected shape</summary>
    public string DeleteTheSelectedShape { get; set; } = "Delete the selected shape";

    /// <summary>Editing a cell — Tab moves to the next one</summary>
    public string EditingACellTabMovesToThe { get; set; } = "Editing a cell — Tab moves to the next one";

    /// <summary>Editing text — double-tap a word to select it, Esc to leave</summary>
    public string EditingTextDoubleTapAWordTo { get; set; } = "Editing text — double-tap a word to select it, Esc to leave";

    /// <summary>Group selected — double-tap to select a shape inside it</summary>
    public string GroupSelectedDoubleTapToSelectA { get; set; } = "Group selected — double-tap to select a shape inside it";

    /// <summary>Shape selected — double-tap to edit its text</summary>
    public string ShapeSelectedDoubleTapToEditIts { get; set; } = "Shape selected — double-tap to edit its text";

    /// <summary>Tap a shape to select it; double-tap to edit its text.</summary>
    public string TapAShapeToSelectItDouble { get; set; } = "Tap a shape to select it; double-tap to edit its text.";

    /// <summary>Replace the current match</summary>
    public string ReplaceTheCurrentMatch { get; set; } = "Replace the current match";

    /// <summary>Replace every match</summary>
    public string ReplaceEveryMatch { get; set; } = "Replace every match";

    /// <summary>Select every shape</summary>
    public string SelectEveryShape { get; set; } = "Select every shape";

    /// <summary>Duration</summary>
    public string Duration { get; set; } = "Duration";

    /// <summary>Every slide takes this slide's transition</summary>
    public string EverySlideTakesThisSlideSTransition { get; set; } = "Every slide takes this slide's transition";

    /// <summary>After</summary>
    public string After { get; set; } = "After";

    /// <summary>Remove the selected shapes' animations</summary>
    public string RemoveTheSelectedShapesAnimations { get; set; } = "Remove the selected shapes' animations";

    /// <summary>Start</summary>
    public string Start { get; set; } = "Start";

    /// <summary>Play this animation earlier</summary>
    public string PlayThisAnimationEarlier { get; set; } = "Play this animation earlier";

    /// <summary>Delay</summary>
    public string Delay { get; set; } = "Delay";

    /// <summary>Play this animation later</summary>
    public string PlayThisAnimationLater { get; set; } = "Play this animation later";

    /// <summary>Size (in)</summary>
    public string SizeIn { get; set; } = "Size (in)";

    /// <summary>Height</summary>
    public string Height { get; set; } = "Height";

    /// <summary>Width</summary>
    public string Width { get; set; } = "Width";

    /// <summary>Insert a row above</summary>
    public string InsertARowAbove { get; set; } = "Insert a row above";

    /// <summary>Insert a row below</summary>
    public string InsertARowBelow { get; set; } = "Insert a row below";

    /// <summary>Delete the row</summary>
    public string DeleteTheRow { get; set; } = "Delete the row";

    /// <summary>Insert a column to the left</summary>
    public string InsertAColumnToTheLeft { get; set; } = "Insert a column to the left";

    /// <summary>Insert a column to the right</summary>
    public string InsertAColumnToTheRight { get; set; } = "Insert a column to the right";

    /// <summary>Delete the column</summary>
    public string DeleteTheColumn { get; set; } = "Delete the column";

    /// <summary>Merge the selected block of cells</summary>
    public string MergeTheSelectedBlockOfCells { get; set; } = "Merge the selected block of cells";

    /// <summary>Undo a merge</summary>
    public string UndoAMerge { get; set; } = "Undo a merge";

    /// <summary>Collapse All</summary>
    public string CollapseAll { get; set; } = "Collapse All";

    /// <summary>Expand All</summary>
    public string ExpandAll { get; set; } = "Expand All";

    /// <summary>Accent 1</summary>
    public string Accent1 { get; set; } = "Accent 1";

    /// <summary>Accent 2</summary>
    public string Accent2 { get; set; } = "Accent 2";

    /// <summary>Accent 3</summary>
    public string Accent3 { get; set; } = "Accent 3";

    /// <summary>Accent 4</summary>
    public string Accent4 { get; set; } = "Accent 4";

    /// <summary>Accent 5</summary>
    public string Accent5 { get; set; } = "Accent 5";

    /// <summary>Accent 6</summary>
    public string Accent6 { get; set; } = "Accent 6";

    /// <summary>Sorter</summary>
    public string Sorter { get; set; } = "Sorter";

    /// <summary>Drag a slide to move it; double-tap to open it</summary>
    public string DragASlideToMoveItDouble2 { get; set; } = "Drag a slide to move it; double-tap to open it";

    /// <summary>Outline — edit titles and text; a tab at the start of a line indents it</summary>
    public string OutlineEditTitlesAndTextATab { get; set; } = "Outline — edit titles and text; a tab at the start of a line indents it";

    /// <summary>Shapes selected — Ctrl+G groups them</summary>
    public string ShapesSelectedCtrlGGroupsThem { get; set; } = "Shapes selected — Ctrl+G groups them";

    /// <summary>Web page or file</summary>
    public string WebPageOrFile { get; set; } = "Web page or file";

    /// <summary>Slide in this presentation</summary>
    public string SlideInThisPresentation { get; set; } = "Slide in this presentation";

    /// <summary>Show action</summary>
    public string ShowAction { get; set; } = "Show action";

    /// <summary>Address</summary>
    public string Address { get; set; } = "Address";

    /// <summary>Slide</summary>
    public string Slide { get; set; } = "Slide";

    /// <summary>Footer text</summary>
    public string FooterText { get; set; } = "Footer text";

    /// <summary>Width (in)</summary>
    public string WidthIn { get; set; } = "Width (in)";

    /// <summary>Height (in)</summary>
    public string HeightIn { get; set; } = "Height (in)";

    /// <summary>Scale content to fit (Ensure Fit)</summary>
    public string ScaleContentToFitEnsureFit { get; set; } = "Scale content to fit (Ensure Fit)";

    /// <summary>Solid fill</summary>
    public string SolidFill { get; set; } = "Solid fill";

    /// <summary>Gradient fill</summary>
    public string GradientFill { get; set; } = "Gradient fill";

    /// <summary>Picture fill</summary>
    public string PictureFill { get; set; } = "Picture fill";

    /// <summary>Insert Video</summary>
    public string InsertVideo { get; set; } = "Insert Video";

    /// <summary>Chart title</summary>
    public string ChartTitle { get; set; } = "Chart title";

    /// <summary>New Presentation</summary>
    public string NewPresentation { get; set; } = "New Presentation";

    /// <summary>Export to PDF</summary>
    public string ExportToPDF { get; set; } = "Export to PDF";

    /// <summary>Export Slide as PNG</summary>
    public string ExportSlideAsPNG { get; set; } = "Export Slide as PNG";

    /// <summary>Export All Slides as PNG</summary>
    public string ExportAllSlidesAsPNG { get; set; } = "Export All Slides as PNG";

    /// <summary>Zoom 100%</summary>
    public string Zoom100Percent { get; set; } = "Zoom 100%";

    // ---- formats and names the engine writes ----

    /// <summary>Change Case: lowercase.</summary>
    public string Lowercase { get; set; } = "lowercase";

    /// <summary>Change Case: toggle case.</summary>
    public string ToggleCase { get; set; } = "tOGGLE cASE";

    /// <summary>The Merge Cells tooltip.</summary>
    public string MergeCellsTip { get; set; } = "Shift+click a second cell to select a block";

    /// <summary>The delete-slide confirmation's title; {0} is the slide number.</summary>
    public string DeleteSlideQuestion { get; set; } = "Delete slide {0}?";

    /// <summary>The delete-slide confirmation's body; {0} describes the slide.</summary>
    public string WillBeRemovedFromTheDeck { get; set; } = "{0} will be removed from the deck. You can undo this.";

    /// <summary>Describes a titled slide in the delete confirmation; {0} is its title.</summary>
    public string TitleAndEverythingOnIt { get; set; } = "“{0}” and everything on it";

    /// <summary>The chart data dialog's add-series button.</summary>
    public string AddSeries { get; set; } = "+ Series";

    /// <summary>The chart data dialog's add-category button.</summary>
    public string AddCategory { get; set; } = "+ Category";

    /// <summary>An untitled slide in a list; {0} is its number.</summary>
    public string SlideNumbered { get; set; } = "Slide {0}";

    /// <summary>An unnamed shape in the animation pane; {0} is its id.</summary>
    public string ShapeNumbered { get; set; } = "Shape {0}";

    /// <summary>The outline view's title box name; {0} is the slide number.</summary>
    public string SlideTitleLabel { get; set; } = "Slide {0} title";

    /// <summary>The outline view's text box name; {0} is the slide number.</summary>
    public string SlideTextLabel { get; set; } = "Slide {0} text";

    /// <summary>A theme accent colour; {0} is 1-6.</summary>
    public string AccentNumbered { get; set; } = "Accent {0}";

    /// <summary>Fit Slide to Window, in the command search.</summary>
    public string FitSlideToWindowCommand { get; set; } = "Fit Slide to Window";

    /// <summary>A new blank deck's name; {0} counts up from 1.</summary>
    public string UntitledPresentation { get; set; } = "Presentation{0}";

    /// <summary>A new chart series' name; {0} is its number.</summary>
    public string SeriesNumbered { get; set; } = "Series {0}";

    /// <summary>A new chart category's name; {0} is its number.</summary>
    public string CategoryNumbered { get; set; } = "Category {0}";

    /// <summary>A new chart's title.</summary>
    public string SampleChartTitle { get; set; } = "Chart Title";

    /// <summary>A new pie chart's title and series.</summary>
    public string SampleChartSales { get; set; } = "Sales";

    /// <summary>The column chart type.</summary>
    public string ChartColumn { get; set; } = "Column";

    /// <summary>The bar chart type.</summary>
    public string ChartBar { get; set; } = "Bar";

    /// <summary>The line chart type.</summary>
    public string ChartLine { get; set; } = "Line";

    /// <summary>The pie chart type.</summary>
    public string ChartPie { get; set; } = "Pie";

    /// <summary>The Appear animation effect.</summary>
    public string AnimationAppear { get; set; } = "Appear";

    /// <summary>The Fade animation effect.</summary>
    public string AnimationFade { get; set; } = "Fade";

    /// <summary>The Fly In animation effect.</summary>
    public string AnimationFlyIn { get; set; } = "Fly In";

    /// <summary>The Wipe animation effect.</summary>
    public string AnimationWipe { get; set; } = "Wipe";

    /// <summary>The Zoom animation effect.</summary>
    public string AnimationZoom { get; set; } = "Zoom";

    /// <summary>The Grow/Shrink animation effect.</summary>
    public string AnimationGrowShrink { get; set; } = "Grow/Shrink";

    /// <summary>The Spin animation effect.</summary>
    public string AnimationSpin { get; set; } = "Spin";

    /// <summary>The Pulse animation effect.</summary>
    public string AnimationPulse { get; set; } = "Pulse";

    /// <summary>The Disappear animation effect.</summary>
    public string AnimationDisappear { get; set; } = "Disappear";

    /// <summary>The Fade Out animation effect.</summary>
    public string AnimationFadeOut { get; set; } = "Fade Out";

    /// <summary>The Fly Out animation effect.</summary>
    public string AnimationFlyOut { get; set; } = "Fly Out";

    /// <summary>The Custom animation effect.</summary>
    public string AnimationCustom { get; set; } = "Custom";

    /// <summary>The None transition.</summary>
    public string TransitionNone { get; set; } = "None";

    /// <summary>The Fade transition.</summary>
    public string TransitionFade { get; set; } = "Fade";

    /// <summary>The Push transition.</summary>
    public string TransitionPush { get; set; } = "Push";

    /// <summary>The Wipe transition.</summary>
    public string TransitionWipe { get; set; } = "Wipe";

    /// <summary>The Split transition.</summary>
    public string TransitionSplit { get; set; } = "Split";

    /// <summary>The Reveal transition.</summary>
    public string TransitionReveal { get; set; } = "Reveal";

    /// <summary>The Cover transition.</summary>
    public string TransitionCover { get; set; } = "Cover";

    /// <summary>The Zoom transition.</summary>
    public string TransitionZoom { get; set; } = "Zoom";

    /// <summary>The Morph transition.</summary>
    public string TransitionMorph { get; set; } = "Morph";

    /// <summary>The Custom transition.</summary>
    public string TransitionCustom { get; set; } = "Custom";

    /// <summary>The From Bottom effect option.</summary>
    public string FromBottom { get; set; } = "From Bottom";

    /// <summary>The From Top effect option.</summary>
    public string FromTop { get; set; } = "From Top";

    /// <summary>The From Left effect option.</summary>
    public string FromLeft { get; set; } = "From Left";

    /// <summary>The From Right effect option.</summary>
    public string FromRight { get; set; } = "From Right";

    /// <summary>The Horizontal In effect option.</summary>
    public string HorizontalIn { get; set; } = "Horizontal In";

    /// <summary>The Horizontal Out effect option.</summary>
    public string HorizontalOut { get; set; } = "Horizontal Out";

    /// <summary>The Vertical In effect option.</summary>
    public string VerticalIn { get; set; } = "Vertical In";

    /// <summary>The Vertical Out effect option.</summary>
    public string VerticalOut { get; set; } = "Vertical Out";

    /// <summary>The In effect option.</summary>
    public string DirectionIn { get; set; } = "In";

    /// <summary>The Out effect option.</summary>
    public string DirectionOut { get; set; } = "Out";

    /// <summary>The Colored Fill quick style.</summary>
    public string ColoredFill { get; set; } = "Colored Fill";

    /// <summary>The Colored Outline quick style.</summary>
    public string ColoredOutline { get; set; } = "Colored Outline";

    /// <summary>The Subtle Effect quick style.</summary>
    public string SubtleEffect { get; set; } = "Subtle Effect";

    /// <summary>The Intense Effect quick style.</summary>
    public string IntenseEffect { get; set; } = "Intense Effect";

    /// <summary>The Info page's hidden-slide count.</summary>
    public string HiddenSlides { get; set; } = "Hidden slides";

    /// <summary>The Info page's word count.</summary>
    public string Words { get; set; } = "Words";

    /// <summary>The Info page's count of slides with notes.</summary>
    public string SlidesWithNotes { get; set; } = "Slides with notes";

    /// <summary>The Project update template.</summary>
    public string ProjectUpdate { get; set; } = "Project update";

    /// <summary>The Project update template's description.</summary>
    public string ProjectUpdateDescription { get; set; } = "Title and content slides for a status review, on the Slate theme";

    /// <summary>The Pitch deck template.</summary>
    public string PitchDeck { get; set; } = "Pitch deck";

    /// <summary>The Pitch deck template's description.</summary>
    public string PitchDeckDescription { get; set; } = "Problem, solution, market, model, team and the ask, on the Midnight theme";

    /// <summary>The Lesson template.</summary>
    public string Lesson { get; set; } = "Lesson";

    /// <summary>The Lesson template's description.</summary>
    public string LessonDescription { get; set; } = "Objectives, a concept, an example and practice, on the Botanical theme";

    /// <summary>The template category.</summary>
    public string Featured { get; set; } = "Featured";

    /// <summary>A master in a deck with several; {0} is its number.</summary>
    public string SlideMasterNumbered { get; set; } = "Slide Master {0}";

    /// <summary>Fills a format string from this class under the current culture.</summary>
    public string Format(string format, params object?[] args) => string.Format(CultureInfo.CurrentCulture, format, args);

    /// <summary>The name a chart type's menu entry shows.</summary>
    public string ChartKindName(SlideChartKind kind) => kind switch
    {
        SlideChartKind.Bar => this.ChartBar,
        SlideChartKind.Line => this.ChartLine,
        SlideChartKind.Pie => this.ChartPie,
        _ => this.ChartColumn
    };

    /// <summary>The name the animation gallery shows for an effect.</summary>
    public string AnimationName(SlideAnimationEffect effect) => effect switch
    {
        SlideAnimationEffect.Appear => this.AnimationAppear,
        SlideAnimationEffect.Fade => this.AnimationFade,
        SlideAnimationEffect.FlyIn => this.AnimationFlyIn,
        SlideAnimationEffect.Wipe => this.AnimationWipe,
        SlideAnimationEffect.Zoom => this.AnimationZoom,
        SlideAnimationEffect.GrowShrink => this.AnimationGrowShrink,
        SlideAnimationEffect.Spin => this.AnimationSpin,
        SlideAnimationEffect.Pulse => this.AnimationPulse,
        SlideAnimationEffect.Disappear => this.AnimationDisappear,
        SlideAnimationEffect.FadeOut => this.AnimationFadeOut,
        SlideAnimationEffect.FlyOut => this.AnimationFlyOut,
        _ => this.AnimationCustom
    };

    /// <summary>The name the transition gallery shows.</summary>
    public string TransitionName(SlideTransitionKind kind) => kind switch
    {
        SlideTransitionKind.None => this.TransitionNone,
        SlideTransitionKind.Fade => this.TransitionFade,
        SlideTransitionKind.Push => this.TransitionPush,
        SlideTransitionKind.Wipe => this.TransitionWipe,
        SlideTransitionKind.Split => this.TransitionSplit,
        SlideTransitionKind.Reveal => this.TransitionReveal,
        SlideTransitionKind.Cover => this.TransitionCover,
        SlideTransitionKind.Zoom => this.TransitionZoom,
        SlideTransitionKind.Morph => this.TransitionMorph,
        _ => this.TransitionCustom
    };

    /// <summary>The name an Effect Options menu shows for a direction.</summary>
    public string DirectionName(SlideTransitionDirection direction) => direction switch
    {
        SlideTransitionDirection.FromBottom => this.FromBottom,
        SlideTransitionDirection.FromTop => this.FromTop,
        SlideTransitionDirection.FromLeft => this.FromLeft,
        SlideTransitionDirection.FromRight => this.FromRight,
        SlideTransitionDirection.HorizontalIn => this.HorizontalIn,
        SlideTransitionDirection.HorizontalOut => this.HorizontalOut,
        SlideTransitionDirection.VerticalIn => this.VerticalIn,
        SlideTransitionDirection.VerticalOut => this.VerticalOut,
        SlideTransitionDirection.In => this.DirectionIn,
        _ => this.DirectionOut
    };

    /// <summary>The name the Quick Styles menu shows for a kind.</summary>
    public string QuickStyleName(SlideQuickStyleKind kind) => kind switch
    {
        SlideQuickStyleKind.ColoredFill => this.ColoredFill,
        SlideQuickStyleKind.ColoredOutline => this.ColoredOutline,
        SlideQuickStyleKind.SubtleEffect => this.SubtleEffect,
        _ => this.IntenseEffect
    };
}

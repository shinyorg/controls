namespace Shiny.Maui.Controls.ImageEditor;

/// <summary>
/// The words an <c>ImageEditor</c> shows or reads out on its own: the ribbon's tabs, groups and tool
/// names, the quick-access commands, option tooltips, the crop hint and the zoom readout. English by
/// default; hand the editor a new instance with your own text for an app in another language.
/// <c>CropApplyText</c>, <c>CropCancelText</c> and (MAUI) <c>SaveText</c> stay properties of the
/// editor itself. A few entries are only used by one host, noted on each.
/// </summary>
public class ImageEditorStrings
{
    /// <summary>The undo command.</summary>
    public string UndoText { get; set; } = "Undo";

    /// <summary>The redo command.</summary>
    public string RedoText { get; set; } = "Redo";

    /// <summary>The reset command.</summary>
    public string ResetText { get; set; } = "Reset";

    /// <summary>The main tab.</summary>
    public string HomeTabText { get; set; } = "Home";

    /// <summary>The zoom tab.</summary>
    public string ViewTabText { get; set; } = "View";

    /// <summary>The group holding Move, Crop, Draw and Text.</summary>
    public string ToolsGroupText { get; set; } = "Tools";

    /// <summary>The group holding the shape tools.</summary>
    public string ShapesGroupText { get; set; } = "Shapes";

    /// <summary>The group holding Rotate and the app's own actions.</summary>
    public string ImageGroupText { get; set; } = "Image";

    /// <summary>The zoom group.</summary>
    public string ZoomGroupText { get; set; } = "Zoom";

    /// <summary>The move tool.</summary>
    public string MoveText { get; set; } = "Move";

    /// <summary>The crop tool.</summary>
    public string CropText { get; set; } = "Crop";

    /// <summary>The freehand drawing tool, and its options tab.</summary>
    public string DrawText { get; set; } = "Draw";

    /// <summary>The text tool, and its options tab.</summary>
    public string TextToolText { get; set; } = "Text";

    /// <summary>The line tool.</summary>
    public string LineText { get; set; } = "Line";

    /// <summary>The arrow tool.</summary>
    public string ArrowText { get; set; } = "Arrow";

    /// <summary>The rectangle tool.</summary>
    public string RectangleText { get; set; } = "Rectangle";

    /// <summary>The ellipse tool.</summary>
    public string EllipseText { get; set; } = "Ellipse";

    /// <summary>The circle tool.</summary>
    public string CircleText { get; set; } = "Circle";

    /// <summary>The rotate command.</summary>
    public string RotateText { get; set; } = "Rotate";

    /// <summary>The zoom-out command.</summary>
    public string ZoomOutText { get; set; } = "Zoom out";

    /// <summary>The zoom-in command.</summary>
    public string ZoomInText { get; set; } = "Zoom in";

    /// <summary>Blazor: the zoom-out button's short label.</summary>
    public string ZoomOutShortText { get; set; } = "Out";

    /// <summary>Blazor: the zoom-in button's short label.</summary>
    public string ZoomInShortText { get; set; } = "In";

    /// <summary>The fit-to-view command's label.</summary>
    public string FitText { get; set; } = "Fit";

    /// <summary>Blazor: the fit-to-view command's tooltip.</summary>
    public string FitToViewText { get; set; } = "Fit to view";

    /// <summary>Blazor: the zoom readout's tooltip.</summary>
    public string ResetZoomText { get; set; } = "Reset zoom";

    /// <summary>The zoom readout; <c>{0}</c> is the percentage.</summary>
    public string ZoomPercentText { get; set; } = "{0}%";

    /// <summary>The options tab of a shape tool.</summary>
    public string ShapeTabText { get; set; } = "Shape";

    /// <summary>The caption over the text tool's options tab.</summary>
    public string TextToolsText { get; set; } = "Text Tools";

    /// <summary>The caption over a shape tool's options tab.</summary>
    public string ShapeToolsText { get; set; } = "Shape Tools";

    /// <summary>The caption over a drawing tool's options tab.</summary>
    public string DrawingToolsText { get; set; } = "Drawing Tools";

    /// <summary>A shape's outline group.</summary>
    public string BorderGroupText { get; set; } = "Border";

    /// <summary>The ink colour group, and the colour swatch's tooltip.</summary>
    public string ColourText { get; set; } = "Colour";

    /// <summary>A shape's fill group, and the fill toggle while a fill is on.</summary>
    public string FillText { get; set; } = "Fill";

    /// <summary>Blazor: the fill toggle while there is no fill.</summary>
    public string NoFillText { get; set; } = "No fill";

    /// <summary>MAUI: what a screen reader says for the fill toggle while a fill is on.</summary>
    public string FillOnText { get; set; } = "Fill on";

    /// <summary>MAUI: what a screen reader says for the fill toggle while there is no fill.</summary>
    public string FillOffText { get; set; } = "Fill off";

    /// <summary>Blazor: the fill colour swatch's tooltip.</summary>
    public string FillColourText { get; set; } = "Fill colour";

    /// <summary>Blazor: the fill opacity slider's tooltip and screen-reader name.</summary>
    public string FillOpacityText { get; set; } = "Fill opacity";

    /// <summary>The text tool's font group, and the font list's tooltip.</summary>
    public string FontText { get; set; } = "Font";

    /// <summary>Blazor: the font size list's tooltip.</summary>
    public string FontSizeText { get; set; } = "Font size";

    /// <summary>A font size; <c>{0}</c> is the number, in the current culture.</summary>
    public string PointsText { get; set; } = "{0} pt";

    /// <summary>Blazor: a stroke width button's tooltip; <c>{0}</c> is the width.</summary>
    public string StrokeWidthText { get; set; } = "{0}px";

    /// <summary>MAUI: the Done button of the font and font size pickers.</summary>
    public string DoneText { get; set; } = "Done";

    /// <summary>The hint shown between Cancel and Apply while cropping.</summary>
    public string CropHintText { get; set; } = "Drag the edges to crop";

    /// <summary>The placeholder of the box a text annotation is typed into.</summary>
    public string TextPlaceholder { get; set; } = "Type here...";
}

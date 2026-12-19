using System.Globalization;
using Shiny.Controls.Office.Document;
using Shiny.Controls.Office.Shapes;
using Shiny.Controls.Office.Shell;
using Shiny.Controls.Office.Spreadsheet;
using Shiny.Controls.Office.Text;

namespace Shiny.Controls.Office;

/// <summary>The lookups that pick one of the words above for an app, a state or a built-in item.</summary>
public partial class OfficeStrings
{
    /// <summary>Fills one of the format strings (those with <c>{0}</c>) under the current culture.</summary>
    public static string Fill(string format, params object?[] args)
        => string.Format(CultureInfo.CurrentCulture, format, args);

    internal static readonly OfficeStrings Default = new();


    /// <summary>What <paramref name="app"/> calls its file inside a sentence — "document", "workbook".</summary>
    public string DocumentNounFor(OfficeApp app) => app switch
    {
        OfficeApp.Excel => this.WorkbookNoun,
        OfficeApp.PowerPoint => this.PresentationNoun,
        OfficeApp.OneNote => this.NotebookNoun,
        _ => this.DocumentNoun
    };

    /// <summary><see cref="DocumentNounFor"/> with its first letter in capitals, for a title.</summary>
    public string TitleNounFor(OfficeApp app)
    {
        var noun = this.DocumentNounFor(app);
        return noun.Length == 0 ? noun : CultureInfo.CurrentCulture.TextInfo.ToUpper(noun[0]) + noun[1..];
    }

    /// <summary>What an unsaved file of <paramref name="app"/> is called — "Document1", "Book1".</summary>
    public string DefaultDocumentNameFor(OfficeApp app) => app switch
    {
        OfficeApp.Excel => this.NewWorkbookName,
        OfficeApp.PowerPoint => this.NewPresentationName,
        OfficeApp.OneNote => this.NewNotebookName,
        _ => this.NewDocumentName
    };

    /// <summary>The blank template's name for <paramref name="app"/>.</summary>
    public string BlankTemplateNameFor(OfficeApp app) => app switch
    {
        OfficeApp.Excel => this.BlankWorkbook,
        OfficeApp.PowerPoint => this.BlankPresentation,
        OfficeApp.OneNote => this.BlankNotebook,
        _ => this.BlankDocument
    };

    /// <summary>The backstage Home headline for <paramref name="app"/>.</summary>
    public string HeadlineFor(OfficeApp app) => app switch
    {
        OfficeApp.Excel => this.ExcelHeadline,
        OfficeApp.PowerPoint => this.PowerPointHeadline,
        OfficeApp.OneNote => this.OneNoteHeadline,
        _ => this.WordHeadline
    };

    /// <summary>The greeting for the hour of <paramref name="now"/>.</summary>
    public string GreetingFor(DateTime now) => now.Hour switch
    {
        < 5 => this.GoodEvening,
        < 12 => this.GoodMorning,
        < 18 => this.GoodAfternoon,
        _ => this.GoodEvening
    };

    /// <summary>The title bar's save-state words, or null for <see cref="OfficeSaveState.None"/>.</summary>
    public string? SaveStateFor(OfficeSaveState state) => state switch
    {
        OfficeSaveState.Saved => this.Saved,
        OfficeSaveState.SavedLocally => this.SavedLocally,
        OfficeSaveState.Saving => this.Saving,
        OfficeSaveState.Unsaved => this.UnsavedChanges,
        OfficeSaveState.Error => this.CouldNotSave,
        _ => null
    };

    /// <summary>The mode dropdown's title for <paramref name="mode"/>.</summary>
    public string EditModeTitleFor(OfficeEditMode mode) => mode switch
    {
        OfficeEditMode.Reviewing => this.ModeReviewing,
        OfficeEditMode.Viewing => this.ModeViewing,
        _ => this.ModeEditing
    };

    /// <summary>The mode dropdown's second line for <paramref name="mode"/>.</summary>
    public string EditModeDescriptionFor(OfficeEditMode mode) => mode switch
    {
        OfficeEditMode.Reviewing => this.ModeReviewingDescription,
        OfficeEditMode.Viewing => this.ModeViewingDescription,
        _ => this.ModeEditingDescription
    };

    /// <summary>
    /// The tooltip for a view mode: these words for the built-in <see cref="OfficeViewModes"/>, the mode's
    /// own <see cref="OfficeViewMode.Text"/> for one a host made.
    /// </summary>
    public string ViewModeTextFor(OfficeViewMode mode)
    {
        if (ReferenceEquals(mode, OfficeViewModes.Read)) return this.ReadMode;
        if (ReferenceEquals(mode, OfficeViewModes.Print)) return this.PrintLayout;
        if (ReferenceEquals(mode, OfficeViewModes.Web)) return this.WebLayout;
        if (ReferenceEquals(mode, OfficeViewModes.Normal) || ReferenceEquals(mode, OfficeViewModes.SlideNormal)) return this.NormalView;
        if (ReferenceEquals(mode, OfficeViewModes.PageLayout)) return this.PageLayout;
        if (ReferenceEquals(mode, OfficeViewModes.PageBreak)) return this.PageBreakPreview;
        if (ReferenceEquals(mode, OfficeViewModes.Sorter)) return this.SlideSorter;
        if (ReferenceEquals(mode, OfficeViewModes.Reading)) return this.ReadingView;
        return mode.Text;
    }

    /// <summary>The name of a built-in <see cref="OfficeFileFormats"/> format; a host's own keeps its <see cref="OfficeFileFormat.Name"/>.</summary>
    public string FileFormatNameFor(OfficeFileFormat format) => this.FileFormatTextFor(format, description: false);

    /// <summary>The description of a built-in <see cref="OfficeFileFormats"/> format; a host's own keeps its <see cref="OfficeFileFormat.Description"/>.</summary>
    public string FileFormatDescriptionFor(OfficeFileFormat format) => this.FileFormatTextFor(format, description: true);

    string FileFormatTextFor(OfficeFileFormat format, bool description)
    {
        if (ReferenceEquals(format, OfficeFileFormats.Docx)) return description ? this.WordDocumentFormatDescription : this.WordDocumentFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Xlsx)) return description ? this.ExcelWorkbookFormatDescription : this.ExcelWorkbookFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Pptx)) return description ? this.PowerPointFormatDescription : this.PowerPointFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Notebook)) return description ? this.NotebookFormatDescription : this.NotebookFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Pdf)) return description ? this.PdfFormatDescription : this.PdfFormat;
        if (ReferenceEquals(format, OfficeFileFormats.PlainText)) return description ? this.PlainTextFormatDescription : this.PlainTextFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Html)) return description ? this.WebPageFormatDescription : this.WebPageFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Csv)) return description ? this.CsvFormatDescription : this.CsvFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Png)) return description ? this.PngFormatDescription : this.PngFormat;
        if (ReferenceEquals(format, OfficeFileFormats.Jpeg)) return description ? this.JpegFormatDescription : this.JpegFormat;
        return description ? format.Description : format.Name;
    }

    /// <summary>The display name of an insertable shape.</summary>
    public string ShapeNameFor(ShapeGeometry geometry) => geometry switch
    {
        ShapeGeometry.Rectangle => this.ShapeRectangle,
        ShapeGeometry.RoundedRectangle => this.ShapeRoundedRectangle,
        ShapeGeometry.Ellipse => this.ShapeEllipse,
        ShapeGeometry.Triangle => this.ShapeTriangle,
        ShapeGeometry.RightTriangle => this.ShapeRightTriangle,
        ShapeGeometry.Diamond => this.ShapeDiamond,
        ShapeGeometry.Pentagon => this.ShapePentagon,
        ShapeGeometry.Hexagon => this.ShapeHexagon,
        ShapeGeometry.Star5 => this.ShapeStar,
        ShapeGeometry.RightArrow => this.ShapeRightArrow,
        ShapeGeometry.LeftArrow => this.ShapeLeftArrow,
        ShapeGeometry.UpArrow => this.ShapeUpArrow,
        ShapeGeometry.DownArrow => this.ShapeDownArrow,
        ShapeGeometry.Chevron => this.ShapeChevron,
        ShapeGeometry.Parallelogram => this.ShapeParallelogram,
        ShapeGeometry.Trapezoid => this.ShapeTrapezoid,
        ShapeGeometry.Plus => this.ShapePlus,
        ShapeGeometry.Can => this.ShapeCylinder,
        ShapeGeometry.Cloud => this.ShapeCloud,
        ShapeGeometry.Line => this.ShapeLine,
        _ => geometry.ToString()
    };

    /// <summary>The display name of a highlight swatch, keyed on its OOXML name.</summary>
    public string HighlightNameFor(HighlightPalette.Swatch swatch) => swatch.Name switch
    {
        "yellow" => this.HighlightYellow,
        "green" => this.HighlightBrightGreen,
        "cyan" => this.HighlightTurquoise,
        "magenta" => this.HighlightPink,
        "blue" => this.HighlightBlue,
        "red" => this.HighlightRed,
        "darkBlue" => this.HighlightDarkBlue,
        "darkCyan" => this.HighlightTeal,
        "darkGreen" => this.HighlightGreen,
        "darkMagenta" => this.HighlightViolet,
        "darkRed" => this.HighlightDarkRed,
        "darkYellow" => this.HighlightDarkYellow,
        "darkGray" => this.HighlightGray50,
        "lightGray" => this.HighlightGray25,
        "black" => this.HighlightBlack,
        "white" => this.HighlightWhite,
        _ => swatch.DisplayName
    };

    /// <summary>The display name of a highlight colour, or <see cref="CustomColor"/> for one not in the palette.</summary>
    public string HighlightNameFor(ArgbColor color)
    {
        var swatch = HighlightPalette.Swatches.FirstOrDefault(x => x.Color == color);
        return swatch is null ? this.CustomColor : this.HighlightNameFor(swatch);
    }

    /// <summary>The name of a built-in page margins preset; another keeps its own.</summary>
    public string MarginPresetNameFor(PageMarginPreset preset)
    {
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Normal) return this.MarginsNormal;
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Narrow) return this.MarginsNarrow;
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Moderate) return this.MarginsModerate;
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Wide) return this.MarginsWide;
        return preset.Name;
    }

    /// <summary>The measurements line of a built-in page margins preset; another keeps its own.</summary>
    public string MarginPresetDescriptionFor(PageMarginPreset preset)
    {
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Normal) return this.MarginsNormalDescription;
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Narrow) return this.MarginsNarrowDescription;
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Moderate) return this.MarginsModerateDescription;
        if (preset.Margins == Shiny.Controls.Office.Document.PageMargins.Wide) return this.MarginsWideDescription;
        return preset.Description;
    }

    /// <summary>The name of a tab stop alignment — "Left Tab".</summary>
    public string TabStopNameFor(OfficeTabAlignment alignment) => alignment switch
    {
        OfficeTabAlignment.Center => this.CenterTab,
        OfficeTabAlignment.Right => this.RightTab,
        OfficeTabAlignment.Decimal => this.DecimalTab,
        _ => this.LeftTab
    };

    /// <summary>The zoom dialog's label for a preset.</summary>
    public string ZoomPresetTextFor(OfficeZoomPreset preset) => preset switch
    {
        OfficeZoomPreset.Percent200 => OfficeZoomModel.Format(2),
        OfficeZoomPreset.Percent100 => OfficeZoomModel.Format(1),
        OfficeZoomPreset.Percent75 => OfficeZoomModel.Format(0.75),
        OfficeZoomPreset.PageWidth => this.PageWidth,
        OfficeZoomPreset.TextWidth => this.TextWidth,
        OfficeZoomPreset.WholePage => this.WholePage,
        _ => preset.ToString()
    };

    /// <summary>The gallery caption for one of Word's built-in quick styles, by style id; null for another.</summary>
    public string? StyleNameFor(string styleId) => styleId switch
    {
        "Normal" => this.StyleNormal,
        "NoSpacing" => this.StyleNoSpacing,
        "Heading1" => this.StyleHeading1,
        "Heading2" => this.StyleHeading2,
        "Heading3" => this.StyleHeading3,
        "Title" => this.StyleTitle,
        "Subtitle" => this.StyleSubtitle,
        "SubtleEmphasis" => this.StyleSubtleEmphasis,
        "Emphasis" => this.StyleEmphasis,
        "IntenseEmphasis" => this.StyleIntenseEmphasis,
        "Strong" => this.StyleStrong,
        "Quote" => this.StyleQuote,
        "IntenseQuote" => this.StyleIntenseQuote,
        "ListParagraph" => this.StyleListParagraph,
        _ => null
    };
}

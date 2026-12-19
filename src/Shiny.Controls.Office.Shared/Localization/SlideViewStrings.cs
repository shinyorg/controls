using System.Globalization;

namespace Shiny.Controls.Office;

/// <summary>
/// The words the slide viewer and slide show (SlideView) show on top of the shared <see cref="OfficeStrings"/>,
/// and the prompts an empty placeholder shows while a deck is edited. English by default; set any of them
/// to show it in another language. A value with <c>{0}</c> in it is a format string.
/// </summary>
public class SlideViewStrings : OfficeStrings
{
    // ---- written by the engine ----

    /// <summary>The prompt an empty title placeholder shows.</summary>
    public string ClickToAddTitle { get; set; } = "Click to add title";

    /// <summary>The prompt an empty subtitle placeholder shows.</summary>
    public string ClickToAddSubtitle { get; set; } = "Click to add subtitle";

    /// <summary>The prompt an empty body placeholder shows, and the notes page's empty notes.</summary>
    public string ClickToAddText { get; set; } = "Click to add text";

    /// <summary>The section the earlier slides go into when the first section is added.</summary>
    public string DefaultSection { get; set; } = "Default Section";

    /// <summary>The slide counter on the show's control bar: {0} of {1}.</summary>
    public string SlideCounter { get; set; } = "{0} / {1}";

    /// <summary>The black screen after the last slide of a show.</summary>
    public string EndOfShowClickToExit { get; set; } = "End of slide show, click to exit.";

    /// <summary>The title of the sheet that plays a slide's video or audio outside the app.</summary>
    public string Play { get; set; } = "Play";

    /// <summary>Elapsed time</summary>
    public string ElapsedTime { get; set; } = "Elapsed time";

    /// <summary>Resume</summary>
    public string Resume { get; set; } = "Resume";

    /// <summary>Pause</summary>
    public string Pause { get; set; } = "Pause";

    /// <summary>End of slide show</summary>
    public string EndOfSlideShow { get; set; } = "End of slide show";

    /// <summary>Next slide</summary>
    public string NextSlide { get; set; } = "Next slide";

    /// <summary>No notes on this slide.</summary>
    public string NoNotesOnThisSlide { get; set; } = "No notes on this slide.";

    /// <summary>Previous</summary>
    public string Previous { get; set; } = "Previous";

    /// <summary>Next</summary>
    public string Next { get; set; } = "Next";

    /// <summary>Black</summary>
    public string Black { get; set; } = "Black";

    /// <summary>White</summary>
    public string White { get; set; } = "White";

    /// <summary>Smaller notes</summary>
    public string SmallerNotes { get; set; } = "Smaller notes";

    /// <summary>Larger notes</summary>
    public string LargerNotes { get; set; } = "Larger notes";

    /// <summary>End Show</summary>
    public string EndShow { get; set; } = "End Show";

    /// <summary>Previous slide</summary>
    public string PreviousSlide { get; set; } = "Previous slide";

    /// <summary>Notes</summary>
    public string Notes { get; set; } = "Notes";

    /// <summary>Exit</summary>
    public string Exit { get; set; } = "Exit";

    /// <summary>Slide Master</summary>
    public string SlideMaster { get; set; } = "Slide Master";

    /// <summary>Fills <see cref="SlideOfSlides"/> under the current culture.</summary>
    public string FormatSlideOfSlides(int position, int count)
        => string.Format(CultureInfo.CurrentCulture, this.SlideOfSlides, position, count);

    /// <summary>Fills <see cref="SlideCounter"/> under the current culture.</summary>
    public string FormatSlideCounter(int position, int count)
        => string.Format(CultureInfo.CurrentCulture, this.SlideCounter, position, count);

    /// <summary>The prompts, for telling whether a deck read with other strings must be read again.</summary>
    internal string PromptKey => string.Join('\u001f', this.ClickToAddTitle, this.ClickToAddSubtitle, this.ClickToAddText, this.SlideMaster);
}

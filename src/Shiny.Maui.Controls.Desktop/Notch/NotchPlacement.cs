#if !ANDROID && !IOS && !MACCATALYST
namespace Shiny.Maui.Controls.Desktop.Notch;

/// <summary>Where a notch window of any size goes, for the platform that puts it there.</summary>
/// <param name="HugNotch">On the display's camera notch, flush with the very top.</param>
/// <param name="TopMargin">See <see cref="NotchWindowOptions.TopMargin"/>.</param>
/// <param name="CoverMenuBar">See <see cref="NotchWindowOptions.CoverMenuBar"/>.</param>
/// <param name="DisplayId">The display, or null for the primary one.</param>
/// <param name="Position">See <see cref="INotchWindowService.HorizontalPosition"/>.</param>
/// <param name="Anchor">See <see cref="INotchWindowService.Anchor"/>: over everything else, when there is one.</param>
readonly record struct NotchPlacement(bool HugNotch, double TopMargin, bool CoverMenuBar, string? DisplayId, double Position, Point? Anchor)
{
    /// <summary>
    /// The window's left edge, from the left of an area <paramref name="areaWidth"/> wide: at the anchor, else centred
    /// on the camera or at the position, and always kept in the area.
    /// </summary>
    public double Left(double areaWidth, double width)
    {
        var wanted = this.Anchor is { } at ? at.X : (areaWidth * (this.HugNotch ? 0.5 : this.Position)) - (width / 2);
        return Math.Clamp(wanted, 0, Math.Max(0, areaWidth - width));
    }
}
#endif

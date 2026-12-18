using Microsoft.Maui.Controls;
using Shiny.Maui.Controls.Cells;
using Shouldly;
using Xunit;
using EntryCell = Shiny.Maui.Controls.Cells.EntryCell;
using LabelCell = Shiny.Maui.Controls.Cells.LabelCell;
using SwitchCell = Shiny.Maui.Controls.Cells.SwitchCell;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// A cell's title is centred on the row with its icon and accessory, and an entry cell's box is only as
/// high as the field it is on the desktop heads, so a text-box row lines its box up with its title and
/// is no taller than the box and the cell's padding.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class CellTitleLayoutTests
{
    [Fact]
    public void WithoutADescription_TheTitleSpansBothRows()
    {
        new Application();

        var cell = new EntryCell { Title = "Name" };

        // Spanning both rows, as the accessory does, centres the title on the box beside it.
        Grid.GetRowSpan(TitleArea(cell, "Name")).ShouldBe(2);
    }

    [Fact]
    public void WithADescription_TheTitleKeepsTheFirstRow()
    {
        new Application();

        var cell = new SwitchCell { Title = "Remote", Description = "Turns on with the mode" };

        Grid.GetRowSpan(TitleArea(cell, "Remote")).ShouldBe(1);
    }

    [Fact]
    public void RemovingTheDescription_SpansTheTitleAgain()
    {
        new Application();

        var cell = new LabelCell { Title = "Version", Description = "Installed" };
        cell.Description = null;

        Grid.GetRowSpan(TitleArea(cell, "Version")).ShouldBe(2);
    }

    [Fact]
    public void OnTheDesktopHeads_TheEntryKeepsItsNaturalHeight()
    {
        new Application();

        var cell = new EntryCell { Title = "Name" };
        var box = cell.GetVisualTreeDescendants().OfType<Entry>().Single();

        // The plain TFM is what the AppKit and GTK4 heads build from: no fixed height there, so an
        // NSTextField (which draws its text at the top of its frame) is no taller than its text.
        box.HeightRequest.ShouldBe(-1d);
    }

    static Grid TitleArea(CellBase cell, string title)
    {
        var label = cell.GetVisualTreeDescendants().OfType<Label>().Single(l => l.Text == title);
        return (Grid)label.Parent;
    }
}

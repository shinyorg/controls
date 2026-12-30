using Microsoft.Maui.Controls;
using Shiny.Maui.Controls.Cells;
using Shouldly;
using Xunit;
using TvTableSection = Shiny.Maui.Controls.Sections.TableSection;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// Separators between cells follow the cells that show. A cell hidden after it was drawn hid itself but left its
/// separator, so a section whose cells were filtered at run time (a search over a long list) showed a band of lines
/// where they had been. Only a cell the section didn't draw being shown re-renders it, so these are the cases that
/// change visibility without a re-render, and the ones on either side of one.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class TableViewCellSeparatorTests
{
    static (TableView Table, TvTableSection Section) Build(int cells, Func<int, bool>? visible = null)
    {
        // A dispatcher that runs at once, so a re-render has happened by the next line; installed here, not left to
        // whichever test ran before.
        TestDispatcherProvider.Install();
        new Application();

        var table = new TableView();
        var section = new TvTableSection("Section");
        for (var i = 0; i < cells; i++)
            section.Cells.Add(new LabelCell { Title = $"Row {i}", IsVisible = visible?.Invoke(i) ?? true });
        table.Root.Sections.Add(section);
        return (table, section);
    }

    /// <summary>The section's own layout: the one view in the table's content that isn't a section separator.</summary>
    static VerticalStackLayout SectionLayout(TableView table) =>
        ((VerticalStackLayout)table.ScrollContent).Children.OfType<VerticalStackLayout>().Single();

    static IReadOnlyList<BoxView> Separators(VerticalStackLayout layout) =>
        layout.Children.OfType<BoxView>().ToList();

    static int ShownSeparators(TableView table) => Separators(SectionLayout(table)).Count(x => x.IsVisible);

    /// <summary>Where the shown separators are, as the indexes of the cells they follow among the layout's children.</summary>
    static IReadOnlyList<string> Lines(TableView table)
    {
        var layout = SectionLayout(table);
        var result = new List<string>();
        CellBase? last = null;
        foreach (var child in layout.Children)
        {
            if (child is CellBase cell)
                last = cell;
            else if (child is BoxView { IsVisible: true } && last is LabelCell label)
                result.Add(label.Title);
        }
        return result;
    }

    [Fact]
    public void AllShown_OneSeparatorBetweenEachPair()
    {
        var (table, _) = Build(3);

        Separators(SectionLayout(table)).Count.ShouldBe(2);
        ShownSeparators(table).ShouldBe(2);
    }

    [Fact]
    public void HidingAMiddleCell_LeavesOneLineBetweenTheOthers()
    {
        var (table, section) = Build(3);

        section.Cells[1].IsVisible = false;

        ShownSeparators(table).ShouldBe(1);
        Lines(table).ShouldBe(["Row 0"]);
    }

    [Fact]
    public void HidingTheLastCell_LeavesNoLineUnderTheNewLast()
    {
        var (table, section) = Build(3);

        section.Cells[2].IsVisible = false;

        Lines(table).ShouldBe(["Row 0"]);
    }

    [Fact]
    public void HidingTheFirstCell_LeavesNoLineAboveTheNewFirst()
    {
        var (table, section) = Build(3);

        section.Cells[0].IsVisible = false;

        Lines(table).ShouldBe(["Row 1"]);
    }

    [Fact]
    public void HidingAllButOne_LeavesNoLines()
    {
        var (table, section) = Build(4);

        section.Cells[0].IsVisible = false;
        section.Cells[1].IsVisible = false;
        section.Cells[3].IsVisible = false;

        ShownSeparators(table).ShouldBe(0);
    }

    [Fact]
    public void HidingEveryCell_LeavesNoLines()
    {
        var (table, section) = Build(3);

        foreach (var cell in section.Cells)
            cell.IsVisible = false;

        ShownSeparators(table).ShouldBe(0);
    }

    /// <summary>The case that found it: a long list filtered by a search, then the search cleared.</summary>
    [Fact]
    public void FilteringALongListAndClearingIt_PutsEveryLineBack()
    {
        var (table, section) = Build(60);

        foreach (var (cell, i) in section.Cells.Select((c, i) => (c, i)))
            cell.IsVisible = i is 10 or 30 or 59;

        Lines(table).ShouldBe(["Row 10", "Row 30"]);

        foreach (var cell in section.Cells)
            cell.IsVisible = true;

        ShownSeparators(table).ShouldBe(59);
    }

    [Fact]
    public void ShowingAHiddenCellAgain_RestoresItsLine()
    {
        var (table, section) = Build(3);
        section.Cells[1].IsVisible = false;

        section.Cells[1].IsVisible = true;

        Lines(table).ShouldBe(["Row 0", "Row 1"]);
    }

    /// <summary>
    /// Showing a cell the section never drew re-renders it as before, with its separators made afresh, and the cells
    /// carried into the new layout are followed there.
    /// </summary>
    [Fact]
    public void AfterARerender_TheNewLayoutFollowsItsCells()
    {
        var (table, section) = Build(3, i => i != 1);
        Lines(table).ShouldBe(["Row 0"]);

        section.Cells[1].IsVisible = true;
        Lines(table).ShouldBe(["Row 0", "Row 1"]);

        section.Cells[2].IsVisible = false;
        Lines(table).ShouldBe(["Row 0"]);
    }

    /// <summary>
    /// A layout the section has left behind is never touched again: the cells it drew now belong to the new one, and
    /// what they do mustn't redraw lines in a view that's gone.
    /// </summary>
    [Fact]
    public void AfterARerender_TheOldLayoutIsLeftAlone()
    {
        var (table, section) = Build(3, i => i != 1);
        var old = SectionLayout(table);
        var oldSeparators = Separators(old);
        oldSeparators.Count.ShouldBe(1);

        section.Cells[1].IsVisible = true;
        SectionLayout(table).ShouldNotBeSameAs(old);

        section.Cells[0].IsVisible = false;
        section.Cells[2].IsVisible = false;

        oldSeparators.Single().IsVisible.ShouldBeTrue("the old layout's handlers let go once its rows moved");
        ShownSeparators(table).ShouldBe(0);
    }

    /// <summary>A change other than visibility doesn't touch the lines.</summary>
    [Fact]
    public void OtherPropertyChanges_LeaveTheLinesAlone()
    {
        var (table, section) = Build(3);
        section.Cells[1].IsVisible = false;

        ((LabelCell)section.Cells[1]).Title = "Renamed";
        ((LabelCell)section.Cells[0]).Title = "Renamed too";

        ShownSeparators(table).ShouldBe(1);
    }

    [Fact]
    public void OneCell_HasNoSeparatorToFollow()
    {
        var (table, section) = Build(1);

        section.Cells[0].IsVisible = false;
        section.Cells[0].IsVisible = true;

        Separators(SectionLayout(table)).Count.ShouldBe(0);
    }

    /// <summary>Drag sorting wraps each cell in a row of its own; its separators follow the cells all the same.</summary>
    [Fact]
    public void DragSortRows_FollowTheirCellsToo()
    {
        TestDispatcherProvider.Install();
        new Application();
        var table = new TableView();
        var section = new TvTableSection("Section") { UseDragSort = true };
        for (var i = 0; i < 3; i++)
            section.Cells.Add(new LabelCell { Title = $"Row {i}" });
        table.Root.Sections.Add(section);
        var layout = SectionLayout(table);
        Separators(layout).Count(x => x.IsVisible).ShouldBe(2);

        section.Cells[2].IsVisible = false;

        Separators(layout).Count(x => x.IsVisible).ShouldBe(1);
    }
}

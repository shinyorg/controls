using System.Collections;
using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;
using Shiny.Maui.Controls.DataGrid;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// The selection is kept by item, not by row. Rows are rebuilt on every sort, filter, page turn and
/// items refresh; selection used to live on those rows only, so every rebuild dropped it, and the next
/// tap rewrote <see cref="DataGrid.DataGrid.SelectedItems"/> from the rows on screen alone.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class DataGridSelectionTests
{
    class Person
    {
        public string Name { get; set; } = "";
        public int Age { get; set; }
        public override string ToString() => this.Name;
    }

    public DataGridSelectionTests()
    {
        TestDispatcherProvider.Install();
        _ = new Application();
    }

    static readonly string[] Names = { "Dora", "Alan", "Cleo", "Bert", "Eve" };

    sealed class Harness
    {
        public required DataGrid.DataGrid Grid { get; init; }
        public required DataGridColumn NameColumn { get; init; }
        public required ObservableCollection<Person> Items { get; init; }
        public required ObservableCollection<object> Selected { get; init; }
        public List<IReadOnlyList<object>> Events { get; } = new();

        public Person this[string name] => this.Items.First(p => p.Name == name);
    }

    static Harness Build(DataGridSelectionMode mode = DataGridSelectionMode.Multiple, int pageSize = 0)
    {
        var items = new ObservableCollection<Person>(Names.Select((n, i) => new Person { Name = n, Age = 20 + i }));
        var nameColumn = new DataGridColumn { Title = "Name", PropertyName = nameof(Person.Name) };
        var selected = new ObservableCollection<object>();

        var grid = new DataGrid.DataGrid { SelectionMode = mode, PageSize = pageSize, SelectedItems = selected };
        grid.Columns.Add(nameColumn);
        grid.Columns.Add(new DataGridColumn { Title = "Age", PropertyName = nameof(Person.Age) });
        grid.ItemsSource = items;

        var harness = new Harness { Grid = grid, NameColumn = nameColumn, Items = items, Selected = selected };
        grid.SelectionChanged += (_, e) => harness.Events.Add(e.SelectedItems);
        return harness;
    }

    static string Joined(IEnumerable items) => string.Join(",", items.Cast<object>());

    // ---------- surviving a rebuild ----------

    [Fact]
    public void SelectionSurvivesASort()
    {
        var h = Build();
        h.Grid.TapRow(h["Alan"]);
        h.Grid.TapRow(h["Eve"]);
        var events = h.Events.Count;

        h.Grid.OnHeaderTapped(h.NameColumn);

        h.Grid.IsRowShownSelected(h["Alan"]).ShouldBe(true);
        h.Grid.IsRowShownSelected(h["Eve"]).ShouldBe(true);
        h.Grid.IsRowShownSelected(h["Cleo"]).ShouldBe(false);
        Joined(h.Selected).ShouldBe("Alan,Eve");
        h.Events.Count.ShouldBe(events, "a sort is not a selection change");
    }

    [Fact]
    public void TappingAfterASortAddsToTheSelectionInsteadOfReplacingIt()
    {
        var h = Build();
        h.Grid.TapRow(h["Alan"]);
        h.Grid.OnHeaderTapped(h.NameColumn);

        h.Grid.TapRow(h["Cleo"]);

        Joined(h.Selected).ShouldBe("Alan,Cleo");
        Joined(h.Events[^1]).ShouldBe("Alan,Cleo");
    }

    [Fact]
    public void ItemsFilteredOutOfViewStaySelected()
    {
        var h = Build();
        h.Grid.TapRow(h["Alan"]);
        var events = h.Events.Count;

        h.Grid.SetQuickSearch("Cleo");
        h.Grid.IsRowShownSelected(h["Alan"]).ShouldBeNull("filtered out of view");
        h.Grid.TapRow(h["Cleo"]);

        Joined(h.Selected).ShouldBe("Alan,Cleo");
        h.Events.Count.ShouldBe(events + 1, "only the tap raised");

        h.Grid.SetQuickSearch(null);
        h.Grid.IsRowShownSelected(h["Alan"]).ShouldBe(true);
        h.Grid.IsRowShownSelected(h["Cleo"]).ShouldBe(true);
    }

    [Fact]
    public void ReFilteringNeitherDropsNorRaises()
    {
        var h = Build();
        h.Grid.TapRow(h["Bert"]);
        var events = h.Events.Count;

        h.Grid.SetQuickSearch("e");
        h.Grid.SetQuickSearch("er");
        h.Grid.SetQuickSearch("Do");

        Joined(h.Selected).ShouldBe("Bert");
        h.Events.Count.ShouldBe(events);
    }

    [Fact]
    public void ItemsOnOtherPagesStaySelected()
    {
        var h = Build(pageSize: 2);
        h.Grid.TapRow(h["Dora"]);

        h.Grid.GoToPage(1);
        h.Grid.TapRow(h["Bert"]);
        Joined(h.Selected).ShouldBe("Dora,Bert");

        h.Grid.GoToPage(0);
        h.Grid.IsRowShownSelected(h["Dora"]).ShouldBe(true);
        h.Grid.IsRowShownSelected(h["Alan"]).ShouldBe(false);
        Joined(h.Selected).ShouldBe("Dora,Bert");
    }

    [Fact]
    public void AnItemsRefreshKeepsTheSelection()
    {
        var h = Build();
        h.Grid.TapRow(h["Alan"]);
        var events = h.Events.Count;

        h.Items.Add(new Person { Name = "Finn" });

        h.Grid.IsRowShownSelected(h["Alan"]).ShouldBe(true);
        Joined(h.Selected).ShouldBe("Alan");
        h.Events.Count.ShouldBe(events);
    }

    [Fact]
    public void SingleSelectionSurvivesASort()
    {
        var h = Build(DataGridSelectionMode.Single);
        h.Grid.TapRow(h["Cleo"]);

        h.Grid.OnHeaderTapped(h.NameColumn);

        h.Grid.IsRowShownSelected(h["Cleo"]).ShouldBe(true);
        h.Grid.SelectedItem.ShouldBe(h["Cleo"]);
    }

    [Fact]
    public void ASingleTapRaisesOneEvent()
    {
        var h = Build(DataGridSelectionMode.Single);
        h.Grid.TapRow(h["Cleo"]);
        var events = h.Events.Count;

        h.Grid.TapRow(h["Alan"]);

        h.Events.Count.ShouldBe(events + 1, "deselecting the old row and selecting the new one is one change");
        Joined(h.Events[^1]).ShouldBe("Alan");
        h.Grid.IsRowShownSelected(h["Cleo"]).ShouldBe(false);
    }

    // ---------- leaving the source ----------

    [Fact]
    public void AnItemRemovedFromTheSourceLeavesTheSelection()
    {
        var h = Build();
        h.Grid.TapRow(h["Alan"]);
        h.Grid.TapRow(h["Eve"]);
        var events = h.Events.Count;

        h.Items.Remove(h["Alan"]);

        Joined(h.Selected).ShouldBe("Eve");
        h.Events.Count.ShouldBe(events + 1);
        Joined(h.Events[^1]).ShouldBe("Eve");
    }

    [Fact]
    public void AnItemRemovedWhileFilteredOutStillLeavesTheSelection()
    {
        var h = Build();
        var alan = h["Alan"];
        h.Grid.TapRow(alan);
        h.Grid.SetQuickSearch("Eve");

        h.Items.Remove(alan);
        h.Grid.SetQuickSearch(null);

        h.Selected.ShouldBeEmpty();
        h.Grid.CurrentSelection.ShouldBeEmpty();
    }

    [Fact]
    public void ReplacingTheSourceKeepsOnlyTheItemsStillInIt()
    {
        var h = Build();
        h.Grid.TapRow(h["Alan"]);
        h.Grid.TapRow(h["Eve"]);

        h.Grid.ItemsSource = h.Items.Where(p => p.Name != "Eve").ToList();

        Joined(h.Selected).ShouldBe("Alan");
    }

    // ---------- select all ----------

    [Fact]
    public void SelectAllOnAPageKeepsSelectionsOnOtherPages()
    {
        var h = Build(pageSize: 2);
        h.Grid.TapRow(h["Dora"]);
        h.Grid.GoToPage(2);
        h.Grid.TapRow(h["Eve"]);
        h.Grid.GoToPage(1);
        var events = h.Events.Count;

        h.Grid.ToggleSelectAll(true);

        Joined(h.Selected).ShouldBe("Dora,Eve,Cleo,Bert");
        h.Events.Count.ShouldBe(events + 1, "select-all is one change, not one per row");
        h.Grid.SelectAllChecked.ShouldBe(true);

        h.Grid.ToggleSelectAll(false);
        Joined(h.Selected).ShouldBe("Dora,Eve");
    }

    [Fact]
    public void TheSelectAllBoxFollowsThePageInView()
    {
        var h = Build(pageSize: 2);
        h.Grid.TapRow(h["Dora"]);
        h.Grid.TapRow(h["Alan"]);
        h.Grid.SelectAllChecked.ShouldBe(true);

        h.Grid.GoToPage(1);
        h.Grid.SelectAllChecked.ShouldBe(false);

        h.Grid.GoToPage(0);
        h.Grid.SelectAllChecked.ShouldBe(true);
    }

    // ---------- the two-way binding ----------

    [Fact]
    public void AssigningSelectedItemsSelectsThoseRows()
    {
        var h = Build();

        h.Grid.SelectedItems = new ObservableCollection<object> { h["Cleo"], h["Bert"] };

        h.Grid.IsRowShownSelected(h["Cleo"]).ShouldBe(true);
        h.Grid.IsRowShownSelected(h["Bert"]).ShouldBe(true);
        h.Grid.IsRowShownSelected(h["Alan"]).ShouldBe(false);
        h.Grid.CurrentSelection.Count.ShouldBe(2);
    }

    [Fact]
    public void EditingTheBoundListSelectsAndDeselects()
    {
        var h = Build();

        h.Selected.Add(h["Cleo"]);
        h.Grid.IsRowShownSelected(h["Cleo"]).ShouldBe(true);

        h.Selected.Remove(h["Cleo"]);
        h.Grid.IsRowShownSelected(h["Cleo"]).ShouldBe(false);
    }

    [Fact]
    public void TheBoundListIsTheSameInstanceAfterATap()
    {
        var h = Build();

        h.Grid.TapRow(h["Alan"]);

        h.Grid.SelectedItems.ShouldBeSameAs(h.Selected);
        Joined(h.Selected).ShouldBe("Alan");
    }

    [Fact]
    public void TurningSelectionOffClearsIt()
    {
        var h = Build();
        h.Grid.TapRow(h["Alan"]);

        h.Grid.SelectionMode = DataGridSelectionMode.None;

        h.Selected.ShouldBeEmpty();
        h.Grid.IsRowShownSelected(h["Alan"]).ShouldBe(false);
        h.Events[^1].ShouldBeEmpty();
    }
}

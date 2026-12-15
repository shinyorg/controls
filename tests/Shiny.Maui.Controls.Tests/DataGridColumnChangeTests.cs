using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Shiny.Maui.Controls.DataGrid;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// A column changed after the grid was built has to rebuild the header and the rows together. The
/// grid never listened to its columns, so <c>IsVisible = false</c> at runtime left the header alone
/// while the next unrelated row rebuild dropped the column from the rows only: headers out of line
/// with their cells and the trailing cells empty.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class DataGridColumnChangeTests
{
    class Person
    {
        public string Name { get; set; } = "";
        public int Age { get; set; }
        public string City { get; set; } = "";
    }

    public DataGridColumnChangeTests()
    {
        TestDispatcherProvider.Install();
        _ = new Application();
    }

    static (DataGrid.DataGrid Grid, DataGridColumn Name, DataGridColumn Age, DataGridColumn City) Build()
    {
        var name = new DataGridColumn { Title = "Name", PropertyName = nameof(Person.Name) };
        var age = new DataGridColumn { Title = "Age", PropertyName = nameof(Person.Age) };
        var city = new DataGridColumn { Title = "City", PropertyName = nameof(Person.City) };

        var grid = new DataGrid.DataGrid();
        grid.Columns.Add(name);
        grid.Columns.Add(age);
        grid.Columns.Add(city);
        grid.ItemsSource = new List<Person>
        {
            new() { Name = "Ada", Age = 36, City = "London" },
            new() { Name = "Alan", Age = 41, City = "Wilmslow" }
        };
        return (grid, name, age, city);
    }

    static IReadOnlyList<string> HeaderTitles(DataGrid.DataGrid grid)
        => grid.HeaderGrid.GetVisualTreeDescendants()
            .OfType<Label>()
            .Where(l => l.FontAttributes == FontAttributes.Bold)
            .Select(l => l.Text)
            .ToList();

    /// <summary>The column count of the row view the CollectionView would build for the first row.</summary>
    static int RowColumnCount(DataGrid.DataGrid grid)
    {
        var container = (Grid)grid.BuildDisplayItemView(grid.DisplayItems[0]);
        return ((Grid)container.Children[0]).ColumnDefinitions.Count;
    }

    static IReadOnlyList<string?> RowTexts(DataGrid.DataGrid grid)
    {
        var container = (Grid)grid.BuildDisplayItemView(grid.DisplayItems[0]);
        return ((Grid)container.Children[0]).Children.OfType<Label>().Select(l => l.Text).ToList();
    }

    [Fact]
    public void HidingAColumnAfterLayoutDropsItFromTheHeader()
    {
        var (grid, _, age, _) = Build();
        HeaderTitles(grid).ShouldBe(new[] { "Name", "Age", "City" });

        age.IsVisible = false;

        HeaderTitles(grid).ShouldBe(new[] { "Name", "City" });
        grid.HeaderColumnWidths.Count.ShouldBe(2);
    }

    [Fact]
    public void HeaderAndRowsAgreeAfterAColumnIsHidden()
    {
        var (grid, _, age, _) = Build();

        age.IsVisible = false;

        RowColumnCount(grid).ShouldBe(grid.HeaderColumnWidths.Count);
        RowTexts(grid).ShouldBe(new[] { "Ada", "London" });
    }

    [Fact]
    public void ShowingAColumnAgainBringsItBackInBoth()
    {
        var (grid, _, age, _) = Build();
        age.IsVisible = false;

        age.IsVisible = true;

        HeaderTitles(grid).ShouldBe(new[] { "Name", "Age", "City" });
        RowColumnCount(grid).ShouldBe(3);
        RowTexts(grid).ShouldBe(new[] { "Ada", "36", "London" });
    }

    /// <summary>
    /// A CollectionView only re-binds the cells it already built, so the rows keep their old column
    /// layout until it is replaced. Toggling a column has to swap it, or the old cells stay on screen.
    /// </summary>
    [Fact]
    public void TogglingAColumnReplacesTheRowsViewSoNoStaleCellsSurvive()
    {
        var (grid, _, age, _) = Build();
        var before = grid.RowsView;

        age.IsVisible = false;

        grid.RowsView.ShouldNotBeSameAs(before);
    }

    [Fact]
    public void ChangingAColumnWidthReachesTheHeader()
    {
        var (grid, name, _, _) = Build();

        name.Width = new GridLength(220);

        grid.HeaderColumnWidths[0].ShouldBe(new GridLength(220));
        RowColumnCount(grid).ShouldBe(3);
    }

    [Fact]
    public void AFormattingChangeRebuildsTheRows()
    {
        var (grid, _, age, _) = Build();
        var before = grid.RowsView;

        age.Suffix = " yrs";

        grid.RowsView.ShouldNotBeSameAs(before);
        RowTexts(grid).ShouldBe(new[] { "Ada", "36 yrs", "London" });
    }

    [Fact]
    public void RetitlingAColumnUpdatesTheHeader()
    {
        var (grid, name, _, _) = Build();

        name.Title = "Full name";

        HeaderTitles(grid).ShouldBe(new[] { "Full name", "Age", "City" });
    }

    [Fact]
    public void MovingAColumnReordersHeaderAndRows()
    {
        var (grid, _, _, _) = Build();

        grid.Columns.Move(2, 0);

        HeaderTitles(grid).ShouldBe(new[] { "City", "Name", "Age" });
        RowTexts(grid).ShouldBe(new[] { "London", "Ada", "36" });
    }

    [Fact]
    public void AddingAndRemovingColumnsKeepsHeaderAndRowsInStep()
    {
        var (grid, _, age, _) = Build();

        grid.Columns.Remove(age);
        HeaderTitles(grid).ShouldBe(new[] { "Name", "City" });
        RowTexts(grid).ShouldBe(new[] { "Ada", "London" });

        grid.Columns.Add(age);
        HeaderTitles(grid).ShouldBe(new[] { "Name", "City", "Age" });
        RowTexts(grid).ShouldBe(new[] { "Ada", "London", "36" });
    }

    /// <summary>A column taken out of the grid must stop driving it.</summary>
    [Fact]
    public void ARemovedColumnIsNoLongerObserved()
    {
        var (grid, _, age, _) = Build();
        grid.Columns.Remove(age);
        var before = grid.RowsView;

        age.IsVisible = false;

        grid.RowsView.ShouldBeSameAs(before);
    }

    [Fact]
    public void ClearingTheColumnsStopsObservingThemAll()
    {
        var (grid, name, _, _) = Build();
        grid.Columns.Clear();
        var before = grid.RowsView;

        name.IsVisible = false;

        grid.RowsView.ShouldBeSameAs(before);
    }
}

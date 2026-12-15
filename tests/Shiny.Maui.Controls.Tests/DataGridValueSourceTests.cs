using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Shiny.Maui.Controls.DataGrid;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// One column value, one path. The default cell used to be a MAUI string binding to
/// <c>Data.{PropertyName}</c> while sorting, search, filters, grouping, aggregates and editing read
/// the value through <c>GetCellValue</c> - which honours <see cref="DataGridColumn.ValueGetter"/>. So
/// a column whose getter supplied the value, with a <c>PropertyName</c> that was only a key (or no
/// <c>PropertyName</c> at all), rendered blank cells while sorting on it worked; and a nested path
/// (<c>Address.City</c>) or a lower-cased name rendered fine while sorting and search saw nothing.
/// </summary>
/// <remarks>
/// Every test here runs the same five column shapes side by side, on the same grid, and reads the
/// <b>rendered</b> label in a realized row view - not the column helper - because the helper was
/// right all along; it was the cell that disagreed with it.
/// <list type="bullet">
/// <item>(a) <c>Name</c>: <c>PropertyName</c> of a real property, no getter.</item>
/// <item>(b) <c>Mastery</c>: <c>ValueGetter</c>, <c>PropertyName</c> naming nothing on the item, Percent.
/// <c>Updated</c> is the same shape, as a Date, with no setter.</item>
/// <item>(c) <c>Resources</c>: <c>ValueGetter</c> and no <c>PropertyName</c>, Number.</item>
/// <item>(d) <c>City</c>: nested <c>PropertyName</c> path <c>Address.City</c>.</item>
/// <item>(e) <c>Score</c>: a <c>TextFormatter</c>.</item>
/// </list>
/// </remarks>
[Collection(ApplicationResourcesCollection.Name)]
public class DataGridValueSourceTests
{
    const string Id = "dg";
    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    sealed class Address : INotifyPropertyChanged
    {
        string? city;

        public string? City
        {
            get => this.city;
            set
            {
                this.city = value;
                this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(this.City)));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
    }

    sealed class Progress
    {
        public double? MasteryScore { get; set; }
    }

    sealed class Card : INotifyPropertyChanged
    {
        public string? Name { get; set; }
        public Address? Address { get; set; }
        public Progress? Progress { get; set; }
        public int ResourceCount { get; set; }
        public int? Score { get; set; }
        public DateTime? LastUpdated { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public void Raise(string? name) => this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public override string ToString() => this.Name ?? "";
    }

    public DataGridValueSourceTests()
    {
        TestDispatcherProvider.Install();
        _ = new Application();
    }

    static Card Ada() => new()
    {
        Name = "Ada",
        Address = new Address { City = "London" },
        Progress = new Progress { MasteryScore = 0.5 },
        ResourceCount = 1200,
        Score = 7,
        LastUpdated = new DateTime(2024, 3, 4)
    };

    static Card Bert() => new()
    {
        Name = "Bert",
        Address = null,
        Progress = null,
        ResourceCount = 3,
        Score = null,
        LastUpdated = null
    };

    static Card Cleo() => new()
    {
        Name = "Cleo",
        Address = new Address { City = "Paris" },
        Progress = new Progress { MasteryScore = 0.25 },
        ResourceCount = 40,
        Score = 2,
        LastUpdated = new DateTime(2025, 1, 2)
    };

    sealed class Harness
    {
        public required DataGrid.DataGrid Grid { get; init; }
        public required List<Card> Cards { get; init; }
        public required DataGridColumn Name { get; init; }
        public required DataGridColumn Mastery { get; init; }
        public required DataGridColumn Resources { get; init; }
        public required DataGridColumn City { get; init; }
        public required DataGridColumn Score { get; init; }
        public required DataGridColumn Updated { get; init; }

        public Card this[string name] => this.Cards.First(c => c.Name == name);
    }

    static Harness Build(Action<DataGrid.DataGrid>? configure = null)
    {
        var name = new DataGridColumn { Title = "Name", PropertyName = nameof(Card.Name), NullText = "—", Culture = Invariant };
        var mastery = new DataGridColumn
        {
            Title = "Mastery",
            PropertyName = "Mastery_",
            ValueGetter = x => ((Card)x).Progress?.MasteryScore,
            ValueSetter = (x, v) =>
            {
                var card = (Card)x;
                card.Progress ??= new Progress();
                card.Progress.MasteryScore = v is null or "" ? null : Convert.ToDouble(v, Invariant);
            },
            DisplayAs = DataGridColumnFormat.Percent,
            Decimals = 0,
            NullText = "—",
            Culture = Invariant
        };
        var resources = new DataGridColumn
        {
            Title = "Resources",
            ValueGetter = x => ((Card)x).ResourceCount,
            ValueSetter = (x, v) => ((Card)x).ResourceCount = Convert.ToInt32(v, Invariant),
            DisplayAs = DataGridColumnFormat.Number,
            Decimals = 0,
            Culture = Invariant
        };
        var city = new DataGridColumn { Title = "City", PropertyName = "Address.City", NullText = "—", Culture = Invariant };
        var score = new DataGridColumn
        {
            Title = "Score",
            PropertyName = nameof(Card.Score),
            TextFormatter = v => $"{v} pts",
            NullText = "—",
            Culture = Invariant
        };
        var updated = new DataGridColumn
        {
            Title = "Updated",
            PropertyName = "Updated_",
            ValueGetter = x => ((Card)x).LastUpdated,
            DisplayAs = DataGridColumnFormat.Date,
            NullText = "—",
            Culture = Invariant
        };

        var grid = new DataGrid.DataGrid { AutomationId = Id };
        foreach (var column in new[] { name, mastery, resources, city, score, updated })
            grid.Columns.Add(column);
        configure?.Invoke(grid);

        var cards = new List<Card> { Ada(), Bert(), Cleo() };
        grid.ItemsSource = cards;
        return new Harness
        {
            Grid = grid,
            Cards = cards,
            Name = name,
            Mastery = mastery,
            Resources = resources,
            City = city,
            Score = score,
            Updated = updated
        };
    }

    static IReadOnlyList<DataGridRow> Rows(DataGrid.DataGrid grid)
        => grid.DisplayItems.OfType<DataGridRow>().ToList();

    static DataGridRow RowOf(DataGrid.DataGrid grid, Card card)
        => Rows(grid).First(r => ReferenceEquals(r.Data, card));

    /// <summary>The label the grid named as this row's cell for <paramref name="column"/>, in a freshly realized row view.</summary>
    static Label CellLabel(DataGrid.DataGrid grid, View rowView, DataGridRow row, DataGridColumn column)
    {
        var visibleIndex = grid.Columns.Where(c => c.IsVisible).ToList().IndexOf(column);
        var id = $"{Id}{DataGrid.DataGrid.CellAutomationIdSuffix}_{row.Index}_{visibleIndex}";
        return rowView.GetVisualTreeDescendants().OfType<Label>().Single(l => l.AutomationId == id);
    }

    static string? CellText(DataGrid.DataGrid grid, DataGridRow row, DataGridColumn column)
        => CellLabel(grid, grid.BuildDisplayItemView(row), row, column).Text;

    /// <summary>Every visible cell of every row on screen, as rendered, row by row.</summary>
    static IReadOnlyList<string> Rendered(DataGrid.DataGrid grid)
        => Rows(grid)
            .Select(row =>
            {
                var view = grid.BuildDisplayItemView(row);
                return string.Join(" | ", grid.Columns.Where(c => c.IsVisible).Select(c => CellLabel(grid, view, row, c).Text));
            })
            .ToList();

    static IReadOnlyList<string?> Order(DataGrid.DataGrid grid)
        => Rows(grid).Select(r => ((Card)r.Data).Name).ToList();

    static T Part<T>(Element root, string suffix) where T : Element
        => root.GetVisualTreeDescendants().OfType<T>().Single(e => e.AutomationId == Id + suffix);

    const string AdaRow = "Ada | 50 % | 1,200 | London | 7 pts | 03/04/2024";
    const string BertRow = "Bert | — | 3 | — | — | —";
    const string CleoRow = "Cleo | 25 % | 40 | Paris | 2 pts | 01/02/2025";

    // ---------- rendered text ----------

    [Fact]
    public void EveryColumnShapeRendersItsTextInTheRealizedCell()
    {
        var h = Build();

        // (b) and (c) were blank - the binding pointed at a property that does not exist, or there
        // was no PropertyName to bind at all - and (b)'s null did not even show its NullText.
        Rendered(h.Grid).ShouldBe(new[] { AdaRow, BertRow, CleoRow });
    }

    [Fact]
    public void TheRenderedCellIsExactlyWhatSearchAndExportRead()
    {
        var h = Build();

        foreach (var row in Rows(h.Grid))
        {
            var view = h.Grid.BuildDisplayItemView(row);
            foreach (var column in h.Grid.Columns)
                CellLabel(h.Grid, view, row, column).Text.ShouldBe(column.GetText(row.Data), $"{column.Title} for {row.Data}");
        }
    }

    [Fact]
    public void ALowerCasedPropertyNameRendersLikeItSortsAndSearches()
    {
        // The reflection path everything else uses matches case-insensitively; the binding did not,
        // so the cell was blank while sorting on the same column worked.
        var column = new DataGridColumn { Title = "Name", PropertyName = "name" };
        var grid = new DataGrid.DataGrid { AutomationId = Id };
        grid.Columns.Add(column);
        grid.ItemsSource = new List<Card> { Ada() };

        CellText(grid, Rows(grid)[0], column).ShouldBe("Ada");
    }

    [Fact]
    public void IndexerAndDictionaryPathsReachTheCellAndTheSort()
    {
        var tags = new DataGridColumn { Title = "Tag", PropertyName = "Tags[1]" };
        var keyed = new DataGridColumn { Title = "Keyed", PropertyName = "Extra[colour]" };
        var grid = new DataGrid.DataGrid { AutomationId = Id };
        grid.Columns.Add(tags);
        grid.Columns.Add(keyed);
        grid.ItemsSource = new List<Tagged>
        {
            new() { Tags = { "x", "zeta" }, Extra = { ["colour"] = "red" } },
            new() { Tags = { "y", "alpha" }, Extra = { ["colour"] = "blue" } }
        };

        Rendered(grid).ShouldBe(new[] { "zeta | red", "alpha | blue" });

        grid.OnHeaderTapped(tags);
        Rendered(grid).ShouldBe(new[] { "alpha | blue", "zeta | red" });
    }

    sealed class Tagged
    {
        public List<string> Tags { get; } = new();
        public Dictionary<string, string> Extra { get; } = new();
    }

    // ---------- sort ----------

    [Theory]
    [InlineData("Mastery", "Bert,Cleo,Ada")]
    [InlineData("Resources", "Bert,Cleo,Ada")]
    [InlineData("City", "Bert,Ada,Cleo")]
    [InlineData("Score", "Bert,Cleo,Ada")]
    [InlineData("Updated", "Bert,Ada,Cleo")]
    [InlineData("Name", "Ada,Bert,Cleo")]
    public void SortingOrdersByTheSameValueTheCellShows(string column, string expected)
    {
        var h = Build();

        h.Grid.OnHeaderTapped(h.Grid.Columns.First(c => c.Title == column));

        string.Join(",", Order(h.Grid)).ShouldBe(expected);
    }

    // ---------- filtering ----------

    [Theory]
    [InlineData("50 %", "Ada")]       // (b) formatted getter value
    [InlineData("1,200", "Ada")]      // (c)
    [InlineData("Paris", "Cleo")]     // (d) nested path - sorting/search used to see null here
    [InlineData("12", "")]            // (e) not "12 pts": nothing has it
    [InlineData("2 pts", "Cleo")]     // (e) the formatter's text
    [InlineData("03/04/2024", "Ada")] // (b) Date
    public void TheToolbarQuickFilterSearchesTheRenderedText(string term, string expected)
    {
        var h = Build(g => g.FilterMode = DataGridFilterMode.Toolbar);

        Part<Entry>(h.Grid, DataGrid.DataGrid.SearchAutomationIdSuffix).Text = term;

        string.Join(",", Order(h.Grid)).ShouldBe(expected);
        Rendered(h.Grid).ShouldAllBe(r => r == AdaRow || r == BertRow || r == CleoRow);
    }

    [Theory]
    [InlineData("Name", "Ad", "Ada")]
    [InlineData("City", "Lon", "Ada")]   // (d) nested: the filter used to read null
    [InlineData("Resources", "40", "Cleo")]
    [InlineData("Mastery", "0.25", "Cleo")]
    public void TheFilterRowFiltersOnTheColumnValue(string column, string text, string expected)
    {
        var h = Build(g => g.FilterMode = DataGridFilterMode.Row);
        var col = h.Grid.Columns.First(c => c.Title == column);
        var index = h.Grid.Columns.IndexOf(col);

        Part<Entry>(h.Grid, $"{DataGrid.DataGrid.FilterEntryAutomationIdSuffix}_{index}").Text = text;

        string.Join(",", Order(h.Grid)).ShouldBe(expected);
    }

    [Fact]
    public void AGetterColumnIsTypedByWhatTheGetterReturns()
    {
        // Typed from the PropertyName it was classed as text: Contains/StartsWith operators on a
        // number, and Auto alignment left instead of right like the property-backed number column.
        var h = Build(g => g.FilterMode = DataGridFilterMode.Menu);

        h.Grid.OpenFilterMenu(h.Resources);
        var operators = Part<Picker>(h.Grid, DataGrid.DataGrid.FilterOperatorAutomationIdSuffix).Items.ToList();
        operators.ShouldNotContain("contains");
        operators.ShouldContain(">");

        h.Grid.ResolveAlignment(h.Resources, DataGridCellAlignment.Auto).ShouldBe(TextAlignment.End);
        h.Grid.ResolveAlignment(h.Mastery, DataGridCellAlignment.Auto).ShouldBe(TextAlignment.End);
        h.Grid.ResolveAlignment(h.Name, DataGridCellAlignment.Auto).ShouldBe(TextAlignment.Start);
    }

    [Fact]
    public void TheMenuFilterAppliesToAGetterColumn()
    {
        var h = Build(g => g.FilterMode = DataGridFilterMode.Menu);

        h.Grid.OpenFilterMenu(h.Resources);
        var picker = Part<Picker>(h.Grid, DataGrid.DataGrid.FilterOperatorAutomationIdSuffix);
        picker.SelectedIndex = picker.Items.IndexOf(">");
        Part<Entry>(h.Grid, DataGrid.DataGrid.FilterValueAutomationIdSuffix).Text = "10";
        Part<Button>(h.Grid, DataGrid.DataGrid.FilterApplyAutomationIdSuffix).SendClicked();

        string.Join(",", Order(h.Grid)).ShouldBe("Ada,Cleo");
        Rendered(h.Grid).ShouldBe(new[] { AdaRow, CleoRow });
    }

    // ---------- grouping + aggregates ----------

    [Theory]
    [InlineData("Mastery_", "—,25 %,50 %")]
    [InlineData("Resources", "3,40,1,200")]
    [InlineData("Address.City", "—,London,Paris")]
    [InlineData("Score", "—,2 pts,7 pts")]
    public void GroupHeadersReadLikeTheCellsUnderThem(string by, string expected)
    {
        var h = Build(g => g.GroupBy.Add(by));

        string.Join(",", h.Grid.Groups.Select(g => g.KeyText)).ShouldBe(expected);
    }

    [Fact]
    public void AggregatesSumTheGetterValuesInTheColumnsOwnFormat()
    {
        var h = Build(g =>
        {
            var total = new DataGridSummaryRow();
            total.Cells.Add(new DataGridSummaryCell { Column = "Mastery_", Aggregate = DataGridAggregateType.Sum });
            total.Cells.Add(new DataGridSummaryCell { Column = "Resources", Aggregate = DataGridAggregateType.Sum });
            total.Cells.Add(new DataGridSummaryCell { Column = "Address.City", Aggregate = DataGridAggregateType.Count });
            g.SummaryRows.Add(total);
        });

        var footer = h.Grid.FooterViews
            .SelectMany(v => v.GetVisualTreeDescendants().OfType<Label>())
            .Select(l => l.Text)
            .Where(t => !string.IsNullOrEmpty(t))
            .ToList();

        footer.ShouldBe(new[] { "75 %", "1,243", "3" });
    }

    [Fact]
    public void GroupedRowsStillRenderEveryColumn()
    {
        var h = Build(g => g.GroupBy.Add("Mastery_"));

        Rendered(h.Grid).ShouldBe(new[] { BertRow, CleoRow, AdaRow });
    }

    // ---------- editing ----------

    static Harness Editing()
    {
        var h = Build(g =>
        {
            g.EditMode = DataGridEditMode.Form;
            g.EditTrigger = DataGridEditTrigger.OnRowClick;
        });
        h.Grid.TapRow(h["Ada"]);
        return h;
    }

    static Entry? Editor(Harness h, DataGridColumn column)
    {
        var view = h.Grid.BuildDisplayItemView(RowOf(h.Grid, h["Ada"]));
        var id = $"{Id}{DataGrid.DataGrid.EditAutomationIdSuffix}_{h.Grid.Columns.IndexOf(column)}";
        return view.GetVisualTreeDescendants().OfType<Entry>().SingleOrDefault(e => e.AutomationId == id);
    }

    [Fact]
    public void TheEditorStartsFromTheGetterValue()
    {
        var h = Editing();

        Editor(h, h.Name)!.Text.ShouldBe("Ada");
        Editor(h, h.Mastery)!.Text.ShouldBe(0.5.ToString());
        Editor(h, h.Resources)!.Text.ShouldBe("1200");
        Editor(h, h.City)!.Text.ShouldBe("London");
    }

    [Fact]
    public void AnEditRoundTripsThroughValueSetterAndTheNestedPath()
    {
        var h = Editing();
        var ada = h["Ada"];

        Editor(h, h.Mastery)!.Text = "0.75";
        Editor(h, h.Resources)!.Text = "77";
        Editor(h, h.City)!.Text = "Madrid";
        Editor(h, h.Name)!.Text = "Ada L";
        Part<Button>(h.Grid, DataGrid.DataGrid.SaveAutomationIdSuffix).SendClicked();

        ada.Progress!.MasteryScore.ShouldBe(0.75);
        ada.ResourceCount.ShouldBe(77);
        ada.Address!.City.ShouldBe("Madrid");
        ada.Name.ShouldBe("Ada L");
        CellText(h.Grid, RowOf(h.Grid, ada), h.Mastery).ShouldBe("75 %");
        CellText(h.Grid, RowOf(h.Grid, ada), h.Resources).ShouldBe("77");
        CellText(h.Grid, RowOf(h.Grid, ada), h.City).ShouldBe("Madrid");
    }

    [Fact]
    public void AGetterColumnWithNowhereToWriteIsReadOnlyInTheEditRow()
    {
        // Updated has a getter, no setter and a PropertyName that names nothing - an editor there
        // would accept text and silently drop it on Save.
        var h = Editing();

        Editor(h, h.Updated).ShouldBeNull();
        var view = h.Grid.BuildDisplayItemView(RowOf(h.Grid, h["Ada"]));
        view.GetVisualTreeDescendants().OfType<Label>().Select(l => l.Text).ShouldContain("03/04/2024");
    }

    [Fact]
    public void SaveOnlyWritesTheColumnsThatWereEdited()
    {
        var writes = new List<object?>();
        var h = Build(g =>
        {
            g.EditMode = DataGridEditMode.Form;
            g.EditTrigger = DataGridEditTrigger.OnRowClick;
        });
        h.Resources.ValueSetter = (_, v) => writes.Add(v);
        var ada = h["Ada"];
        h.Grid.TapRow(ada);

        Editor(h, h.Name)!.Text = "Ada L";
        Part<Button>(h.Grid, DataGrid.DataGrid.SaveAutomationIdSuffix).SendClicked();

        writes.ShouldBeEmpty();
        ada.Name.ShouldBe("Ada L");
    }

    [Fact]
    public void SaveDoesNotRevertWhatAnEditTemplateWroteIntoTheItem()
    {
        var h = Build(g =>
        {
            g.EditMode = DataGridEditMode.Form;
            g.EditTrigger = DataGridEditTrigger.OnRowClick;
        });
        h.Name.EditTemplate = new DataTemplate(() => new Entry());
        var ada = h["Ada"];
        h.Grid.TapRow(ada);

        // What a two-way bound EditTemplate does: writes straight into the item.
        ada.Name = "Grace";
        Part<Button>(h.Grid, DataGrid.DataGrid.SaveAutomationIdSuffix).SendClicked();

        ada.Name.ShouldBe("Grace");
    }

    [Fact]
    public void ATemplateColumnsEditTemplateIsShownInTheEditRow()
    {
        var template = new DataGridTemplateColumn
        {
            Title = "Custom",
            CellTemplate = new DataTemplate(() => new Label()),
            EditTemplate = new DataTemplate(() => new Editor())
        };
        var h = Build(g =>
        {
            g.EditMode = DataGridEditMode.Form;
            g.EditTrigger = DataGridEditTrigger.OnRowClick;
        });
        h.Grid.Columns.Add(template);
        h.Grid.TapRow(h["Ada"]);

        var view = h.Grid.BuildDisplayItemView(RowOf(h.Grid, h["Ada"]));
        var editor = view.GetVisualTreeDescendants().OfType<Editor>().ShouldHaveSingleItem();
        editor.BindingContext.ShouldBeSameAs(h["Ada"]);
    }

    // ---------- live updates ----------

    [Fact]
    public void APropertyBackedCellFollowsItsPropertyChanging()
    {
        var h = Build();
        var ada = h["Ada"];
        var row = RowOf(h.Grid, ada);
        var view = h.Grid.BuildDisplayItemView(row);

        ada.Name = "Ada Lovelace";
        ada.Raise(nameof(Card.Name));

        CellLabel(h.Grid, view, row, h.Name).Text.ShouldBe("Ada Lovelace");
    }

    [Fact]
    public void AGetterCellFollowsAnyChangeOnTheItem()
    {
        var h = Build();
        var ada = h["Ada"];
        var row = RowOf(h.Grid, ada);
        var view = h.Grid.BuildDisplayItemView(row);

        ada.Progress!.MasteryScore = 0.9;
        ada.Raise(nameof(Card.Progress));
        CellLabel(h.Grid, view, row, h.Mastery).Text.ShouldBe("90 %");

        // A getter can read anything, so a change under any name refreshes it.
        ada.ResourceCount = 5;
        ada.Raise("SomethingElse");
        CellLabel(h.Grid, view, row, h.Resources).Text.ShouldBe("5");

        ada.Progress = null;
        ada.Raise(null);
        CellLabel(h.Grid, view, row, h.Mastery).Text.ShouldBe("—");
    }

    [Fact]
    public void ANestedCellFollowsBothTheLeafAndAReplacedParent()
    {
        var h = Build();
        var ada = h["Ada"];
        var row = RowOf(h.Grid, ada);
        var view = h.Grid.BuildDisplayItemView(row);

        ada.Address!.City = "Leeds";
        CellLabel(h.Grid, view, row, h.City).Text.ShouldBe("Leeds");

        var old = ada.Address;
        ada.Address = new Address { City = "York" };
        ada.Raise(nameof(Card.Address));
        CellLabel(h.Grid, view, row, h.City).Text.ShouldBe("York");

        // The old Address is no longer on the path, so it no longer drives the cell.
        old.City = "Nowhere";
        CellLabel(h.Grid, view, row, h.City).Text.ShouldBe("York");
    }

    [Fact]
    public void ARecycledCellStopsFollowingItsOldItem()
    {
        var h = Build();
        var ada = h["Ada"];
        var cleo = h["Cleo"];
        var view = h.Grid.BuildDisplayItemView(RowOf(h.Grid, ada));

        // The CollectionView re-binds the same view to another row.
        var cleoRow = RowOf(h.Grid, cleo);
        view.BindingContext = cleoRow;
        CellLabel(h.Grid, view, cleoRow, h.Mastery).Text.ShouldBe("25 %");

        ada.Progress!.MasteryScore = 0.99;
        ada.Raise(null);

        CellLabel(h.Grid, view, cleoRow, h.Mastery).Text.ShouldBe("25 %");
    }

    [Fact]
    public void ACellStyleFollowsALiveValueChange()
    {
        var h = Build();
        h.Mastery.CellStyle = x => ((Card)x).Progress?.MasteryScore < 0.3 ? new DataGridCellStyle { TextColor = Colors.Red } : null;
        var ada = h["Ada"];
        var row = RowOf(h.Grid, ada);
        var view = h.Grid.BuildDisplayItemView(row);
        CellLabel(h.Grid, view, row, h.Mastery).TextColor.ShouldNotBe(Colors.Red);

        ada.Progress!.MasteryScore = 0.1;
        ada.Raise(nameof(Card.Progress));

        var label = CellLabel(h.Grid, view, row, h.Mastery);
        label.Text.ShouldBe("10 %");
        label.TextColor.ShouldBe(Colors.Red);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference RealizeARow(Card card)
    {
        var grid = new DataGrid.DataGrid();
        grid.Columns.Add(new DataGridColumn { Title = "Mastery", PropertyName = "Mastery_", ValueGetter = x => ((Card)x).Progress?.MasteryScore });
        grid.Columns.Add(new DataGridColumn { Title = "City", PropertyName = "Address.City" });
        grid.ItemsSource = new List<Card> { card };
        var view = grid.BuildDisplayItemView(grid.DisplayItems[0]);
        return new WeakReference(view);
    }

    [Fact]
    public void AnItemThatOutlivesTheGridDoesNotKeepItsCellsAlive()
    {
        // Stands in for a view model's item: it outlives every page the grid is shown on.
        var card = Ada();
        var weak = RealizeARow(card);

        TestDispatcherProvider.Instance.Timers.Clear();
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        GC.Collect();

        weak.IsAlive.ShouldBeFalse("the row item is rooting the cell through its PropertyChanged");
        Should.NotThrow(() => card.Raise(null));
        card.Address!.City = "still fine";
        GC.KeepAlive(card);
    }

    // ---------- after a rebuild ----------

    [Fact]
    public void TextSurvivesASort()
    {
        var h = Build();

        h.Grid.OnHeaderTapped(h.Mastery);

        Rendered(h.Grid).ShouldBe(new[] { BertRow, CleoRow, AdaRow });
    }

    [Fact]
    public void TextSurvivesHidingAndShowingAColumn()
    {
        var h = Build();

        h.Mastery.IsVisible = false;
        Rendered(h.Grid).ShouldBe(new[]
        {
            "Ada | 1,200 | London | 7 pts | 03/04/2024",
            "Bert | 3 | — | — | —",
            "Cleo | 40 | Paris | 2 pts | 01/02/2025"
        });

        h.Mastery.IsVisible = true;
        Rendered(h.Grid).ShouldBe(new[] { AdaRow, BertRow, CleoRow });
    }

    [Fact]
    public void TextSurvivesAPageChange()
    {
        var h = Build(g => g.PageSize = 2);
        Rendered(h.Grid).ShouldBe(new[] { AdaRow, BertRow });

        h.Grid.GoToPage(1);

        Rendered(h.Grid).ShouldBe(new[] { CleoRow });
    }
}

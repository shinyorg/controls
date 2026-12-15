using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;
using Shouldly;
using Xunit;

namespace Shiny.Blazor.Controls.Tests;

/// <summary>
/// Parity with the MAUI grid: the selection is kept by item, so a sort, filter or page turn leaves it
/// alone and items filtered out of view or on another page stay selected; an item that leaves
/// <c>Items</c> leaves the selection; and the header checkbox only touches the rows in view. Rendered for
/// real, because the selection is what the parameters and the callbacks say it is.
/// </summary>
public class DataGridSelectionTests
{
    class Person
    {
        public string Name { get; set; } = "";
        public override string ToString() => this.Name;
    }

    sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    /// <summary>Hands the live grid back to the test.</summary>
    sealed class CapturingGrid : DataGrid<Person>
    {
        [Parameter] public Action<CapturingGrid>? Capture { get; set; }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            this.Capture?.Invoke(this);
        }
    }

    sealed class Harness : IAsyncDisposable
    {
        public required HtmlRenderer Renderer { get; init; }
        public required CapturingGrid Grid { get; init; }
        public required HtmlRootComponent Root { get; init; }
        public required List<Person> People { get; init; }
        /// <summary>What SelectedItemsChanged / SelectedItemChanged reported, in order.</summary>
        public required List<string> Raised { get; init; }

        public Person this[string name] => this.People.First(p => p.Name == name);

        public Task Run(Func<CapturingGrid, Task> action) => this.Renderer.Dispatcher.InvokeAsync(() => action(this.Grid));

        public Task SetItems(IEnumerable<Person> items)
            => this.Run(g => g.SetParametersAsync(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Items"] = items })));

        public string Html() => this.Renderer.Dispatcher.InvokeAsync(() => this.Root.ToHtmlString()).Result;

        public string Selected => string.Join(",", this.Grid.SelectedItems);

        public ValueTask DisposeAsync() => this.Renderer.DisposeAsync();
    }

    static readonly string[] Names = { "Dora", "Alan", "Cleo", "Bert", "Eve" };

    static void NameColumn(RenderTreeBuilder b, bool hidden = false)
    {
        b.OpenComponent<PropertyColumn<Person, string>>(0);
        b.AddComponentParameter(1, nameof(PropertyColumn<Person, string>.Property), (Expression<Func<Person, string>>)(p => p.Name));
        b.AddComponentParameter(2, nameof(ColumnBase<Person>.Hidden), hidden);
        b.CloseComponent();
    }

    static async Task<Harness> BuildAsync(int rowsPerPage = 0, DataGridSelectionMode mode = DataGridSelectionMode.Multiple)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IJSRuntime>(new NoJs());
        var renderer = new HtmlRenderer(services.BuildServiceProvider(), NullLoggerFactory.Instance);

        var people = Names.Select(n => new Person { Name = n }).ToList();
        CapturingGrid? grid = null;
        var raised = new List<string>();

        var root = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<CapturingGrid>(ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Items"] = people,
            ["SelectionMode"] = mode,
            ["RowsPerPage"] = rowsPerPage > 0 ? rowsPerPage : 10,
            // Paging is on when the grid has a pager to show.
            ["PagerContent"] = rowsPerPage > 0 ? (RenderFragment)(_ => { }) : null,
            ["Columns"] = (RenderFragment)(b => NameColumn(b)),
            ["Capture"] = (Action<CapturingGrid>)(g => grid = g),
            ["SelectedItemsChanged"] = EventCallback.Factory.Create<IReadOnlyCollection<Person>>(new object(), items => raised.Add(string.Join(",", items))),
            ["SelectedItemChanged"] = EventCallback.Factory.Create<Person?>(new object(), item => raised.Add(item?.Name ?? "<none>"))
        })));

        return new Harness { Renderer = renderer, Grid = grid!, Root = root, People = people, Raised = raised };
    }

    [Fact]
    public async Task SelectionSurvivesASortAndRaisesNothing()
    {
        await using var h = await BuildAsync();
        await h.Run(g => g.ToggleRowAsync(h["Alan"]));
        await h.Run(g => g.ToggleRowAsync(h["Eve"]));
        var raised = h.Raised.Count;

        await h.Run(g => g.ToggleSortAsync(g.VisibleColumns[0]));

        h.Grid.IsSelected(h["Alan"]).ShouldBeTrue();
        h.Grid.IsSelected(h["Eve"]).ShouldBeTrue();
        h.Selected.ShouldBe("Alan,Eve");
        h.Raised.Count.ShouldBe(raised);
    }

    [Fact]
    public async Task ItemsFilteredOutOfViewStaySelected()
    {
        await using var h = await BuildAsync();
        await h.Run(g => g.ToggleRowAsync(h["Alan"]));

        await h.Run(g => g.SetQuickSearchAsync("Cleo"));
        await h.Run(g => g.ToggleRowAsync(h["Cleo"]));

        h.Selected.ShouldBe("Alan,Cleo");
    }

    /// <summary>The header checkbox used to clear everything first, so it dropped other pages' picks.</summary>
    [Fact]
    public async Task SelectAllKeepsSelectionsOnOtherPages()
    {
        await using var h = await BuildAsync(rowsPerPage: 2);
        await h.Run(g => g.ToggleRowAsync(h["Eve"]));   // page 3

        await h.Run(g => g.ToggleSelectAllAsync(true)); // page 1: Dora, Alan

        h.Selected.ShouldBe("Eve,Dora,Alan");
        h.Grid.AllSelected.ShouldBeTrue();

        await h.Run(g => g.ToggleSelectAllAsync(false));
        h.Selected.ShouldBe("Eve");
    }

    [Fact]
    public async Task AnItemRemovedFromItemsLeavesTheSelection()
    {
        await using var h = await BuildAsync();
        await h.Run(g => g.ToggleRowAsync(h["Alan"]));
        await h.Run(g => g.ToggleRowAsync(h["Eve"]));
        var raised = h.Raised.Count;

        await h.SetItems(h.People.Where(p => p.Name != "Alan").ToList());

        h.Selected.ShouldBe("Eve");
        h.Grid.IsSelected(h["Alan"]).ShouldBeFalse();
        h.Raised.Count.ShouldBe(raised + 1);
        h.Raised[^1].ShouldBe("Eve");
    }

    [Fact]
    public async Task ReSupplyingTheSameItemsRaisesNothing()
    {
        await using var h = await BuildAsync();
        await h.Run(g => g.ToggleRowAsync(h["Alan"]));
        var raised = h.Raised.Count;

        await h.SetItems(h.People.ToList());

        h.Selected.ShouldBe("Alan");
        h.Raised.Count.ShouldBe(raised);
    }

    [Fact]
    public async Task ASingleSelectionRemovedFromItemsIsCleared()
    {
        await using var h = await BuildAsync(mode: DataGridSelectionMode.Single);
        await h.Run(g => g.ToggleRowAsync(h["Cleo"]));

        await h.SetItems(h.People.Where(p => p.Name != "Cleo").ToList());

        h.Grid.SelectedItem.ShouldBeNull();
        h.Raised[^1].ShouldBe("<none>");
    }

    /// <summary>
    /// The header and the rows are rendered from the same column list in one pass, so hiding a
    /// column at runtime takes it out of both - the MAUI bug has no Blazor counterpart, and this pins it.
    /// </summary>
    [Fact]
    public async Task HidingAColumnAtRuntimeTakesItOutOfHeaderAndRowsTogether()
    {
        await using var h = await BuildAsync();
        var columns = (RenderFragment)(b =>
        {
            NameColumn(b, hidden: true);
            b.OpenComponent<PropertyColumn<Person, int>>(10);
            b.AddComponentParameter(11, nameof(PropertyColumn<Person, int>.Property), (Expression<Func<Person, int>>)(p => p.Name.Length));
            b.AddComponentParameter(12, nameof(ColumnBase<Person>.Title), "Length");
            b.CloseComponent();
        });

        await h.Run(g => g.SetParametersAsync(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Columns"] = columns })));

        var html = h.Html();
        var headerCells = Regex.Matches(Regex.Match(html, "<thead.*?</thead>", RegexOptions.Singleline).Value, "<th[ >]").Count;
        var firstRow = Regex.Match(html, "<tbody.*?<tr.*?</tr>", RegexOptions.Singleline).Value;
        var rowCells = Regex.Matches(firstRow, "<td[ >]").Count;

        h.Grid.VisibleColumns.Count.ShouldBe(1);
        rowCells.ShouldBe(headerCells);
        firstRow.ShouldNotContain(">Dora<");
    }
}

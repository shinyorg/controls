using System.Globalization;
using System.Linq.Expressions;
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
/// Blazor parity with the MAUI value-source fix. The Blazor cell already rendered
/// <c>GetText</c> - the same path sort and filter read - so there was no blank-cell split here. What
/// the audit did find is on the edges of that one path: a nested expression (<c>x =&gt; x.Address.City</c>)
/// threw out of rendering, sorting and search for a row with no <c>Address</c>, and its edit wrote
/// <c>City</c> onto the root item (a <c>TargetException</c> that took every commit on that row down);
/// a computed expression got an editor whose value was silently dropped; and Save wrote every column
/// back, reverting whatever an <c>EditTemplate</c> had written straight into the item.
/// </summary>
public class DataGridValueSourceTests
{
    sealed class Address
    {
        public string? City { get; set; }
    }

    sealed class Progress
    {
        public double? MasteryScore { get; set; }
    }

    sealed class Card
    {
        public string Name { get; set; } = "";
        public Address? Address { get; set; }
        public Progress? Progress { get; set; }
        public override string ToString() => this.Name;
    }

    sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    sealed class CapturingGrid : DataGrid<Card>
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
        public required List<Card> Cards { get; init; }

        public Card this[string name] => this.Cards.First(c => c.Name == name);

        public ColumnBase<Card> Column(string title) => this.Grid.VisibleColumns.First(c => c.HeaderText == title);

        public Task Run(Func<CapturingGrid, Task> action) => this.Renderer.Dispatcher.InvokeAsync(() => action(this.Grid));

        public string Html() => System.Net.WebUtility.HtmlDecode(this.Renderer.Dispatcher.InvokeAsync(() => this.Root.ToHtmlString()).Result);

        public string Order => string.Join(",", this.Grid.ProcessedItems().Select(c => c.Name));

        public ValueTask DisposeAsync() => this.Renderer.DisposeAsync();
    }

    static void Column<TProp>(RenderTreeBuilder b, int seq, string title, Expression<Func<Card, TProp>> property, params (string Name, object? Value)[] extra)
    {
        b.OpenComponent<PropertyColumn<Card, TProp>>(seq);
        b.AddComponentParameter(seq + 1, nameof(PropertyColumn<Card, TProp>.Property), property);
        b.AddComponentParameter(seq + 2, nameof(ColumnBase<Card>.Title), title);
        b.AddComponentParameter(seq + 3, nameof(PropertyColumn<Card, TProp>.Culture), new CultureInfo("en-US"));
        var i = seq + 4;
        foreach (var (name, value) in extra)
            b.AddComponentParameter(i++, name, value);
        b.CloseComponent();
    }

    static void Columns(RenderTreeBuilder b, bool withTemplate)
    {
        Column(b, 0, "Name", x => x.Name);
        Column(b, 10, "City", x => x.Address!.City, ("NullText", "—"));
        // No ?. in an expression tree: a computed expression is how a getter-style column is written.
        Column(b, 20, "Mastery", x => x.Progress == null ? null : x.Progress.MasteryScore,
            ("DisplayAs", DataGridColumnFormat.Percent), ("Decimals", 0), ("NullText", "—"));

        if (withTemplate)
        {
            b.OpenComponent<TemplateColumn<Card>>(40);
            b.AddComponentParameter(41, nameof(ColumnBase<Card>.Title), "Custom");
            b.AddComponentParameter(42, nameof(ColumnBase<Card>.EditTemplate), (RenderFragment<CellContext<Card>>)(ctx => eb => eb.AddContent(0, ctx.Item.Name)));
            b.CloseComponent();
        }
    }

    /// <param name="orphan">Include Bert, the row with no Address. The editing tests leave him out so
    /// each one fails, before the fix, for its own reason rather than for the nested-null render.</param>
    static async Task<Harness> BuildAsync(bool withTemplate = false, bool orphan = true)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IJSRuntime>(new NoJs());
        var renderer = new HtmlRenderer(services.BuildServiceProvider(), NullLoggerFactory.Instance);

        var cards = new List<Card>
        {
            new() { Name = "Ada", Address = new Address { City = "London" }, Progress = new Progress { MasteryScore = 0.5 } },
            new() { Name = "Bert", Address = orphan ? null : new Address { City = "Rome" }, Progress = null },
            new() { Name = "Cleo", Address = new Address { City = "Paris" }, Progress = new Progress { MasteryScore = 0.25 } }
        };
        CapturingGrid? grid = null;

        var root = await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<CapturingGrid>(ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Items"] = cards,
            ["EditMode"] = DataGridEditMode.Form,
            ["Columns"] = (RenderFragment)(b => Columns(b, withTemplate)),
            ["Capture"] = (Action<CapturingGrid>)(g => grid = g)
        })));

        return new Harness { Renderer = renderer, Grid = grid!, Root = root, Cards = cards };
    }

    [Fact]
    public async Task ANestedPathWithANullParentRendersNullTextInsteadOfThrowing()
    {
        await using var h = await BuildAsync();

        var html = h.Html();
        html.ShouldContain("London");
        html.ShouldContain("Paris");
        html.ShouldContain("50%");
        html.ShouldContain("—");
    }

    [Fact]
    public async Task TheRenderedCellIsWhatSortAndSearchRead()
    {
        await using var h = await BuildAsync();

        var html = h.Html();
        foreach (var card in h.Cards)
        {
            foreach (var col in h.Grid.VisibleColumns)
                html.ShouldContain(col.GetText(card) ?? "", customMessage: $"{col.HeaderText} for {card}");
        }
    }

    [Fact]
    public async Task SortingANestedColumnPutsTheNullParentFirst()
    {
        await using var h = await BuildAsync();

        await h.Run(g => g.ToggleSortAsync(h.Column("City")));

        h.Order.ShouldBe("Bert,Ada,Cleo");
    }

    [Fact]
    public async Task QuickSearchOverANestedColumnSkipsTheNullParent()
    {
        await using var h = await BuildAsync();

        await h.Run(g => g.SetQuickSearchAsync("Lon"));

        h.Order.ShouldBe("Ada");
    }

    [Fact]
    public async Task EditingANestedColumnWritesTheNestedObject()
    {
        await using var h = await BuildAsync(orphan: false);
        var ada = h["Ada"];

        await h.Run(async g =>
        {
            await g.StartEditRowAsync(ada);
            g.SetEditValue(h.Column("City"), "Madrid");
            await g.CommitEditAsync();
        });

        ada.Address!.City.ShouldBe("Madrid");
        h.Html().ShouldContain("Madrid");
    }

    [Fact]
    public async Task EditingAnotherColumnOnARowWithANestedColumnCommits()
    {
        await using var h = await BuildAsync(orphan: false);
        var ada = h["Ada"];

        await h.Run(async g =>
        {
            await g.StartEditRowAsync(ada);
            g.SetEditValue(h.Column("Name"), "Ada L");
            await g.CommitEditAsync();
        });

        ada.Name.ShouldBe("Ada L");
        ada.Address!.City.ShouldBe("London");
    }

    [Fact]
    public async Task AComputedColumnGetsNoEditor()
    {
        await using var h = await BuildAsync(orphan: false);

        h.Grid.EffectiveEditable(h.Column("Mastery")).ShouldBeFalse();
        h.Grid.EffectiveEditable(h.Column("Name")).ShouldBeTrue();
        h.Grid.EffectiveEditable(h.Column("City")).ShouldBeTrue();
    }

    [Fact]
    public async Task SaveDoesNotRevertWhatAnEditTemplateWroteIntoTheItem()
    {
        await using var h = await BuildAsync(orphan: false);
        var ada = h["Ada"];

        await h.Run(async g =>
        {
            await g.StartEditRowAsync(ada);
            // What <input @bind="context.Item.Name" /> in an EditTemplate does.
            ada.Name = "Grace";
            await g.CommitEditAsync();
        });

        ada.Name.ShouldBe("Grace");
    }

    [Fact]
    public async Task ATemplateColumnsEditTemplateIsOffered()
    {
        await using var h = await BuildAsync(withTemplate: true, orphan: false);

        h.Grid.EffectiveEditable(h.Column("Custom")).ShouldBeTrue();
    }
}

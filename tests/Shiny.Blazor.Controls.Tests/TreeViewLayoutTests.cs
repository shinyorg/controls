using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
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
/// The space before a row's content: the chevron's box (ChevronSize + ChevronPadding), the gaps
/// after the chevron and the checkbox, and which rows keep the chevron at all (ChevronSpace).
/// </summary>
public class TreeViewLayoutTests
{
    record Node(string Name, List<Node> Children)
    {
        public Node(string name) : this(name, new()) { }
    }

    sealed class NoJs : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => default;
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => default;
    }

    // Roots: folder (leaf1, leaf2) and lone. The roots are rendered only; folder is collapsed.
    static readonly Node Leaf1 = new("leaf1");
    static readonly Node Leaf2 = new("leaf2");
    static readonly Node Folder = new("folder", new() { Leaf1, Leaf2 });
    static readonly Node Lone = new("lone");

    static async Task<string> RenderAsync(IEnumerable<Node> roots, Dictionary<string, object?>? extra = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IJSRuntime>(new NoJs());
        var provider = services.BuildServiceProvider();

        var values = new Dictionary<string, object?>
        {
            [nameof(TreeView<Node>.ItemsSource)] = roots,
            [nameof(TreeView<Node>.ChildrenSelector)] = (Func<Node, IEnumerable<Node>?>)(n => n.Children),
            [nameof(TreeView<Node>.HasChildrenSelector)] = (Func<Node, bool>)(n => n.Children.Count > 0)
        };
        foreach (var kv in extra ?? new())
            values[kv.Key] = kv.Value;

        await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);
        return await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<TreeView<Node>>(ParameterView.FromDictionary(values));
            return output.ToHtmlString();
        });
    }

    static int CountChevrons(string html) => Regex.Matches(html, "class=\"shiny-treeview-chevron\"").Count;

    [Fact]
    public async Task Defaults_KeepTheChevronOnEveryRow_WithTodaysBoxAndGap()
    {
        var html = await RenderAsync(new[] { Folder, Lone });

        CountChevrons(html).ShouldBe(2);
        // ChevronSize 14 + ChevronPadding 6, then ChevronSpacing 4.
        html.ShouldContain("width:20px;height:20px;margin-right:4px;");
    }

    [Fact]
    public async Task ChevronPaddingAndSpacing_SizeTheChevron()
    {
        var html = await RenderAsync(new[] { Folder }, new()
        {
            [nameof(TreeView<Node>.ChevronSize)] = 12d,
            [nameof(TreeView<Node>.ChevronPadding)] = 0d,
            [nameof(TreeView<Node>.ChevronSpacing)] = 2.5d
        });

        html.ShouldContain("width:12px;height:12px;margin-right:2.5px;");
    }

    [Fact]
    public async Task CheckBoxSpacing_IsTheGapAfterTheCheckBox()
    {
        var html = await RenderAsync(new[] { Lone }, new()
        {
            [nameof(TreeView<Node>.SelectionMode)] = BlazorTreeSelectionMode.Multiple,
            [nameof(TreeView<Node>.CheckBoxSpacing)] = 1d
        });

        html.ShouldContain("class=\"shiny-treeview-check\" style=\"margin-right:1px;\"");
    }

    [Fact]
    public async Task WhenHasChildren_DropsTheChevronFromLeaves()
    {
        var html = await RenderAsync(new[] { Folder, Lone }, new()
        {
            [nameof(TreeView<Node>.ChevronSpace)] = BlazorTreeChevronSpace.WhenHasChildren
        });

        CountChevrons(html).ShouldBe(1);
    }

    [Fact]
    public async Task WhenSiblingsHaveChildren_KeepsItWhereALevelHasAFolder()
    {
        var space = new Dictionary<string, object?>
        {
            [nameof(TreeView<Node>.ChevronSpace)] = BlazorTreeChevronSpace.WhenSiblingsHaveChildren
        };

        // folder and lone line up.
        CountChevrons(await RenderAsync(new[] { Folder, Lone }, space)).ShouldBe(2);
        // A level of leaves only gives the column back.
        CountChevrons(await RenderAsync(new[] { Leaf1, Leaf2 }, space)).ShouldBe(0);
    }
}

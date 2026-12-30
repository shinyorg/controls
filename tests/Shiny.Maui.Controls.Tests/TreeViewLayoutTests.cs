using Microsoft.Maui.Controls;
using Shiny.Maui.Controls.Tree;
using Shiny.Maui.Controls.Tree.Internal;
using Shouldly;
using Xunit;

namespace Shiny.Maui.Controls.Tests;

/// <summary>
/// Every piece of horizontal space before a row's content can be set: the chevron's tap target
/// (ChevronSize + ChevronPadding), the gaps after the chevron and the checkbox, and whether a row
/// keeps the chevron's column at all. A part a row doesn't have takes no gap with it.
/// </summary>
[Collection(ApplicationResourcesCollection.Name)]
public class TreeViewLayoutTests
{
    record Node(string Name, List<Node> Children)
    {
        public Node(string name) : this(name, new()) { }
    }

    // folder (folder2 (leaf2), leaf1), lone (no children), and a group of leaves only.
    static TreeView BuildTree(out Node folder, out Node folder2, out Node leaf1, out Node leaf2, out Node lone)
    {
        new Application();

        leaf2 = new Node("leaf2");
        folder2 = new Node("folder2", new() { leaf2 });
        leaf1 = new Node("leaf1");
        folder = new Node("folder", new() { folder2, leaf1 });
        lone = new Node("lone");

        return new TreeView
        {
            ChildrenSelector = o => ((Node)o).Children,
            HasChildrenSelector = o => ((Node)o).Children.Count > 0,
            ItemsSource = new List<Node> { folder, lone }
        };
    }

    static List<TreeNodeView> Rows(TreeView tree) => tree.RowViews.OrderBy(r => r.RowIndex).ToList();

    static TreeNodeView Row(TreeView tree, Node item) => Rows(tree).Single(r => ReferenceEquals(r.Node.Item, item));

    [Fact]
    public void Defaults_KeepTodaysChevronBoxAndGap_WithNoGridSpacing()
    {
        var tree = BuildTree(out _, out _, out _, out _, out _);

        tree.ChevronPadding.ShouldBe(6);
        tree.ChevronSpacing.ShouldBe(4);
        tree.CheckBoxSpacing.ShouldBe(4);
        tree.ChevronSpace.ShouldBe(TreeChevronSpace.Always);

        foreach (var row in Rows(tree))
        {
            // Grid spacing would also sit beside the empty indent and checkbox columns.
            row.Inner.ColumnSpacing.ShouldBe(0);
            row.ChevronHost.WidthRequest.ShouldBe(16 + 6);
            row.ChevronHost.HeightRequest.ShouldBe(16 + 6);
            row.ChevronHost.Margin.ShouldBe(new Thickness(0, 0, 4, 0));
            row.ChevronHost.IsVisible.ShouldBeTrue();
        }
    }

    [Fact]
    public void RootRows_HaveNoIndentWidth()
    {
        var tree = BuildTree(out var folder, out var folder2, out _, out _, out _);
        tree.IndentSize = 12;
        tree.ExpandAll();

        ((View)Row(tree, folder).Inner.Children[0]).WidthRequest.ShouldBe(0);
        ((View)Row(tree, folder2).Inner.Children[0]).WidthRequest.ShouldBe(12);
    }

    [Fact]
    public void ChevronPaddingAndSpacing_SizeTheChevron()
    {
        var tree = BuildTree(out _, out _, out _, out _, out _);

        tree.ChevronSize = 12;
        tree.ChevronPadding = 0;
        tree.ChevronSpacing = 2;

        var chevron = Rows(tree)[0].ChevronHost;
        chevron.WidthRequest.ShouldBe(12);
        chevron.HeightRequest.ShouldBe(12);
        chevron.Margin.ShouldBe(new Thickness(0, 0, 2, 0));
    }

    [Fact]
    public void NegativeChevronPadding_NeverMakesANegativeBox()
    {
        var tree = BuildTree(out _, out _, out _, out _, out _);

        tree.ChevronSize = 4;
        tree.ChevronPadding = -10;

        Rows(tree)[0].ChevronHost.WidthRequest.ShouldBe(0);
    }

    [Fact]
    public void CheckBoxSpacing_IsTheGapAfterTheCheckBox()
    {
        var tree = BuildTree(out _, out _, out _, out _, out _);
        tree.SelectionMode = TreeSelectionMode.Multiple;

        Rows(tree)[0].CheckBox!.Margin.ShouldBe(new Thickness(0, 0, 4, 0));

        tree.CheckBoxSpacing = 0;
        Rows(tree)[0].CheckBox!.Margin.ShouldBe(new Thickness(0, 0, 0, 0));
    }

    [Fact]
    public void WhenHasChildren_OnlyExpandableRowsKeepTheChevron()
    {
        var tree = BuildTree(out var folder, out var folder2, out var leaf1, out var leaf2, out var lone);
        tree.ChevronSpace = TreeChevronSpace.WhenHasChildren;
        tree.ExpandAll();

        Row(tree, folder).ChevronHost.IsVisible.ShouldBeTrue();
        Row(tree, folder2).ChevronHost.IsVisible.ShouldBeTrue();
        Row(tree, leaf1).ChevronHost.IsVisible.ShouldBeFalse();
        Row(tree, leaf2).ChevronHost.IsVisible.ShouldBeFalse();
        Row(tree, lone).ChevronHost.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void WhenSiblingsHaveChildren_ALevelLinesUp_AndAllLeafLevelsGiveItBack()
    {
        var tree = BuildTree(out var folder, out var folder2, out var leaf1, out var leaf2, out var lone);
        tree.ChevronSpace = TreeChevronSpace.WhenSiblingsHaveChildren;
        tree.ExpandAll();

        // Roots: folder has children, so lone keeps the column too and the two line up.
        Row(tree, folder).ChevronHost.IsVisible.ShouldBeTrue();
        Row(tree, lone).ChevronHost.IsVisible.ShouldBeTrue();
        // Under folder: folder2 has children, so leaf1 keeps it.
        Row(tree, folder2).ChevronHost.IsVisible.ShouldBeTrue();
        Row(tree, leaf1).ChevronHost.IsVisible.ShouldBeTrue();
        // Under folder2 every row is a leaf.
        Row(tree, leaf2).ChevronHost.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void ChangingChevronSpace_RebuildsTheRows()
    {
        var tree = BuildTree(out _, out _, out _, out _, out var lone);

        Row(tree, lone).ChevronHost.IsVisible.ShouldBeTrue();
        tree.ChevronSpace = TreeChevronSpace.WhenHasChildren;
        Row(tree, lone).ChevronHost.IsVisible.ShouldBeFalse();
        tree.ChevronSpace = TreeChevronSpace.Always;
        Row(tree, lone).ChevronHost.IsVisible.ShouldBeTrue();
    }

    [Fact]
    public void ChangedItemsSource_ReEvaluatesTheLevel()
    {
        var tree = BuildTree(out var folder, out _, out _, out _, out var lone);
        tree.ChevronSpace = TreeChevronSpace.WhenSiblingsHaveChildren;
        var roots = new System.Collections.ObjectModel.ObservableCollection<Node> { lone };
        tree.ItemsSource = roots;

        Row(tree, lone).ChevronHost.IsVisible.ShouldBeFalse();

        roots.Add(folder);
        Row(tree, lone).ChevronHost.IsVisible.ShouldBeTrue();

        roots.Remove(folder);
        Row(tree, lone).ChevronHost.IsVisible.ShouldBeFalse();
    }

    [Fact]
    public void LazyLoadedChildren_AreEvaluatedAsTheyArrive()
    {
        new Application();
        var remoteFolder = new Node("remoteFolder", new() { new Node("deep") });
        var remoteLeaf = new Node("remoteLeaf");
        var lazy = new Node("lazy");

        var tree = new TreeView
        {
            ChevronSpace = TreeChevronSpace.WhenSiblingsHaveChildren,
            HasChildrenSelector = o => ReferenceEquals(o, lazy) || ((Node)o).Children.Count > 0,
            ChildrenLoader = _ => Task.FromResult<IEnumerable<object>>(new object[] { remoteFolder, remoteLeaf }),
            ItemsSource = new List<Node> { lazy }
        };

        tree.Expand(lazy);

        Row(tree, remoteFolder).ChevronHost.IsVisible.ShouldBeTrue();
        Row(tree, remoteLeaf).ChevronHost.IsVisible.ShouldBeTrue();
    }

    [Fact]
    public void Virtualized_KeptRowsReEvaluateWhenTheirSiblingsChange()
    {
        new Application();
        var a = new Node("a");
        var b = new Node("b", new() { new Node("b.0") });
        var withChildren = new HashSet<Node>();

        var tree = new TreeView
        {
            IsVirtualized = true,
            RowHeight = 40,
            ChevronSpace = TreeChevronSpace.WhenSiblingsHaveChildren,
            ChildrenSelector = o => ((Node)o).Children,
            HasChildrenSelector = o => withChildren.Contains((Node)o),
            ItemsSource = new List<Node> { a, b }
        };
        tree.RealizeVisibleRows(0, 400);
        var rowA = Row(tree, a);
        rowA.ChevronHost.IsVisible.ShouldBeFalse();

        // b now reports children; an expand keeps a's row rather than rebuilding it.
        withChildren.Add(b);
        tree.Expand(b);
        tree.RealizeVisibleRows(0, 400);

        Row(tree, a).ShouldBeSameAs(rowA);
        rowA.ChevronHost.IsVisible.ShouldBeTrue();
    }
}

namespace Shiny.Blazor.Controls;

public enum BlazorTreeLoadState
{
    NotLoaded,
    Loading,
    Loaded,
    Error
}

public class BlazorTreeNode<TItem>
{
    internal BlazorTreeNode(TItem item, BlazorTreeNode<TItem>? parent, int depth)
    {
        Item = item;
        Parent = parent;
        Depth = depth;
    }

    public TItem Item { get; }
    public BlazorTreeNode<TItem>? Parent { get; }
    public int Depth { get; }

    /// <summary>Stable identity used to correlate DOM rows with nodes during drag/drop.</summary>
    internal string Id { get; } = Guid.NewGuid().ToString("N");

    public bool IsExpanded { get; internal set; }
    public bool IsSelected { get; internal set; }
    public BlazorTreeLoadState LoadState { get; internal set; }
    public Exception? LoadError { get; internal set; }
    public List<BlazorTreeNode<TItem>>? Children { get; internal set; }
}

/// <summary>Which rows keep room for the expand chevron. See <c>TreeView.ChevronSpace</c>.</summary>
public enum BlazorTreeChevronSpace
{
    /// <summary>Every row keeps the chevron's width, leaves included, so every row's content lines up by depth.</summary>
    Always,

    /// <summary>
    /// A row keeps it when it or one of its siblings has children, so the rows under one parent still
    /// line up, and a parent whose children are all leaves gives that width back on each of them.
    /// </summary>
    WhenSiblingsHaveChildren,

    /// <summary>Only a row that has children keeps it; a leaf's content starts right after its indent.</summary>
    WhenHasChildren
}

public enum BlazorTreeSelectionMode
{
    None,
    Single,
    Multiple
}

public enum BlazorTreeDropPosition
{
    Above,
    Below,
    Into
}

public class TreeItemEventArgs<TItem>
{
    public TreeItemEventArgs(BlazorTreeNode<TItem> node)
    {
        Node = node;
    }
    public BlazorTreeNode<TItem> Node { get; }
    public TItem Item => Node.Item;
}

public class TreeLoadFailedEventArgs<TItem> : TreeItemEventArgs<TItem>
{
    public TreeLoadFailedEventArgs(BlazorTreeNode<TItem> node, Exception ex) : base(node)
    {
        Exception = ex;
    }
    public Exception Exception { get; }
}

public class TreeItemDroppedEventArgs<TItem>
{
    public TreeItemDroppedEventArgs(BlazorTreeNode<TItem> source, BlazorTreeNode<TItem> target, BlazorTreeDropPosition position)
    {
        Source = source;
        Target = target;
        Position = position;
    }
    public BlazorTreeNode<TItem> Source { get; }
    public BlazorTreeNode<TItem> Target { get; }
    public BlazorTreeDropPosition Position { get; }
    public TItem SourceItem => Source.Item;
    public TItem TargetItem => Target.Item;
}

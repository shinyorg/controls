using System.ComponentModel;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls.DataGrid;

/// <summary>
/// Keeps one default text cell showing <see cref="DataGridColumn.GetText"/> for the row it is bound
/// to, and refreshes it when the row item changes.
/// </summary>
/// <remarks>
/// <para>
/// The cell used to be a MAUI string binding to <c>Data.{PropertyName}</c>. That ignored
/// <see cref="DataGridColumn.ValueGetter"/> - so a column whose getter supplied the value, and whose
/// <c>PropertyName</c> was only a key, rendered blank cells while sorting and search on it worked -
/// and it resolved the path with different rules from the reflection everything else uses. Now the
/// text comes from the one place search, grouping, auto-width and export read it.
/// </para>
/// <para>
/// Refresh rules: a <see cref="DataGridColumn.ValueGetter"/> can read anything, so its cell refreshes
/// on <b>any</b> <c>PropertyChanged</c> of the row item. A property-backed cell refreshes when any
/// object along its path raises a change for the next step of the path (or a blank name, which means
/// "everything changed"), and re-subscribes, so <c>Address.City</c> follows a replaced
/// <c>Address</c> as well as a changed <c>City</c> - what the binding used to do.
/// </para>
/// <para>
/// Every subscription is weak (<see cref="WeakEventSubscription"/>): a row item routinely outlives the
/// page, and a recycled or discarded cell must not be kept alive by it. The subscriptions are dropped
/// and remade whenever the CollectionView re-binds the cell to another row.
/// </para>
/// </remarks>
sealed class DataGridCellText
{
    readonly DataGridColumn column;
    readonly Label label;
    readonly List<IDisposable> subscriptions = new();

    // Held strongly here (and so for exactly as long as the label holds this object through its
    // BindingContextChanged handler); the item's invocation list only holds it weakly.
    readonly PropertyChangedEventHandler onItemChanged;
    object? item;
    bool refreshQueued;

    DataGridCellText(DataGridColumn column, Label label)
    {
        this.column = column;
        this.label = label;
        this.onItemChanged = this.OnItemChanged;
        label.BindingContextChanged += this.OnBindingContextChanged;
    }

    /// <summary>Raised after the text was refreshed for a change on the item (not for a re-bind).</summary>
    public event Action? Changed;

    public static DataGridCellText Attach(DataGridColumn column, Label label) => new(column, label);

    void OnBindingContextChanged(object? sender, EventArgs e)
    {
        this.item = (this.label.BindingContext as DataGridRow)?.Data;
        this.Subscribe();
        this.label.Text = this.item is null ? null : this.column.GetText(this.item);
    }

    void Subscribe()
    {
        foreach (var subscription in this.subscriptions)
            subscription.Dispose();
        this.subscriptions.Clear();

        if (this.item is null)
            return;

        // The root is always watched: a getter column refreshes on anything it raises, and a
        // property column's first segment lives on it.
        this.Add(this.item);

        // Each further object along the path the column names. Nothing to walk when there is no
        // path, and a path that names nothing on the item stops at the root.
        foreach (var (source, _) in DataGridReflection.Walk(this.item, this.column.PropertyName).Skip(1))
            this.Add(source);
    }

    void Add(object source)
    {
        var subscription = WeakEventSubscription.PropertyChanged(source, this.onItemChanged);
        if (subscription is not null)
            this.subscriptions.Add(subscription);
    }

    void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!this.IsRelevant(sender, e.PropertyName))
            return;

        // A model is free to raise from a worker thread; the label may only be touched on its own.
        var dispatcher = this.label.Dispatcher;
        if (dispatcher is not null && dispatcher.IsDispatchRequired)
        {
            if (this.refreshQueued)
                return;
            this.refreshQueued = true;
            dispatcher.Dispatch(this.Refresh);
            return;
        }

        this.Refresh();
    }

    bool IsRelevant(object? sender, string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
            return true;

        if (this.column.ValueGetter is not null && ReferenceEquals(sender, this.item))
            return true;

        return DataGridReflection.Walk(this.item, this.column.PropertyName)
            .Any(step => ReferenceEquals(step.Source, sender) && Names(step.Segment, propertyName));
    }

    // An indexer step changes under "Item[]" (ObservableCollection) or its own bracketed name; treat
    // any notification from an indexed collection as relevant rather than guess the convention.
    static bool Names(DataGridReflection.PathSegment segment, string propertyName)
        => segment.Member is null || string.Equals(segment.Member, propertyName, StringComparison.OrdinalIgnoreCase);

    void Refresh()
    {
        this.refreshQueued = false;
        if (this.item is null)
            return;

        // The path may now run through different objects (a replaced Address); follow them.
        this.Subscribe();
        this.label.Text = this.column.GetText(this.item);
        this.Changed?.Invoke();
    }
}

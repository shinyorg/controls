using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using Shiny.Maui.Controls.Infrastructure;

namespace Shiny.Maui.Controls.DataGrid;

/// <summary>
/// Row selection, kept by item rather than by row.
/// </summary>
/// <remarks>
/// <para>The rows are throwaway wrappers: every sort, filter, page turn, expand and items refresh
/// rebuilds them. Selection used to live only on those wrappers (<see cref="DataGridRow.IsSelected"/>),
/// so each rebuild started every row unselected, and the next tap rewrote <see cref="SelectedItems"/>
/// from the rows on screen alone - which threw away anything selected on another page or filtered out
/// of view.</para>
/// <para>Now the grid owns an ordered set of selected items and the rows only mirror it. A rebuild reads
/// it (<see cref="IsItemSelected"/> in <c>CreateRow</c>) and raises nothing; only a real change - a tap,
/// a checkbox, select-all, an item leaving <see cref="ItemsSource"/>, a mode change - is published to
/// <see cref="SelectedItems"/>, <see cref="SelectedItem"/>, <see cref="SelectionChanged"/> and
/// <see cref="SelectionChangedCommand"/>, once per change. Items are matched with
/// <see cref="object.Equals(object?)"/>, the same as the expanded-row set.</para>
/// </remarks>
public partial class DataGrid
{
    // Ordered (for SelectedItems) plus a lookup (for every row of every rebuild).
    readonly List<object> selection = new();
    readonly HashSet<object> selectionLookup = new();

    bool syncingSelection;
    bool selectionPrunePending;
    bool updatingSelectAll;
    CheckBox? selectAllBox;
    IDisposable? selectedItemsSubscription;

    /// <summary>The grid's selection, in selection order - for tests.</summary>
    internal IReadOnlyList<object> CurrentSelection => this.selection;

    /// <summary>Taps the row showing <paramref name="item"/>, as a user would - for tests.</summary>
    internal void TapRow(object item) => this.OnRowTapped(this.dataRows.First(r => Equals(r.Data, item)));

    /// <summary>Whether the row showing <paramref name="item"/> is drawn selected, or null when it is not in view - for tests.</summary>
    internal bool? IsRowShownSelected(object item) => this.dataRows.FirstOrDefault(r => Equals(r.Data, item))?.IsSelected;

    /// <summary>The header's select-all checkbox state, or null when there is none - for tests.</summary>
    internal bool? SelectAllChecked => this.selectAllBox?.IsChecked;

    bool IsItemSelected(object item)
        => this.SelectionMode != DataGridSelectionMode.None && this.selectionLookup.Contains(item);

    bool AddToSelection(object item)
    {
        if (!this.selectionLookup.Add(item))
            return false;

        this.selection.Add(item);
        return true;
    }

    bool RemoveFromSelection(object item)
    {
        if (!this.selectionLookup.Remove(item))
            return false;

        this.selection.Remove(item);
        return true;
    }

    /// <summary>Replaces the whole selection. Returns true when it actually changed.</summary>
    bool ReplaceSelection(IEnumerable<object> items)
    {
        var next = new List<object>();
        var lookup = new HashSet<object>();
        foreach (var item in items.Where(lookup.Add))
            next.Add(item);

        if (next.SequenceEqual(this.selection))
            return false;

        this.selection.Clear();
        this.selectionLookup.Clear();
        this.selection.AddRange(next);
        foreach (var item in next)
            this.selectionLookup.Add(item);
        return true;
    }

    // ---------- Changes coming from the rows ----------

    /// <summary>A row's checkbox or a multi-select tap flipped <see cref="DataGridRow.IsSelected"/>.</summary>
    void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // With selection off nothing in the grid flips a row, and there is no selection to record into.
        if (e.PropertyName != nameof(DataGridRow.IsSelected)
            || this.syncingSelection
            || this.SelectionMode == DataGridSelectionMode.None
            || sender is not DataGridRow row)
            return;

        var changed = row.IsSelected
            ? (this.SelectionMode == DataGridSelectionMode.Single
                ? this.ReplaceSelection(new[] { row.Data })
                : this.AddToSelection(row.Data))
            : this.RemoveFromSelection(row.Data);

        this.ApplySelectionToRows();
        if (changed)
            this.PublishSelection();
    }

    /// <summary>Single mode: the tapped item becomes the selection, wherever the old one was.</summary>
    void SelectOnly(object item)
    {
        var changed = this.ReplaceSelection(new[] { item });
        this.ApplySelectionToRows();
        if (changed)
            this.PublishSelection();
    }

    /// <summary>
    /// The header checkbox. Applies to the rows in view only: checking it adds them, unchecking removes
    /// them, and selected items on other pages or filtered out of view are left alone.
    /// </summary>
    internal void ToggleSelectAll(bool select)
    {
        if (this.SelectionMode != DataGridSelectionMode.Multiple)
            return;

        var changed = false;
        foreach (var row in this.dataRows)
            changed |= select ? this.AddToSelection(row.Data) : this.RemoveFromSelection(row.Data);

        this.ApplySelectionToRows();
        if (changed)
            this.PublishSelection();
    }

    // ---------- Changes coming from the bindable properties ----------

    void OnSelectedItemChanged(object? newValue)
    {
        if (this.syncingSelection || this.SelectionMode != DataGridSelectionMode.Single)
            return;

        // Set from outside (a view model): adopt it quietly, as before - the caller already knows.
        this.ReplaceSelection(newValue is null ? Array.Empty<object>() : new[] { newValue });
        this.ApplySelectionToRows();
        this.WriteSelectedItems();
    }

    void OnSelectedItemsChanged(IList? list)
    {
        this.selectedItemsSubscription?.Dispose();
        this.selectedItemsSubscription = WeakEventSubscription.CollectionChanged(list, this.OnSelectedItemsCollectionChanged);

        if (!this.syncingSelection)
            this.AdoptSelectedItems();
    }

    void OnSelectedItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // The grid's own write-back (PublishSelection) clears and refills the list - not a new selection.
        if (!this.syncingSelection)
            this.AdoptSelectedItems();
    }

    /// <summary>The view model assigned or edited <see cref="SelectedItems"/>: select exactly its items.</summary>
    void AdoptSelectedItems()
    {
        if (this.SelectionMode != DataGridSelectionMode.Multiple || this.SelectedItems is not { } list)
            return;

        if (!this.ReplaceSelection(list.Cast<object>().Where(i => i is not null)))
            return;

        this.ApplySelectionToRows();

        this.syncingSelection = true;
        try
        {
            this.SelectedItem = this.selection.Count > 0 ? this.selection[0] : null;
        }
        finally
        {
            this.syncingSelection = false;
        }
    }

    void OnSelectionModeChanged()
    {
        var changed = this.SelectionMode switch
        {
            DataGridSelectionMode.None => this.ReplaceSelection(Array.Empty<object>()),
            DataGridSelectionMode.Single => this.ReplaceSelection(this.selection.Take(1).ToList()),
            _ => false
        };

        this.RebuildAll();
        if (changed)
            this.PublishSelection();
    }

    // ---------- Items leaving the source ----------

    /// <summary>
    /// Drops selected items that are no longer in <see cref="ItemsSource"/> (in tree mode, anywhere in
    /// the loaded tree). Run only after the source itself changed - a sort, filter or page turn never
    /// removes anything. Server-side data is left alone: the grid only ever sees one page of it.
    /// </summary>
    bool PruneSelectionIfSourceChanged()
    {
        if (!this.selectionPrunePending)
            return false;

        this.selectionPrunePending = false;
        if (this.selection.Count == 0 || this.ServerData is not null)
            return false;

        var present = new HashSet<object>(this.AllSourceItems());
        var gone = this.selection.Where(i => !present.Contains(i)).ToList();
        foreach (var item in gone)
            this.RemoveFromSelection(item);

        return gone.Count > 0;
    }

    IEnumerable<object> AllSourceItems()
    {
        var roots = this.ItemsSource?.Cast<object>() ?? Enumerable.Empty<object>();
        return this.TreeEnabled
            ? roots.SelectMany(r => this.Descendants(r).Prepend(r))
            : roots;
    }

    // ---------- Reflecting the selection ----------

    /// <summary>Makes every row (and the header checkbox) mirror the selection, without raising anything.</summary>
    void ApplySelectionToRows()
    {
        this.syncingSelection = true;
        try
        {
            foreach (var row in this.dataRows)
                row.IsSelected = this.IsItemSelected(row.Data);
        }
        finally
        {
            this.syncingSelection = false;
        }
        this.UpdateSelectAllBox();
    }

    bool AllRowsInViewSelected
        => this.HasMultiSelect && this.dataRows.Count > 0 && this.dataRows.All(r => this.IsItemSelected(r.Data));

    void UpdateSelectAllBox()
    {
        if (this.selectAllBox is null)
            return;

        this.updatingSelectAll = true;
        try
        {
            this.selectAllBox.IsChecked = this.AllRowsInViewSelected;
        }
        finally
        {
            this.updatingSelectAll = false;
        }
    }

    /// <summary>Writes the selection back to the bindable properties and raises the change, once.</summary>
    void PublishSelection()
    {
        var snapshot = this.WriteSelectedItems();

        this.SelectionChanged?.Invoke(this, new DataGridSelectionChangedEventArgs(snapshot));
        if (this.SelectionChangedCommand?.CanExecute(snapshot) == true)
            this.SelectionChangedCommand.Execute(snapshot);
    }

    List<object> WriteSelectedItems()
    {
        var snapshot = this.selection.ToList();

        this.syncingSelection = true;
        try
        {
            if (this.SelectedItems is { IsReadOnly: false, IsFixedSize: false } list && !SameItems(list, snapshot))
            {
                list.Clear();
                foreach (var item in snapshot)
                    list.Add(item);
            }

            this.SelectedItem = snapshot.Count > 0 ? snapshot[0] : null;
        }
        finally
        {
            this.syncingSelection = false;
        }
        return snapshot;
    }

    static bool SameItems(IList list, List<object> items)
        => list.Count == items.Count && list.Cast<object>().SequenceEqual(items);
}

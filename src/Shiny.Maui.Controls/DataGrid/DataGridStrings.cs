namespace Shiny.Maui.Controls.DataGrid;

/// <summary>
/// The words a <see cref="DataGrid"/> shows or reads out on its own - search and filter prompts, the
/// filter menu, the edit buttons, the pager and the column-header tooltips. English by default; hand the
/// grid an instance with your own text (a new instance, so the grid rebuilds) for a page in another language.
/// </summary>
public class DataGridStrings
{
    /// <summary>The toolbar search box's placeholder.</summary>
    public string SearchPlaceholder { get; set; } = "Search…";

    /// <summary>The placeholder of each box in the filter row.</summary>
    public string FilterPlaceholder { get; set; } = "Filter";

    /// <summary>The filter menu's operator picker title.</summary>
    public string FilterOperatorTitle { get; set; } = "Operator";

    /// <summary>The filter menu's value box placeholder.</summary>
    public string FilterValuePlaceholder { get; set; } = "Value";

    /// <summary>The filter menu's apply button.</summary>
    public string ApplyText { get; set; } = "Apply";

    /// <summary>The filter menu's clear button.</summary>
    public string ClearText { get; set; } = "Clear";

    /// <summary>The form editor's save button.</summary>
    public string SaveText { get; set; } = "Save";

    /// <summary>The form editor's cancel button.</summary>
    public string CancelText { get; set; } = "Cancel";

    /// <summary>What a screen reader says for a busy spinner.</summary>
    public string LoadingText { get; set; } = "Loading";

    /// <summary>A column resize handle's tooltip; <c>{0}</c> is the column title.</summary>
    public string ResizeColumnText { get; set; } = "Resize {0}";

    /// <summary>A column's group-by toggle tooltip; <c>{0}</c> is the column title.</summary>
    public string GroupByText { get; set; } = "Group by {0}";

    /// <summary>The pager's range; <c>{0}</c> is the first row, <c>{1}</c> the last and <c>{2}</c> the total.</summary>
    public string PageRangeText { get; set; } = "{0}-{1} of {2}";

    /// <summary>The pager's first page button.</summary>
    public string FirstPageText { get; set; } = "First";

    /// <summary>The pager's previous page button.</summary>
    public string PreviousPageText { get; set; } = "Previous";

    /// <summary>The pager's next page button.</summary>
    public string NextPageText { get; set; } = "Next";

    /// <summary>The pager's last page button.</summary>
    public string LastPageText { get; set; } = "Last";

    /// <summary>The <c>Contains</c> filter operator.</summary>
    public string ContainsText { get; set; } = "contains";

    /// <summary>The <c>NotContains</c> filter operator.</summary>
    public string NotContainsText { get; set; } = "not contains";

    /// <summary>The <c>Equals</c> filter operator.</summary>
    public string EqualsText { get; set; } = "equals";

    /// <summary>The <c>NotEquals</c> filter operator.</summary>
    public string NotEqualsText { get; set; } = "not equals";

    /// <summary>The <c>StartsWith</c> filter operator.</summary>
    public string StartsWithText { get; set; } = "starts with";

    /// <summary>The <c>EndsWith</c> filter operator.</summary>
    public string EndsWithText { get; set; } = "ends with";

    /// <summary>The <c>Empty</c> filter operator.</summary>
    public string EmptyText { get; set; } = "is empty";

    /// <summary>The <c>NotEmpty</c> filter operator.</summary>
    public string NotEmptyText { get; set; } = "is not empty";

    /// <summary>The <c>GreaterThan</c> filter operator.</summary>
    public string GreaterThanText { get; set; } = ">";

    /// <summary>The <c>GreaterThanOrEqual</c> filter operator.</summary>
    public string GreaterThanOrEqualText { get; set; } = "≥";

    /// <summary>The <c>LessThan</c> filter operator.</summary>
    public string LessThanText { get; set; } = "<";

    /// <summary>The <c>LessThanOrEqual</c> filter operator.</summary>
    public string LessThanOrEqualText { get; set; } = "≤";

    /// <summary>The <c>Is</c> filter operator.</summary>
    public string IsText { get; set; } = "is";

    /// <summary>The <c>IsNot</c> filter operator.</summary>
    public string IsNotText { get; set; } = "is not";

    /// <summary>The units of a <c>FileSize</c> column, bytes first, each step 1024 times the last.</summary>
    public string[] FileSizeUnits { get; set; } = { "B", "KB", "MB", "GB", "TB", "PB" };

    /// <summary>The label of a filter operator.</summary>
    public string OperatorLabel(DataGridFilterOperator op) => op switch
    {
        DataGridFilterOperator.Contains => this.ContainsText,
        DataGridFilterOperator.NotContains => this.NotContainsText,
        DataGridFilterOperator.Equals => this.EqualsText,
        DataGridFilterOperator.NotEquals => this.NotEqualsText,
        DataGridFilterOperator.StartsWith => this.StartsWithText,
        DataGridFilterOperator.EndsWith => this.EndsWithText,
        DataGridFilterOperator.Empty => this.EmptyText,
        DataGridFilterOperator.NotEmpty => this.NotEmptyText,
        DataGridFilterOperator.GreaterThan => this.GreaterThanText,
        DataGridFilterOperator.GreaterThanOrEqual => this.GreaterThanOrEqualText,
        DataGridFilterOperator.LessThan => this.LessThanText,
        DataGridFilterOperator.LessThanOrEqual => this.LessThanOrEqualText,
        DataGridFilterOperator.Is => this.IsText,
        DataGridFilterOperator.IsNot => this.IsNotText,
        _ => op.ToString()
    };
}

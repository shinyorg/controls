namespace Shiny.Maui.Controls.Tree;

/// <summary>Which rows keep room for the expand chevron. See <see cref="TreeView.ChevronSpace"/>.</summary>
public enum TreeChevronSpace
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

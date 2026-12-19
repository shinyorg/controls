namespace Shiny.Controls.FloorPlan;

/// <summary>
/// The words the plan draws itself: furniture captions and the floor outlet's letter. English by
/// default; set the host control's <c>Strings</c> (or <see cref="FloorPlanEngine.Strings"/>) to draw
/// them in another language.
/// </summary>
/// <remarks>
/// Room labels, cubicle occupants and anything else that comes from the document is drawn as the
/// document has it, so only text the engine makes up is here. Tool names are on the tools themselves
/// (<c>Name</c>), and the label a new room starts with is the tool's <c>DefaultLabel</c>.
/// </remarks>
public class FloorPlanStrings
{
    /// <summary>The caption on a <see cref="FurnitureKind.Desk"/>.</summary>
    public string DeskText { get; set; } = "Desk";

    /// <summary>The caption on a <see cref="FurnitureKind.Chair"/>.</summary>
    public string ChairText { get; set; } = "Chair";

    /// <summary>The caption on a <see cref="FurnitureKind.Table"/>.</summary>
    public string TableText { get; set; } = "Table";

    /// <summary>The caption on a <see cref="FurnitureKind.Bookshelf"/>.</summary>
    public string BookshelfText { get; set; } = "Bookshelf";

    /// <summary>The caption on a <see cref="FurnitureKind.Sofa"/>.</summary>
    public string SofaText { get; set; } = "Sofa";

    /// <summary>The caption on a <see cref="FurnitureKind.FileCabinet"/>.</summary>
    public string FileCabinetText { get; set; } = "File Cabinet";

    /// <summary>The letter drawn in a <see cref="OutletType.Floor"/> outlet's symbol.</summary>
    public string FloorOutletSymbol { get; set; } = "F";

    /// <summary>The caption for a piece of furniture.</summary>
    public virtual string FurnitureCaption(FurnitureKind kind) => kind switch
    {
        FurnitureKind.Desk => this.DeskText,
        FurnitureKind.Chair => this.ChairText,
        FurnitureKind.Table => this.TableText,
        FurnitureKind.Bookshelf => this.BookshelfText,
        FurnitureKind.Sofa => this.SofaText,
        FurnitureKind.FileCabinet => this.FileCabinetText,
        _ => kind.ToString()
    };
}

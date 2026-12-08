namespace Shiny.Blazor.Controls;

/// <summary>
/// What a surface is, for the theme's material recipes (<c>--shiny-material-{role}-*</c>). A theme
/// decides what each role is made of - solid in Basic, tonal in Material, glass in Themes.Glass.
/// </summary>
public enum MaterialRole
{
    /// <summary>Tab bars, toolbars, navigation bars.</summary>
    Bar,

    /// <summary>Floating panels, sheets, dialogs.</summary>
    Sheet,

    /// <summary>Menus, tooltips, autocomplete lists, toasts.</summary>
    Popover,

    /// <summary>Cards.</summary>
    Card,

    /// <summary>Buttons, chips, switch/slider thumbs, segmented selection.</summary>
    Control,

    /// <summary>The backdrop behind a modal.</summary>
    Scrim
}


/// <summary>Helpers for putting a material role on markup.</summary>
public static class ShinyMaterial
{
    /// <summary>The attribute the material layer (shiny-material.css) and glass.js look for.</summary>
    public const string Attribute = "data-shiny-material";

    /// <summary>The attribute value for a role: <c>bar</c>, <c>sheet</c>, … .</summary>
    public static string Name(this MaterialRole role) => role switch
    {
        MaterialRole.Bar => "bar",
        MaterialRole.Sheet => "sheet",
        MaterialRole.Popover => "popover",
        MaterialRole.Card => "card",
        MaterialRole.Control => "control",
        MaterialRole.Scrim => "scrim",
        _ => "card"
    };
}

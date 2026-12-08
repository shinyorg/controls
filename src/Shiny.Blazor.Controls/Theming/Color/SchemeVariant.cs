namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// How a scheme spreads one seed colour across its palettes. The same names as Material 3's
/// scheme variants, and the same names the MAUI host uses.
/// </summary>
public enum SchemeVariant
{
    /// <summary>The Material default: a calm primary at the seed's hue, low-chroma secondary, tertiary 60° round.</summary>
    TonalSpot,

    /// <summary>Near-greyscale with a hint of the seed.</summary>
    Neutral,

    /// <summary>Maximum colourfulness for the primary; secondary and tertiary rotated per hue band.</summary>
    Vibrant,

    /// <summary>Deliberately off the seed's hue: primary 240° round, playful secondary and tertiary.</summary>
    Expressive,

    /// <summary>Keeps the seed exactly as the primary container; tertiary is its temperature complement.</summary>
    Fidelity,

    /// <summary>Like Fidelity, for colour pulled from content (an image); tertiary is an analogous hue.</summary>
    Content,

    /// <summary>Pure greys.</summary>
    Monochrome,

    /// <summary>Colourful accents over a fully neutral surface ramp.</summary>
    Rainbow,

    /// <summary>Accents rotated 50° away from the seed, seed hue on the tertiary.</summary>
    FruitSalad
}

namespace Shiny.Blazor.Controls.OnScreenKeyboard;

/// <summary>
/// Every word the on-screen keyboard shows or says: the faces of the layer key and the screen-reader
/// names of the keys drawn as glyphs. English unless the app sets its own on
/// <see cref="OnScreenKeyboardOptions.Strings"/>. The letters and symbols on the keys are the
/// US-QWERTY layout's and are not here.
/// </summary>
public sealed class OnScreenKeyboardStrings
{
    /// <summary>What a screen reader calls the keyboard itself.</summary>
    public string Keyboard { get; set; } = "On-screen keyboard";

    /// <summary>The layer key's face while the letters are showing.</summary>
    public string SymbolsKeyFace { get; set; } = "123";

    /// <summary>The layer key's face while the symbols are showing.</summary>
    public string LettersKeyFace { get; set; } = "ABC";

    /// <summary>The layer key's spoken name while the letters are showing.</summary>
    public string Symbols { get; set; } = "Numbers and symbols";

    /// <summary>The layer key's spoken name while the symbols are showing.</summary>
    public string Letters { get; set; } = "Letters";

    /// <summary>The space bar.</summary>
    public string Space { get; set; } = "Space";

    /// <summary>Backspace.</summary>
    public string Backspace { get; set; } = "Backspace";

    /// <summary>Enter.</summary>
    public string Enter { get; set; } = "Enter";

    /// <summary>Tab.</summary>
    public string Tab { get; set; } = "Tab";

    /// <summary>Shift.</summary>
    public string Shift { get; set; } = "Shift";

    /// <summary>Caps Lock.</summary>
    public string CapsLock { get; set; } = "Caps lock";

    /// <summary>The left arrow.</summary>
    public string MoveLeft { get; set; } = "Move caret left";

    /// <summary>The right arrow.</summary>
    public string MoveRight { get; set; } = "Move caret right";

    /// <summary>The up arrow.</summary>
    public string MoveUp { get; set; } = "Move caret up";

    /// <summary>The down arrow.</summary>
    public string MoveDown { get; set; } = "Move caret down";

    /// <summary>The key that puts the keyboard away.</summary>
    public string Hide { get; set; } = "Hide keyboard";
}

namespace Shiny.Controls.Keyboard;

/// <summary>
/// The words a gesture is written with on Windows, Linux and Android (<c>Ctrl+Shift+Del</c>), and
/// the few Apple keeps as words (<c>Space</c>). English unless the app sets its own. Apple's symbols
/// (<c>⌘ ⇧ ⌫ ↩</c>) and the arrows are the same in every language and are not here.
/// </summary>
/// <remarks>
/// Set <see cref="KeyNames.DisplayNames"/> once at startup, before any shortcut is shown: both hosts
/// read it whenever a gesture is written out (hints, <c>DisplayText</c>, the cheat sheet, <c>Format</c>).
/// </remarks>
public class KeyDisplayNames
{
    /// <summary>Control.</summary>
    public string Control { get; set; } = "Ctrl";

    /// <summary>The Meta key on Windows.</summary>
    public string Windows { get; set; } = "Win";

    /// <summary>The Meta key on Linux and Android.</summary>
    public string Super { get; set; } = "Super";

    /// <summary>Alt.</summary>
    public string Alt { get; set; } = "Alt";

    /// <summary>Shift.</summary>
    public string Shift { get; set; } = "Shift";

    /// <summary>Escape.</summary>
    public string Escape { get; set; } = "Esc";

    /// <summary>Enter.</summary>
    public string Enter { get; set; } = "Enter";

    /// <summary>Tab.</summary>
    public string Tab { get; set; } = "Tab";

    /// <summary>The space bar, on every platform.</summary>
    public string Space { get; set; } = "Space";

    /// <summary>Backspace.</summary>
    public string Backspace { get; set; } = "Backspace";

    /// <summary>Delete.</summary>
    public string Delete { get; set; } = "Del";

    /// <summary>Insert, on every platform.</summary>
    public string Insert { get; set; } = "Ins";

    /// <summary>Home.</summary>
    public string Home { get; set; } = "Home";

    /// <summary>End.</summary>
    public string End { get; set; } = "End";

    /// <summary>Page Up.</summary>
    public string PageUp { get; set; } = "PgUp";

    /// <summary>Page Down.</summary>
    public string PageDown { get; set; } = "PgDn";

    /// <summary>The context menu key, on every platform.</summary>
    public string ContextMenu { get; set; } = "Menu";

    /// <summary>Print Screen, on every platform.</summary>
    public string PrintScreen { get; set; } = "PrtSc";

    /// <summary>What a numeric keypad key is prefixed with (<c>Num +</c>, <c>Num 5</c>, <c>Num Enter</c>), on every platform but Apple's keypad Enter.</summary>
    public string NumpadPrefix { get; set; } = "Num";

    /// <summary>
    /// Last word on any key, called before the table above: return the text for the canonical key
    /// name (<c>Escape</c>, <c>MediaPlayPause</c>, <c>F5</c>…) on that platform, or null to use the table.
    /// </summary>
    public Func<string, KeyboardPlatform, string?>? Override { get; set; }
}

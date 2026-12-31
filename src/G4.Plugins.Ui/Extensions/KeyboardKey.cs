using System;
using System.Collections.Generic;
using System.Linq;

namespace G4.Extensions;

/// <summary>
/// Identifies one named keyboard key for the User32 and the standard keyboard actions.
/// </summary>
/// <param name="Name">The name of the key in the UIA driver server.</param>
/// <param name="WebDriverName">The name of the key in the WebDriver client, or <c>null</c> when it has none.</param>
/// <remarks>
/// Recorders, layouts and people spell the same key in different ways, such as <c>Page Down</c> and <c>PgDn</c>.
/// Every spelling leads to one identifier, and keys in different places, such as the two Enter keys, stay apart.
/// </remarks>
internal sealed record KeyboardKey(string Name, string WebDriverName)
{
    #region *** Constants    ***
    // Finds a key by any of its spellings, in any letter case.
    private static readonly Dictionary<string, KeyboardKey> Keys = NewKeys();
    #endregion

    #region *** Methods      ***
    /// <summary>
    /// Finds the key that a label names.
    /// </summary>
    /// <param name="label">The label, such as <c>Num Enter</c>.</param>
    /// <returns>The key, or <c>null</c> when the label names none, as with a single character.</returns>
    public static KeyboardKey Find(string label)
    {
        return string.IsNullOrEmpty(label)
            ? null
            : Keys.GetValueOrDefault(label);
    }

    // Builds the lookup from every spelling to its key.
    private static Dictionary<string, KeyboardKey> NewKeys()
    {
        var keys = new Dictionary<string, KeyboardKey>(StringComparer.OrdinalIgnoreCase);

        // Editing and whitespace keys.
        Add(keys, "Backspace", "Backspace");
        Add(keys, "Clear", "Clear");
        Add(keys, "Del", "Delete");
        Add(keys, "Enter", "Enter", "Return");
        Add(keys, "Ins", "Insert");
        Add(keys, "Spacebar", "Space");
        Add(keys, "Tab", "Tab");

        // Navigation keys. Center is the keypad 5 key without Num Lock.
        Add(keys, "Center", null);
        Add(keys, "Down", "ArrowDown", "Down Arrow");
        Add(keys, "End", "End");
        Add(keys, "Home", "Home");
        Add(keys, "Left", "ArrowLeft", "Left Arrow");
        Add(keys, "PgDn", "PageDown", "Page Down");
        Add(keys, "PgUp", "PageUp", "Page Up");
        Add(keys, "Right", "ArrowRight", "Right Arrow");
        Add(keys, "Up", "ArrowUp", "Up Arrow");

        // System and lock keys.
        Add(keys, "Cancel", "Cancel");
        Add(keys, "CapsLock", null, "Caps Lock");
        Add(keys, "Esc", "Escape");
        Add(keys, "Help", "Help");
        Add(keys, "Num", null, "NumLock", "Num Lock");
        Add(keys, "Pause", "Pause");
        Add(keys, "PrtSc", null, "PrintScreen", "Print Screen", "Prnt Scrn");
        Add(keys, "Scroll", null, "ScrollLock", "Scroll Lock");

        // Modifiers. A plain Shift is the left one, because servers before the keypad names know no other spelling.
        Add(keys, "Alt", "Alt");
        Add(keys, "Ctrl", "Control");
        Add(keys, "LAlt", "LeftAlt", "Left Alt");
        Add(keys, "LCtrl", "LeftControl", "LControl", "Left Ctrl", "Left Control");
        Add(keys, "LShift", "LeftShift", "Left Shift", "Shift");
        Add(keys, "LWin", "Meta", "Left Windows");
        Add(keys, "RAlt", null, "RightAlt", "Right Alt");
        Add(keys, "RCtrl", null, "RightControl", "RControl", "Right Ctrl", "Right Control");
        Add(keys, "RShift", null, "RightShift", "Right Shift");
        Add(keys, "RWin", null, "Right Windows");
        Add(keys, "Win", "Command");

        // Function keys.
        for (var i = 1; i <= 12; i++)
        {
            Add(keys, $"F{i}", $"F{i}");
        }

        // Numeric keypad. These keys differ from the main ones, so they keep names of their own.
        for (var i = 0; i <= 9; i++)
        {
            Add(keys, $"Num {i}", $"NumberPad{i}");
        }

        Add(keys, "Num *", "Multiply");
        Add(keys, "Num +", "Add");
        Add(keys, "Num -", "Subtract");
        Add(keys, "Num /", "Divide");
        Add(keys, "Num Del", "Decimal");
        Add(keys, "Num Enter", null);
        Add(keys, "Separator", "Separator");

        return keys;

        // Registers a key under all its names: the one of the UIA driver server, the one of the WebDriver client or null,
        // and any other spellings.
        // A spelling that two keys share fails here, because it names the wrong one of them.
        static void Add(Dictionary<string, KeyboardKey> keys, params string[] names)
        {
            // Register the name that the UIA driver server knows.
            var key = new KeyboardKey(Name: names[0], WebDriverName: names[1]);
            keys.Add(key.Name, key);

            // Register the second name only when it differs, because both vocabularies often share one name.
            var isShared = key.Name.Equals(key.WebDriverName, StringComparison.OrdinalIgnoreCase);
            if (key.WebDriverName != null && !isShared)
            {
                keys.Add(key.WebDriverName, key);
            }

            // Accept the spellings of recorders and keyboard layouts too.
            foreach (var label in names.Skip(2))
            {
                keys.Add(label, key);
            }
        }
    }
    #endregion
}

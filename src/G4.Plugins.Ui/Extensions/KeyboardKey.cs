using System;
using System.Collections.Generic;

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
    // Finds a key by any of its spellings, in any letter case.
    private static readonly Dictionary<string, KeyboardKey> s_keys = NewKeys();

    /// <summary>
    /// Finds the key that a label names.
    /// </summary>
    /// <param name="label">The label, such as <c>Num Enter</c>.</param>
    /// <returns>The key, or <c>null</c> when the label names none, as with a single character.</returns>
    public static KeyboardKey Find(string label)
    {
        return string.IsNullOrEmpty(label)
            ? null
            : s_keys.GetValueOrDefault(label);
    }

    // Builds the lookup from every spelling to its key.
    private static Dictionary<string, KeyboardKey> NewKeys()
    {
        var keys = new Dictionary<string, KeyboardKey>(StringComparer.OrdinalIgnoreCase);

        // Editing and whitespace keys.
        Add("Backspace", "Backspace");
        Add("Clear", "Clear");
        Add("Del", "Delete");
        Add("Enter", "Enter", "Return");
        Add("Ins", "Insert");
        Add("Spacebar", "Space");
        Add("Tab", "Tab");

        // Navigation keys. Center is the keypad 5 key without Num Lock.
        Add("Center", null);
        Add("Down", "ArrowDown", "Down Arrow");
        Add("End", "End");
        Add("Home", "Home");
        Add("Left", "ArrowLeft", "Left Arrow");
        Add("PgDn", "PageDown", "Page Down");
        Add("PgUp", "PageUp", "Page Up");
        Add("Right", "ArrowRight", "Right Arrow");
        Add("Up", "ArrowUp", "Up Arrow");

        // System and lock keys.
        Add("Cancel", "Cancel");
        Add("CapsLock", null, "Caps Lock");
        Add("Esc", "Escape");
        Add("Help", "Help");
        Add("Num", null, "NumLock", "Num Lock");
        Add("Pause", "Pause");
        Add("PrtSc", null, "PrintScreen", "Print Screen", "Prnt Scrn");
        Add("Scroll", null, "ScrollLock", "Scroll Lock");

        // Modifiers. A plain Shift is the left one, because servers before the keypad names know no other spelling.
        Add("Alt", "Alt");
        Add("Ctrl", "Control");
        Add("LAlt", "LeftAlt", "Left Alt");
        Add("LCtrl", "LeftControl", "LControl", "Left Ctrl", "Left Control");
        Add("LShift", "LeftShift", "Left Shift", "Shift");
        Add("LWin", "Meta", "Left Windows");
        Add("RAlt", null, "RightAlt", "Right Alt");
        Add("RCtrl", null, "RightControl", "RControl", "Right Ctrl", "Right Control");
        Add("RShift", null, "RightShift", "Right Shift");
        Add("RWin", null, "Right Windows");
        Add("Win", "Command");

        // Function keys.
        for (var i = 1; i <= 12; i++)
        {
            Add($"F{i}", $"F{i}");
        }

        // Numeric keypad. These keys differ from the main ones, so they keep names of their own.
        for (var i = 0; i <= 9; i++)
        {
            Add($"Num {i}", $"NumberPad{i}");
        }

        Add("Num *", "Multiply");
        Add("Num +", "Add");
        Add("Num -", "Subtract");
        Add("Num /", "Divide");
        Add("Num Del", "Decimal");
        Add("Num Enter", null);
        Add("Separator", "Separator");

        return keys;

        // Registers a key under its two names and its other spellings.
        void Add(string name, string webDriverName, params string[] labels)
        {
            var key = new KeyboardKey(name, webDriverName);
            keys.Add(name, key);

            // Both vocabularies often share one name, so the second one replaces the same entry.
            keys[webDriverName ?? name] = key;

            // Reject a spelling that two keys share, because it would name the wrong one.
            foreach (var label in labels)
            {
                keys.Add(label, key);
            }
        }
    }
}

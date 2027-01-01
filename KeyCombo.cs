using System.Text;

namespace ControllerMouse;

/// <summary>
/// Parses and formats keyboard key / shortcut strings such as "Enter", "F4", "Ctrl+Shift+T".
/// </summary>
public static class KeyCombo
{
    public sealed class Parsed
    {
        public List<ushort> Modifiers { get; } = new(); // virtual keys, in press order
        public List<string> ModifierNames { get; } = new();
        public ushort KeyVk { get; set; }
        public bool KeyExtended { get; set; }
        public string KeyName { get; set; } = "";
    }

    private const ushort VK_SHIFT = 0x10;
    private const ushort VK_CONTROL = 0x11;
    private const ushort VK_MENU = 0x12;
    private const ushort VK_LWIN = 0x5B;

    private static readonly Dictionary<string, (ushort Vk, bool Extended)> Keys = BuildKeys();
    private static readonly Dictionary<string, (ushort Vk, string Name)> Modifiers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ctrl"] = (VK_CONTROL, "Ctrl"),
        ["Control"] = (VK_CONTROL, "Ctrl"),
        ["Alt"] = (VK_MENU, "Alt"),
        ["Shift"] = (VK_SHIFT, "Shift"),
        ["Win"] = (VK_LWIN, "Win"),
    };

    private static Dictionary<string, (ushort, bool)> BuildKeys()
    {
        var d = new Dictionary<string, (ushort, bool)>(StringComparer.OrdinalIgnoreCase);
        for (char c = 'A'; c <= 'Z'; c++) d[c.ToString()] = ((ushort)c, false);
        for (char c = '0'; c <= '9'; c++) d[c.ToString()] = ((ushort)c, false);
        for (int i = 1; i <= 12; i++) d["F" + i] = ((ushort)(0x6F + i), false);

        void Add(string name, ushort vk, bool ext = false) => d[name] = (vk, ext);
        Add("Enter", 0x0D);
        Add("Esc", 0x1B);
        Add("Escape", 0x1B);
        Add("Backspace", 0x08);
        Add("Tab", 0x09);
        Add("Space", 0x20);
        Add("Up", 0x26, true);
        Add("Down", 0x28, true);
        Add("Left", 0x25, true);
        Add("Right", 0x27, true);
        Add("Home", 0x24, true);
        Add("End", 0x23, true);
        Add("PageUp", 0x21, true);
        Add("PageDown", 0x22, true);
        Add("Insert", 0x2D, true);
        Add("Delete", 0x2E, true);
        Add("CapsLock", 0x14);
        Add("PrintScreen", 0x2C, true);
        Add("Pause", 0x13);
        Add("NumLock", 0x90, true);
        Add("ScrollLock", 0x91);
        Add("Apps", 0x5D, true);
        Add("VolumeUp", 0xAF, true);
        Add("VolumeDown", 0xAE, true);
        Add("VolumeMute", 0xAD, true);
        Add("MediaPlayPause", 0xB3, true);
        Add("MediaNext", 0xB0, true);
        Add("MediaPrev", 0xB1, true);
        Add("MediaStop", 0xB2, true);
        Add("Minus", 0xBD);
        Add("Equal", 0xBB);
        Add("Comma", 0xBC);
        Add("Period", 0xBE);
        Add("Slash", 0xBF);
        Add("Semicolon", 0xBA);
        Add("Quote", 0xDE);
        Add("LBracket", 0xDB);
        Add("RBracket", 0xDD);
        Add("Backslash", 0xDC);
        Add("Backtick", 0xC0);
        // Standalone Windows key (also usable as a modifier elsewhere in the combo).
        Add("Win", VK_LWIN);
        return d;
    }

    public static bool TryParse(string? combo, out Parsed parsed, out string canonical)
    {
        parsed = new Parsed();
        canonical = "";
        if (string.IsNullOrWhiteSpace(combo)) return false;

        var parts = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return false;

        // Fixed modifier order: Ctrl, Alt, Shift, Win
        var modSet = new HashSet<ushort>();
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (!Modifiers.TryGetValue(parts[i], out var m)) return false;
            if (modSet.Add(m.Vk))
            {
                parsed.Modifiers.Add(m.Vk);
                parsed.ModifierNames.Add(m.Name);
            }
        }
        // (The last token may itself be "Win" as a standalone key — handled by the Keys table.)

        string keyName = parts[^1];
        if (!Keys.TryGetValue(keyName, out var k)) return false;

        parsed.KeyVk = k.Vk;
        parsed.KeyExtended = k.Extended;
        parsed.KeyName = CanonicalKeyName(keyName);

        var sb = new StringBuilder();
        foreach (var mod in parsed.ModifierNames) sb.Append(mod).Append('+');
        sb.Append(parsed.KeyName);
        canonical = sb.ToString();
        return true;
    }

    private static string CanonicalKeyName(string keyName)
    {
        if (keyName.Equals("Escape", StringComparison.OrdinalIgnoreCase)) return "Esc";
        if (keyName.Length == 1) return keyName.ToUpperInvariant();
        return Keys.Keys.FirstOrDefault(x => x.Equals(keyName, StringComparison.OrdinalIgnoreCase)) ?? keyName;
    }

    /// <summary>Converts a WinForms key event (key code + modifiers) into a canonical combo string.</summary>
    public static bool TryFormat(System.Windows.Forms.Keys keyData, out string combo)
    {
        combo = "";
        var keyCode = keyData & System.Windows.Forms.Keys.KeyCode;
        // Ignore modifier-only key presses while recording.
        if (keyCode == System.Windows.Forms.Keys.ControlKey || keyCode == System.Windows.Forms.Keys.LControlKey ||
            keyCode == System.Windows.Forms.Keys.RControlKey || keyCode == System.Windows.Forms.Keys.ShiftKey ||
            keyCode == System.Windows.Forms.Keys.LShiftKey || keyCode == System.Windows.Forms.Keys.RShiftKey ||
            keyCode == System.Windows.Forms.Keys.Menu || keyCode == System.Windows.Forms.Keys.LMenu ||
            keyCode == System.Windows.Forms.Keys.RMenu || keyCode == System.Windows.Forms.Keys.LWin ||
            keyCode == System.Windows.Forms.Keys.RWin)
        {
            return false;
        }

        string? main = keyCode switch
        {
            System.Windows.Forms.Keys.Enter or System.Windows.Forms.Keys.Return => "Enter",
            System.Windows.Forms.Keys.Escape => "Esc",
            System.Windows.Forms.Keys.Back => "Backspace",
            System.Windows.Forms.Keys.Space => "Space",
            System.Windows.Forms.Keys.PageUp => "PageUp",
            System.Windows.Forms.Keys.PageDown => "PageDown",
            System.Windows.Forms.Keys.Insert => "Insert",
            System.Windows.Forms.Keys.Delete => "Delete",
            System.Windows.Forms.Keys.Home => "Home",
            System.Windows.Forms.Keys.End => "End",
            System.Windows.Forms.Keys.Up => "Up",
            System.Windows.Forms.Keys.Down => "Down",
            System.Windows.Forms.Keys.Left => "Left",
            System.Windows.Forms.Keys.Right => "Right",
            System.Windows.Forms.Keys.CapsLock => "CapsLock",
            System.Windows.Forms.Keys.PrintScreen => "PrintScreen",
            System.Windows.Forms.Keys.Pause => "Pause",
            System.Windows.Forms.Keys.NumLock => "NumLock",
            System.Windows.Forms.Keys.Scroll => "ScrollLock",
            System.Windows.Forms.Keys.Apps => "Apps",
            System.Windows.Forms.Keys.VolumeUp => "VolumeUp",
            System.Windows.Forms.Keys.VolumeDown => "VolumeDown",
            System.Windows.Forms.Keys.VolumeMute => "VolumeMute",
            System.Windows.Forms.Keys.MediaPlayPause => "MediaPlayPause",
            System.Windows.Forms.Keys.MediaNextTrack => "MediaNext",
            System.Windows.Forms.Keys.MediaPreviousTrack => "MediaPrev",
            System.Windows.Forms.Keys.MediaStop => "MediaStop",
            System.Windows.Forms.Keys.OemMinus => "Minus",
            System.Windows.Forms.Keys.Oemplus => "Equal",
            System.Windows.Forms.Keys.Oemcomma => "Comma",
            System.Windows.Forms.Keys.OemPeriod => "Period",
            System.Windows.Forms.Keys.OemQuestion => "Slash",
            System.Windows.Forms.Keys.OemSemicolon => "Semicolon",
            System.Windows.Forms.Keys.OemQuotes => "Quote",
            System.Windows.Forms.Keys.OemOpenBrackets => "LBracket",
            System.Windows.Forms.Keys.OemCloseBrackets => "RBracket",
            System.Windows.Forms.Keys.OemPipe => "Backslash",
            System.Windows.Forms.Keys.Oemtilde => "Backtick",
            >= System.Windows.Forms.Keys.A and <= System.Windows.Forms.Keys.Z => keyCode.ToString(),
            >= System.Windows.Forms.Keys.D0 and <= System.Windows.Forms.Keys.D9 => ((char)('0' + (keyCode - System.Windows.Forms.Keys.D0))).ToString(),
            >= System.Windows.Forms.Keys.F1 and <= System.Windows.Forms.Keys.F12 => "F" + (keyCode - System.Windows.Forms.Keys.F1 + 1),
            _ => null,
        };
        if (main == null) return false;

        var sb = new StringBuilder();
        bool ctrl = (keyData & System.Windows.Forms.Keys.Control) == System.Windows.Forms.Keys.Control;
        bool alt = (keyData & System.Windows.Forms.Keys.Alt) == System.Windows.Forms.Keys.Alt;
        bool shift = (keyData & System.Windows.Forms.Keys.Shift) == System.Windows.Forms.Keys.Shift;
        // Win modifier arrives through the key itself (LWin/RWin) — not detectable as flag; skip.
        if (ctrl) sb.Append("Ctrl+");
        if (alt) sb.Append("Alt+");
        if (shift) sb.Append("Shift+");
        sb.Append(main);
        if (!TryParse(sb.ToString(), out _, out string canon)) return false;
        combo = canon;
        return true;
    }
}

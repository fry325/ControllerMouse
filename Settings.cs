using System.Text.Json;
using System.Text.Json.Serialization;

namespace ControllerMouse;

public enum StickMapping
{
    Left,
    Right,
}

public enum ClickSource
{
    None,
    LeftTrigger,
    RightTrigger,
    A,
    B,
    X,
    Y,
    LeftShoulder,
    RightShoulder,
    LeftThumb,
    RightThumb,
    Start,
    Back,
    DPadUp,
    DPadDown,
    DPadLeft,
    DPadRight,
    Touchpad,
    Mute,
}

/// <summary>One gamepad button binding: what it does on press and (optionally) on hold.</summary>
public sealed class ButtonBinding
{
    /// <summary>Action on press/tap. See <see cref="Actions"/> for the string format.</summary>
    public string Action { get; set; } = "None";

    /// <summary>Optional action when the button is held for <see cref="HoldMs"/> ("None" = no hold action).</summary>
    public string HoldAction { get; set; } = "None";

    /// <summary>Hold time in milliseconds before <see cref="HoldAction"/> fires.</summary>
    public int HoldMs { get; set; } = 500;

    /// <summary>When true, holding the button repeats <see cref="Action"/> (like holding a keyboard key).</summary>
    public bool Repeat { get; set; } = false;
}

/// <summary>Action string helpers shared by Settings, MappingEngine and the settings UI.</summary>
public static class Actions
{
    public const string None = "None";
    public const string MouseLeft = "Mouse:Left";
    public const string MouseRight = "Mouse:Right";
    public const string MouseMiddle = "Mouse:Middle";
    public const string MouseBack = "Mouse:Back";
    public const string MouseForward = "Mouse:Forward";
    public const string WheelUp = "Wheel:Up";
    public const string WheelDown = "Wheel:Down";
    public const string Voice = "Special:Voice";
    public const string TaskSwitcher = "Special:TaskSwitcher";
    public const string Modifier = "Special:Modifier";
    public const string WindowMaximizeToggle = "Window:MaximizeToggle";
    public const string WindowMinimize = "Window:Minimize";
    public const string Screenshot = "Special:Screenshot";
    public const string ScreenshotFull = "Special:ScreenshotFull";
    public const string ScreenshotMonitor = "Special:ScreenshotMonitor";

    public static bool IsValid(string? action)
    {
        if (string.IsNullOrWhiteSpace(action)) return false;
        if (action == None) return true;
        if (action == Voice || action == TaskSwitcher || action == Modifier) return true;
        if (action == Screenshot || action == ScreenshotFull || action == ScreenshotMonitor) return true;
        if (action == WindowMaximizeToggle || action == WindowMinimize) return true;
        if (action == MouseLeft || action == MouseRight || action == MouseMiddle ||
            action == MouseBack || action == MouseForward || action == WheelUp || action == WheelDown) return true;
        if (action.StartsWith("Key:", StringComparison.Ordinal))
        {
            return KeyCombo.TryParse(action.Substring(4), out _, out _);
        }
        return false;
    }

    public static string Normalize(string? action)
    {
        if (string.IsNullOrWhiteSpace(action)) return None;
        action = action.Trim();
        if (action.StartsWith("Key:", StringComparison.Ordinal))
        {
            var combo = action.Substring(4);
            return KeyCombo.TryParse(combo, out _, out var canonical) ? "Key:" + canonical : None;
        }
        return IsValid(action) ? action : None;
    }
}

public sealed class MappingSettings
{
    /// <summary>Stick used to move the cursor: "Left" or "Right".</summary>
    public StickMapping CursorStick { get; set; } = StickMapping.Left;

    /// <summary>Stick whose vertical axis scrolls the wheel: "Left" or "Right".</summary>
    public StickMapping ScrollStick { get; set; } = StickMapping.Right;

    // Face-button layout mirrors the keyboard arrow keys: Y=up, A=down, X=left, B=right.
    // Used only while the task switcher (Alt+Tab) is open.
    public ClickSource TaskSwitcherUp { get; set; } = ClickSource.Y;
    public ClickSource TaskSwitcherDown { get; set; } = ClickSource.A;
    public ClickSource TaskSwitcherLeft { get; set; } = ClickSource.X;
    public ClickSource TaskSwitcherRight { get; set; } = ClickSource.B;
}

public sealed class Settings
{
    /// <summary>Which gamepad inputs map to which mouse/keyboard actions.</summary>
    public MappingSettings Mapping { get; set; } = new();

    /// <summary>
    /// Per-button bindings, keyed by pad button name (A, B, X, Y, LeftShoulder, RightShoulder,
    /// LeftTrigger, RightTrigger, LeftThumb, RightThumb, Back, Start, DPadUp/Down/Left/Right, Touchpad, Mute).
    /// </summary>
    public Dictionary<string, ButtonBinding> Bindings { get; set; } = new();

    /// <summary>
    /// Combos while the modifier button (default LeftTrigger=L2) is held, keyed by face button
    /// (A, B, X, Y). Values are action strings, e.g. "Key:Alt+F4". "None" = no combo.
    /// </summary>
    public Dictionary<string, string> ModifierCombos { get; set; } = new();

    /// <summary>
    /// Touchpad swipe gestures when no modifier is held (DualSense only),
    /// keyed by "SwipeUp" / "SwipeDown" / "SwipeLeft" / "SwipeRight".
    /// </summary>
    public Dictionary<string, string> TouchSwipes { get; set; } = new();

    /// <summary>
    /// Touchpad swipe gestures while the modifier button (L2) is held (DualSense only),
    /// keyed by "SwipeUp" / "SwipeDown" / "SwipeLeft" / "SwipeRight".
    /// </summary>
    public Dictionary<string, string> ModifierSwipes { get; set; } = new();

    /// <summary>Action fired when L3 and R3 are pressed at the same time (chord). "None" disables the chord.</summary>
    public string ChordAction { get; set; } = Actions.ScreenshotMonitor;

    /// <summary>Radial deadzone for both sticks, in normalized units (0..1).</summary>
    public double Deadzone { get; set; } = 0.15;

    /// <summary>Response curve exponent for stick deflection (1 = linear, higher = finer control near center).</summary>
    public double CurveExponent { get; set; } = 1.8;

    /// <summary>Cursor speed at full cursor-stick deflection, in pixels per second (before stick sensitivity).</summary>
    public double MaxCursorSpeedPxPerSec { get; set; } = 1200;

    /// <summary>Sensitivity multiplier for the physical left stick's action (cursor or scroll speed).</summary>
    public double LeftStickSensitivity { get; set; } = 1.6;

    /// <summary>Sensitivity multiplier for the physical right stick's action (scroll or cursor speed).</summary>
    public double RightStickSensitivity { get; set; } = 1.6;

    /// <summary>Trigger value (0..255) at which the mouse button is pressed.</summary>
    public int TriggerPressThreshold { get; set; } = 128;

    /// <summary>Trigger value (0..255) at or below which the mouse button is released (hysteresis).</summary>
    public int TriggerReleaseThreshold { get; set; } = 90;

    /// <summary>Scroll speed at full scroll-stick deflection, in wheel notches (120 units) per second.</summary>
    public double MaxScrollNotchesPerSec { get; set; } = 12;

    /// <summary>Right-stick deflection (0..1) needed to move the selection in the task switcher.</summary>
    public double TaskSwitcherStickThreshold { get; set; } = 0.2;

    /// <summary>Hold time in milliseconds before Backspace starts auto-repeating.</summary>
    public int BackspaceRepeatDelayMs { get; set; } = 400;

    /// <summary>Interval in milliseconds between Backspace repeats while the button is held.</summary>
    public int BackspaceRepeatMs { get; set; } = 50;

    /// <summary>Gamepad polling interval in milliseconds.</summary>
    public int PollIntervalMs { get; set; } = 4;

    /// <summary>XInput slot (0..3) to read.</summary>
    public uint ControllerSlot { get; set; } = 0;

    /// <summary>When true, writes a diagnostic log (debug.log next to the exe).</summary>
    public bool DebugLog { get; set; } = false;

    /// <summary>UI language: "en" (English, default), "zh" (Chinese) or "auto" (follow Windows display language).</summary>
    public string Language { get; set; } = "en";

    /// <summary>When true, also reads a Sony DualSense (PS5) controller over USB HID.</summary>
    public bool EnableDualSense { get; set; } = true;

    /// <summary>
    /// Stick gain applied to the DualSense: 1.0 = same range as an Xbox controller,
    /// higher (e.g. 1.2) makes cursor/scroll reach full speed earlier.
    /// </summary>
    public double DualSenseStickBoost { get; set; } = 1.0;

    /// <summary>Ordered list of bindable pad button names (index order matches the settings UI).</summary>
    public static readonly string[] ButtonNames =
    {
        "A", "B", "X", "Y",
        "LeftShoulder", "RightShoulder", "LeftTrigger", "RightTrigger",
        "LeftThumb", "RightThumb", "Back", "Start",
        "DPadUp", "DPadDown", "DPadLeft", "DPadRight",
        "Touchpad", "Mute",
    };

    public static Dictionary<string, ButtonBinding> DefaultBindings() => new()
    {
        ["A"] = new ButtonBinding { Action = Actions.MouseLeft },
        ["B"] = new ButtonBinding { Action = Actions.MouseBack },
        ["X"] = new ButtonBinding { Action = Actions.MouseForward },
        ["Y"] = new ButtonBinding { Action = Actions.MouseRight },
        ["LeftShoulder"] = new ButtonBinding { Action = "Key:Alt+Tab", HoldAction = Actions.TaskSwitcher, HoldMs = 500 },
        ["RightShoulder"] = new ButtonBinding { Action = "Key:Ctrl+Tab" },
        ["LeftTrigger"] = new ButtonBinding { Action = Actions.Modifier },
        ["RightTrigger"] = new ButtonBinding { Action = "Key:Enter" },
        ["LeftThumb"] = new ButtonBinding { Action = "Key:Ctrl+C" },
        ["RightThumb"] = new ButtonBinding { Action = "Key:Ctrl+V" },
        ["Back"] = new ButtonBinding { Action = "Key:Esc" },
        ["Start"] = new ButtonBinding { Action = "Key:Backspace", Repeat = true },
        ["DPadUp"] = new ButtonBinding { Action = "Key:Up", Repeat = true },
        ["DPadDown"] = new ButtonBinding { Action = "Key:Down", Repeat = true },
        ["DPadLeft"] = new ButtonBinding { Action = "Key:Left", Repeat = true },
        ["DPadRight"] = new ButtonBinding { Action = "Key:Right", Repeat = true },
        ["Touchpad"] = new ButtonBinding { Action = Actions.Voice },
        ["Mute"] = new ButtonBinding { Action = Actions.None },
    };

    public static Dictionary<string, string> DefaultModifierCombos() => new()
    {
        ["A"] = "Key:Win",     // L2 + ✕/Cross(A) -> Windows key
        ["B"] = "Key:Shift+2", // L2 + ○/B
        ["X"] = Actions.Screenshot, // L2 + □/X -> screenshot
        ["Y"] = "Key:Ctrl+F4", // L2 + △/Y -> close tab
    };

    public static Dictionary<string, string> DefaultTouchSwipes() => new()
    {
        ["SwipeUp"] = Actions.WindowMaximizeToggle,  // swipe up -> maximize / restore window
        ["SwipeDown"] = Actions.WindowMinimize,      // swipe down -> minimize window
        ["SwipeLeft"] = "Key:Win+Left",              // swipe left -> snap window left
        ["SwipeRight"] = "Key:Win+Right",            // swipe right -> snap window right
    };

    public static Dictionary<string, string> DefaultModifierSwipes() => new()
    {
        ["SwipeUp"] = Actions.None,
        ["SwipeDown"] = "Key:Alt+F4",                // L2 + swipe down -> close window
        ["SwipeLeft"] = Actions.None,
        ["SwipeRight"] = Actions.None,
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "settings.json");

    public static Settings Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var loaded = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), JsonOptions);
                if (loaded != null)
                {
                    loaded.Sanitize();
                    try
                    {
                        // Write back so newly added fields show up in the file.
                        loaded.Save(path);
                    }
                    catch
                    {
                        // read-only directory is fine, just keep using the in-memory values
                    }
                    return loaded;
                }
            }
        }
        catch
        {
            // fall through to defaults on malformed file
        }

        var defaults = new Settings();
        defaults.Sanitize();
        try
        {
            defaults.Save(path);
        }
        catch
        {
            // read-only directory is fine, just use in-memory defaults
        }
        return defaults;
    }

    public void Save(string path)
    {
        File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
    }

    public void Sanitize()
    {
        Mapping ??= new MappingSettings();

        // A stick cannot drive both the cursor and the wheel; keep scroll on the other one.
        if (Mapping.ScrollStick == Mapping.CursorStick)
        {
            Mapping.ScrollStick = Mapping.CursorStick == StickMapping.Left ? StickMapping.Right : StickMapping.Left;
        }

        if (!Enum.IsDefined(Mapping.CursorStick)) Mapping.CursorStick = StickMapping.Left;
        if (!Enum.IsDefined(Mapping.ScrollStick)) Mapping.ScrollStick = StickMapping.Right;
        if (!Enum.IsDefined(Mapping.TaskSwitcherUp)) Mapping.TaskSwitcherUp = ClickSource.Y;
        if (!Enum.IsDefined(Mapping.TaskSwitcherDown)) Mapping.TaskSwitcherDown = ClickSource.A;
        if (!Enum.IsDefined(Mapping.TaskSwitcherLeft)) Mapping.TaskSwitcherLeft = ClickSource.X;
        if (!Enum.IsDefined(Mapping.TaskSwitcherRight)) Mapping.TaskSwitcherRight = ClickSource.B;

        // Bindings: merge missing buttons from defaults, normalise action strings.
        Bindings ??= new Dictionary<string, ButtonBinding>();
        var defaults = DefaultBindings();
        foreach (var name in ButtonNames)
        {
            if (!Bindings.TryGetValue(name, out var b) || b == null)
            {
                Bindings[name] = defaults[name];
                continue;
            }
            b.Action = Actions.Normalize(b.Action);
            b.HoldAction = Actions.Normalize(b.HoldAction);
            b.HoldMs = Math.Clamp(b.HoldMs, 50, 5000);
            if (b.HoldAction == Actions.None) b.HoldMs = Math.Max(b.HoldMs, 50);
        }

        ModifierCombos ??= new Dictionary<string, string>();
        var defaultCombos = DefaultModifierCombos();
        foreach (var face in new[] { "A", "B", "X", "Y" })
        {
            if (!ModifierCombos.ContainsKey(face) || ModifierCombos[face] == null)
            {
                ModifierCombos[face] = defaultCombos[face];
            }
            else
            {
                ModifierCombos[face] = Actions.Normalize(ModifierCombos[face]);
            }
        }

        ChordAction = Actions.Normalize(ChordAction ?? Actions.ScreenshotMonitor);

        TouchSwipes ??= new Dictionary<string, string>();
        var defaultSwipes = DefaultTouchSwipes();
        foreach (var swipe in new[] { "SwipeUp", "SwipeDown", "SwipeLeft", "SwipeRight" })
        {
            if (!TouchSwipes.ContainsKey(swipe) || TouchSwipes[swipe] == null)
            {
                TouchSwipes[swipe] = defaultSwipes[swipe];
            }
            else
            {
                TouchSwipes[swipe] = Actions.Normalize(TouchSwipes[swipe]);
            }
        }

        ModifierSwipes ??= new Dictionary<string, string>();
        var defaultModSwipes = DefaultModifierSwipes();
        foreach (var swipe in new[] { "SwipeUp", "SwipeDown", "SwipeLeft", "SwipeRight" })
        {
            if (!ModifierSwipes.ContainsKey(swipe) || ModifierSwipes[swipe] == null)
            {
                ModifierSwipes[swipe] = defaultModSwipes[swipe];
            }
            else
            {
                ModifierSwipes[swipe] = Actions.Normalize(ModifierSwipes[swipe]);
            }
        }

        Deadzone = Math.Clamp(Deadzone, 0.0, 0.9);
        CurveExponent = Math.Clamp(CurveExponent, 1.0, 4.0);
        MaxCursorSpeedPxPerSec = Math.Clamp(MaxCursorSpeedPxPerSec, 50, 20000);
        LeftStickSensitivity = Math.Clamp(LeftStickSensitivity, 0.1, 10.0);
        RightStickSensitivity = Math.Clamp(RightStickSensitivity, 0.1, 10.0);
        TriggerPressThreshold = Math.Clamp(TriggerPressThreshold, 1, 255);
        TriggerReleaseThreshold = Math.Clamp(TriggerReleaseThreshold, 0, TriggerPressThreshold);
        MaxScrollNotchesPerSec = Math.Clamp(MaxScrollNotchesPerSec, 0.5, 100);
        TaskSwitcherStickThreshold = Math.Clamp(TaskSwitcherStickThreshold, 0.2, 0.95);
        BackspaceRepeatDelayMs = Math.Clamp(BackspaceRepeatDelayMs, 100, 3000);
        BackspaceRepeatMs = Math.Clamp(BackspaceRepeatMs, 20, 500);
        PollIntervalMs = Math.Clamp(PollIntervalMs, 1, 50);
        ControllerSlot = Math.Min(ControllerSlot, 3);
        DualSenseStickBoost = Math.Clamp(DualSenseStickBoost, 0.5, 3.0);
        Language = (Language ?? "en").Trim().ToLowerInvariant();
        if (Language != "auto" && Language != "zh" && Language != "en") Language = "en";
    }
}

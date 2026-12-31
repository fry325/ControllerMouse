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

/// <summary>Which gamepad input drives which mouse action.</summary>
public sealed class MappingSettings
{
    /// <summary>Stick used to move the cursor: "Left" or "Right".</summary>
    public StickMapping CursorStick { get; set; } = StickMapping.Left;

    /// <summary>Stick whose vertical axis scrolls the wheel: "Left" or "Right".</summary>
    public StickMapping ScrollStick { get; set; } = StickMapping.Right;

    /// <summary>Input that acts as the left mouse button (trigger or button name).</summary>
    public ClickSource LeftClick { get; set; } = ClickSource.A;

    /// <summary>Input that acts as the right mouse button (trigger or button name).</summary>
    public ClickSource RightClick { get; set; } = ClickSource.RightTrigger;

    /// <summary>Input that acts as the mouse Back button (XButton1, browser back).</summary>
    public ClickSource BackButton { get; set; } = ClickSource.B;

    /// <summary>Input that acts as the mouse Forward button (XButton2, browser forward).</summary>
    public ClickSource ForwardButton { get; set; } = ClickSource.X;

    /// <summary>
    /// Input that, when held for <see cref="Settings.TaskSwitcherLongPressMs"/>, opens the Alt+Tab task switcher
    /// ("None" disables). While held, X/Y/A/B act as arrow keys to move the selection.
    /// </summary>
    public ClickSource TaskSwitcherButton { get; set; } = ClickSource.LeftShoulder;

    /// <summary>Input that acts as the keyboard Esc key, e.g. to exit fullscreen video ("None" disables).</summary>
    public ClickSource EscButton { get; set; } = ClickSource.Back;

    /// <summary>Input that acts as the keyboard Enter key, e.g. to send a chat message ("None" disables).</summary>
    public ClickSource EnterButton { get; set; } = ClickSource.Y;

    /// <summary>Input that acts as the keyboard Backspace key ("None" disables).</summary>
    public ClickSource BackspaceButton { get; set; } = ClickSource.Start;

    /// <summary>Input that sends Ctrl+Tab to switch to the next tab ("None" disables).</summary>
    public ClickSource NextTabButton { get; set; } = ClickSource.RightShoulder;

    /// <summary>Input that sends Ctrl+C (copy) ("None" disables).</summary>
    public ClickSource CopyButton { get; set; } = ClickSource.LeftThumb;

    /// <summary>Input that sends Ctrl+V (paste) ("None" disables).</summary>
    public ClickSource PasteButton { get; set; } = ClickSource.RightThumb;

    // Face-button layout mirrors the keyboard arrow keys: Y=up, A=down, X=left, B=right.
    // Used only while the task switcher (Alt+Tab) is open.
    public ClickSource TaskSwitcherUp { get; set; } = ClickSource.Y;
    public ClickSource TaskSwitcherDown { get; set; } = ClickSource.A;
    public ClickSource TaskSwitcherLeft { get; set; } = ClickSource.X;
    public ClickSource TaskSwitcherRight { get; set; } = ClickSource.B;

    /// <summary>Input that toggles Windows voice typing (Win+H): DualSense touchpad click by default ("None" disables).</summary>
    public ClickSource VoiceInputButton { get; set; } = ClickSource.Touchpad;
}

public sealed class Settings
{
    /// <summary>Which gamepad inputs map to which mouse actions.</summary>
    public MappingSettings Mapping { get; set; } = new();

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

    /// <summary>Hold time in milliseconds before the task switcher opens.</summary>
    public int TaskSwitcherLongPressMs { get; set; } = 500;

    /// <summary>Right-stick deflection (0..1) needed to move the selection in the task switcher.</summary>
    public double TaskSwitcherStickThreshold { get; set; } = 0.5;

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

    /// <summary>When true, also reads a Sony DualSense (PS5) controller over USB HID.</summary>
    public bool EnableDualSense { get; set; } = true;

    /// <summary>
    /// Stick gain applied to the DualSense: 1.0 = same range as an Xbox controller,
    /// higher (e.g. 1.2) makes cursor/scroll reach full speed earlier.
    /// </summary>
    public double DualSenseStickBoost { get; set; } = 1.0;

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

    private void Sanitize()
    {
        Mapping ??= new MappingSettings();

        // A stick cannot drive both the cursor and the wheel; keep scroll on the other one.
        if (Mapping.ScrollStick == Mapping.CursorStick)
        {
            Mapping.ScrollStick = Mapping.CursorStick == StickMapping.Left ? StickMapping.Right : StickMapping.Left;
        }

        if (!Enum.IsDefined(Mapping.CursorStick)) Mapping.CursorStick = StickMapping.Left;
        if (!Enum.IsDefined(Mapping.ScrollStick)) Mapping.ScrollStick = StickMapping.Right;
        if (!Enum.IsDefined(Mapping.LeftClick)) Mapping.LeftClick = ClickSource.A;
        if (!Enum.IsDefined(Mapping.RightClick)) Mapping.RightClick = ClickSource.RightTrigger;
        if (!Enum.IsDefined(Mapping.BackButton)) Mapping.BackButton = ClickSource.B;
        if (!Enum.IsDefined(Mapping.ForwardButton)) Mapping.ForwardButton = ClickSource.X;
        if (!Enum.IsDefined(Mapping.TaskSwitcherButton)) Mapping.TaskSwitcherButton = ClickSource.LeftShoulder;
        if (!Enum.IsDefined(Mapping.EscButton)) Mapping.EscButton = ClickSource.Back;
        if (!Enum.IsDefined(Mapping.EnterButton)) Mapping.EnterButton = ClickSource.Y;
        if (!Enum.IsDefined(Mapping.BackspaceButton)) Mapping.BackspaceButton = ClickSource.Start;
        if (!Enum.IsDefined(Mapping.NextTabButton)) Mapping.NextTabButton = ClickSource.RightShoulder;
        if (!Enum.IsDefined(Mapping.CopyButton)) Mapping.CopyButton = ClickSource.LeftThumb;
        if (!Enum.IsDefined(Mapping.PasteButton)) Mapping.PasteButton = ClickSource.RightThumb;
        if (!Enum.IsDefined(Mapping.TaskSwitcherUp)) Mapping.TaskSwitcherUp = ClickSource.Y;
        if (!Enum.IsDefined(Mapping.TaskSwitcherDown)) Mapping.TaskSwitcherDown = ClickSource.A;
        if (!Enum.IsDefined(Mapping.TaskSwitcherLeft)) Mapping.TaskSwitcherLeft = ClickSource.X;
        if (!Enum.IsDefined(Mapping.TaskSwitcherRight)) Mapping.TaskSwitcherRight = ClickSource.B;
        if (!Enum.IsDefined(Mapping.VoiceInputButton)) Mapping.VoiceInputButton = ClickSource.Touchpad;

        TaskSwitcherLongPressMs = Math.Clamp(TaskSwitcherLongPressMs, 100, 3000);
        TaskSwitcherStickThreshold = Math.Clamp(TaskSwitcherStickThreshold, 0.2, 0.95);
        BackspaceRepeatDelayMs = Math.Clamp(BackspaceRepeatDelayMs, 100, 3000);
        BackspaceRepeatMs = Math.Clamp(BackspaceRepeatMs, 20, 500);
        DualSenseStickBoost = Math.Clamp(DualSenseStickBoost, 0.5, 3.0);

        Deadzone = Math.Clamp(Deadzone, 0.0, 0.9);
        CurveExponent = Math.Clamp(CurveExponent, 1.0, 4.0);
        MaxCursorSpeedPxPerSec = Math.Clamp(MaxCursorSpeedPxPerSec, 50, 20000);
        LeftStickSensitivity = Math.Clamp(LeftStickSensitivity, 0.1, 10.0);
        RightStickSensitivity = Math.Clamp(RightStickSensitivity, 0.1, 10.0);
        TriggerPressThreshold = Math.Clamp(TriggerPressThreshold, 1, 255);
        TriggerReleaseThreshold = Math.Clamp(TriggerReleaseThreshold, 0, TriggerPressThreshold);
        MaxScrollNotchesPerSec = Math.Clamp(MaxScrollNotchesPerSec, 0.5, 100);
        PollIntervalMs = Math.Clamp(PollIntervalMs, 1, 50);
        ControllerSlot = Math.Min(ControllerSlot, 3);
    }
}

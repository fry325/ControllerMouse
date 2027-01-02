namespace ControllerMouse;

/// <summary>
/// Turns one gamepad snapshot into mouse / keyboard events using the per-button
/// <see cref="Settings.Bindings"/> table, plus the analog stick actions
/// (cursor movement and scrolling) configured in <see cref="Settings.Mapping"/>.
/// </summary>
internal sealed class MappingEngine
{
    private enum SwitchDir
    {
        None,
        Up,
        Down,
        Left,
        Right,
    }

    private sealed class BindingRuntime
    {
        public string Name = "";
        public ButtonBinding Def = new();
        public ushort Mask;
        public int TriggerKind; // 0 = button, 1 = left trigger, 2 = right trigger

        public bool Down;      // current debounced pressed state
        public bool WasDown;   // previous frame's Down
        public bool HoldArmed; // waiting for the hold threshold
        public bool HoldFired;
        public double HoldTime;
        public bool Repeating;
        public double NextRepeat;
        public bool MouseDownActive;
    }

    private static readonly string[] FaceButtons = { "A", "B", "X", "Y" };

    private Settings _settings;
    private List<BindingRuntime> _bindings = new();
    private BindingRuntime? _modifier;
    private readonly Dictionary<string, string> _combos = new();
    private readonly Dictionary<string, bool> _comboPrev = new();

    // Fractional leftovers so slow stick deflections still move smoothly.
    private double _moveAccX;
    private double _moveAccY;
    private double _scrollAcc;

    // Task switcher (hold -> Alt+Tab panel, right stick / face buttons -> arrow keys).
    private bool _switcherActive;
    private BindingRuntime? _switcherOwner;
    private bool _chordActive;
    private string? _chordPendingName;
    private double _chordPendingTime;
    private SwitchDir _swDir = SwitchDir.None;
    private bool _swFired;
    private readonly bool[] _swButtons = new bool[5]; // indexed by (int)SwitchDir

    private readonly object _sync = new();

    public MappingEngine(Settings settings)
    {
        _settings = settings;
        Reload();
    }

    /// <summary>Re-reads the binding table after the settings were modified and saved.</summary>
    public void Reload()
    {
        lock (_sync)
        {
            ReloadCore();
        }
    }

    private void ReloadCore()
    {
        _bindings = new List<BindingRuntime>();
        _modifier = null;
        _combos.Clear();

        foreach (var name in Settings.ButtonNames)
        {
            if (!_settings.Bindings.TryGetValue(name, out var def) || def == null)
            {
                continue;
            }

            var rt = new BindingRuntime
            {
                Name = name,
                Def = def,
                Mask = ButtonMaskForName(name),
                TriggerKind = name == "LeftTrigger" ? 1 : name == "RightTrigger" ? 2 : 0,
            };
            _bindings.Add(rt);
            if (def.Action == Actions.Modifier)
            {
                _modifier = rt;
            }
        }

        foreach (var face in FaceButtons)
        {
            _combos[face] = _settings.ModifierCombos.TryGetValue(face, out var c) ? c : Actions.None;
            _comboPrev[face] = false;
        }

        Reset();
    }

    private double CursorSensitivity =>
        _settings.Mapping.CursorStick == StickMapping.Left ? _settings.LeftStickSensitivity : _settings.RightStickSensitivity;

    private double ScrollSensitivity =>
        _settings.Mapping.ScrollStick == StickMapping.Left ? _settings.LeftStickSensitivity : _settings.RightStickSensitivity;

    public void Update(in XInputGamepad pad, double dtSeconds)
    {
        lock (_sync)
        {
            UpdateCore(in pad, dtSeconds);
        }
    }

    private void UpdateCore(in XInputGamepad pad, double dtSeconds)
    {
        foreach (var rt in _bindings)
        {
            rt.Down = ReadPressed(rt, in pad, rt.Down);
        }

        bool modifierDown = _modifier != null && _modifier.Down;

        if (_switcherActive)
        {
            if (_switcherOwner != null && _switcherOwner.Down)
            {
                TrackTaskSwitcherStick(pad.sThumbRX, pad.sThumbRY);
                TrackTaskSwitcherButtons(in pad);
            }
            else
            {
                EndTaskSwitcher();
            }

            foreach (var rt in _bindings)
            {
                rt.WasDown = rt.Down;
            }
            return;
        }

        // Modifier layer: while the modifier input is held, face buttons fire their combos
        // instead of their normal bindings.
        foreach (var face in FaceButtons)
        {
            bool down = false;
            foreach (var rt in _bindings)
            {
                if (rt.Name == face)
                {
                    down = rt.Down;
                    break;
                }
            }

            bool was = _comboPrev[face];
            _comboPrev[face] = down;
            if (down && !was && modifierDown)
            {
                string combo = _combos[face];
                if (combo != Actions.None)
                {
                    ExecuteAction(combo);
                }
            }
        }

        // L3 + R3 chord: when enabled, both stick clicks are held back for a short
        // window; pressing them together fires ChordAction instead of their own actions.
        bool chordEnabled = _settings.ChordAction != Actions.None;
        BindingRuntime? chordA = null;
        BindingRuntime? chordB = null;
        if (chordEnabled)
        {
            chordA = _bindings.FirstOrDefault(b => b.Name == "LeftThumb");
            chordB = _bindings.FirstOrDefault(b => b.Name == "RightThumb");
            if (chordA != null && chordB != null)
            {
                HandleChord(chordA, chordB, dtSeconds);
            }
        }

        // Normal per-button bindings.
        foreach (var rt in _bindings)
        {
            if (rt == chordA || rt == chordB)
            {
                // Managed by HandleChord (WasDown is updated there).
                continue;
            }

            if (rt == _modifier)
            {
                rt.WasDown = rt.Down;
                continue;
            }

            if (modifierDown && Array.IndexOf(FaceButtons, rt.Name) >= 0)
            {
                // Face buttons belong to the modifier layer while it is held.
                rt.WasDown = rt.Down;
                continue;
            }

            ProcessBinding(rt, dtSeconds);

            if (_switcherActive)
            {
                return;
            }
        }

        UpdateCursor(in pad, dtSeconds);
        UpdateScroll(in pad, dtSeconds);
    }

    private const double ChordWindowSeconds = 0.08;

    /// <summary>
    /// L3 + R3 chord: delays both stick-click actions briefly so that pressing them
    /// together fires <see cref="Settings.ChordAction"/>; releasing before the window
    /// (or holding one alone past it) fires that button's own action instead.
    /// </summary>
    private void HandleChord(BindingRuntime a, BindingRuntime b, double dt)
    {
        bool aDown = a.Down;
        bool bDown = b.Down;

        if (_chordActive)
        {
            if (!aDown && !bDown)
            {
                _chordActive = false;
                _chordPendingName = null;
                _chordPendingTime = 0;
            }
            a.WasDown = aDown;
            b.WasDown = bDown;
            return;
        }

        if (aDown && bDown)
        {
            // Both stick clicks pressed together: fire the chord once, suppress both singles.
            DebugLog.Write($"chord L3+R3 -> {_settings.ChordAction}");
            ExecuteAction(_settings.ChordAction);
            _chordActive = true;
            _chordPendingName = null;
            _chordPendingTime = 0;
            a.WasDown = true;
            b.WasDown = true;
            return;
        }

        if (!aDown && !bDown)
        {
            // Releases: a button released before the window fires its own action now.
            foreach (var rt in new[] { a, b })
            {
                if (rt.WasDown)
                {
                    if (_chordPendingName == rt.Name)
                    {
                        FireSingleTap(rt);
                    }
                    if (rt.MouseDownActive)
                    {
                        MouseInput.MouseUp(rt.Def.Action);
                        rt.MouseDownActive = false;
                    }
                }
                rt.WasDown = false;
            }
            _chordPendingName = null;
            _chordPendingTime = 0;
            return;
        }

        // Exactly one of the two is down.
        var single = aDown ? a : b;
        if (!single.WasDown)
        {
            // New press: wait a short window to see if the partner joins in.
            _chordPendingName = single.Name;
            _chordPendingTime = 0;
        }
        else if (_chordPendingName == single.Name)
        {
            _chordPendingTime += dt;
            if (_chordPendingTime >= ChordWindowSeconds)
            {
                // Held alone long enough: fire its own action as a normal press.
                PressAction(single, single.Def.Action);
                _chordPendingName = null;
                _chordPendingTime = 0;
            }
        }

        a.WasDown = aDown;
        b.WasDown = bDown;
    }

    private void FireSingleTap(BindingRuntime rt)
    {
        if (string.IsNullOrEmpty(rt.Def.Action) || rt.Def.Action == Actions.None)
        {
            return;
        }
        PressAction(rt, rt.Def.Action);
        if (rt.MouseDownActive)
        {
            MouseInput.MouseUp(rt.Def.Action);
            rt.MouseDownActive = false;
        }
    }

    private void ProcessBinding(BindingRuntime rt, double dt)
    {
        ButtonBinding def = rt.Def;

        if (rt.Down)
        {
            if (!rt.WasDown)
            {
                // Press edge.
                rt.HoldFired = false;
                rt.HoldArmed = false;
                rt.HoldTime = 0;
                rt.Repeating = false;

                if (HasHoldAction(def))
                {
                    rt.HoldArmed = true;
                }
                else
                {
                    PressAction(rt, def.Action);
                    if (def.Repeat)
                    {
                        rt.Repeating = true;
                        rt.NextRepeat = _settings.BackspaceRepeatDelayMs / 1000.0;
                    }
                }
            }
            else
            {
                rt.HoldTime += dt;

                if (rt.HoldArmed)
                {
                    if (rt.HoldTime >= def.HoldMs / 1000.0)
                    {
                        rt.HoldArmed = false;
                        rt.HoldFired = true;
                        ExecuteAction(def.HoldAction);
                    }
                }
                else if (rt.Repeating && rt.HoldTime >= rt.NextRepeat)
                {
                    PressAction(rt, def.Action);
                    rt.NextRepeat += _settings.BackspaceRepeatMs / 1000.0;
                }
            }
        }
        else if (rt.WasDown)
        {
            // Release edge.
            if (rt.HoldArmed && !rt.HoldFired)
            {
                rt.HoldArmed = false;
                ExecuteAction(def.Action);
            }
            if (rt.MouseDownActive)
            {
                MouseInput.MouseUp(def.Action);
                rt.MouseDownActive = false;
            }
            rt.HoldArmed = false;
            rt.Repeating = false;
        }

        rt.WasDown = rt.Down;
    }

    private static bool HasHoldAction(ButtonBinding def) =>
        !string.IsNullOrEmpty(def.HoldAction) && def.HoldAction != Actions.None;

    /// <summary>
    /// Called from the poller when the DualSense touchpad recognised a swipe
    /// ("Up" / "Down" / "Left" / "Right"). Uses <see cref="Settings.ModifierSwipes"/>
    /// while the modifier input (L2) is held, otherwise <see cref="Settings.TouchSwipes"/>.
    /// </summary>
    public void OnTouchSwipe(string direction)
    {
        lock (_sync)
        {
            if (_switcherActive)
            {
                return;
            }
            bool modifierDown = _modifier != null && _modifier.Down;
            var map = modifierDown ? _settings.ModifierSwipes : _settings.TouchSwipes;
            string key = "Swipe" + direction;
            if (map.TryGetValue(key, out var action) && !string.IsNullOrEmpty(action) && action != Actions.None)
            {
                DebugLog.Write($"touch swipe {key} (modifier={modifierDown}) -> {action}");
                ExecuteAction(action);
            }
        }
    }

    private void PressAction(BindingRuntime rt, string action)
    {
        if (IsMouseButtonAction(action))
        {
            if (!rt.MouseDownActive)
            {
                rt.MouseDownActive = true;
                MouseInput.MouseDown(action);
            }
            return;
        }

        ExecuteAction(action);
    }

    private static bool IsMouseButtonAction(string action) =>
        action == Actions.MouseLeft || action == Actions.MouseRight || action == Actions.MouseMiddle ||
        action == Actions.MouseBack || action == Actions.MouseForward;

    private void ExecuteAction(string action)
    {
        if (string.IsNullOrEmpty(action) || action == Actions.None)
        {
            return;
        }

        switch (action)
        {
            case Actions.MouseLeft:
            case Actions.MouseRight:
            case Actions.MouseMiddle:
            case Actions.MouseBack:
            case Actions.MouseForward:
                // Tap-style mouse click (hold semantics are handled in PressAction).
                MouseInput.MouseDown(action);
                MouseInput.MouseUp(action);
                return;
            case Actions.WheelUp:
                MouseInput.Wheel(MouseInput.WHEEL_DELTA);
                return;
            case Actions.WheelDown:
                MouseInput.Wheel(-MouseInput.WHEEL_DELTA);
                return;
            case Actions.Voice:
                DebugLog.Write("voice input toggle (Win+H)");
                MouseInput.TapVoiceTyping();
                return;
            case Actions.TaskSwitcher:
                BeginTaskSwitcher();
                return;
            case Actions.Modifier:
                return;
            case Actions.WindowMaximizeToggle:
                WindowControl.ToggleMaximizeRestore();
                return;
            case Actions.WindowMinimize:
                WindowControl.Minimize();
                return;
            case Actions.Screenshot:
                MouseInput.TapCombo("Win+Shift+S");
                return;
            case Actions.ScreenshotFull:
                MouseInput.TapCombo("Win+PrintScreen");
                return;
            case Actions.ScreenshotMonitor:
                ScreenshotService.CaptureMonitorUnderCursor();
                return;
        }

        if (action.StartsWith("Key:", StringComparison.Ordinal))
        {
            MouseInput.TapCombo(action.Substring(4));
        }
    }

    // ---------------- task switcher ----------------

    private void BeginTaskSwitcher()
    {
        // Release any held mouse buttons and pending holds before taking over the screen.
        foreach (var rt in _bindings)
        {
            if (rt.MouseDownActive)
            {
                rt.MouseDownActive = false;
                MouseInput.MouseUp(rt.Def.Action);
            }
            rt.HoldArmed = false;
            rt.Repeating = false;
        }
        _moveAccX = 0;
        _moveAccY = 0;
        _scrollAcc = 0;

        // Hold Alt and tap Tab once: opens the task switcher and keeps it open while Alt is down.
        MouseInput.KeyDown(MouseInput.VK_LMENU);
        MouseInput.TapKey(MouseInput.VK_TAB);

        _switcherActive = true;
        _switcherOwner = _bindings.FirstOrDefault(b => b.Def.HoldAction == Actions.TaskSwitcher);
        Array.Clear(_swButtons);
        _swDir = SwitchDir.None;
        _swFired = false;
        DebugLog.Write("switch open");
    }

    private void EndTaskSwitcher()
    {
        if (!_switcherActive)
        {
            return;
        }
        // Releasing Alt commits the selection and closes the switcher.
        MouseInput.KeyUp(MouseInput.VK_LMENU);
        _switcherActive = false;
        _switcherOwner = null;
        Array.Clear(_swButtons);
        _swDir = SwitchDir.None;
        _swFired = false;
        DebugLog.Write("switch close");
    }

    private void TrackTaskSwitcherStick(short rawX, short rawY)
    {
        double nx = rawX / 32768.0;
        double ny = rawY / 32768.0;
        double threshold = _settings.TaskSwitcherStickThreshold;
        double magnitude = Math.Max(Math.Abs(nx), Math.Abs(ny));

        // Latch with hysteresis: one arrow press per stick push, re-armed only after
        // the stick drops well below the trigger threshold (half of it).
        double rearm = threshold * 0.5;
        if (_swFired)
        {
            if (magnitude < rearm)
            {
                _swFired = false;
                _swDir = SwitchDir.None;
            }
            return;
        }

        if (magnitude <= threshold)
        {
            return;
        }

        SwitchDir dir;
        double ax = Math.Abs(nx);
        double ay = Math.Abs(ny);
        if (ax >= ay)
        {
            dir = nx > 0 ? SwitchDir.Right : SwitchDir.Left;
        }
        else
        {
            dir = ny > 0 ? SwitchDir.Up : SwitchDir.Down;
        }

        _swFired = true;
        _swDir = dir;
        DebugLog.Write($"switch fire dir={dir} rx={rawX} ry={rawY}");
        SendArrow(dir);
    }

    private void TrackTaskSwitcherButtons(in XInputGamepad pad)
    {
        UpdateSwitchButton(in pad, _settings.Mapping.TaskSwitcherUp, SwitchDir.Up);
        UpdateSwitchButton(in pad, _settings.Mapping.TaskSwitcherDown, SwitchDir.Down);
        UpdateSwitchButton(in pad, _settings.Mapping.TaskSwitcherLeft, SwitchDir.Left);
        UpdateSwitchButton(in pad, _settings.Mapping.TaskSwitcherRight, SwitchDir.Right);
    }

    private void UpdateSwitchButton(in XInputGamepad pad, ClickSource source, SwitchDir dir)
    {
        int i = (int)dir;
        bool pressed = IsPressed(in pad, source);
        if (pressed == _swButtons[i])
        {
            return;
        }
        _swButtons[i] = pressed;
        if (pressed)
        {
            DebugLog.Write($"switch fire dir={dir} (button)");
            SendArrow(dir);
        }
    }

    private static void SendArrow(SwitchDir dir)
    {
        // Alt is already held down by the switcher itself. Arrow keys are extended keys,
        // so they are sent with KEYEVENTF_EXTENDEDKEY (TapKey(..., extended: true)).
        ushort vk = dir switch
        {
            SwitchDir.Up => MouseInput.VK_UP,
            SwitchDir.Down => MouseInput.VK_DOWN,
            SwitchDir.Left => MouseInput.VK_LEFT,
            SwitchDir.Right => MouseInput.VK_RIGHT,
            _ => 0,
        };
        if (vk != 0)
        {
            MouseInput.TapKey(vk, extended: true);
        }
    }

    // ---------------- resets ----------------

    /// <summary>Releases any held mouse buttons / Alt key and clears all pending state.</summary>
    public void Reset()
    {
        lock (_sync)
        {
            ResetCore();
        }
    }

    private void ResetCore()
    {
        if (_switcherActive)
        {
            EndTaskSwitcher();
        }
        _chordActive = false;
        _chordPendingName = null;
        _chordPendingTime = 0;

        foreach (var rt in _bindings)
        {
            if (rt.MouseDownActive)
            {
                rt.MouseDownActive = false;
                MouseInput.MouseUp(rt.Def.Action);
            }
            rt.HoldArmed = false;
            rt.HoldFired = false;
            rt.HoldTime = 0;
            rt.Repeating = false;
            rt.NextRepeat = 0;
            if (!rt.Down)
            {
                rt.WasDown = false;
            }
        }
        foreach (var face in FaceButtons)
        {
            _comboPrev[face] = false;
        }

        _moveAccX = 0;
        _moveAccY = 0;
        _scrollAcc = 0;
    }

    // ---------------- analog sticks ----------------

    private void UpdateCursor(in XInputGamepad pad, double dt)
    {
        short rawX = _settings.Mapping.CursorStick == StickMapping.Left ? pad.sThumbLX : pad.sThumbRX;
        short rawY = _settings.Mapping.CursorStick == StickMapping.Left ? pad.sThumbLY : pad.sThumbRY;

        double nx = rawX / 32768.0;
        double ny = rawY / 32768.0;

        double r = Math.Sqrt(nx * nx + ny * ny);
        double dz = _settings.Deadzone;
        if (r <= dz)
        {
            _moveAccX = 0;
            _moveAccY = 0;
            return;
        }

        // Radial deadzone + response curve: normal -1..1 into 0..1, then reshape.
        double magnitude = Math.Min(1.0, (r - dz) / (1.0 - dz));
        magnitude = Math.Pow(magnitude, _settings.CurveExponent);

        double dirX = nx / r;
        double dirY = ny / r;

        // XInput Y is positive up; screen Y is positive down.
        double speed = _settings.MaxCursorSpeedPxPerSec * CursorSensitivity;
        double vx = dirX * magnitude * speed;
        double vy = -dirY * magnitude * speed;

        _moveAccX += vx * dt;
        _moveAccY += vy * dt;

        int dx = (int)_moveAccX;
        int dy = (int)_moveAccY;
        if (dx == 0 && dy == 0)
        {
            return;
        }

        _moveAccX -= dx;
        _moveAccY -= dy;
        MouseInput.MoveBy(dx, dy);
    }

    private void UpdateScroll(in XInputGamepad pad, double dt)
    {
        short rawY = _settings.Mapping.ScrollStick == StickMapping.Left ? pad.sThumbLY : pad.sThumbRY;
        double ny = rawY / 32768.0;
        double dz = _settings.Deadzone;
        if (Math.Abs(ny) <= dz)
        {
            _scrollAcc = 0;
            return;
        }

        double magnitude = Math.Min(1.0, (Math.Abs(ny) - dz) / (1.0 - dz));
        magnitude = Math.Pow(magnitude, _settings.CurveExponent);

        // Stick up (positive) = scroll up = positive wheel delta.
        // Accumulate in raw wheel units (WHEEL_DELTA = 120 per notch) and emit
        // partial deltas every tick; modern apps scroll smoothly by them instead
        // of jumping a whole notch at a time, which makes slow scrolling jerky.
        double unitsPerSec = Math.Sign(ny) * magnitude * _settings.MaxScrollNotchesPerSec * ScrollSensitivity * MouseInput.WHEEL_DELTA;
        _scrollAcc += unitsPerSec * dt;

        int delta = (int)_scrollAcc;
        if (delta == 0)
        {
            return;
        }

        _scrollAcc -= delta;
        MouseInput.Wheel(delta);
    }

    // ---------------- helpers ----------------

    private bool ReadPressed(BindingRuntime rt, in XInputGamepad pad, bool wasDown)
    {
        return rt.TriggerKind switch
        {
            1 => TriggerPressed(pad.bLeftTrigger, wasDown),
            2 => TriggerPressed(pad.bRightTrigger, wasDown),
            _ => (pad.wButtons & rt.Mask) != 0,
        };
    }

    private bool TriggerPressed(byte trigger, bool isDown) =>
        isDown ? trigger > _settings.TriggerReleaseThreshold : trigger >= _settings.TriggerPressThreshold;

    private bool IsPressed(in XInputGamepad pad, ClickSource source) => source switch
    {
        ClickSource.None => false,
        ClickSource.LeftTrigger => pad.bLeftTrigger >= _settings.TriggerPressThreshold,
        ClickSource.RightTrigger => pad.bRightTrigger >= _settings.TriggerPressThreshold,
        _ => (pad.wButtons & ButtonMask(source)) != 0,
    };

    private static ushort ButtonMaskForName(string name) => name switch
    {
        "A" => XInputButtons.A,
        "B" => XInputButtons.B,
        "X" => XInputButtons.X,
        "Y" => XInputButtons.Y,
        "LeftShoulder" => XInputButtons.LeftShoulder,
        "RightShoulder" => XInputButtons.RightShoulder,
        "LeftThumb" => XInputButtons.LeftThumb,
        "RightThumb" => XInputButtons.RightThumb,
        "Back" => XInputButtons.Back,
        "Start" => XInputButtons.Start,
        "DPadUp" => XInputButtons.DPadUp,
        "DPadDown" => XInputButtons.DPadDown,
        "DPadLeft" => XInputButtons.DPadLeft,
        "DPadRight" => XInputButtons.DPadRight,
        "Touchpad" => XInputButtons.Touchpad,
        "Mute" => XInputButtons.Mute,
        _ => 0,
    };

    private static ushort ButtonMask(ClickSource source) => source switch
    {
        ClickSource.A => XInputButtons.A,
        ClickSource.B => XInputButtons.B,
        ClickSource.X => XInputButtons.X,
        ClickSource.Y => XInputButtons.Y,
        ClickSource.LeftShoulder => XInputButtons.LeftShoulder,
        ClickSource.RightShoulder => XInputButtons.RightShoulder,
        ClickSource.LeftThumb => XInputButtons.LeftThumb,
        ClickSource.RightThumb => XInputButtons.RightThumb,
        ClickSource.Start => XInputButtons.Start,
        ClickSource.Back => XInputButtons.Back,
        ClickSource.DPadUp => XInputButtons.DPadUp,
        ClickSource.DPadDown => XInputButtons.DPadDown,
        ClickSource.DPadLeft => XInputButtons.DPadLeft,
        ClickSource.DPadRight => XInputButtons.DPadRight,
        ClickSource.Touchpad => XInputButtons.Touchpad,
        ClickSource.Mute => XInputButtons.Mute,
        _ => 0,
    };
}

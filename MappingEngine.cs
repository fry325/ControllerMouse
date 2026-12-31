namespace ControllerMouse;

/// <summary>
/// Turns one XInput gamepad snapshot into mouse events using the bindings in
/// <see cref="Settings.Mapping"/>: one stick moves the cursor, the other stick's
/// vertical axis scrolls, and chosen inputs act as mouse buttons
/// (left / right / back / forward).
/// </summary>
internal sealed class MappingEngine
{
    private enum MouseAction
    {
        Left = 0,
        Right = 1,
        Back = 2,
        Forward = 3,
    }

    private enum SwitchDir
    {
        None,
        Up,
        Down,
        Left,
        Right,
    }

    private readonly Settings _settings;
    private readonly MappingSettings _map;

    // Fractional leftovers so slow stick deflections still move smoothly.
    private double _moveAccX;
    private double _moveAccY;
    private double _scrollAcc;

    private readonly bool[] _down = new bool[4];
    private bool _escDown;
    private bool _enterDown;
    private bool _backspaceDown;
    private double _backspaceHold;
    private double _backspaceNextRepeat;
    private bool _nextTabDown;
    private bool _copyDown;
    private bool _pasteDown;
    private bool _voiceDown;

    // Task switcher (hold button -> Alt+Tab, face buttons -> arrow keys).
    private bool _switcherActive;
    private double _switcherHoldTime;
    private long _lastQuickTapMs;
    private bool _swHeldPrev;
    private readonly bool[] _swButtons = new bool[5]; // indexed by (int)SwitchDir
    private SwitchDir _swDir = SwitchDir.None;
    private bool _swFired;

    public MappingEngine(Settings settings)
    {
        _settings = settings;
        _map = settings.Mapping;
    }

    private double CursorSensitivity =>
        _map.CursorStick == StickMapping.Left ? _settings.LeftStickSensitivity : _settings.RightStickSensitivity;

    private double ScrollSensitivity =>
        _map.ScrollStick == StickMapping.Left ? _settings.LeftStickSensitivity : _settings.RightStickSensitivity;

    public void Update(in XInputGamepad pad, double dtSeconds)
    {
        bool switcherHeld = IsSwitcherButtonPressed(in pad);
        _swHeldPrev = switcherHeld;

        if (_switcherActive)
        {
            if (switcherHeld)
            {
                TrackTaskSwitcherStick(pad.sThumbRX, pad.sThumbRY);
                TrackTaskSwitcherButtons(in pad);
            }
            else
            {
                EndTaskSwitcher();
            }
            return;
        }

        if (switcherHeld && _map.TaskSwitcherButton != ClickSource.None)
        {
            _switcherHoldTime += dtSeconds;
            if (_switcherHoldTime >= _settings.TaskSwitcherLongPressMs / 1000.0)
            {
                BeginTaskSwitcher();
                return;
            }
        }
        else
        {
            if (_switcherHoldTime > 0)
            {
                // Short tap (released before the long-press threshold): quick Alt+Tab,
                // i.e. jump straight to the previously used window like tapping Alt+Tab.
                long nowMs = Environment.TickCount64;
                if (_switcherHoldTime >= 0.04 && nowMs - _lastQuickTapMs >= 250)
                {
                    _lastQuickTapMs = nowMs;
                    DebugLog.Write($"task switcher quick Alt+Tab (held {_switcherHoldTime:F2}s)");
                    MouseInput.TapAltTab();
                }
                _switcherHoldTime = 0;
            }
        }

        if (_map.CursorStick == StickMapping.Left)
        {
            UpdateCursor(pad.sThumbLX, pad.sThumbLY, dtSeconds);
        }
        else
        {
            UpdateCursor(pad.sThumbRX, pad.sThumbRY, dtSeconds);
        }

        short scrollAxis = _map.ScrollStick == StickMapping.Left ? pad.sThumbLY : pad.sThumbRY;
        UpdateScroll(scrollAxis, dtSeconds);

        UpdateClick(in pad, _map.LeftClick, MouseAction.Left);
        UpdateClick(in pad, _map.RightClick, MouseAction.Right);
        UpdateClick(in pad, _map.BackButton, MouseAction.Back);
        UpdateClick(in pad, _map.ForwardButton, MouseAction.Forward);
        UpdateEsc(in pad);
        UpdateEnter(in pad);
        UpdateBackspace(in pad, dtSeconds);
        UpdateNextTab(in pad);
        UpdateCopyPaste(in pad);
        UpdateVoiceInput(in pad);
    }

    private void UpdateCopyPaste(in XInputGamepad pad)
    {
        bool copy = IsPressed(in pad, _map.CopyButton);
        if (copy != _copyDown)
        {
            _copyDown = copy;
            if (copy)
            {
                MouseInput.TapCopy();
            }
        }

        bool paste = IsPressed(in pad, _map.PasteButton);
        if (paste != _pasteDown)
        {
            _pasteDown = paste;
            if (paste)
            {
                MouseInput.TapPaste();
            }
        }
    }

    private void UpdateNextTab(in XInputGamepad pad)
    {
        bool pressed = IsPressed(in pad, _map.NextTabButton);
        if (pressed == _nextTabDown)
        {
            return;
        }
        _nextTabDown = pressed;
        if (pressed)
        {
            MouseInput.TapNextTab();
        }
    }

    private void UpdateBackspace(in XInputGamepad pad, double dt)
    {
        bool pressed = IsPressed(in pad, _map.BackspaceButton);
        if (!pressed)
        {
            _backspaceDown = false;
            return;
        }

        if (!_backspaceDown)
        {
            // Short press: one Backspace, like tapping the key.
            _backspaceDown = true;
            _backspaceHold = 0;
            _backspaceNextRepeat = _settings.BackspaceRepeatDelayMs / 1000.0;
            MouseInput.TapKey(MouseInput.VK_BACK);
            return;
        }

        // Hold: keep sending Backspace repeats, like holding the key down.
        _backspaceHold += dt;
        if (_backspaceHold >= _backspaceNextRepeat)
        {
            MouseInput.TapKey(MouseInput.VK_BACK);
            _backspaceNextRepeat += _settings.BackspaceRepeatMs / 1000.0;
        }
    }

    private void UpdateEnter(in XInputGamepad pad)
    {
        bool pressed = IsPressed(in pad, _map.EnterButton);
        if (pressed == _enterDown)
        {
            return;
        }
        _enterDown = pressed;
        if (pressed)
        {
            MouseInput.TapKey(MouseInput.VK_RETURN);
        }
    }

    private void UpdateVoiceInput(in XInputGamepad pad)
    {
        bool pressed = IsPressed(in pad, _map.VoiceInputButton);
        if (pressed == _voiceDown)
        {
            return;
        }
        _voiceDown = pressed;
        if (pressed)
        {
            DebugLog.Write("voice input toggle (Win+H)");
            MouseInput.TapVoiceTyping();
        }
    }

    private void UpdateEsc(in XInputGamepad pad)
    {
        bool pressed = IsPressed(in pad, _map.EscButton);
        if (pressed == _escDown)
        {
            return;
        }
        _escDown = pressed;
        if (pressed)
        {
            MouseInput.TapKey(MouseInput.VK_ESCAPE);
        }
    }

    /// <summary>Releases any held mouse buttons / Alt key and clears accumulated motion.</summary>
    public void Reset()
    {
        if (_switcherActive)
        {
            EndTaskSwitcher();
        }
        _switcherHoldTime = 0;
        _swHeldPrev = false;
        _swDir = SwitchDir.None;
        _swFired = false;
        _escDown = false;
        _enterDown = false;
        _backspaceDown = false;
        _backspaceHold = 0;
        _backspaceNextRepeat = 0;
        _nextTabDown = false;
        _copyDown = false;
        _pasteDown = false;
        _voiceDown = false;

        for (int i = 0; i < _down.Length; i++)
        {
            if (_down[i])
            {
                _down[i] = false;
                SendButton((MouseAction)i, false);
            }
        }
        _moveAccX = 0;
        _moveAccY = 0;
        _scrollAcc = 0;
    }

    private void BeginTaskSwitcher()
    {
        // Swallow any held mouse buttons before taking over the screen.
        for (int i = 0; i < _down.Length; i++)
        {
            if (_down[i])
            {
                _down[i] = false;
                SendButton((MouseAction)i, false);
            }
        }
        _moveAccX = 0;
        _moveAccY = 0;
        _scrollAcc = 0;

        // Hold Alt and tap Tab once: opens the task switcher and keeps it open while Alt is down.
        MouseInput.KeyDown(MouseInput.VK_LMENU);
        MouseInput.TapKey(MouseInput.VK_TAB);

        _switcherActive = true;
        _switcherHoldTime = 0;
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
        Array.Clear(_swButtons);
        _swDir = SwitchDir.None;
        _swFired = false;
        DebugLog.Write("switch close");
    }

    private bool IsSwitcherButtonPressed(in XInputGamepad pad)
    {
        switch (_map.TaskSwitcherButton)
        {
            case ClickSource.None:
                return false;
            case ClickSource.LeftTrigger:
                return TriggerPressed(pad.bLeftTrigger, _swHeldPrev);
            case ClickSource.RightTrigger:
                return TriggerPressed(pad.bRightTrigger, _swHeldPrev);
            default:
                return (pad.wButtons & ButtonMask(_map.TaskSwitcherButton)) != 0;
        }
    }

    private void TrackTaskSwitcherStick(short rawX, short rawY)
    {
        double nx = rawX / 32768.0;
        double ny = rawY / 32768.0;
        double threshold = _settings.TaskSwitcherStickThreshold;
        double magnitude = Math.Max(Math.Abs(nx), Math.Abs(ny));

        // Latch with hysteresis: one arrow press per stick push, re-armed only after
        // the stick drops well below the trigger threshold (half of it). Holding a
        // direction never auto-repeats because the Alt+Tab grid wraps around.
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
        // Digital face buttons instead of the analog stick: one arrow press per button
        // press, no drift/noise, and the normal mouse/Back/Forward bindings on these
        // buttons stay suppressed while the switcher is open (Update returns early).
        UpdateSwitchButton(in pad, _map.TaskSwitcherUp, SwitchDir.Up);
        UpdateSwitchButton(in pad, _map.TaskSwitcherDown, SwitchDir.Down);
        UpdateSwitchButton(in pad, _map.TaskSwitcherLeft, SwitchDir.Left);
        UpdateSwitchButton(in pad, _map.TaskSwitcherRight, SwitchDir.Right);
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

    private bool IsPressed(in XInputGamepad pad, ClickSource source) => source switch
    {
        ClickSource.None => false,
        ClickSource.LeftTrigger => pad.bLeftTrigger >= _settings.TriggerPressThreshold,
        ClickSource.RightTrigger => pad.bRightTrigger >= _settings.TriggerPressThreshold,
        _ => (pad.wButtons & ButtonMask(source)) != 0,
    };

    private void UpdateCursor(short rawX, short rawY, double dt)
    {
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

    private void UpdateScroll(short rawY, double dt)
    {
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

    private void UpdateClick(in XInputGamepad pad, ClickSource source, MouseAction action)
    {
        bool isDown = _down[(int)action];
        bool pressed;
        switch (source)
        {
            case ClickSource.None:
                pressed = false;
                break;
            case ClickSource.LeftTrigger:
                pressed = TriggerPressed(pad.bLeftTrigger, isDown);
                break;
            case ClickSource.RightTrigger:
                pressed = TriggerPressed(pad.bRightTrigger, isDown);
                break;
            default:
                pressed = (pad.wButtons & ButtonMask(source)) != 0;
                break;
        }

        if (pressed == isDown)
        {
            return;
        }

        _down[(int)action] = pressed;
        SendButton(action, pressed);
    }

    private static void SendButton(MouseAction action, bool down)
    {
        switch (action)
        {
            case MouseAction.Left:
                if (down) MouseInput.LeftDown(); else MouseInput.LeftUp();
                break;
            case MouseAction.Right:
                if (down) MouseInput.RightDown(); else MouseInput.RightUp();
                break;
            case MouseAction.Back:
                if (down) MouseInput.XButtonDown(MouseInput.XBUTTON1); else MouseInput.XButtonUp(MouseInput.XBUTTON1);
                break;
            case MouseAction.Forward:
                if (down) MouseInput.XButtonDown(MouseInput.XBUTTON2); else MouseInput.XButtonUp(MouseInput.XBUTTON2);
                break;
        }
    }

    private bool TriggerPressed(byte trigger, bool isDown) =>
        isDown ? trigger > _settings.TriggerReleaseThreshold : trigger >= _settings.TriggerPressThreshold;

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

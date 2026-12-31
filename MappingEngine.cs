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

    private readonly Settings _settings;
    private readonly MappingSettings _map;

    // Fractional leftovers so slow stick deflections still move smoothly.
    private double _moveAccX;
    private double _moveAccY;
    private double _scrollAcc;

    private readonly bool[] _down = new bool[4];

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
    }

    /// <summary>Releases any held mouse buttons and clears accumulated motion.</summary>
    public void Reset()
    {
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
        _ => 0,
    };
}

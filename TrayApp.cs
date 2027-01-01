using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ControllerMouse;

internal sealed class TrayApp : ApplicationContext
{
    private readonly Settings _settings;
    private readonly MappingEngine _engine;
    private readonly NotifyIcon _icon;
    private readonly ToolStripMenuItem _pauseItem;
    private readonly Thread _worker;
    private DualSenseReader? _dualSense;
    private SettingsForm? _settingsForm;

    private volatile bool _paused;
    private volatile bool _connected;
    private volatile bool _running = true;
    private volatile bool _xboxConnected;
    private volatile bool _dualSenseConnected;

    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint uMilliseconds);

    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint uMilliseconds);

    /// <summary>Loads the application icon embedded in the exe (multi-size app.ico).</summary>
    public static Icon LoadAppIcon(Size size)
    {
        try
        {
            var asm = typeof(TrayApp).Assembly;
            using var s = asm.GetManifestResourceStream("ControllerMouse.app.ico");
            if (s != null)
            {
                return new Icon(s, size);
            }
        }
        catch
        {
            // fall through to the system icon
        }
        return SystemIcons.Application;
    }

    public TrayApp()
    {
        _settings = Settings.Load(Settings.DefaultPath);
        DebugLog.Enabled = _settings.DebugLog;
        _engine = new MappingEngine(_settings);
        if (_settings.EnableDualSense)
        {
            _dualSense = new DualSenseReader(_settings.DualSenseStickBoost);
        }

        _pauseItem = new ToolStripMenuItem("暂停映射", null, (_, _) => TogglePause());
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("设置…", null, (_, _) => ShowSettings()));
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("退出", null, (_, _) => ExitApp()));

        _icon = new NotifyIcon
        {
            Icon = LoadAppIcon(SystemInformation.SmallIconSize),
            Text = "手柄鼠标映射",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => ShowSettings();
        UpdateTooltip();

        _worker = new Thread(WorkerLoop) { IsBackground = true, Name = "GamepadPoller" };
        _worker.Start();
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _pauseItem.Checked = _paused;
        if (_paused)
        {
            _engine.Reset();
        }
        UpdateTooltip();
    }

    private void SetPaused(bool paused)
    {
        if (_paused == paused)
        {
            return;
        }
        _paused = paused;
        _pauseItem.Checked = _paused;
        if (_paused)
        {
            _engine.Reset();
        }
        UpdateTooltip();
    }

    public void ShowSettings()
    {
        if (_settingsForm != null && !_settingsForm.IsDisposed)
        {
            _settingsForm.Activate();
            return;
        }

        _settingsForm = new SettingsForm(
            _settings,
            Settings.DefaultPath,
            ApplySettings,
            () => _paused,
            SetPaused,
            ExitApp,
            () => (_xboxConnected, _dualSenseConnected));
        _settingsForm.FormClosed += (_, _) => _settingsForm = null;
        _settingsForm.Show();
        _settingsForm.Activate();
    }

    private void ApplySettings(Settings settings)
    {
        DebugLog.Enabled = settings.DebugLog;
        _engine.Reload();

        // DualSense reader binds its stick gain at construction, so rebuild it.
        _dualSense?.Dispose();
        _dualSense = null;
        if (settings.EnableDualSense)
        {
            _dualSense = new DualSenseReader(settings.DualSenseStickBoost);
        }
    }

    private void ExitApp()
    {
        _running = false;
        _worker.Join(500);
        _dualSense?.Dispose();
        _engine.Reset();
        _icon.Visible = false;
        _icon.Dispose();
        ExitThread();
    }

    private void WorkerLoop()
    {
        timeBeginPeriod(1);
        try
        {
            var sw = Stopwatch.StartNew();
            long lastTicks = sw.ElapsedTicks;
            double dt = _settings.PollIntervalMs / 1000.0;

            while (_running)
            {
                long nowTicks = sw.ElapsedTicks;
                dt = (nowTicks - lastTicks) / (double)Stopwatch.Frequency;
                lastTicks = nowTicks;
                if (dt > 0.1)
                {
                    dt = 0.1;
                }

                var state = new XInputState();
                uint result = XInputApi.XInputGetState(_settings.ControllerSlot, ref state);
                bool xboxConnected = result == XInputApi.ErrorSuccess;
                bool dsConnected = _dualSense?.Connected ?? false;
                _xboxConnected = xboxConnected;
                _dualSenseConnected = dsConnected;
                bool connected = xboxConnected || dsConnected;

                if (connected != _connected)
                {
                    _connected = connected;
                    if (!connected)
                    {
                        _engine.Reset();
                    }
                    UpdateTooltip();
                }

                if (_dualSense != null)
                {
                    while (_dualSense.TryDequeueSwipe(out string swipeDir))
                    {
                        if (connected && !_paused)
                        {
                            _engine.OnTouchSwipe(swipeDir);
                        }
                    }
                }

                if (connected && !_paused)
                {
                    XInputGamepad pad;
                    if (xboxConnected && dsConnected)
                    {
                        pad = Merge(in state.Gamepad, _dualSense!.GetState());
                    }
                    else if (xboxConnected)
                    {
                        pad = state.Gamepad;
                    }
                    else
                    {
                        pad = _dualSense!.GetState();
                    }

                    _engine.Update(in pad, dt);
                }

                Thread.Sleep(_settings.PollIntervalMs);
            }
        }
        finally
        {
            timeEndPeriod(1);
        }
    }

    /// <summary>Combines two controllers so both Xbox and DualSense inputs work at the same time.</summary>
    private static XInputGamepad Merge(in XInputGamepad a, in XInputGamepad b)
    {
        return new XInputGamepad
        {
            wButtons = (ushort)(a.wButtons | b.wButtons),
            bLeftTrigger = Math.Max(a.bLeftTrigger, b.bLeftTrigger),
            bRightTrigger = Math.Max(a.bRightTrigger, b.bRightTrigger),
            sThumbLX = Math.Abs((int)b.sThumbLX) > Math.Abs((int)a.sThumbLX) ? b.sThumbLX : a.sThumbLX,
            sThumbLY = Math.Abs((int)b.sThumbLY) > Math.Abs((int)a.sThumbLY) ? b.sThumbLY : a.sThumbLY,
            sThumbRX = Math.Abs((int)b.sThumbRX) > Math.Abs((int)a.sThumbRX) ? b.sThumbRX : a.sThumbRX,
            sThumbRY = Math.Abs((int)b.sThumbRY) > Math.Abs((int)a.sThumbRY) ? b.sThumbRY : a.sThumbRY,
        };
    }

    private void UpdateTooltip()
    {
        // NotifyIcon.Text is limited to 63 characters.
        string status = _paused ? "已暂停" : (_connected ? "运行中" : "未连接手柄");
        _icon.Text = $"手柄鼠标映射 - {status}";
        _pauseItem.Text = _paused ? "恢复映射" : "暂停映射";
    }
}

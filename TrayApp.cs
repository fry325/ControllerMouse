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

    private volatile bool _paused;
    private volatile bool _connected;
    private volatile bool _running = true;

    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint uMilliseconds);

    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint uMilliseconds);

    public TrayApp()
    {
        _settings = Settings.Load(Settings.DefaultPath);
        DebugLog.Enabled = _settings.DebugLog;
        _engine = new MappingEngine(_settings);

        _pauseItem = new ToolStripMenuItem("暂停映射", null, (_, _) => TogglePause());
        var menu = new ContextMenuStrip();
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("退出", null, (_, _) => ExitApp()));

        _icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "手柄鼠标映射",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => TogglePause();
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

    private void ExitApp()
    {
        _running = false;
        _worker.Join(500);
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
                bool connected = result == XInputApi.ErrorSuccess;

                if (connected != _connected)
                {
                    _connected = connected;
                    if (!connected)
                    {
                        _engine.Reset();
                    }
                    UpdateTooltip();
                }

                if (connected && !_paused)
                {
                    _engine.Update(in state.Gamepad, dt);
                }

                Thread.Sleep(_settings.PollIntervalMs);
            }
        }
        finally
        {
            timeEndPeriod(1);
        }
    }

    private void UpdateTooltip()
    {
        // NotifyIcon.Text is limited to 63 characters.
        string status = _paused ? "已暂停" : (_connected ? "运行中" : "未连接手柄");
        _icon.Text = $"手柄鼠标映射 - {status}";
        _pauseItem.Text = _paused ? "恢复映射" : "暂停映射";
    }
}

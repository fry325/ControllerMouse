using System.Drawing;

namespace ControllerMouse;

/// <summary>WinForms settings window: per-button action editor with key recording, hold actions and tuning values.</summary>
internal sealed class SettingsForm : Form
{
    private enum UiAction
    {
        None,
        MouseLeft,
        MouseRight,
        MouseMiddle,
        MouseBack,
        MouseForward,
        WheelUp,
        WheelDown,
        Key,
        Voice,
        TaskSwitcher,
        Modifier,
        WindowMaxToggle,
        WindowMin,
        WinKey,
    }

    private static readonly string[] UiActionNames =
    {
        "不映射", "鼠标左键", "鼠标右键", "鼠标中键", "鼠标后退", "鼠标前进",
        "滚轮上滚", "滚轮下滚", "键盘按键/快捷键", "语音输入", "任务切换", "修饰键",
        "窗口最大化/还原", "窗口最小化", "Win 键",
    };

    // Labels when both controller types are connected (or none detected yet).
    private static readonly Dictionary<string, string> ButtonLabels = new()
    {
        ["A"] = "A / ✕ (Cross)",
        ["B"] = "B / ○ (Circle)",
        ["X"] = "X / □ (Square)",
        ["Y"] = "Y / △ (Triangle)",
        ["LeftShoulder"] = "LB / L1",
        ["RightShoulder"] = "RB / R1",
        ["LeftTrigger"] = "LT / L2",
        ["RightTrigger"] = "RT / R2",
        ["LeftThumb"] = "L3（按下左摇杆）",
        ["RightThumb"] = "R3（按下右摇杆）",
        ["Back"] = "视图键 / Create",
        ["Start"] = "Menu / Options",
        ["DPadUp"] = "十字键 上",
        ["DPadDown"] = "十字键 下",
        ["DPadLeft"] = "十字键 左",
        ["DPadRight"] = "十字键 右",
        ["Touchpad"] = "触摸板按压",
        ["Mute"] = "静音键",
    };

    private static readonly Dictionary<string, string> XboxLabels = new()
    {
        ["A"] = "A 键",
        ["B"] = "B 键",
        ["X"] = "X 键",
        ["Y"] = "Y 键",
        ["LeftShoulder"] = "LB（左肩键）",
        ["RightShoulder"] = "RB（右肩键）",
        ["LeftTrigger"] = "LT（左扳机）",
        ["RightTrigger"] = "RT（右扳机）",
        ["LeftThumb"] = "L3（按下左摇杆）",
        ["RightThumb"] = "R3（按下右摇杆）",
        ["Back"] = "视图键 (View ⧉)",
        ["Start"] = "Menu (☰)",
        ["DPadUp"] = "十字键 上",
        ["DPadDown"] = "十字键 下",
        ["DPadLeft"] = "十字键 左",
        ["DPadRight"] = "十字键 右",
        ["Touchpad"] = "触摸板按压",
        ["Mute"] = "静音键",
    };

    private static readonly Dictionary<string, string> PsLabels = new()
    {
        ["A"] = "✕（Cross）",
        ["B"] = "○（Circle）",
        ["X"] = "□（Square）",
        ["Y"] = "△（Triangle）",
        ["LeftShoulder"] = "L1（左肩键）",
        ["RightShoulder"] = "R1（右肩键）",
        ["LeftTrigger"] = "L2（左扳机）",
        ["RightTrigger"] = "R2（右扳机）",
        ["LeftThumb"] = "L3（按下左摇杆）",
        ["RightThumb"] = "R3（按下右摇杆）",
        ["Back"] = "Create 键",
        ["Start"] = "Options (≡)",
        ["DPadUp"] = "十字键 上",
        ["DPadDown"] = "十字键 下",
        ["DPadLeft"] = "十字键 左",
        ["DPadRight"] = "十字键 右",
        ["Touchpad"] = "触摸板按压",
        ["Mute"] = "静音键",
    };

    private enum ControllerMode
    {
        Both,
        Xbox,
        PlayStation,
    }

    private sealed class RecorderBox : TextBox
    {
        public string Combo = "";
        private bool _recording;
        private string _backup = "";

        public RecorderBox(int width = 150)
        {
            Width = width;
            ReadOnly = true;
            Cursor = Cursors.Hand;
            TextAlign = HorizontalAlignment.Center;
            BackColor = SystemColors.Window;
            SetCombo("");
        }

        public void SetCombo(string combo)
        {
            Combo = combo ?? "";
            Text = Combo.Length == 0 ? "（无）" : Combo;
        }

        protected override bool IsInputKey(Keys keyData) => true;

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            if (!_recording)
            {
                _recording = true;
                _backup = Combo;
                BackColor = Color.FromArgb(255, 250, 200);
                Text = "请按键盘…";
            }
        }

        protected override void OnLeave(EventArgs e)
        {
            base.OnLeave(e);
            // Only revert if the user left while still waiting for a key press;
            // a captured value must be kept.
            if (_recording)
            {
                EndRecord(false);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;

            if (!_recording)
            {
                // Already has a value: Delete/Backspace clears, any other key re-records.
                if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
                {
                    SetCombo("");
                    return;
                }
                if (!KeyCombo.TryFormat(e.KeyData, out string c0))
                {
                    return; // modifier-only key, wait for the main key
                }
                SetCombo(c0);
                return;
            }

            if (KeyCombo.TryFormat(e.KeyData, out string combo))
            {
                _recording = false;
                BackColor = SystemColors.Window;
                SetCombo(combo);
            }
        }

        private void EndRecord(bool keep)
        {
            _recording = false;
            BackColor = SystemColors.Window;
            if (!keep)
            {
                SetCombo(_backup);
            }
        }
    }

    private sealed class ActionEditor
    {
        public ComboBox Type = null!;
        public RecorderBox KeyBox = null!;
        public FlowLayoutPanel Panel = null!;

        public string GetAction()
        {
            var t = (UiAction)Type.SelectedIndex;
            return t switch
            {
                UiAction.None => Actions.None,
                UiAction.MouseLeft => Actions.MouseLeft,
                UiAction.MouseRight => Actions.MouseRight,
                UiAction.MouseMiddle => Actions.MouseMiddle,
                UiAction.MouseBack => Actions.MouseBack,
                UiAction.MouseForward => Actions.MouseForward,
                UiAction.WheelUp => Actions.WheelUp,
                UiAction.WheelDown => Actions.WheelDown,
                UiAction.Key => KeyBox.Combo.Length == 0 ? Actions.None : "Key:" + KeyBox.Combo,
                UiAction.Voice => Actions.Voice,
                UiAction.TaskSwitcher => Actions.TaskSwitcher,
                UiAction.Modifier => Actions.Modifier,
                UiAction.WindowMaxToggle => Actions.WindowMaximizeToggle,
                UiAction.WindowMin => Actions.WindowMinimize,
                UiAction.WinKey => "Key:Win",
                _ => Actions.None,
            };
        }

        public void SetAction(string action)
        {
            UiAction t = UiAction.None;
            string combo = "";
            if (action.StartsWith("Key:", StringComparison.Ordinal))
            {
                string keyPart = action.Substring(4);
                if (keyPart.Equals("Win", StringComparison.OrdinalIgnoreCase))
                {
                    t = UiAction.WinKey;
                }
                else
                {
                    t = UiAction.Key;
                    combo = keyPart;
                }
            }
            else
            {
                t = action switch
                {
                    Actions.MouseLeft => UiAction.MouseLeft,
                    Actions.MouseRight => UiAction.MouseRight,
                    Actions.MouseMiddle => UiAction.MouseMiddle,
                    Actions.MouseBack => UiAction.MouseBack,
                    Actions.MouseForward => UiAction.MouseForward,
                    Actions.WheelUp => UiAction.WheelUp,
                    Actions.WheelDown => UiAction.WheelDown,
                    Actions.Voice => UiAction.Voice,
                    Actions.TaskSwitcher => UiAction.TaskSwitcher,
                    Actions.Modifier => UiAction.Modifier,
                    Actions.WindowMaximizeToggle => UiAction.WindowMaxToggle,
                    Actions.WindowMinimize => UiAction.WindowMin,
                    "Key:Win" => UiAction.WinKey,
                    _ => UiAction.None,
                };
            }
            Type.SelectedIndex = (int)t;
            KeyBox.SetCombo(combo);
            KeyBox.Visible = t == UiAction.Key;
        }
    }

    private sealed class BindingRow
    {
        public string Name = "";
        public Label Label = null!;
        public ActionEditor Action = null!;
        public ActionEditor Hold = null!;
        public NumericUpDown HoldMs = null!;
        public CheckBox Repeat = null!;
    }

    private readonly Settings _settings;
    private readonly string _path;
    private readonly Action<Settings> _onApplied;
    private readonly Action<bool> _setPaused;
    private readonly Func<bool> _isPaused;
    private readonly Action _exit;
    private readonly Func<(bool Xbox, bool PlayStation)> _connectionProvider;
    private ControllerMode _mode = ControllerMode.Both;
    private System.Windows.Forms.Timer? _modeTimer;

    private readonly List<BindingRow> _rows = new();
    private readonly Dictionary<string, RecorderBox> _comboBoxes = new();
    private readonly List<(string Key, ActionEditor Editor)> _swipeEditors = new();
    private readonly Dictionary<string, Func<Settings, double>> _getters = new();
    private readonly Dictionary<string, Action<Settings, double>> _setters = new();
    private readonly List<(string Key, NumericUpDown Box, string Label)> _numericFields = new();
    private readonly Dictionary<string, ComboBox> _stickCombos = new();
    private CheckBox _enableDualSense = null!;
    private CheckBox _debugLog = null!;
    private Button _pauseButton = null!;

    public SettingsForm(
        Settings settings,
        string path,
        Action<Settings> onApplied,
        Func<bool> isPaused,
        Action<bool> setPaused,
        Action exit,
        Func<(bool Xbox, bool PlayStation)> connectionProvider)
    {
        _settings = settings;
        _path = path;
        _onApplied = onApplied;
        _isPaused = isPaused;
        _setPaused = setPaused;
        _exit = exit;
        _connectionProvider = connectionProvider;

        Text = "ControllerMouse 设置";
        Icon = TrayApp.LoadAppIcon(new Size(32, 32));
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        Font = new Font("Microsoft YaHei UI", 9f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1240, 860);

        BuildUi();
        PopulateFromSettings(_settings);
        RefreshControllerMode();

        _modeTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _modeTimer.Tick += (_, _) => RefreshControllerMode();
        _modeTimer.Start();

        FormClosed += (_, _) =>
        {
            _modeTimer?.Stop();
            _modeTimer?.Dispose();
            _modeTimer = null;
        };
    }

    /// <summary>Shows only the button names of the connected controller type (both when ambiguous).</summary>
    private void RefreshControllerMode()
    {
        var (xbox, ps) = _connectionProvider();
        ControllerMode mode = xbox && !ps ? ControllerMode.Xbox
            : ps && !xbox ? ControllerMode.PlayStation
            : ControllerMode.Both;
        if (mode == _mode && _rows.Count > 0 && _rows[0].Label.Text == LabelFor("A"))
        {
            return;
        }
        _mode = mode;
        ApplyControllerLabels();
    }

    private string LabelFor(string name)
    {
        var dict = _mode switch
        {
            ControllerMode.Xbox => XboxLabels,
            ControllerMode.PlayStation => PsLabels,
            _ => ButtonLabels,
        };
        return dict.TryGetValue(name, out var text) ? text : name;
    }

    private void ApplyControllerLabels()
    {
        bool showDualSenseOnlyRows = _mode != ControllerMode.Xbox;
        foreach (var row in _rows)
        {
            row.Label.Text = LabelFor(row.Name);
            bool visible = showDualSenseOnlyRows || (row.Name != "Touchpad" && row.Name != "Mute");
            row.Label.Visible = visible;
            row.Action.Panel.Visible = visible;
            row.Hold.Panel.Visible = visible;
            row.HoldMs.Visible = visible;
            row.Repeat.Visible = visible;
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            _setPaused?.Invoke(_isPaused?.Invoke() ?? false);
        }
        base.OnFormClosing(e);
    }

    private void BuildUi()
    {
        var tabs = new TabControl { Dock = DockStyle.Fill };

        // ---------- Tab 1: bindings ----------
        var bindingsPage = new TabPage("按键映射");
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var table = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 6,
            Padding = new Padding(8),
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 185)); // button
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 385)); // action editor
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 385)); // hold action editor
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));  // hold ms
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));  // repeat
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        string[] headers = { "手柄按键", "动作（按下 / 单击）", "长按动作（可选）", "长按时长 ms", "按住连发" };
        for (int i = 0; i < headers.Length; i++)
        {
            table.Controls.Add(new Label { Text = headers[i], AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 6, 3, 6) }, i, 0);
        }

        int rowIndex = 1;
        foreach (var name in Settings.ButtonNames)
        {
            var row = new BindingRow { Name = name };
            row.Label = new Label { Text = ButtonLabels.TryGetValue(name, out var label) ? label : name, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) };
            table.Controls.Add(row.Label, 0, rowIndex);

            row.Action = CreateActionEditor();
            table.Controls.Add(row.Action.Panel, 1, rowIndex);

            row.Hold = CreateActionEditor();
            table.Controls.Add(row.Hold.Panel, 2, rowIndex);

            row.HoldMs = new NumericUpDown { Minimum = 50, Maximum = 5000, Increment = 50, Width = 88 };
            table.Controls.Add(row.HoldMs, 3, rowIndex);

            row.Repeat = new CheckBox { AutoSize = true, Margin = new Padding(12, 6, 3, 3) };
            table.Controls.Add(row.Repeat, 4, rowIndex);

            _rows.Add(row);
            rowIndex++;
        }

        // Modifier combos
        var combosHeader = new Label { Text = "L2 修饰组合（按住修饰键时）", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 16, 3, 6) };
        table.Controls.Add(combosHeader, 0, rowIndex);
        table.SetColumnSpan(combosHeader, 2);
        rowIndex++;

        var comboNames = new (string Face, string Label)[]
        {
            ("A", "L2 + ✕ (A/Cross)"),
            ("B", "L2 + ○ (B/Circle)"),
            ("X", "L2 + □ (X/Square)"),
            ("Y", "L2 + △ (Y/Triangle)"),
        };
        foreach (var (face, lab) in comboNames)
        {
            table.Controls.Add(new Label { Text = lab, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, rowIndex);
            var box = new RecorderBox { Width = 190 };
            var clearBtn = new Button { Text = "清除", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(50, 26), Margin = new Padding(4, 2, 0, 0) };
            clearBtn.Click += (_, _) => box.SetCombo("");
            var winBtn = new Button { Text = "Win", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(46, 26), Margin = new Padding(4, 2, 0, 0) };
            winBtn.Click += (_, _) => box.SetCombo("Win");
            var flow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0), WrapContents = false };
            flow.Controls.Add(box);
            flow.Controls.Add(clearBtn);
            flow.Controls.Add(winBtn);
            table.Controls.Add(flow, 1, rowIndex);
            _comboBoxes[face] = box;
            rowIndex++;
        }

        // Touchpad swipe gestures (DualSense only, fired while the modifier is held)
        var swipeHeader = new Label { Text = "L2 手势（DualSense 触摸板滑动，需按住 L2 修饰键）", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 16, 3, 6) };
        table.Controls.Add(swipeHeader, 0, rowIndex);
        table.SetColumnSpan(swipeHeader, 2);
        rowIndex++;

        var swipeNames = new (string Key, string Label)[]
        {
            ("SwipeUp", "L2 + 触摸板上滑"),
            ("SwipeDown", "L2 + 触摸板下滑"),
            ("SwipeLeft", "L2 + 触摸板左滑"),
            ("SwipeRight", "L2 + 触摸板右滑"),
        };
        foreach (var (key, lab) in swipeNames)
        {
            table.Controls.Add(new Label { Text = lab, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, rowIndex);
            var editor = CreateActionEditor();
            table.Controls.Add(editor.Panel, 1, rowIndex);
            _swipeEditors.Add((key, editor));
            rowIndex++;
        }

        scroll.Controls.Add(table);
        bindingsPage.Controls.Add(scroll);
        tabs.TabPages.Add(bindingsPage);

        // ---------- Tab 2: tuning ----------
        var tunePage = new TabPage("手感与其他");
        var tuneScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var tune = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(12) };
        tune.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        tune.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));

        int tr = 0;
        AddComboRow(tune, ref tr, "光标摇杆 (CursorStick)", "CursorStick", "Left", "Right",
            s => s.Mapping.CursorStick.ToString(), (s, v) => s.Mapping.CursorStick = v == "Left" ? StickMapping.Left : StickMapping.Right);
        AddComboRow(tune, ref tr, "滚轮摇杆 (ScrollStick)", "ScrollStick", "Left", "Right",
            s => s.Mapping.ScrollStick.ToString(), (s, v) => s.Mapping.ScrollStick = v == "Left" ? StickMapping.Left : StickMapping.Right);

        AddNumericRow(tune, ref tr, "摇杆死区 Deadzone (0–0.9)", 0m, 0.9m, 2, 0.05m, s => s.Deadzone, (s, v) => s.Deadzone = v);
        AddNumericRow(tune, ref tr, "响应曲线指数 CurveExponent (1–4)", 1m, 4m, 2, 0.1m, s => s.CurveExponent, (s, v) => s.CurveExponent = v);
        AddNumericRow(tune, ref tr, "基准光标速度 px/s", 50m, 20000m, 0, 100m, s => s.MaxCursorSpeedPxPerSec, (s, v) => s.MaxCursorSpeedPxPerSec = v);
        AddNumericRow(tune, ref tr, "左摇杆灵敏度", 0.1m, 10m, 2, 0.1m, s => s.LeftStickSensitivity, (s, v) => s.LeftStickSensitivity = v);
        AddNumericRow(tune, ref tr, "右摇杆灵敏度", 0.1m, 10m, 2, 0.1m, s => s.RightStickSensitivity, (s, v) => s.RightStickSensitivity = v);
        AddNumericRow(tune, ref tr, "扳机按下阈值 (1–255)", 1m, 255m, 0, 5m, s => s.TriggerPressThreshold, (s, v) => s.TriggerPressThreshold = (int)v);
        AddNumericRow(tune, ref tr, "扳机松开阈值 (0–255)", 0m, 255m, 0, 5m, s => s.TriggerReleaseThreshold, (s, v) => s.TriggerReleaseThreshold = (int)v);
        AddNumericRow(tune, ref tr, "基准滚轮速度（格/秒）", 0.5m, 100m, 1, 1m, s => s.MaxScrollNotchesPerSec, (s, v) => s.MaxScrollNotchesPerSec = v);
        AddNumericRow(tune, ref tr, "任务切换摇杆阈值 (0.2–0.95)", 0.2m, 0.95m, 2, 0.05m, s => s.TaskSwitcherStickThreshold, (s, v) => s.TaskSwitcherStickThreshold = v);
        AddNumericRow(tune, ref tr, "连发开始延迟 ms", 100m, 3000m, 0, 50m, s => s.BackspaceRepeatDelayMs, (s, v) => s.BackspaceRepeatDelayMs = (int)v);
        AddNumericRow(tune, ref tr, "连发间隔 ms", 20m, 500m, 0, 5m, s => s.BackspaceRepeatMs, (s, v) => s.BackspaceRepeatMs = (int)v);
        AddNumericRow(tune, ref tr, "DualSense 摇杆增益 (0.5–3.0)", 0.5m, 3m, 2, 0.1m, s => s.DualSenseStickBoost, (s, v) => s.DualSenseStickBoost = v);
        AddNumericRow(tune, ref tr, "轮询间隔 ms (1–50)", 1m, 50m, 0, 1m, s => s.PollIntervalMs, (s, v) => s.PollIntervalMs = (int)v);
        AddNumericRow(tune, ref tr, "XInput 槽位 (0–3)", 0m, 3m, 0, 1m, s => s.ControllerSlot, (s, v) => s.ControllerSlot = (uint)v);

        _enableDualSense = new CheckBox { Text = "启用 DualSense (PS5, USB) 读取", AutoSize = true };
        tune.Controls.Add(_enableDualSense, 1, tr++);
        _debugLog = new CheckBox { Text = "写诊断日志 debug.log", AutoSize = true };
        tune.Controls.Add(_debugLog, 1, tr++);

        tuneScroll.Controls.Add(tune);
        tunePage.Controls.Add(tuneScroll);
        tabs.TabPages.Add(tunePage);

        // ---------- bottom bar ----------
        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(10, 8, 10, 8),
        };
        Button MakeButton(string text) => new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(72, 30),
            Padding = new Padding(6, 2, 6, 2),
            Margin = new Padding(4, 3, 4, 3),
        };

        _pauseButton = MakeButton("暂停映射");
        _pauseButton.Click += (_, _) =>
        {
            bool paused = !(_isPaused?.Invoke() ?? false);
            _setPaused?.Invoke(paused);
            UpdatePauseButton();
        };
        var exitBtn = MakeButton("退出程序");
        exitBtn.Click += (_, _) =>
        {
            Close();
            _exit?.Invoke();
        };
        var saveBtn = MakeButton("保存并应用");
        saveBtn.Click += (_, _) => SaveAndClose();
        var defaultBtn = MakeButton("恢复默认");
        defaultBtn.Click += (_, _) =>
        {
            var def = new Settings();
            def.Sanitize();
            PopulateFromSettings(def);
        };
        var cancelBtn = MakeButton("取消");
        cancelBtn.Click += (_, _) => Close();
        var pathLabel = new Label
        {
            Text = "保存后即时生效（写入 settings.json）",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Margin = new Padding(12, 10, 3, 3),
        };

        bottom.Controls.Add(_pauseButton);
        bottom.Controls.Add(exitBtn);
        bottom.Controls.Add(saveBtn);
        bottom.Controls.Add(defaultBtn);
        bottom.Controls.Add(cancelBtn);
        bottom.Controls.Add(pathLabel);

        Controls.Add(tabs);
        Controls.Add(bottom);
        UpdatePauseButton();
    }

    private ActionEditor CreateActionEditor()
    {
        var editor = new ActionEditor();
        var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 0, 3) };
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        combo.Items.AddRange(UiActionNames);
        var keyBox = new RecorderBox { Width = 150, Margin = new Padding(4, 0, 0, 0), Visible = false };
        combo.SelectedIndexChanged += (_, _) =>
        {
            keyBox.Visible = combo.SelectedIndex == (int)UiAction.Key;
        };
        panel.Controls.Add(combo);
        panel.Controls.Add(keyBox);
        editor.Panel = panel;
        editor.Type = combo;
        editor.KeyBox = keyBox;
        return editor;
    }

    private void AddNumericRow(TableLayoutPanel table, ref int row, string label, decimal min, decimal max, int decimals, decimal increment,
        Func<Settings, double> getter, Action<Settings, double> setter)
    {
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, row);
        var box = new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = decimals, Increment = increment, Width = 120 };
        table.Controls.Add(box, 1, row);
        _numericFields.Add((label, box, label));
        _getters[label] = getter;
        _setters[label] = setter;
        row++;
    }

    private void AddComboRow(TableLayoutPanel table, ref int row, string label, string key, string opt1, string opt2,
        Func<Settings, string> getter, Action<Settings, string> setter)
    {
        table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, row);
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
        combo.Items.AddRange(new object[] { opt1, opt2 });
        table.Controls.Add(combo, 1, row);
        _stickCombos[key] = combo;
        _numericFields.Add((key, new NumericUpDown(), label));
        row++;
    }

    private void PopulateFromSettings(Settings s)
    {
        foreach (var row in _rows)
        {
            if (s.Bindings.TryGetValue(row.Name, out var b) && b != null)
            {
                row.Action.SetAction(b.Action);
                row.Hold.SetAction(b.HoldAction);
                row.HoldMs.Value = Math.Clamp(b.HoldMs, 50, 5000);
                row.Repeat.Checked = b.Repeat;
            }
            else
            {
                row.Action.SetAction(Actions.None);
                row.Hold.SetAction(Actions.None);
                row.HoldMs.Value = 500;
                row.Repeat.Checked = false;
            }
        }

        foreach (var (face, box) in _comboBoxes)
        {
            string v = s.ModifierCombos.TryGetValue(face, out var c) ? c : Actions.None;
            box.SetCombo(v.StartsWith("Key:", StringComparison.Ordinal) ? v.Substring(4) : "");
        }

        foreach (var (key, editor) in _swipeEditors)
        {
            editor.SetAction(s.TouchSwipes.TryGetValue(key, out var act) ? act : Actions.None);
        }

        foreach (var (key, box, label) in _numericFields)
        {
            if (_getters.TryGetValue(label, out var g))
            {
                try
                {
                    decimal val = (decimal)g(s);
                    box.Value = Math.Clamp(val, box.Minimum, box.Maximum);
                }
                catch
                {
                    // ignore out-of-range
                }
            }
        }

        if (_stickCombos.TryGetValue("CursorStick", out var c1)) c1.SelectedItem = s.Mapping.CursorStick == StickMapping.Left ? "Left" : "Right";
        if (_stickCombos.TryGetValue("ScrollStick", out var c2)) c2.SelectedItem = s.Mapping.ScrollStick == StickMapping.Left ? "Left" : "Right";

        _enableDualSense.Checked = s.EnableDualSense;
        _debugLog.Checked = s.DebugLog;
    }

    private void SaveAndClose()
    {
        var s = _settings;
        s.Bindings = new Dictionary<string, ButtonBinding>();
        foreach (var row in _rows)
        {
            s.Bindings[row.Name] = new ButtonBinding
            {
                Action = Actions.Normalize(row.Action.GetAction()),
                HoldAction = Actions.Normalize(row.Hold.GetAction()),
                HoldMs = (int)row.HoldMs.Value,
                Repeat = row.Repeat.Checked,
            };
        }

        s.ModifierCombos = new Dictionary<string, string>();
        foreach (var (face, box) in _comboBoxes)
        {
            s.ModifierCombos[face] = box.Combo.Length == 0 ? Actions.None : "Key:" + box.Combo;
        }

        s.TouchSwipes = new Dictionary<string, string>();
        foreach (var (key, editor) in _swipeEditors)
        {
            s.TouchSwipes[key] = Actions.Normalize(editor.GetAction());
        }

        foreach (var (key, box, label) in _numericFields)
        {
            if (_setters.TryGetValue(label, out var setter))
            {
                setter(s, (double)box.Value);
            }
        }

        if (_stickCombos.TryGetValue("CursorStick", out var c1)) s.Mapping.CursorStick = (string?)c1.SelectedItem == "Right" ? StickMapping.Right : StickMapping.Left;
        if (_stickCombos.TryGetValue("ScrollStick", out var c2)) s.Mapping.ScrollStick = (string?)c2.SelectedItem == "Right" ? StickMapping.Right : StickMapping.Left;

        s.EnableDualSense = _enableDualSense.Checked;
        s.DebugLog = _debugLog.Checked;
        s.Sanitize();

        try
        {
            s.Save(_path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "保存配置失败：" + ex.Message, "ControllerMouse", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _onApplied?.Invoke(s);
        Close();
    }

    private void UpdatePauseButton()
    {
        if (_pauseButton != null)
        {
            _pauseButton.Text = (_isPaused?.Invoke() ?? false) ? "恢复映射" : "暂停映射";
        }
    }
}

using System.Drawing;
using static ControllerMouse.Localization;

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
        Screenshot,
        ScreenshotFull,
        ScreenshotMonitor,
    }

    private static string[] ActionNames() => new[]
    {
        T("不映射", "None"),
        T("鼠标左键", "Mouse left button"),
        T("鼠标右键", "Mouse right button"),
        T("鼠标中键", "Mouse middle button"),
        T("鼠标后退", "Mouse back button"),
        T("鼠标前进", "Mouse forward button"),
        T("滚轮上滚", "Wheel up"),
        T("滚轮下滚", "Wheel down"),
        T("键盘按键/快捷键", "Key / shortcut"),
        T("语音输入", "Voice input"),
        T("任务切换", "Task switcher"),
        T("修饰键", "Modifier key"),
        T("窗口最大化/还原", "Maximize / restore window"),
        T("窗口最小化", "Minimize window"),
        T("Win 键", "Win key"),
        T("截屏（区域, Win+Shift+S）", "Screenshot (region, Win+Shift+S)"),
        T("截屏（所有屏幕, Win+PrtSc）", "Screenshot (all monitors, Win+PrtSc)"),
        T("截屏（单屏·光标所在屏幕 → 剪贴板）", "Screenshot (monitor under cursor → clipboard)"),
    };

    private enum ControllerMode
    {
        Both,
        Xbox,
        PlayStation,
    }

    private static Dictionary<string, string> Labels(ControllerMode mode)
    {
        bool both = mode == ControllerMode.Both;
        bool xbox = mode != ControllerMode.PlayStation;
        bool ps = mode != ControllerMode.Xbox;
        string dpad(string zh, string en) => T(zh, en);

        string Face(string key, string bothTxt, string xboxZh, string xboxEn, string psTxt)
        {
            if (both) return bothTxt;
            if (xbox) return T(xboxZh, xboxEn);
            return psTxt;
        }

        return new Dictionary<string, string>
        {
            ["A"] = Face("A", "A / ✕ (Cross)", "A 键", "A button", "✕（Cross）"),
            ["B"] = Face("B", "B / ○ (Circle)", "B 键", "B button", "○（Circle）"),
            ["X"] = Face("X", "X / □ (Square)", "X 键", "X button", "□（Square）"),
            ["Y"] = Face("Y", "Y / △ (Triangle)", "Y 键", "Y button", "△（Triangle）"),
            ["LeftShoulder"] = both ? "LB / L1" : xbox ? T("LB（左肩键）", "LB (left bumper)") : T("L1（左肩键）", "L1 (left bumper)"),
            ["RightShoulder"] = both ? "RB / R1" : xbox ? T("RB（右肩键）", "RB (right bumper)") : T("R1（右肩键）", "R1 (right bumper)"),
            ["LeftTrigger"] = both ? "LT / L2" : xbox ? T("LT（左扳机）", "LT (left trigger)") : T("L2（左扳机）", "L2 (left trigger)"),
            ["RightTrigger"] = both ? "RT / R2" : xbox ? T("RT（右扳机）", "RT (right trigger)") : T("R2（右扳机）", "R2 (right trigger)"),
            ["LeftThumb"] = T("L3（按下左摇杆）", "L3 (press left stick)"),
            ["RightThumb"] = T("R3（按下右摇杆）", "R3 (press right stick)"),
            ["Back"] = both ? T("视图键 / Create", "View / Create") : xbox ? T("视图键 (View ⧉)", "View (⧉)") : T("Create 键", "Create button"),
            ["Start"] = both ? T("Menu / Options", "Menu / Options") : xbox ? "Menu (☰)" : "Options (≡)",
            ["DPadUp"] = dpad("十字键 上", "D-Pad Up"),
            ["DPadDown"] = dpad("十字键 下", "D-Pad Down"),
            ["DPadLeft"] = dpad("十字键 左", "D-Pad Left"),
            ["DPadRight"] = dpad("十字键 右", "D-Pad Right"),
            ["Touchpad"] = T("触摸板按压", "Touchpad press"),
            ["Mute"] = T("静音键", "Mute button"),
        };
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

            var menu = new ContextMenuStrip();
            var manual = new ToolStripMenuItem(T("手动输入快捷键…", "Enter shortcut manually…"));
            manual.Click += (_, _) => PromptManualInput();
            menu.Items.Add(manual);
            ContextMenuStrip = menu;
        }

        public void SetCombo(string combo)
        {
            Combo = combo ?? "";
            Text = Combo.Length == 0 ? T("（无）", "(none)") : Combo;
        }

        /// <summary>
        /// Lets the user type a shortcut by hand (e.g. Win+Left) for combos the keyboard
        /// recorder cannot capture because Windows intercepts them (Win key, PrintScreen…).
        /// </summary>
        private void PromptManualInput()
        {
            // Leave recording mode so the menu/dialog don't fight the key capture.
            _recording = false;
            BackColor = SystemColors.Window;
            Text = Combo.Length == 0 ? T("（无）", "(none)") : Combo;

            using var dlg = new Form
            {
                Text = T("手动输入快捷键", "Enter shortcut manually"),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                Font = Font,
                AutoScaleMode = AutoScaleMode.Dpi,
                ClientSize = new Size(480, 205),
                MinimumSize = new Size(480, 205),
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(12),
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var hint = new Label
            {
                Text = T("例如：Win+Left、Win+Ctrl+Left、Ctrl+Shift+T、F5", "e.g. Win+Left, Win+Ctrl+Left, Ctrl+Shift+T, F5"),
                AutoSize = true,
                MaximumSize = new Size(456, 0),
                Margin = new Padding(0, 0, 0, 8),
            };
            var box = new TextBox
            {
                Text = Combo,
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 8),
            };
            var btnPanel = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill,
                WrapContents = false,
                Margin = new Padding(0),
            };
            var okBtn = new Button { Text = T("确定", "OK"), DialogResult = DialogResult.OK, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(84, 30), Margin = new Padding(8, 3, 3, 3) };
            var cancelBtn = new Button { Text = T("取消", "Cancel"), DialogResult = DialogResult.Cancel, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(84, 30), Margin = new Padding(3, 3, 3, 3) };
            btnPanel.Controls.Add(cancelBtn);
            btnPanel.Controls.Add(okBtn);
            btnPanel.Margin = new Padding(0, 8, 0, 0);

            layout.Controls.Add(hint, 0, 0);
            layout.Controls.Add(box, 0, 1);
            layout.Controls.Add(btnPanel, 0, 2);
            dlg.Controls.Add(layout);
            dlg.AcceptButton = okBtn;
            dlg.CancelButton = cancelBtn;

            if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return;
            }

            string input = box.Text.Trim();
            if (input.Length == 0)
            {
                SetCombo("");
                return;
            }
            if (KeyCombo.TryParse(input, out _, out string canonical))
            {
                SetCombo(canonical);
            }
            else
            {
                MessageBox.Show(FindForm(), T("无法识别的快捷键：", "Unrecognized shortcut: ") + input, "ControllerMouse", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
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
                Text = T("请按键盘…", "Press keys…");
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
                UiAction.Screenshot => Actions.Screenshot,
                UiAction.ScreenshotFull => Actions.ScreenshotFull,
                UiAction.ScreenshotMonitor => Actions.ScreenshotMonitor,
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
                    Actions.Screenshot => UiAction.Screenshot,
                    Actions.ScreenshotFull => UiAction.ScreenshotFull,
                    Actions.ScreenshotMonitor => UiAction.ScreenshotMonitor,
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
    private readonly List<(string Face, ActionEditor Editor)> _comboEditors = new();
    private readonly List<(string Key, ActionEditor Editor)> _swipeEditors = new();
    private readonly List<(string Key, ActionEditor Editor)> _modSwipeEditors = new();
    private readonly Dictionary<string, Func<Settings, double>> _getters = new();
    private readonly Dictionary<string, Action<Settings, double>> _setters = new();
    private readonly List<(string Key, NumericUpDown Box, string Label)> _numericFields = new();
    private readonly Dictionary<string, ComboBox> _stickCombos = new();
    private ComboBox _langCombo = null!;
    private CheckBox _enableDualSense = null!;
    private CheckBox _debugLog = null!;
    private ActionEditor _chordEditor = null!;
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

        Text = T("ControllerMouse 设置", "ControllerMouse Settings");
        Icon = TrayApp.LoadAppIcon(new Size(32, 32));
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        Font = new Font(English ? "Segoe UI" : "Microsoft YaHei UI", 9f);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(English ? 1450 : 1240, 860);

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
        var dict = Labels(_mode);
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
        _rows.Clear();
        _comboEditors.Clear();
        _swipeEditors.Clear();
        _modSwipeEditors.Clear();
        _getters.Clear();
        _setters.Clear();
        _numericFields.Clear();
        _stickCombos.Clear();

        var tabs = new TabControl { Dock = DockStyle.Fill };

        // ---------- Tab 1: bindings ----------
        var bindingsPage = new TabPage(T("按键映射", "Key bindings"));
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var table = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 6,
            Padding = new Padding(8),
        };
        int colButton = English ? 200 : 185;
        int colAction = English ? 420 : 395;
        int colHold = English ? 410 : 395;
        int colHoldMs = English ? 130 : 95;
        int colRepeat = English ? 110 : 90;
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, colButton)); // button
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, colAction)); // action editor
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, colHold)); // hold action editor
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, colHoldMs));  // hold ms
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, colRepeat));  // repeat
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        string[] headers =
        {
            T("手柄按键", "Button"),
            T("动作（按下 / 单击）", "Action (press / tap)"),
            T("长按动作（可选）", "Hold action (optional)"),
            T("长按时长 ms", "Hold ms"),
            T("按住连发", "Repeat"),
        };
        for (int i = 0; i < headers.Length; i++)
        {
            var hdr = new Label { Text = headers[i], AutoSize = false, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 6, 3, 6) };
            hdr.Width = i switch { 0 => colButton - 8, 1 => colAction - 8, 2 => colHold - 8, 3 => colHoldMs - 8, 4 => colRepeat - 8, _ => 200 };
            hdr.Height = 36;
            table.Controls.Add(hdr, i, 0);
        }

        int rowIndex = 1;
        foreach (var name in Settings.ButtonNames)
        {
            var row = new BindingRow { Name = name };
            row.Label = new Label { Text = LabelFor(name), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) };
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
        var combosHeader = new Label { Text = T("L2 修饰组合（按住修饰键时）", "L2 modifier combos (while modifier is held)"), AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 16, 3, 6) };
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
        foreach (var (face, label2) in comboNames)
        {
            table.Controls.Add(new Label { Text = label2, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, rowIndex);
            var editor = CreateActionEditor();
            table.Controls.Add(editor.Panel, 1, rowIndex);
            _comboEditors.Add((face, editor));
            rowIndex++;
        }

        // Touchpad swipe gestures without modifier (DualSense only)
        var swipeHeader = new Label { Text = T("触摸板手势（DualSense 滑动，不需按修饰键）", "Touchpad gestures (DualSense swipe, no modifier)"), AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 16, 3, 6) };
        table.Controls.Add(swipeHeader, 0, rowIndex);
        table.SetColumnSpan(swipeHeader, 2);
        rowIndex++;

        var swipeNames = new (string Key, string Label)[]
        {
            ("SwipeUp", T("触摸板上滑", "Touchpad swipe up")),
            ("SwipeDown", T("触摸板下滑", "Touchpad swipe down")),
            ("SwipeLeft", T("触摸板左滑", "Touchpad swipe left")),
            ("SwipeRight", T("触摸板右滑", "Touchpad swipe right")),
        };
        foreach (var (key, lab) in swipeNames)
        {
            table.Controls.Add(new Label { Text = lab, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, rowIndex);
            var editor = CreateActionEditor();
            table.Controls.Add(editor.Panel, 1, rowIndex);
            _swipeEditors.Add((key, editor));
            rowIndex++;
        }

        // Touchpad swipe gestures while L2 (modifier) is held (DualSense only)
        var modSwipeHeader = new Label { Text = T("L2 手势（按住 L2 + 触摸板滑动）", "L2 gestures (hold L2 + touchpad swipe)"), AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 16, 3, 6) };
        table.Controls.Add(modSwipeHeader, 0, rowIndex);
        table.SetColumnSpan(modSwipeHeader, 2);
        rowIndex++;

        var modSwipeNames = new (string Key, string Label)[]
        {
            ("SwipeUp", T("L2 + 触摸板上滑", "L2 + touchpad swipe up")),
            ("SwipeDown", T("L2 + 触摸板下滑", "L2 + touchpad swipe down")),
            ("SwipeLeft", T("L2 + 触摸板左滑", "L2 + touchpad swipe left")),
            ("SwipeRight", T("L2 + 触摸板右滑", "L2 + touchpad swipe right")),
        };
        foreach (var (key, lab) in modSwipeNames)
        {
            table.Controls.Add(new Label { Text = lab, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, rowIndex);
            var editor = CreateActionEditor();
            table.Controls.Add(editor.Panel, 1, rowIndex);
            _modSwipeEditors.Add((key, editor));
            rowIndex++;
        }

        // Simultaneous chord: L3 + R3 pressed together
        var chordHeader = new Label { Text = T("组合键（同时按下）", "Chord (pressed together)"), AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(3, 16, 3, 6) };
        table.Controls.Add(chordHeader, 0, rowIndex);
        table.SetColumnSpan(chordHeader, 2);
        rowIndex++;

        table.Controls.Add(new Label { Text = T("L3 + R3 同时按下", "L3 + R3 pressed together"), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, rowIndex);
        _chordEditor = CreateActionEditor();
        table.Controls.Add(_chordEditor.Panel, 1, rowIndex);
        rowIndex++;

        scroll.Controls.Add(table);
        bindingsPage.Controls.Add(scroll);
        tabs.TabPages.Add(bindingsPage);

        // ---------- Tab 2: tuning ----------
        var tunePage = new TabPage(T("手感与其他", "Tuning & misc"));
        var tuneScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var tune = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Padding = new Padding(12) };
        tune.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, English ? 330 : 280));
        tune.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));

        int tr = 0;

        // Language row
        tune.Controls.Add(new Label { Text = T("界面语言（保存后重新打开生效）", "Interface language (applies after reopening)"), AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 8, 3, 3) }, 0, tr);
        _langCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        _langCombo.Items.AddRange(new object[]
        {
            "English",
            "简体中文",
            T("跟随系统 (auto)", "Follow system (auto)"),
        });
        tune.Controls.Add(_langCombo, 1, tr);
        tr++;

        AddComboRow(tune, ref tr, T("光标摇杆 (CursorStick)", "Cursor stick (CursorStick)"), "CursorStick", "Left", "Right",
            s => s.Mapping.CursorStick.ToString(), (s, v) => s.Mapping.CursorStick = v == "Left" ? StickMapping.Left : StickMapping.Right);
        AddComboRow(tune, ref tr, T("滚轮摇杆 (ScrollStick)", "Scroll stick (ScrollStick)"), "ScrollStick", "Left", "Right",
            s => s.Mapping.ScrollStick.ToString(), (s, v) => s.Mapping.ScrollStick = v == "Left" ? StickMapping.Left : StickMapping.Right);

        AddNumericRow(tune, ref tr, T("摇杆死区 Deadzone (0–0.9)", "Stick deadzone (0–0.9)"), 0m, 0.9m, 2, 0.05m, s => s.Deadzone, (s, v) => s.Deadzone = v);
        AddNumericRow(tune, ref tr, T("响应曲线指数 CurveExponent (1–4)", "Response curve exponent (1–4)"), 1m, 4m, 2, 0.1m, s => s.CurveExponent, (s, v) => s.CurveExponent = v);
        AddNumericRow(tune, ref tr, T("基准光标速度 px/s", "Base cursor speed (px/s)"), 50m, 20000m, 0, 100m, s => s.MaxCursorSpeedPxPerSec, (s, v) => s.MaxCursorSpeedPxPerSec = v);
        AddNumericRow(tune, ref tr, T("左摇杆灵敏度", "Left stick sensitivity"), 0.1m, 10m, 2, 0.1m, s => s.LeftStickSensitivity, (s, v) => s.LeftStickSensitivity = v);
        AddNumericRow(tune, ref tr, T("右摇杆灵敏度", "Right stick sensitivity"), 0.1m, 10m, 2, 0.1m, s => s.RightStickSensitivity, (s, v) => s.RightStickSensitivity = v);
        AddNumericRow(tune, ref tr, T("扳机按下阈值 (1–255)", "Trigger press threshold (1–255)"), 1m, 255m, 0, 5m, s => s.TriggerPressThreshold, (s, v) => s.TriggerPressThreshold = (int)v);
        AddNumericRow(tune, ref tr, T("扳机松开阈值 (0–255)", "Trigger release threshold (0–255)"), 0m, 255m, 0, 5m, s => s.TriggerReleaseThreshold, (s, v) => s.TriggerReleaseThreshold = (int)v);
        AddNumericRow(tune, ref tr, T("基准滚轮速度（格/秒）", "Base scroll speed (notches/s)"), 0.5m, 100m, 1, 1m, s => s.MaxScrollNotchesPerSec, (s, v) => s.MaxScrollNotchesPerSec = v);
        AddNumericRow(tune, ref tr, T("任务切换摇杆阈值 (0.2–0.95)", "Task switcher stick threshold (0.2–0.95)"), 0.2m, 0.95m, 2, 0.05m, s => s.TaskSwitcherStickThreshold, (s, v) => s.TaskSwitcherStickThreshold = v);
        AddNumericRow(tune, ref tr, T("连发开始延迟 ms", "Repeat start delay (ms)"), 100m, 3000m, 0, 50m, s => s.BackspaceRepeatDelayMs, (s, v) => s.BackspaceRepeatDelayMs = (int)v);
        AddNumericRow(tune, ref tr, T("连发间隔 ms", "Repeat interval (ms)"), 20m, 500m, 0, 5m, s => s.BackspaceRepeatMs, (s, v) => s.BackspaceRepeatMs = (int)v);
        AddNumericRow(tune, ref tr, T("DualSense 摇杆增益 (0.5–3.0)", "DualSense stick boost (0.5–3.0)"), 0.5m, 3m, 2, 0.1m, s => s.DualSenseStickBoost, (s, v) => s.DualSenseStickBoost = v);
        AddNumericRow(tune, ref tr, T("轮询间隔 ms (1–50)", "Poll interval (ms, 1–50)"), 1m, 50m, 0, 1m, s => s.PollIntervalMs, (s, v) => s.PollIntervalMs = (int)v);
        AddNumericRow(tune, ref tr, T("XInput 槽位 (0–3)", "XInput slot (0–3)"), 0m, 3m, 0, 1m, s => s.ControllerSlot, (s, v) => s.ControllerSlot = (uint)v);

        _enableDualSense = new CheckBox { Text = T("启用 DualSense (PS5, USB) 读取", "Enable DualSense (PS5, USB) input"), AutoSize = true };
        tune.Controls.Add(_enableDualSense, 1, tr++);
        _debugLog = new CheckBox { Text = T("写诊断日志 debug.log", "Write diagnostic log (debug.log)"), AutoSize = true };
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

        _pauseButton = MakeButton(T("暂停映射", "Pause mapping"));
        _pauseButton.Click += (_, _) =>
        {
            bool paused = !(_isPaused?.Invoke() ?? false);
            _setPaused?.Invoke(paused);
            UpdatePauseButton();
        };
        var exitBtn = MakeButton(T("退出程序", "Exit app"));
        exitBtn.Click += (_, _) =>
        {
            Close();
            _exit?.Invoke();
        };
        var saveBtn = MakeButton(T("保存并应用", "Save & apply"));
        saveBtn.Click += (_, _) => SaveAndClose();
        var defaultBtn = MakeButton(T("恢复默认", "Restore defaults"));
        defaultBtn.Click += (_, _) =>
        {
            var def = new Settings();
            def.Sanitize();
            PopulateFromSettings(def);
        };
        var cancelBtn = MakeButton(T("取消", "Cancel"));
        cancelBtn.Click += (_, _) => Close();
        var pathLabel = new Label
        {
            Text = T("保存后即时生效（写入 settings.json）", "Applied immediately (written to settings.json)"),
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

        // Top bar: quick language switch button (English <-> 简体中文)
        var topBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(6, 4, 8, 2),
        };
        var langBtn = MakeButton(English ? "简体中文" : "English");
        langBtn.Click += (_, _) => SwitchLanguage(English ? "zh" : "en");
        topBar.Controls.Add(langBtn);

        Controls.Add(tabs);
        Controls.Add(bottom);
        Controls.Add(topBar);
        UpdatePauseButton();
    }

    /// <summary>Persists current UI values (with the given language) and rebuilds the window in that language.</summary>
    private void SwitchLanguage(string language)
    {
        if (!CollectIntoSettings(language))
        {
            return;
        }
        _onApplied?.Invoke(_settings);
        RebuildForLanguage();
    }

    private void RebuildForLanguage()
    {
        Localization.Configure(_settings.Language);
        Text = T("ControllerMouse 设置", "ControllerMouse Settings");
        Font = new Font(English ? "Segoe UI" : "Microsoft YaHei UI", 9f);
        ClientSize = new Size(English ? 1450 : 1240, 860);
        SuspendLayout();
        while (Controls.Count > 0)
        {
            Controls[0].Dispose();
        }
        BuildUi();
        PopulateFromSettings(_settings);
        ApplyControllerLabels();
        ResumeLayout(true);
        RefreshControllerMode();
    }

    private ActionEditor CreateActionEditor()
    {
        var editor = new ActionEditor();
        var panel = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 0, 3) };
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = English ? 280 : 220 };
        combo.Items.AddRange(ActionNames());
        var keyBox = new RecorderBox { Width = English ? 130 : 150, Margin = new Padding(4, 0, 0, 0), Visible = false };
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

        foreach (var (face, editor) in _comboEditors)
        {
            editor.SetAction(s.ModifierCombos.TryGetValue(face, out var c) ? c : Actions.None);
        }

        foreach (var (key, editor) in _swipeEditors)
        {
            editor.SetAction(s.TouchSwipes.TryGetValue(key, out var act) ? act : Actions.None);
        }

        foreach (var (key, editor) in _modSwipeEditors)
        {
            editor.SetAction(s.ModifierSwipes.TryGetValue(key, out var act) ? act : Actions.None);
        }

        _chordEditor.SetAction(string.IsNullOrEmpty(s.ChordAction) ? Actions.ScreenshotMonitor : s.ChordAction);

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

        _langCombo.SelectedIndex = (s.Language ?? "en") switch { "zh" => 1, "auto" => 2, _ => 0 };
        _enableDualSense.Checked = s.EnableDualSense;
        _debugLog.Checked = s.DebugLog;
    }

    /// <summary>Reads all editors into the settings object, saves to disk. language overrides the language combo.</summary>
    private bool CollectIntoSettings(string? language)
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
        foreach (var (face, editor) in _comboEditors)
        {
            s.ModifierCombos[face] = Actions.Normalize(editor.GetAction());
        }

        s.TouchSwipes = new Dictionary<string, string>();
        foreach (var (key, editor) in _swipeEditors)
        {
            s.TouchSwipes[key] = Actions.Normalize(editor.GetAction());
        }

        s.ModifierSwipes = new Dictionary<string, string>();
        foreach (var (key, editor) in _modSwipeEditors)
        {
            s.ModifierSwipes[key] = Actions.Normalize(editor.GetAction());
        }

        s.ChordAction = Actions.Normalize(_chordEditor.GetAction());

        foreach (var (key, box, label) in _numericFields)
        {
            if (_setters.TryGetValue(label, out var setter))
            {
                setter(s, (double)box.Value);
            }
        }

        if (_stickCombos.TryGetValue("CursorStick", out var c1)) s.Mapping.CursorStick = (string?)c1.SelectedItem == "Right" ? StickMapping.Right : StickMapping.Left;
        if (_stickCombos.TryGetValue("ScrollStick", out var c2)) s.Mapping.ScrollStick = (string?)c2.SelectedItem == "Right" ? StickMapping.Right : StickMapping.Left;

        s.Language = language ?? (_langCombo.SelectedIndex switch { 1 => "zh", 2 => "auto", _ => "en" });
        s.EnableDualSense = _enableDualSense.Checked;
        s.DebugLog = _debugLog.Checked;
        s.Sanitize();

        try
        {
            s.Save(_path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, T("保存配置失败：", "Failed to save settings: ") + ex.Message, "ControllerMouse", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        return true;
    }

    private void SaveAndClose()
    {
        if (!CollectIntoSettings(null))
        {
            return;
        }
        _onApplied?.Invoke(_settings);
        Close();
    }

    private void UpdatePauseButton()
    {
        if (_pauseButton != null)
        {
            _pauseButton.Text = (_isPaused?.Invoke() ?? false) ? T("恢复映射", "Resume mapping") : T("暂停映射", "Pause mapping");
        }
    }
}

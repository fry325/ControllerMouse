# ControllerMouse——用手柄彻底取代鼠标键盘的小工具，方便你躺在沙发椅都能操作Windows电脑

[English](README.md) | 简体中文

<p align="center">
  <img src="app_256.png" width="110" alt="ControllerMouse 图标" />
</p>

手柄按键可以控制鼠标光标和常用系统动作，手柄麦克风唤起Windows语音识别输入。推荐使用自带麦克风的**PS5 DualSense 手柄（USB）**，同时支持 **Xbox 手柄（XInput）**。带图形设置窗口，每个按键的映射都可以自由修改。

<p align="center">
  <img src="docs/controllermouse_gui.png" width="620" alt="ControllerMouse 设置窗口" />
</p>

## 📥 下载即用（三步）

1. 点这里打开 [Releases 下载页](../../releases/latest)
2. 在页面里找到 **`ControllerMouse.exe`**，点击下载
3. 下载完成后**双击它**就能直接用

不需要安装任何东西，也不用管 .NET 或命令行——这是一个打包好的单文件小程序（约 70MB），支持 Windows 10 / 11（64 位）。

> 第一次打开时，Windows 可能会弹出蓝色的"已保护你的电脑"提示（因为这是个人项目，没有买数字签名）：点蓝字 **「更多信息」**，再点 **「仍要运行」** 就可以了，以后不会再弹。

## 默认映射（Xbox / DualSense）

| 系统动作 | 手柄输入 | 按键 / 组合键 |
| --- | --- | --- |
| 移动鼠标光标 | 左摇杆 | 鼠标移动（轻推慢移、推到底快移，带死区和响应曲线） |
| 鼠标左键 | A / ✕ | 鼠标左键（按住不放 = 按住拖动） |
| 鼠标右键 | Y / △ | 鼠标右键 |
| 上下滚动页面 | 右摇杆上下 | 鼠标滚轮（平滑增量，不是一格一格跳） |
| 后退（浏览器/文件夹） | B / ○ | 鼠标后退键（XButton1） |
| 前进（浏览器/文件夹） | X / □ | 鼠标前进键（XButton2） |
| 发送 / 确认 | 右扳机 RT / R2 | Enter |
| 删除文字（退格） | Menu ☰ / Options ≡ | Backspace（短按删一字，按住连续快速删除） |
| 退出 / 取消 | 视图键 ⧉ / Create | Esc |
| 切换到下一个标签页 | R1 / RB | Ctrl+Tab |
| 复制 | 按下左摇杆 L3 | Ctrl+C |
| 截屏（单屏） | 同时按下 L3 + R3 | 截取**光标所在的那块屏幕**并复制到剪贴板（Ctrl+V 可直接粘贴，不保存文件） |
| 粘贴 | 按下右摇杆 R3 | Ctrl+V |
| 快速切换上一个窗口 | 点按 L1 / LB | Alt+Tab |
| 在多个窗口间选择切换 | 长按 L1 / LB (0.5 秒) | Alt+Tab 面板：按住期间右摇杆上下左右摆动（或 Y/A/X/B = 方向键），每推一次走一格、回中才能再推；松开 L1 = 确认切换。面板打开期间鼠标/滚轮/点击/键盘映射全部暂停 |
| 打开开始菜单 | 按住 L2 / LT（修饰键）+ ✕ / A | Win 键 |
| 输入 `@` | 按住 L2 / LT（修饰键）+ ○ / B | Shift+2 |
| 关闭标签页 | 按住 L2 / LT（修饰键）+ △ / Y | Ctrl+F4 |
| 截屏（区域） | 按住 L2 / LT（修饰键）+ □ / X | Win+Shift+S（区域截图） |
| 窗口最大化 / 还原 | 触摸板上滑（DualSense，不按修饰键） | 当前窗口最大化 / 还原（切换） |
| 窗口最小化 | 触摸板下滑（DualSense，不按修饰键） | 当前窗口最小化 |
| 窗口贴左 / 右半屏 | 触摸板左滑 / 右滑（DualSense，不按修饰键） | Win+← / Win+→ |
| 关闭窗口 | 按住 L2 / LT + 触摸板下滑（DualSense） | Alt+F4 |
| 语音输入（说话转文字） | 触摸板按压（DualSense） | Win+H（开关 Windows 语音键入） |
| 方向键 | 十字键 上 / 下 / 左 / 右 | ↑ / ↓ / ← / →（按住连发，像键盘按住方向键） |

按住 L2 期间，面键 A/B/X/Y 的单键功能（左键/后退/前进/Enter）会被屏蔽，只响应"L2+面键"的组合；L2 单独按没有任何动作。L2 + 触摸板左/右滑为空闲位（L2 + □ = 截屏），可在设置窗口自由配置。

**两只手柄可以同时用**：程序同时读取 XInput（Xbox 手柄）和 USB HID（DualSense），两个都在线时输入会合并（按钮取或、摇杆取偏转大的、扳机取大的），无需切换。

## 特性

- 单文件 exe，自带 .NET 运行时，拷贝即用，无需安装
- 轮询频率约 250Hz（`PollIntervalMs = 4`），延迟低
- 支持 Xbox 手柄（XInput）和 PS5 DualSense（USB 原始 HID），两者可同时使用
- **图形化设置窗口**：18 个手柄按键固定成行，逐行设置动作类型 + 目标（键盘按键/快捷键用"按一下键盘录制"），支持长按动作、长按时长、按住连发
- 通用按键映射：任意手柄按键 → 鼠标键（左/右/中/后退/前进）、滚轮、键盘按键或任意组合快捷键（Ctrl+C、Ctrl+Tab、Alt+F4…）
- L2 修饰层：按住 L2 + 面键 = 4 个组合快捷键位
- 摇杆处理：径向死区 + 可调响应曲线 + 小数位移累加，慢推不会丢像素
- 扳机按键带迟滞（按下/松开阈值分离），不会在临界点抖动连点
- 滚轮按小数增量发送，现代应用（浏览器、资源管理器、VS Code 等）可平滑滚动
- 键盘映射：Enter / Esc / Backspace（长按连发）；Alt+Tab 任务切换面板（长按 + 右摇杆/面键当方向键）
- 语音输入：DualSense 触摸板按压开关 Windows 语音键入（Win+H），用手柄自带麦克风说话代替打字
- 界面默认英文：设置窗口**右上角有一个「简体中文」按钮**，点一下立刻切换成中文并保存，下次打开也保持中文（也可以在「手感与其他 → 界面语言」里切换 English/简体中文/跟随系统）
- 手柄断开或程序暂停时自动松开所有已按下的鼠标键 / Alt 键
- 配置文件为 exe 同目录的 `settings.json`，首次运行自动生成；设置窗口保存后**即时生效**

## 系统要求

- Windows 10 / 11 x64
- Xbox 手柄：支持 XInput 的型号（Xbox 360 / One / Series，有线、无线接收器或蓝牙均可）
- PS5 DualSense：**USB 线连接**（蓝牙下 Windows 不支持它的麦克风音频；鼠标/按键映射同样建议用 USB）
- 语音输入（可选）：Windows 11 的「语音键入」（Win+H），需要联网；中文需要系统已安装对应语言

## 使用

1. 连接手柄并确认系统能识别。
2. 运行 `ControllerMouse.exe`，托盘区会出现一个图标。
3. 操作方式：
   - **双击托盘图标**：打开设置窗口
   - **右键托盘图标**：菜单里有 设置…、暂停/恢复映射、退出
   - 托盘提示文字会显示当前状态：`运行中` / `已暂停` / `未连接手柄`

### 设置窗口

- 托盘双击/菜单打开。顶部两个标签页：**按键映射**、**手感与其他**
- 「按键映射」：每行一个手柄按键（A/B/X/Y、LB/RB、LT/RT、L3/R3、视图键/Menu、十字键四向、触摸板、静音键）
  - **动作（按下/单击）**：下拉选动作类型——不映射 / 鼠标左键 / 右键 / 中键 / 后退 / 前进 / 滚轮上滚 / 滚轮下滚 / 键盘按键或快捷键 / 语音输入 / 任务切换 / 修饰键 / 窗口最大化·还原 / 窗口最小化 / Win 键 / 截屏（区域）/ 截屏（所有屏幕）/ 截屏（单屏·光标所在屏幕→剪贴板）
  - 选了"键盘按键或快捷键"后，旁边的录制框**点一下然后直接按键盘**：按 `F4` 记成 `F4`，按 `Ctrl+Shift+T` 记成 `Ctrl+Shift+T`；再点录制框按新键可改，按 Delete 清空；**右键录制框 →「手动输入快捷键…」**可以手打 `Win+Left`、`Win+Ctrl+Left` 这类被系统拦截录不到的组合（也可用来改任意组合）
  - **长按动作（可选）** + **长按时长 ms**：按住超过该时长触发长按动作；没按够就松手则触发普通动作（L1 的"轻点 Alt+Tab / 长按任务切换"就是这样配的）
  - **按住连发**：勾上后按住 = 重复执行普通动作（Options 的退格连发就是这样配的，延迟/间隔用下面的 `BackspaceRepeatDelayMs` / `BackspaceRepeatMs`）
  - 下方还有 **L2 修饰组合**、**触摸板手势**（不按修饰键）、**L2 手势**（按住 L2 + 滑动）和 **L3 + R3 组合键** 几个区，都用同样的动作编辑器配置
- 「手感与其他」：光标/滚轮摇杆、死区、曲线、速度、灵敏度、扳机阈值、切任务摇杆阈值、连发间隔、DualSense 增益、轮询间隔等
- 点 **保存并应用** 立即生效（写入 `settings.json`）；**恢复默认** 重置窗口里的值；底部还有 **暂停映射 / 退出程序**

### 语音输入（DualSense）

1. 用 USB 连接 DualSense，Windows「设置 → 系统 → 声音 → 输入」把默认输入设备设为 **耳机式麦克风 (DualSense Wireless Controller)**
2. 第一次用 `Win+H` 时按系统提示启用「语音键入」（中文需联网）
3. 光标放到输入框里，**按一下触摸板** → 开始听写，说话 → 文字自动输入；**再按一下触摸板** → 关闭语音输入
4. 配合 △（Enter）发送消息、Options（Backspace）退格，可以完全用嘴 + 手柄打字

> 注意：`SendInput` 无法向以管理员身份运行的窗口注入鼠标/键盘事件（Windows UIPI 限制）。如果需要在提权窗口里使用，请以管理员身份运行本程序。

## 配置文件

配置文件在 exe 同目录 `settings.json`，首次运行自动生成；**推荐用设置窗口修改**，保存即时生效。想直接编辑 JSON 的话改完需重启程序：

```json
{
  "Mapping": {
    "CursorStick": "Left",
    "ScrollStick": "Right",
    "TaskSwitcherUp": "Y",
    "TaskSwitcherDown": "A",
    "TaskSwitcherLeft": "X",
    "TaskSwitcherRight": "B"
  },
  "Bindings": {
    "A":           { "Action": "Mouse:Left",   "HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "B":           { "Action": "Mouse:Back",   "HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "X":           { "Action": "Mouse:Forward","HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "Y":           { "Action": "Mouse:Right",  "HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "LeftShoulder":{ "Action": "Key:Alt+Tab",  "HoldAction": "Special:TaskSwitcher", "HoldMs": 500, "Repeat": false },
    "RightShoulder":{ "Action": "Key:Ctrl+Tab","HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "LeftTrigger": { "Action": "Special:Modifier", "HoldAction": "None",        "HoldMs": 500, "Repeat": false },
    "RightTrigger":{ "Action": "Key:Enter",    "HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "LeftThumb":   { "Action": "Key:Ctrl+C",   "HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "RightThumb":  { "Action": "Key:Ctrl+V",   "HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    // ChordAction: L3 + R3 pressed together (default: full-screen screenshot)
    "Back":        { "Action": "Key:Esc",      "HoldAction": "None",            "HoldMs": 500, "Repeat": false },
    "Start":       { "Action": "Key:Backspace","HoldAction": "None",            "HoldMs": 500, "Repeat": true },
    "DPadUp":      { "Action": "Key:Up",    "HoldAction": "None", "HoldMs": 500, "Repeat": true },
    "DPadDown":    { "Action": "Key:Down",  "HoldAction": "None", "HoldMs": 500, "Repeat": true },
    "DPadLeft":    { "Action": "Key:Left",  "HoldAction": "None", "HoldMs": 500, "Repeat": true },
    "DPadRight":   { "Action": "Key:Right", "HoldAction": "None", "HoldMs": 500, "Repeat": true },
    "Touchpad":    { "Action": "Special:Voice", "HoldAction": "None",           "HoldMs": 500, "Repeat": false },
    "Mute":        { "Action": "None", "HoldAction": "None", "HoldMs": 500, "Repeat": false }
  },
  "ModifierCombos": {
    "A": "Key:Win",
    "B": "Key:Shift+2",
    "X": "Special:Screenshot",
    "Y": "Key:Ctrl+F4"
  },
  "TouchSwipes": {
    "SwipeUp": "Window:MaximizeToggle",
    "SwipeDown": "Window:Minimize",
    "SwipeLeft": "Key:Win+Left",
    "SwipeRight": "Key:Win+Right"
  },
  "ModifierSwipes": {
    "SwipeUp": "None",
    "SwipeDown": "Key:Alt+F4",
    "SwipeLeft": "None",
    "SwipeRight": "None"
  },
  "ChordAction": "Special:ScreenshotMonitor",
  "Deadzone": 0.15,
  "CurveExponent": 1.8,
  "MaxCursorSpeedPxPerSec": 1200,
  "LeftStickSensitivity": 1.6,
  "RightStickSensitivity": 1.6,
  "TriggerPressThreshold": 128,
  "TriggerReleaseThreshold": 90,
  "MaxScrollNotchesPerSec": 12,
  "TaskSwitcherStickThreshold": 0.2,
  "BackspaceRepeatDelayMs": 400,
  "BackspaceRepeatMs": 50,
  "PollIntervalMs": 4,
  "ControllerSlot": 0,
  "EnableDualSense": true,
  "DualSenseStickBoost": 1.0,
  "DebugLog": false,
  "Language": "en"
}
```

### 动作字符串（`Bindings.*.Action` / `HoldAction`、`ModifierCombos`）

| 写法 | 含义 |
| --- | --- |
| `"None"` | 不映射 |
| `"Mouse:Left"` `"Mouse:Right"` `"Mouse:Middle"` `"Mouse:Back"` `"Mouse:Forward"` | 鼠标键（按下手柄键=按下鼠标键，松开=松开，可拖拽） |
| `"Wheel:Up"` `"Wheel:Down"` | 滚轮滚一格 |
| `"Key:Enter"` `"Key:Esc"` `"Key:F4"` `"Key:Win"` `"Key:Ctrl+C"` `"Key:Alt+F4"` `"Key:Win+Ctrl+Left"` … | 键盘按键或快捷键（按下时发一次）；单独的 `Key:Win` 为 Win 键 |
| `"Special:Voice"` | 开关 Windows 语音键入（Win+H） |
| `"Special:TaskSwitcher"` | 打开 Alt+Tab 任务切换面板（配合长按动作；松开触发键 = 确认） |
| `"Special:Modifier"` | 修饰键：按住时面键 A/B/X/Y 改走 `ModifierCombos` |
| `"Window:MaximizeToggle"` | 当前前台窗口最大化 / 还原（切换） |
| `"Window:Minimize"` | 当前前台窗口最小化 |
| `"Special:Screenshot"` | 截屏（发送 Win+Shift+S：区域截图） |
| `"Special:ScreenshotFull"` | 所有屏幕截屏（发送 Win+PrtSc，自动保存到「图片\屏幕截图」） |
| `"Special:ScreenshotMonitor"` | 单屏截屏：只截鼠标光标所在的那块屏幕，并复制到剪贴板（不保存文件） |

支持的键名：`A`–`Z`、`0`–`9`、`F1`–`F12`、`Win`（单独作主键）、`Enter` `Esc` `Backspace` `Tab` `Space` `Up` `Down` `Left` `Right` `Home` `End` `PageUp` `PageDown` `Insert` `Delete` `CapsLock` `PrintScreen` `Pause` `NumLock` `ScrollLock` `Apps` `VolumeUp` `VolumeDown` `VolumeMute` `MediaPlayPause` `MediaNext` `MediaPrev` `MediaStop` `Minus` `Equal` `Comma` `Period` `Slash` `Semicolon` `Quote` `LBracket` `RBracket` `Backslash` `Backtick`；修饰键 `Ctrl` `Alt` `Shift` `Win`。

### 其他字段

| 字段 | 默认值 | 说明 |
| --- | --- | --- |
| `Mapping.CursorStick` | `"Left"` | 哪根摇杆移动光标（`"Left"` / `"Right"`） |
| `Mapping.ScrollStick` | `"Right"` | 哪根摇杆的上下控制滚轮（不能与 `CursorStick` 相同） |
| `Mapping.TaskSwitcherUp/Down/Left/Right` | `Y` `A` `X` `B` | 切换面板中当方向键用的面键 |
| `Deadzone` | `0.15` | 摇杆径向死区（0–1）。漂移大时调高，比如 `0.2` |
| `CurveExponent` | `1.8` | 响应曲线指数，1 为线性，越大越容易微调 |
| `MaxCursorSpeedPxPerSec` | `1200` | 光标摇杆推到底的基准光标速度（像素/秒），实际速度 = 该值 × 对应摇杆的灵敏度 |
| `LeftStickSensitivity` / `RightStickSensitivity` | `1.6` | 左右摇杆灵敏度倍率（作用于摇杆当前负责的功能） |
| `TriggerPressThreshold` / `TriggerReleaseThreshold` | `128` / `90` | 扳机（LT/RT）按下 / 松开阈值（0–255，回滞防抖） |
| `MaxScrollNotchesPerSec` | `12` | 滚轮摇杆推到底的基准滚动速度（格/秒），实际速度 = 该值 × 对应摇杆的灵敏度 |
| `TaskSwitcherStickThreshold` | `0.2` | 切换面板中右摇杆摆动多大算一次方向输入（0–1）；每次拨动一格，需回中（低于阈值一半）后才能再拨 |
| `BackspaceRepeatDelayMs` | `400` | 按住连发多久后开始连续触发（毫秒） |
| `BackspaceRepeatMs` | `50` | 连续触发间隔（毫秒） |
| `PollIntervalMs` | `4` | 手柄轮询间隔（毫秒） |
| `ControllerSlot` | `0` | 读取的 XInput 槽位（0–3） |
| `EnableDualSense` | `true` | 是否同时读取 USB 连接的 DualSense 手柄 |
| `DualSenseStickBoost` | `1.0` | DualSense 摇杆增益（0.5–3.0）：`1.0` 不加速、与 Xbox 同量程；`1.2` 等让光标/滚轮更早到全速 |
| `DebugLog` | `false` | 为 `true` 时在 exe 旁写 debug.log 诊断日志 |
| `Language` | `"en"` | 界面语言：`"en"` 英文（默认）、`"zh"` 简体中文、`"auto"` 跟随系统 |
| `ChordAction` | `"Special:ScreenshotMonitor"` | L3 + R3 同时按下时执行的动作（默认单屏截屏；`"None"` 关闭该组合键） |

## 从源码构建

需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)。

```bash
# 调试运行
dotnet run -c Release

# 发布单文件 exe（输出到 dist/ControllerMouse.exe）
dotnet publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
```

(在 PowerShell / bash 中把 `^` 换成反斜杠 `\` 或写在同一行。)

## 项目结构

```
ControllerMouse.csproj   项目文件（根目录即项目目录）
Program.cs               入口：单实例互斥 + 启动托盘应用
TrayApp.cs               托盘图标、菜单、后台轮询线程、设置窗口的打开与应用
SettingsForm.cs          图形设置窗口：每键一行映射编辑、键位录制、长按/连发、手感参数
MappingEngine.cs         核心映射引擎：按 Bindings 表执行动作 + 摇杆光标/滚轮 + 任务切换面板
KeyCombo.cs              键盘按键/快捷键解析与格式化（"Ctrl+Shift+T" 等）
DualSenseReader.cs       原始 HID 读取 PS5 DualSense（USB 报告 0x01），转成与 XInput 相同的状态结构
MouseInput.cs            SendInput P/Invoke 封装（鼠标/键盘/组合键）
XInputApi.cs             xinput1_4.dll P/Invoke 封装（XInputGetState）
Settings.cs              settings.json 结构、默认值、校验与动作字符串工具
DebugLog.cs              可选诊断日志
probe/                   开发期诊断工具（对比 XInput / Windows.Gaming.Input / 原始 HID 报告）
```

## 故障排查

- **托盘显示"未连接手柄"**：Xbox 手柄先在 Steam 或 `joy.cpl` 里确认能被系统识别（蓝牙连接的 Xbox 手柄偶尔会"系统里看得见但 XInput 读不到"，关掉手柄重新开机即可，必要时蓝牙设置里删除设备后重新配对）；DualSense 请确认用 USB 连接并出现在设备管理器里。
- **DualSense 触摸板按了没反应 / 语音不工作**：确认默认输入设备已设为「耳机式麦克风 (DualSense Wireless Controller)」，并且 Windows 的语音键入（Win+H）已启用且联网；也可以先在键盘上按 Win+H 看系统语音键入本身是否正常。
- **静止时光标自己飘 / 滚轮自己动**：调高 `Deadzone`（例如 `0.2`）。
- **慢推滚轮在某些老程序里没反应**：部分旧式 Win32 控件只认整格（120 单位）的滚轮事件。
- **在管理员窗口里不生效**：以管理员身份运行本程序。
- **十字键在资源管理器里会移动选中项**：那是别的程序（如 Steam 大屏）把十字键映射成了键盘方向键，可在对应软件里关掉手柄桌面布局。
- **DualSense 摇杆速度想再调**：改 `DualSenseStickBoost`（默认 `1.0` 不加速，`1.2` 更快）。

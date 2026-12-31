# ControllerMouse

用手柄当鼠标 + 键盘用的 Windows 小工具。常驻系统托盘，支持 **Xbox 手柄（XInput）** 和 **PS5 DualSense 手柄（USB）**，把摇杆/按键/扳机映射成鼠标操作、键盘快捷键、Alt+Tab 任务切换和语音输入。默认映射：

| 手柄输入（Xbox / DualSense） | 动作 |
| --- | --- |
| 左摇杆 | 移动光标（轻推慢移、推到底快移，带死区和响应曲线） |
| A / ✕ | 鼠标左键 |
| 右扳机 (RT / R2) | 鼠标右键 |
| 右摇杆上下 | 滚轮滚动（平滑增量，不是一格一格跳） |
| B / ○ | 鼠标后退键（XButton1，浏览器后退） |
| X / □ | 鼠标前进键（XButton2，浏览器前进） |
| 视图键 (⧉) / Create 键 | 键盘 Esc 键（全屏视频退出等） |
| Y / △ | 键盘 Enter 键（发消息发送等） |
| Menu (☰) / Options (≡) | 键盘 Backspace 退格键（短按删一个字；按住不放连续快速删除） |
| 右肩键 R1/RB | Ctrl+Tab（切换到下一个标签页） |
| 按下左摇杆 L3 / LS | Ctrl+C（复制） |
| 按下右摇杆 R3 / RS | Ctrl+V（粘贴） |
| 点按左肩键 L1/LB（短按） | 快速 Alt+Tab：直接切到上一个窗口 |
| 长按左肩键 L1/LB (0.5 秒) | 打开 Alt+Tab 任务切换界面；按住期间右摇杆上下左右摆动 = 方向键（也可用 Y/A/X/B 当上下左右），每推一次走一格、回中才能再推；松开左肩键 = 确认切换。切换界面打开期间鼠标/滚轮/点击全部暂停 |
| 触摸板按压（DualSense） | 开关 Windows 语音键入（Win+H），配合 DualSense 自带麦克风可语音代替键盘输入 |

**两只手柄可以同时在用**：程序同时读取 XInput（Xbox 手柄）和 USB HID（DualSense），两个都在线时输入会合并（按钮取或、摇杆取偏转大的、扳机取大的），无需切换。DualSense 摇杆的增益由 `DualSenseStickBoost` 配置（默认 `1.0`，与 Xbox 同量程；觉得慢可调到 `1.2`）。

所有映射都可以在 `settings.json` 的 `Mapping` 里改（摇杆左右任选，鼠标键/键盘键可绑定任意扳机或按键）。

## 特性

- 单文件 exe，自带 .NET 运行时，拷贝即用，无需安装
- 轮询频率约 250Hz（`PollIntervalMs = 4`），延迟低
- 支持 Xbox 手柄（XInput）和 PS5 DualSense（USB 原始 HID），两者可同时使用
- 摇杆处理：径向死区 + 可调响应曲线 + 小数位移累加，慢推不会丢像素
- 扳机按键带迟滞（按下阈值 / 松开阈值分离），不会在临界点抖动连点
- 滚轮按小数增量发送，现代应用（浏览器、资源管理器、VS Code 等）可平滑滚动
- 键盘映射：Enter / Esc / Backspace；Alt+Tab 任务切换（长按 L1 + 右摇杆/面键当方向键）
- 语音输入：DualSense 触摸板按压开关 Windows 语音键入（Win+H），用手柄自带麦克风说话代替打字
- 映射可配置：摇杆、点击键、键盘键、任务切换键、语音键都在 `settings.json` 里
- 手柄断开或程序暂停时自动松开所有已按下的鼠标键 / Alt 键
- 配置文件为 exe 同目录的 `settings.json`，首次运行自动生成

## 系统要求

- Windows 10 / 11 x64
- Xbox 手柄：支持 XInput 的型号（Xbox 360 / One / Series，有线、无线接收器或蓝牙均可）
- PS5 DualSense：**USB 线连接**（蓝牙下 Windows 不支持它的麦克风音频；鼠标/按键映射同样建议用 USB）
- 语音输入（可选）：Windows 11 的「语音键入」（Win+H），需要联网；中文需要系统已安装对应语言

## 使用

1. 连接手柄并确认系统能识别（Xbox 手柄看 `joy.cpl` 或 Steam；DualSense 插 USB 后设备管理器会出现 `DualSense Wireless Controller`）。
2. 运行 `ControllerMouse.exe`，托盘区会出现一个图标。
3. 直接使用映射即可。
   - **双击托盘图标**：暂停 / 恢复映射
   - **右键托盘图标**：菜单里有 暂停/恢复、退出
   - 托盘提示文字会显示当前状态：`运行中` / `已暂停` / `未连接手柄`

### 语音输入（DualSense）

1. 用 USB 连接 DualSense，Windows「设置 → 系统 → 声音 → 输入」把默认输入设备设为 **耳机式麦克风 (DualSense Wireless Controller)**
2. 第一次用 `Win+H` 时按系统提示启用「语音键入」（中文需联网）
3. 光标放到输入框里，**按一下触摸板** → 开始听写，说话 → 文字自动输入；**再按一下触摸板** → 关闭语音输入
4. 配合 △（Enter）发送消息、Options（Backspace）退格，可以完全用嘴 + 手柄打字

> 注意：`SendInput` 无法向以管理员身份运行的窗口注入鼠标/键盘事件（Windows UIPI 限制）。如果需要在提权窗口里使用，请以管理员身份运行本程序。

## 配置

程序首次启动时会在 exe 同目录生成 `settings.json`，修改后重启程序生效：

```json
{
  "Mapping": {
    "CursorStick": "Left",
    "ScrollStick": "Right",
    "LeftClick": "A",
    "RightClick": "RightTrigger",
    "BackButton": "B",
    "ForwardButton": "X",
    "TaskSwitcherButton": "LeftShoulder",
    "EscButton": "Back",
    "EnterButton": "Y",
    "BackspaceButton": "Start",
    "NextTabButton": "RightShoulder",
    "CopyButton": "LeftThumb",
    "PasteButton": "RightThumb",
    "TaskSwitcherUp": "Y",
    "TaskSwitcherDown": "A",
    "TaskSwitcherLeft": "X",
    "TaskSwitcherRight": "B",
    "VoiceInputButton": "Touchpad"
  },
  "Deadzone": 0.15,
  "CurveExponent": 1.8,
  "MaxCursorSpeedPxPerSec": 1200,
  "LeftStickSensitivity": 1.6,
  "RightStickSensitivity": 1.6,
  "TriggerPressThreshold": 128,
  "TriggerReleaseThreshold": 90,
  "MaxScrollNotchesPerSec": 12,
  "TaskSwitcherLongPressMs": 500,
  "TaskSwitcherStickThreshold": 0.5,
  "BackspaceRepeatDelayMs": 400,
  "BackspaceRepeatMs": 50,
  "PollIntervalMs": 4,
  "ControllerSlot": 0,
  "EnableDualSense": true,
  "DualSenseStickBoost": 1.0,
  "DebugLog": false
}
```

### 映射（`Mapping`）

| 字段 | 默认值 | 可选值 |
| --- | --- | --- |
| `CursorStick` | `"Left"` | `"Left"` / `"Right"` — 哪根摇杆移动光标 |
| `ScrollStick` | `"Right"` | `"Left"` / `"Right"` — 哪根摇杆的上下控制滚轮（不能与 `CursorStick` 相同） |
| `LeftClick` | `"A"` | `"None"`、`"LeftTrigger"`、`"RightTrigger"`，或按键 `"A"` `"B"` `"X"` `"Y"` `"LeftShoulder"` `"RightShoulder"` `"LeftThumb"` `"RightThumb"` `"Start"` `"Back"` `"DPadUp"` `"DPadDown"` `"DPadLeft"` `"DPadRight"` `"Touchpad"` `"Mute"`（后两个仅 DualSense 有效） |
| `RightClick` | `"RightTrigger"` | 同上 |
| `BackButton` | `"B"` | 同上 — 鼠标后退键（XButton1，浏览器后退） |
| `ForwardButton` | `"X"` | 同上 — 鼠标前进键（XButton2，浏览器前进） |
| `TaskSwitcherButton` | `"LeftShoulder"` | 长按该输入（0.5 秒）打开 Alt+Tab 任务切换界面；短按则快速 Alt+Tab 切到上一个窗口（`LeftShoulder` 即 L1/LB；也可填扳机等，扳机按模拟量阈值判定），`"None"` 禁用 |
| `EscButton` | `"Back"` | 该输入作为键盘 Esc 键（`"Back"` 即 Xbox 手柄上的视图键 ⧉ / DualSense 的 Create 键），`"None"` 禁用 |
| `EnterButton` | `"Y"` | 该输入作为键盘 Enter 键（`"Y"` 即 Xbox 的 Y / DualSense 的 △，切换面板中仍作为方向上键），`"None"` 禁用 |
| `BackspaceButton` | `"Start"` | 该输入作为键盘 Backspace 键（`"Start"` 即 DualSense 的 Options ≡ / Xbox 的 Menu 键）；短按删一个，按住连续删除，`"None"` 禁用 |
| `NextTabButton` | `"RightShoulder"` | 该输入发送 Ctrl+Tab 切换到下一个标签页（`"RightShoulder"` 即 R1/RB），`"None"` 禁用 |
| `CopyButton` | `"LeftThumb"` | 该输入发送 Ctrl+C 复制（`"LeftThumb"` 即按下左摇杆 L3），`"None"` 禁用 |
| `PasteButton` | `"RightThumb"` | 该输入发送 Ctrl+V 粘贴（`"RightThumb"` 即按下右摇杆 R3），`"None"` 禁用 |
| `TaskSwitcherUp` | `"Y"` | 切换界面中：方向上键（与右摇杆同时可用，可设 `"None"` 只用摇杆） |
| `TaskSwitcherDown` | `"A"` | 切换界面中：方向下键 |
| `TaskSwitcherLeft` | `"X"` | 切换界面中：方向左键 |
| `TaskSwitcherRight` | `"B"` | 切换界面中：方向右键 |
| `VoiceInputButton` | `"Touchpad"` | 开关 Windows 语音键入（Win+H）的输入，默认 DualSense 触摸板按压；`"Mute"` 为静音键（注意它是硬件静音开关），`"None"` 禁用 |

绑定到 `LeftTrigger` / `RightTrigger` 时按模拟量阈值触发（带回滞）；绑定到按键时按下即触发、松开即释放。

### 手感（其余字段）

| 字段 | 默认值 | 说明 |
| --- | --- | --- |
| `Deadzone` | `0.15` | 摇杆径向死区（0–1，按满量程归一化）。手柄静止漂移较大时调高，比如 `0.2` |
| `CurveExponent` | `1.8` | 响应曲线指数，1 为线性，越大越容易微调（慢推更慢、推到底才快） |
| `MaxCursorSpeedPxPerSec` | `1200` | 光标摇杆推到底时的基准光标速度（像素/秒），实际速度 = 该值 × 对应摇杆的灵敏度 |
| `LeftStickSensitivity` | `1.6` | 左摇杆灵敏度倍率（作用于它当前负责的功能：光标或滚轮） |
| `RightStickSensitivity` | `1.6` | 右摇杆灵敏度倍率（作用于它当前负责的功能：光标或滚轮） |
| `TriggerPressThreshold` | `128` | 扳机值（0–255）达到多少时按下鼠标键 |
| `TriggerReleaseThreshold` | `90` | 扳机值回落到多少时松开鼠标键（应小于等于按下阈值） |
| `MaxScrollNotchesPerSec` | `12` | 滚轮摇杆推到底时的基准滚动速度（格/秒，1 格 = 滚轮 120 单位），实际速度 = 该值 × 对应摇杆的灵敏度 |
| `TaskSwitcherLongPressMs` | `500` | 任务切换键需要按住多久才打开 Alt+Tab 界面（毫秒） |
| `TaskSwitcherStickThreshold` | `0.5` | 切换界面中右摇杆摆动多大算一次方向输入（0–1）；每次拨动一格，需回中（低于阈值一半）后才能再拨 |
| `BackspaceRepeatDelayMs` | `400` | 长按 Backspace 键多久后开始连续删除（毫秒） |
| `BackspaceRepeatMs` | `50` | 连续删除时每次 Backspace 的间隔（毫秒） |
| `PollIntervalMs` | `4` | 手柄轮询间隔（毫秒） |
| `ControllerSlot` | `0` | 读取的 XInput 槽位（0–3） |
| `EnableDualSense` | `true` | 是否同时读取 USB 连接的 DualSense 手柄 |
| `DualSenseStickBoost` | `1.0` | DualSense 摇杆增益（0.5–3.0）：`1.0` 不加速，与 Xbox 同量程；`1.2` 等更大的值让光标/滚轮更早到全速 |
| `DebugLog` | `false` | 为 `true` 时在 exe 旁写 debug.log 诊断日志 |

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
TrayApp.cs               托盘图标、菜单、后台轮询线程、手柄连接状态
MappingEngine.cs         核心映射逻辑：按 Mapping 配置把摇杆/按键/扳机转成鼠标/键盘事件
DualSenseReader.cs       原始 HID 读取 PS5 DualSense（USB 报告 0x01），转成与 XInput 相同的状态结构
MouseInput.cs            SendInput P/Invoke 封装
XInputApi.cs             xinput1_4.dll P/Invoke 封装（XInputGetState）
Settings.cs              settings.json 读写与取值校验
probe/                   开发期诊断工具（对比 XInput / Windows.Gaming.Input / 原始 HID 报告）
```

## 故障排查

- **托盘显示"未连接手柄"**：Xbox 手柄先在 Steam 或 `joy.cpl` 里确认能被系统识别（蓝牙连接的 Xbox 手柄偶尔会"系统里看得见但 XInput 读不到"，关掉手柄重新开机即可，必要时蓝牙设置里删除设备后重新配对）；DualSense 请确认用 USB 连接并出现在设备管理器里。
- **DualSense 触摸板按了没反应 / 语音不工作**：确认默认输入设备已设为「耳机式麦克风 (DualSense Wireless Controller)」，并且 Windows 的语音键入（Win+H）已启用且联网；也可以先在键盘上按 Win+H 看系统语音键入本身是否正常。
- **静止时光标自己飘 / 滚轮自己动**：调高 `Deadzone`（例如 `0.2`）。
- **慢推滚轮在某些老程序里没反应**：部分旧式 Win32 控件只认整格（120 单位）的滚轮事件。可以反馈，后续可加兼容开关。
- **在管理员窗口里不生效**：以管理员身份运行本程序。
- **DualSense 摇杆速度想再调**：改 `settings.json` 的 `DualSenseStickBoost`（默认 `1.0` 不加速，`1.2` 更快）。

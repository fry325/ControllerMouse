# ControllerMouse — replace your mouse & keyboard with a gamepad, so you can use a Windows PC from the couch

English | [简体中文](README.zh-CN.md)

Control the mouse cursor and common system actions with a gamepad; use the controller microphone to trigger Windows voice typing. **PS5 DualSense (USB)** is recommended because of its built-in microphone; **Xbox controllers (XInput)** are supported too. Includes a graphical settings window where every button mapping can be freely changed.

<p align="center">
  <img src="app_256.png" width="110" alt="ControllerMouse icon" />
</p>

<p align="center">
  <img src="docs/controllermouse_gui_en.png" width="620" alt="ControllerMouse settings window" />
</p>

## 📥 Download and run (3 steps)

1. Open the [Releases page](../../releases/latest)
2. Find **`ControllerMouse.exe`** and click it to download
3. **Double-click** the downloaded file — that's it

Nothing to install, no .NET or command line needed: it is a self-contained single-file app (~70 MB) for Windows 10 / 11 (64-bit).

> The first time you open it, Windows may show a blue "Windows protected your PC" message (this is a personal project without a paid code-signing certificate). Click **"More info"** → **"Run anyway"** — it won't ask again.

## Default mappings (Xbox / DualSense)

| System action | Gamepad input | Key / shortcut |
| --- | --- | --- |
| Move mouse cursor | Left stick | Mouse move (slow near center, faster at full tilt; deadzone + response curve) |
| Left mouse button | A / ✕ | Mouse left button (hold = click-and-drag) |
| Right mouse button | Y / △ | Mouse right button |
| Scroll page | Right stick up/down | Mouse wheel (smooth partial deltas, not one notch at a time) |
| Back (browser / Explorer) | B / ○ | Mouse back button (XButton1) |
| Forward (browser / Explorer) | X / □ | Mouse forward button (XButton2) |
| Send / confirm | RT / R2 | Enter |
| Delete text (backspace) | Menu ☰ / Options ≡ | Backspace (tap deletes one char; hold repeats quickly) |
| Exit / cancel | View ⧉ / Create | Esc |
| Next tab | R1 / RB | Ctrl+Tab |
| Copy | Left stick click L3 | Ctrl+C |
| Screenshot (one monitor) | Press L3 + R3 together | Captures the **monitor under the cursor** and copies it to the clipboard (paste with Ctrl+V, no file saved) |
| Paste | Right stick click R3 | Ctrl+V |
| Quick switch to previous window | Tap L1 / LB | Alt+Tab |
| Pick among windows | Hold L1 / LB (0.5 s) | Alt+Tab panel: while held, swing the right stick (or Y/A/X/B as arrow keys); one step per push, re-center to push again; release L1 to confirm. Mouse/scroll/click/key mappings are paused while the panel is open |
| Open Start menu | Hold L2 / LT (modifier) + ✕ / A | Win key |
| Type `@` | Hold L2 / LT (modifier) + ○ / B | Shift+2 |
| Close tab | Hold L2 / LT (modifier) + △ / Y | Ctrl+F4 |
| Screenshot (region) | Hold L2 / LT (modifier) + □ / X | Win+Shift+S (region snip) |
| Maximize / restore window | Touchpad swipe up (DualSense, no modifier) | Maximize / restore foreground window (toggle) |
| Minimize window | Touchpad swipe down (DualSense, no modifier) | Minimize foreground window |
| Snap window left / right | Touchpad swipe left / right (DualSense, no modifier) | Win+← / Win+→ |
| Close window | Hold L2 / LT + touchpad swipe down (DualSense) | Alt+F4 |
| Voice input (speech to text) | Touchpad press (DualSense) | Win+H (toggle Windows voice typing) |
| Arrow keys | D-Pad up / down / left / right | ↑ / ↓ / ← / → (repeat while held, like holding arrow keys) |

While L2 is held, the normal single-press actions of A/B/X/Y (left click / back / forward / Enter) are suppressed and only the "L2 + face button" combos fire; pressing L2 alone does nothing. L2 + touchpad swipe left/right are free slots (L2 + □ = screenshot), configurable in the settings window.

**Both controllers can be used at the same time**: the app reads XInput (Xbox) and USB HID (DualSense) simultaneously and merges their inputs (buttons OR'd, stronger stick deflection wins, larger trigger wins) — no switching needed.

## Features

- Single-file exe bundling the .NET runtime — copy and run, no installation
- ~250 Hz polling (`PollIntervalMs = 4`), low latency
- Supports Xbox controllers (XInput) and PS5 DualSense (raw USB HID) at the same time
- **Graphical settings window**: the controller buttons are fixed rows; per row choose an action type + target (keyboard keys / shortcuts are captured by pressing them), hold action, hold duration, repeat-while-held; changes apply immediately on save
- Generic remapping: any gamepad button → mouse button (left/right/middle/back/forward), wheel, any keyboard key or shortcut (Ctrl+C, Ctrl+Tab, Alt+F4, Win…)
- L2 modifier layer: hold L2 + face button = four shortcut slots
- DualSense touchpad gestures: swipe up (no modifier) = maximize/restore, swipe down = minimize, swipe left/right = snap left/right; hold L2 + swipe down = close window (all configurable)
- **L3 + R3 pressed together** = screenshot the monitor under the cursor, copied to the clipboard (configurable via `ChordAction`)
- Stick processing: radial deadzone + adjustable response curve + fractional movement accumulation
- Trigger buttons with hysteresis (separate press/release thresholds) — no jitter clicks
- Wheel sent as fractional deltas so modern apps scroll smoothly
- Keyboard mappings: Enter / Esc / Backspace (repeat on hold); Alt+Tab task switcher panel (hold + stick/face keys as arrow keys)
- Voice input: DualSense touchpad press toggles Windows voice typing (Win+H) using the controller microphone
- Releases held mouse buttons / Alt key when the controller disconnects or the app is paused
- Config file `settings.json` next to the exe, created on first run; settings window saves **apply immediately**
- English UI by default: click the **简体中文** button at the top-right of the settings window to switch to Chinese (it is saved, so the next launch stays in Chinese); or use Settings → Tuning & misc → Interface language (`"Language": "en" | "zh" | "auto"`)

## Requirements

- Windows 10 / 11 x64
- Xbox controller: any XInput model (Xbox 360 / One / Series; USB, wireless adapter or Bluetooth)
- PS5 DualSense: **USB cable** (Windows does not support its microphone audio over Bluetooth; USB is recommended for mappings too)
- Voice input (optional): Windows 11 "Voice typing" (Win+H), needs internet; Chinese requires the corresponding language installed

## Usage

1. Connect the controller and make sure Windows recognizes it.
2. Run `ControllerMouse.exe` — a tray icon appears.
3. Controls:
   - **Double-click tray icon**: open the settings window
   - **Right-click tray icon**: Settings…, Pause/Resume mapping, Exit
   - Tooltip shows status: `Running` / `Paused` / `No controller`

### Settings window

- Two tabs: **Key bindings**, **Tuning & misc**
- "Key bindings": one row per gamepad button (A/B/X/Y, LB/RB, LT/RT, L3/R3, View/Menu, D-Pad, Touchpad, Mute)
  - **Action (press/tap)**: choose type — None / Mouse left / right / middle / back / forward / Wheel up / Wheel down / Key or shortcut / Voice input / Task switcher / Modifier / Maximize-restore window / Minimize window / Win key / Screenshot (region) / Screenshot (all monitors) / Screenshot (monitor under cursor)
  - After choosing "Key / shortcut", **click the recorder box and press the key(s) on the keyboard**: `F4` → `F4`, `Ctrl+Shift+T` → `Ctrl+Shift+T`; click and press again to change, Delete clears; **right-click the recorder box → "Enter shortcut manually…"** to type combos the keyboard recorder cannot capture (e.g. `Win+Left`, `Win+Ctrl+Left`)
  - **Hold action (optional)** + **Hold ms**: holding longer than this fires the hold action; releasing earlier fires the normal action (how L1 tap = Alt+Tab / hold = switcher is configured)
  - **Repeat while held**: holding repeats the normal action (Options backspace repeat)
  - **L2 modifier combos**, **Touchpad gestures** (no modifier), **L2 gestures** and the **L3 + R3 chord** row use the same action editor
- "Tuning & misc": cursor/scroll stick, deadzone, curve, speed, sensitivities, trigger thresholds, task switcher threshold, repeat delay/interval, DualSense boost, poll interval, interface language, etc.
- **Save & apply** takes effect immediately; **Restore defaults** resets the window; bottom bar also has **Pause mapping / Exit app**

### Voice input (DualSense)

1. Connect DualSense via USB; in Windows Settings → System → Sound → Input set the default input device to **Headset Microphone (DualSense Wireless Controller)**
2. The first time `Win+H` is used, follow the prompt to enable Voice typing (Chinese needs internet)
3. Put the cursor in a text field and **press the touchpad** → dictation starts; speak → text is typed; **press the touchpad again** to stop
4. Combined with △ (Enter) to send and Options (Backspace) to erase, you can chat with just your voice + controller

> Note: `SendInput` cannot inject mouse/keyboard events into elevated (administrator) windows (Windows UIPI). Run this app as administrator if you need it there.

## Configuration

`settings.json` lives next to the exe and is created on first run; **the settings window is the recommended way to edit it** (applies immediately). If you edit the JSON directly, restart the app afterwards:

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

### Action strings (`Bindings.*.Action` / `HoldAction`, `ModifierCombos`, `TouchSwipes`)

| Value | Meaning |
| --- | --- |
| `"None"` | Do nothing |
| `"Mouse:Left"` `"Mouse:Right"` `"Mouse:Middle"` `"Mouse:Back"` `"Mouse:Forward"` | Mouse buttons (pressing the pad button holds the mouse button, releasing releases it — supports drag) |
| `"Wheel:Up"` `"Wheel:Down"` | One wheel notch |
| `"Key:Enter"` `"Key:Esc"` `"Key:F4"` `"Key:Win"` `"Key:Ctrl+C"` `"Key:Alt+F4"` `"Key:Win+Ctrl+Left"` … | Keyboard key or shortcut (sent once on press); bare `Key:Win` is the Windows key |
| `"Special:Voice"` | Toggle Windows voice typing (Win+H) |
| `"Special:TaskSwitcher"` | Open the Alt+Tab switcher panel (as a hold action; releasing the trigger button confirms) |
| `"Special:Modifier"` | Modifier key: while held, face buttons A/B/X/Y use `ModifierCombos` |
| `"Window:MaximizeToggle"` | Maximize / restore the foreground window (toggle) |
| `"Window:Minimize"` | Minimize the foreground window |
| `"Special:Screenshot"` | Take a screenshot (sends Win+Shift+S: region snip) |
| `"Special:ScreenshotFull"` | All-monitor screenshot (sends Win+PrtSc, saved to Pictures\Screenshots) |
| `"Special:ScreenshotMonitor"` | Single-monitor screenshot: captures only the monitor under the mouse cursor and copies it to the clipboard (no file saved) |

Supported key names: `A`–`Z`, `0`–`9`, `F1`–`F12`, `Win` (as the main key), `Enter` `Esc` `Backspace` `Tab` `Space` `Up` `Down` `Left` `Right` `Home` `End` `PageUp` `PageDown` `Insert` `Delete` `CapsLock` `PrintScreen` `Pause` `NumLock` `ScrollLock` `Apps` `VolumeUp` `VolumeDown` `VolumeMute` `MediaPlayPause` `MediaNext` `MediaPrev` `MediaStop` `Minus` `Equal` `Comma` `Period` `Slash` `Semicolon` `Quote` `LBracket` `RBracket` `Backslash` `Backtick`; modifiers `Ctrl` `Alt` `Shift` `Win`.

### Other fields

| Field | Default | Description |
| --- | --- | --- |
| `Mapping.CursorStick` | `"Left"` | Stick that moves the cursor (`"Left"` / `"Right"`) |
| `Mapping.ScrollStick` | `"Right"` | Stick whose vertical axis scrolls (must differ from `CursorStick`) |
| `Mapping.TaskSwitcherUp/Down/Left/Right` | `Y` `A` `X` `B` | Face buttons used as arrow keys in the switcher panel |
| `Deadzone` | `0.15` | Radial stick deadzone (0–1). Raise it (e.g. `0.2`) if the cursor drifts at rest |
| `CurveExponent` | `1.8` | Response curve exponent; 1 = linear, higher = finer control near center |
| `MaxCursorSpeedPxPerSec` | `1200` | Base cursor speed at full deflection (px/s); actual = value × that stick's sensitivity |
| `LeftStickSensitivity` / `RightStickSensitivity` | `1.6` | Sensitivity multiplier for the left/right stick |
| `TriggerPressThreshold` / `TriggerReleaseThreshold` | `128` / `90` | Trigger press / release thresholds (0–255, hysteresis) |
| `MaxScrollNotchesPerSec` | `12` | Base scroll speed at full deflection (notches/s); actual = value × that stick's sensitivity |
| `TaskSwitcherStickThreshold` | `0.2` | Right-stick deflection to step in the switcher panel (0–1); one step per push, re-center (below half) before pushing again |
| `BackspaceRepeatDelayMs` | `400` | Delay before repeat-while-held starts (ms) |
| `BackspaceRepeatMs` | `50` | Interval between repeats (ms) |
| `PollIntervalMs` | `4` | Gamepad polling interval (ms) |
| `ControllerSlot` | `0` | XInput slot to read (0–3) |
| `EnableDualSense` | `true` | Also read a USB-connected DualSense |
| `DualSenseStickBoost` | `1.0` | DualSense stick gain (0.5–3.0): `1.0` = same range as Xbox; `1.2` reaches full speed earlier |
| `DebugLog` | `false` | Write `debug.log` next to the exe for diagnostics |
| `Language` | `"en"` | UI language: `"en"` (English, default), `"zh"` (简体中文), `"auto"` (follow system) |
| `ChordAction` | `"Special:ScreenshotMonitor"` | Action fired when L3 + R3 are pressed together (default: single-monitor screenshot; `"None"` disables the chord) |

## Build from source

Requires [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
# Run
dotnet run -c Release

# Publish single-file exe (output: dist/ControllerMouse.exe)
dotnet publish -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
```

(In PowerShell / bash replace `^` with a backslash `\` or put it on one line.)

## Project layout

```
ControllerMouse.csproj   project file (repo root is the project directory)
Program.cs               entry point: single-instance mutex + tray app
TrayApp.cs               tray icon, menu, polling thread, opening/applying the settings window
SettingsForm.cs          settings window: per-button editor, key recorder, hold/repeat, tuning tab
MappingEngine.cs         core engine: executes the Bindings table, sticks to cursor/scroll, task switcher
KeyCombo.cs              parse/format key and shortcut strings ("Ctrl+Shift+T", "Win"…)
Localization.cs          tiny zh/en UI localization helper
DualSenseReader.cs       raw HID reader for PS5 DualSense (USB report 0x01, incl. touchpad swipes)
WindowControl.cs         Win32 foreground window maximize/restore/minimize
MouseInput.cs            SendInput P/Invoke (mouse / keyboard / combos)
XInputApi.cs             xinput1_4.dll P/Invoke (XInputGetState)
Settings.cs              settings schema, defaults, validation, action-string helpers
DebugLog.cs              optional diagnostic log
probe/                   dev diagnostic tool (XInput vs Windows.Gaming.Input vs raw HID reports)
```

## Troubleshooting

- **Tray shows "No controller"**: for Xbox controllers check `joy.cpl` or Steam first (Bluetooth Xbox controllers sometimes need to be power-cycled or re-paired); for DualSense make sure it is connected via USB and shown in Device Manager.
- **DualSense touchpad does nothing / voice not working**: set the default input device to "Headset Microphone (DualSense Wireless Controller)", enable Windows Voice typing (Win+H) and go online; try Win+H on the keyboard to verify.
- **Cursor drifts / wheel scrolls by itself at rest**: raise `Deadzone` (e.g. `0.2`).
- **Slow wheel scrolling does nothing in some legacy apps**: some old Win32 controls only accept full-notch (120-unit) wheel events.
- **Doesn't work in administrator windows**: run this app as administrator.
- **D-Pad moves the selection in Explorer by itself**: another app (e.g. Steam Big Picture) mapped the D-Pad to keyboard arrow keys — turn off the controller desktop layout there.
- **DualSense stick speed**: adjust `DualSenseStickBoost` (default `1.0`, `1.2` is faster).

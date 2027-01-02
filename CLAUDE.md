# CLAUDE.md

Guidance for working in this repository.

## Project

ControllerMouse — a Windows (10/11 x64) tray app that turns an Xbox controller (XInput) and/or
PS5 DualSense (USB, raw HID) into a mouse + keyboard replacement. C# / .NET 8 / WinForms,
published as a single-file self-contained exe. UI is English by default with a Chinese switch
(`Localization.T(zh, en)`).

## Build / run / publish

```bash
# build
dotnet build -c Release

# run from build output
./bin/Release/net8.0-windows/ControllerMouse.exe        # tray app
./bin/Release/net8.0-windows/ControllerMouse.exe --settings   # open settings window (useful for UI checks)

# publish single-file exe to dist/
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -o dist
```

- **Kill any running `ControllerMouse.exe` before publishing** — the exe is locked and publish
  fails with MSB4018. Start the app detached (`Start-Process dist\ControllerMouse.exe`) so it is
  not tied to the shell.
- `probe/` is a standalone diagnostic tool (own csproj, excluded from the main project globs):
  XInput vs Windows.Gaming.Input comparison, raw HID dumps (`Probe.exe hid|ds|desc|live`).

## Architecture

- `TrayApp.cs` — tray icon/menu, polling thread (~250 Hz), merges XInput state + `DualSenseReader`
  state, opens `SettingsForm`, applies settings (engine reload + DualSense reader rebuild).
- `MappingEngine.cs` — core: executes per-button `Bindings` (Action / HoldAction / HoldMs / Repeat),
  L2 modifier layer (`ModifierCombos` + `ModifierSwipes`), L3+R3 chord (`HandleChord`), touchpad
  swipes (`OnTouchSwipe`), Alt+Tab task switcher panel, cursor/scroll math. All input runs on the
  worker thread; public methods lock on `_sync`.
- `DualSenseReader.cs` — USB HID report 0x01 parsing: sticks/triggers/buttons (bytes 1–10),
  touchpad point 1 (bytes 33–36) + 4-way swipe detection, converts to `XInputGamepad` shape.
- `Settings.cs` — JSON schema + `DefaultBindings()` / `DefaultModifierCombos()` /
  `DefaultTouchSwipes()` / `DefaultModifierSwipes()` defaults, `ChordAction`, `Sanitize()`,
  `Actions.*` string helpers (`None`, `Mouse:*`, `Wheel:*`, `Key:<combo>`, `Special:*`, `Window:*`).
- `KeyCombo.cs` — parse/format key & shortcut strings (`Ctrl+Shift+T`, `Win+Left`, standalone `Win`).
- `MouseInput.cs` — SendInput wrappers (mouse, wheel, keys, combos; extended-key flag for arrows).
- `Localization.cs` — `T(zh, en)`; language from `Settings.Language` (`en` default / `zh` / `auto`).
- `SettingsForm.cs` — settings UI: 18 fixed pad-button rows + L2 combos + touchpad/L2 gestures +
  L3+R3 chord row, action editor (type dropdown + key recorder, right-click recorder for manual
  shortcut entry e.g. `Win+Left`), tuning tab, top-right language switch button. Saving writes
  `settings.json` and applies immediately.
- `ScreenshotService.cs` — captures the monitor under the cursor via GDI and puts it on the
  clipboard (STA thread); `WindowControl.cs` — foreground window maximize/restore/minimize.
- `DebugLog.cs` — optional `debug.log` next to the exe (`Settings.DebugLog`).

## When changing defaults or mappings

- Defaults live in **`Settings.cs`** (`DefaultBindings`, `DefaultModifierCombos`,
  `DefaultTouchSwipes`, `DefaultModifierSwipes`, `ChordAction`, plus scalar defaults).
- The user's live config is `dist/settings.json` (git-ignored). When asked to "make the current
  config the default", update **both** `Settings.cs` defaults **and** `dist/settings.json`, and
  update both READMEs.
- Docs: `README.md` (English, default) and `README.zh-CN.md` (Chinese) — keep the mapping tables,
  settings window description, JSON sample and action-string table in sync when behavior changes.
- Current default layout (v1.2.0-dev): A/Cross=left click, B/Circle=mouse back, X/Square=mouse
  forward, Y/Triangle=right click, RT/R2=Enter, L1 tap=Alt+Tab / hold(500ms)=task switcher,
  R1=Ctrl+Tab, L2=modifier (L2+Cross=Win, L2+Circle=Shift+2, L2+Square=region screenshot,
  L2+Triangle=Ctrl+F4), L3=Ctrl+C, R3=Ctrl+V, Create=Esc, Options=Backspace(repeat), D-Pad arrows
  (repeat), touchpad press=voice input (Win+H), unmodified touchpad swipes: up=maximize/restore,
  down=minimize, left=Win+Left, right=Win+Right; L2+touchpad down=Alt+F4; L3+R3 chord=
  single-monitor screenshot to clipboard.

## Conventions / gotchas

- .NET 8 (`net8.0-windows`, `UseWindowsForms`), implicit usings, nullable enabled.
- `.mcp.json` (local MCP token) and `dist/`, `bin/`, `obj/`, `probe/*.txt`, `debug.log` are
  git-ignored — never commit secrets.
- GUI text must go through `Localization.T(zh, en)`; layouts are sized for both languages
  (`English` flag in `SettingsForm`).
- Rebuilding the UI on language switch uses `RebuildForLanguage()` — any new controls must be
  re-created inside `BuildUi()` and repopulated in `PopulateFromSettings()`.
- Hardware-dependent behavior (DualSense swipes/resistance, controller buttons) can only be
  verified with a connected controller; verify what you can via `--settings` screenshots or the
  `probe/` tool. Win+PrtSc / Win+Left style combos work through `KeyCombo` + `SendInput`.

## Release process

1. Bump `<Version>` / `<FileVersion>` in `ControllerMouse.csproj`.
2. Add `.github/release-notes/vX.Y.Z.md` (the workflow uses it as the release body).
3. Commit, then `git tag -a vX.Y.Z -m "..."` and `git push && git push origin vX.Y.Z`.
4. GitHub Actions (`.github/workflows/release.yml`) builds the single-file exe and creates/updates
   the GitHub Release with `ControllerMouse.exe` attached.

Versioning: new features → minor bump (1.2.0), bug fixes → patch (1.1.1).

using System.Runtime.InteropServices;

namespace ControllerMouse;

/// <summary>Injects mouse and keyboard events through SendInput.</summary>
internal static class MouseInput
{
    private const uint INPUT_MOUSE = 0;
    private const uint INPUT_KEYBOARD = 1;

    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
    private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
    private const uint MOUSEEVENTF_XDOWN = 0x0080;
    private const uint MOUSEEVENTF_XUP = 0x0100;
    private const uint MOUSEEVENTF_WHEEL = 0x0800;

    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;

    public const int WHEEL_DELTA = 120;

    /// <summary>XButton1: the "Back" side button on most mice / browsers.</summary>
    public const uint XBUTTON1 = 0x0001;

    /// <summary>XButton2: the "Forward" side button.</summary>
    public const uint XBUTTON2 = 0x0002;

    // Virtual-key codes.
    public const ushort VK_LMENU = 0xA4; // left Alt
    public const ushort VK_TAB = 0x09;
    public const ushort VK_ESCAPE = 0x1B;
    public const ushort VK_RETURN = 0x0D;
    public const ushort VK_BACK = 0x08;
    public const ushort VK_LWIN = 0x5B; // left Windows key
    public const ushort VK_H = 0x48;
    public const ushort VK_CONTROL = 0x11;
    public const ushort VK_C = 0x43;
    public const ushort VK_V = 0x56;
    public const ushort VK_LEFT = 0x25;
    public const ushort VK_UP = 0x26;
    public const ushort VK_RIGHT = 0x27;
    public const ushort VK_DOWN = 0x28;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public INPUTUNION u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct INPUTUNION
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private static void SendMouse(int dx, int dy, uint mouseData, uint flags)
    {
        var input = new INPUT
        {
            type = INPUT_MOUSE,
            u = new INPUTUNION
            {
                mi = new MOUSEINPUT
                {
                    dx = dx,
                    dy = dy,
                    mouseData = mouseData,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                },
            },
        };
        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
    }

    private static void SendKey(ushort vk, bool down, bool extended = false)
    {
        uint flags = down ? 0u : KEYEVENTF_KEYUP;
        if (extended)
        {
            // Arrow keys etc. must carry the extended-key flag, otherwise the system
            // treats them as numpad keys (the Alt+Tab switcher then ignores Up/Down).
            flags |= KEYEVENTF_EXTENDEDKEY;
        }

        var input = new INPUT
        {
            type = INPUT_KEYBOARD,
            u = new INPUTUNION
            {
                ki = new KEYBDINPUT
                {
                    wVk = vk,
                    wScan = (ushort)MapVirtualKey(vk, 0),
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero,
                },
            },
        };
        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
    }

    public static void MoveBy(int dx, int dy) => SendMouse(dx, dy, 0, MOUSEEVENTF_MOVE);
    public static void LeftDown() => SendMouse(0, 0, 0, MOUSEEVENTF_LEFTDOWN);
    public static void LeftUp() => SendMouse(0, 0, 0, MOUSEEVENTF_LEFTUP);
    public static void RightDown() => SendMouse(0, 0, 0, MOUSEEVENTF_RIGHTDOWN);
    public static void RightUp() => SendMouse(0, 0, 0, MOUSEEVENTF_RIGHTUP);
    public static void MiddleDown() => SendMouse(0, 0, 0, MOUSEEVENTF_MIDDLEDOWN);
    public static void MiddleUp() => SendMouse(0, 0, 0, MOUSEEVENTF_MIDDLEUP);
    public static void XButtonDown(uint xButton) => SendMouse(0, 0, xButton, MOUSEEVENTF_XDOWN);
    public static void XButtonUp(uint xButton) => SendMouse(0, 0, xButton, MOUSEEVENTF_XUP);
    public static void Wheel(int delta) => SendMouse(0, 0, unchecked((uint)delta), MOUSEEVENTF_WHEEL);

    public static void KeyDown(ushort vk) => SendKey(vk, true);
    public static void KeyUp(ushort vk) => SendKey(vk, false);
    public static void TapKey(ushort vk, bool extended = false)
    {
        SendKey(vk, true, extended);
        SendKey(vk, false, extended);
    }

    /// <summary>Sends Win+H, which toggles Windows voice typing (speech-to-text).</summary>
    public static void TapVoiceTyping()
    {
        KeyDown(VK_LWIN);
        TapKey(VK_H);
        KeyUp(VK_LWIN);
    }

    /// <summary>Sends Ctrl+Tab (switch to the next tab in browsers, editors, etc.).</summary>
    public static void TapNextTab()
    {
        KeyDown(VK_CONTROL);
        TapKey(VK_TAB);
        KeyUp(VK_CONTROL);
    }

    /// <summary>Sends a quick Alt+Tab tap (switch straight to the previous window).</summary>
    public static void TapAltTab()
    {
        KeyDown(VK_LMENU);
        TapKey(VK_TAB);
        KeyUp(VK_LMENU);
    }

    /// <summary>Sends Ctrl+C (copy).</summary>
    public static void TapCopy()
    {
        KeyDown(VK_CONTROL);
        TapKey(VK_C);
        KeyUp(VK_CONTROL);
    }

    /// <summary>Sends Ctrl+V (paste).</summary>
    public static void TapPaste()
    {
        KeyDown(VK_CONTROL);
        TapKey(VK_V);
        KeyUp(VK_CONTROL);
    }

    /// <summary>Sends an arbitrary key or shortcut combo such as "Enter", "Ctrl+C", "Alt+F4".</summary>
    public static void TapCombo(string combo)
    {
        if (!KeyCombo.TryParse(combo, out var parsed, out _))
        {
            return;
        }

        foreach (var mod in parsed.Modifiers)
        {
            SendKey(mod, true);
        }
        SendKey(parsed.KeyVk, true, parsed.KeyExtended);
        SendKey(parsed.KeyVk, false, parsed.KeyExtended);
        for (int i = parsed.Modifiers.Count - 1; i >= 0; i--)
        {
            SendKey(parsed.Modifiers[i], false);
        }
    }

    public static void MouseDown(string mouseAction)
    {
        switch (mouseAction)
        {
            case Actions.MouseLeft: LeftDown(); break;
            case Actions.MouseRight: RightDown(); break;
            case Actions.MouseMiddle: MiddleDown(); break;
            case Actions.MouseBack: XButtonDown(XBUTTON1); break;
            case Actions.MouseForward: XButtonDown(XBUTTON2); break;
        }
    }

    public static void MouseUp(string mouseAction)
    {
        switch (mouseAction)
        {
            case Actions.MouseLeft: LeftUp(); break;
            case Actions.MouseRight: RightUp(); break;
            case Actions.MouseMiddle: MiddleUp(); break;
            case Actions.MouseBack: XButtonUp(XBUTTON1); break;
            case Actions.MouseForward: XButtonUp(XBUTTON2); break;
        }
    }
}

using System.Runtime.InteropServices;

namespace ControllerMouse;

/// <summary>Injects mouse events through SendInput.</summary>
internal static class MouseInput
{
    private const uint INPUT_MOUSE = 0;
    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    private const uint MOUSEEVENTF_XDOWN = 0x0080;
    private const uint MOUSEEVENTF_XUP = 0x0100;
    private const uint MOUSEEVENTF_WHEEL = 0x0800;

    public const int WHEEL_DELTA = 120;

    /// <summary>XButton1: the "Back" side button on most mice / browsers.</summary>
    public const uint XBUTTON1 = 0x0001;

    /// <summary>XButton2: the "Forward" side button.</summary>
    public const uint XBUTTON2 = 0x0002;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public MOUSEINPUT mi;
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

    private static void Send(int dx, int dy, uint mouseData, uint flags)
    {
        var input = new INPUT
        {
            type = INPUT_MOUSE,
            mi = new MOUSEINPUT
            {
                dx = dx,
                dy = dy,
                mouseData = mouseData,
                dwFlags = flags,
                time = 0,
                dwExtraInfo = IntPtr.Zero,
            },
        };
        SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>());
    }

    public static void MoveBy(int dx, int dy) => Send(dx, dy, 0, MOUSEEVENTF_MOVE);
    public static void LeftDown() => Send(0, 0, 0, MOUSEEVENTF_LEFTDOWN);
    public static void LeftUp() => Send(0, 0, 0, MOUSEEVENTF_LEFTUP);
    public static void RightDown() => Send(0, 0, 0, MOUSEEVENTF_RIGHTDOWN);
    public static void RightUp() => Send(0, 0, 0, MOUSEEVENTF_RIGHTUP);
    public static void XButtonDown(uint xButton) => Send(0, 0, xButton, MOUSEEVENTF_XDOWN);
    public static void XButtonUp(uint xButton) => Send(0, 0, xButton, MOUSEEVENTF_XUP);
    public static void Wheel(int delta) => Send(0, 0, unchecked((uint)delta), MOUSEEVENTF_WHEEL);
}

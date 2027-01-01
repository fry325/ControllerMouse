using System.Runtime.InteropServices;

namespace ControllerMouse;

/// <summary>Maximize / restore / minimize the current foreground window via Win32.</summary>
internal static class WindowControl
{
    private const int SW_MAXIMIZE = 3;
    private const int SW_MINIMIZE = 6;
    private const int SW_RESTORE = 9;

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    /// <summary>Maximize the foreground window, or restore it if it is already maximized.</summary>
    public static void ToggleMaximizeRestore()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero)
        {
            return;
        }
        ShowWindow(hwnd, IsZoomed(hwnd) ? SW_RESTORE : SW_MAXIMIZE);
    }

    public static void Minimize()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd != IntPtr.Zero)
        {
            ShowWindow(hwnd, SW_MINIMIZE);
        }
    }
}

namespace ControllerMouse;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(true, @"Local\ControllerMouse.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        var tray = new TrayApp();
        if (args.Contains("--settings"))
        {
            tray.ShowSettings();
        }
        Application.Run(tray);
    }
}

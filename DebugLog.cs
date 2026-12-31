namespace ControllerMouse;

/// <summary>Optional diagnostic log next to the exe; only written when Settings.DebugLog is true.</summary>
internal static class DebugLog
{
    public static bool Enabled { get; set; }

    private static readonly object Sync = new();
    private static readonly string Path = System.IO.Path.Combine(AppContext.BaseDirectory, "debug.log");

    public static void Write(string message)
    {
        if (!Enabled)
        {
            return;
        }
        try
        {
            lock (Sync)
            {
                File.AppendAllText(Path, $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // logging must never break input handling
        }
    }
}

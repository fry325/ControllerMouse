using System.Drawing;
using System.Drawing.Imaging;

namespace ControllerMouse;

/// <summary>
/// Captures the monitor under the mouse cursor and saves it as a PNG in the same
/// "Pictures\Screenshots" folder Windows uses for Win+PrtSc screenshots.
/// </summary>
internal static class ScreenshotService
{
    public static string? CaptureMonitorUnderCursor()
    {
        try
        {
            Rectangle bounds = Screen.FromPoint(Cursor.Position).Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return null;
            }

            using var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }

            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Screenshots");
            Directory.CreateDirectory(dir);

            string stamp = DateTime.Now.ToString("yyyy-MM-dd HHmmss");
            string path = Path.Combine(dir, $"屏幕截图 {stamp}.png");
            int n = 1;
            while (File.Exists(path))
            {
                n++;
                path = Path.Combine(dir, $"屏幕截图 {stamp} ({n}).png");
            }

            bmp.Save(path, ImageFormat.Png);
            DebugLog.Write($"screenshot saved: {path} ({bounds.Width}x{bounds.Height})");
            return path;
        }
        catch (Exception ex)
        {
            DebugLog.Write("screenshot failed: " + ex.Message);
            return null;
        }
    }
}

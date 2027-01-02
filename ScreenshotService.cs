using System.Drawing;
using System.Drawing.Imaging;

namespace ControllerMouse;

/// <summary>
/// Captures the monitor under the mouse cursor (GDI CopyFromScreen) and puts the image
/// on the clipboard, so it can be pasted anywhere with Ctrl+V.
/// </summary>
internal static class ScreenshotService
{
    public static bool CaptureMonitorUnderCursor()
    {
        try
        {
            Rectangle bounds = Screen.FromPoint(Cursor.Position).Bounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return false;
            }

            using var bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }

            // Clipboard requires an STA thread; the mapping engine runs on a worker thread,
            // so hand the image over to a short-lived STA thread with a few retries.
            bool ok = false;
            var t = new Thread(() =>
            {
                for (int attempt = 0; attempt < 5 && !ok; attempt++)
                {
                    try
                    {
                        Clipboard.SetDataObject(bmp, true);
                        ok = true;
                    }
                    catch
                    {
                        Thread.Sleep(60);
                    }
                }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.IsBackground = true;
            t.Start();
            t.Join(1500);

            DebugLog.Write(ok
                ? $"screenshot to clipboard: {bounds.Width}x{bounds.Height}"
                : "screenshot to clipboard failed");
            return ok;
        }
        catch (Exception ex)
        {
            DebugLog.Write("screenshot failed: " + ex.Message);
            return false;
        }
    }
}

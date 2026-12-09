using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace ScreenAI.Services;

public class ScreenCaptureService
{
    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private const int SM_XVIRTUALSCREEN = 76;
    private const int SM_YVIRTUALSCREEN = 77;
    private const int SM_CXVIRTUALSCREEN = 78;
    private const int SM_CYVIRTUALSCREEN = 79;

    public byte[] CaptureScreenPng(string mode = "Primary")
    {
        int left;
        int top;
        int width;
        int height;

        if (string.Equals(mode, "AllScreens", StringComparison.OrdinalIgnoreCase))
        {
            left = GetSystemMetrics(SM_XVIRTUALSCREEN);
            top = GetSystemMetrics(SM_YVIRTUALSCREEN);
            width = Math.Max(1, GetSystemMetrics(SM_CXVIRTUALSCREEN));
            height = Math.Max(1, GetSystemMetrics(SM_CYVIRTUALSCREEN));
        }
        else
        {
            left = 0;
            top = 0;
            width = Math.Max(1, (int)Math.Round(SystemParameters.PrimaryScreenWidth));
            height = Math.Max(1, (int)Math.Round(SystemParameters.PrimaryScreenHeight));
        }

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(left, top, 0, 0, new System.Drawing.Size(width, height), CopyPixelOperation.SourceCopy);
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}

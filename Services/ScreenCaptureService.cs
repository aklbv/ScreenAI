using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ScreenAI.Models;

namespace ScreenAI.Services;

public sealed class ScreenCaptureService
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetSystemMetrics(int nIndex);

    private const int SmXvirtualscreen = 76;
    private const int SmYvirtualscreen = 77;
    private const int SmCxvirtualscreen = 78;
    private const int SmCyvirtualscreen = 79;

    public static IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var list = new List<MonitorInfo>();
        var screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            var s = screens[i];
            list.Add(new MonitorInfo
            {
                Index = i,
                DeviceName = s.DeviceName,
                DisplayName = s.Primary
                    ? $"Монитор {i + 1} (Основной) — {s.Bounds.Width}×{s.Bounds.Height}"
                    : $"Монитор {i + 1} — {s.Bounds.Width}×{s.Bounds.Height}",
                Bounds = s.Bounds
            });
        }
        return list;
    }

    public byte[] CaptureJpegBytes(int selectedMonitorIndex, int maxWidth = 1600, long jpegQuality = 80)
    {
        Rectangle bounds = GetCaptureBounds(selectedMonitorIndex);
        if (bounds.Width <= 0 || bounds.Height <= 0)
            throw new InvalidOperationException("Некорректные размеры области захвата экрана.");

        using var rawBitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using (var gfx = Graphics.FromImage(rawBitmap))
        {
            gfx.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }

        Bitmap targetBitmap = rawBitmap;
        Bitmap? resizedBitmap = null;

        try
        {
            if (rawBitmap.Width > maxWidth)
            {
                double ratio = (double)maxWidth / rawBitmap.Width;
                int newHeight = Math.Max(1, (int)Math.Round(rawBitmap.Height * ratio));
                resizedBitmap = new Bitmap(maxWidth, newHeight, PixelFormat.Format24bppRgb);
                using var resizeGfx = Graphics.FromImage(resizedBitmap);
                resizeGfx.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                resizeGfx.DrawImage(rawBitmap, 0, 0, maxWidth, newHeight);
                targetBitmap = resizedBitmap;
            }

            ImageCodecInfo jpegCodec = ImageCodecInfo.GetImageEncoders()
                .First(c => c.MimeType.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase));

            using var encoderParams = new EncoderParameters(1);
            encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, jpegQuality);

            using var ms = new MemoryStream();
            targetBitmap.Save(ms, jpegCodec, encoderParams);
            return ms.ToArray();
        }
        finally
        {
            resizedBitmap?.Dispose();
        }
    }

    private static Rectangle GetCaptureBounds(int selectedMonitorIndex)
    {
        if (selectedMonitorIndex >= 0)
        {
            var screens = Screen.AllScreens;
            if (selectedMonitorIndex < screens.Length)
                return screens[selectedMonitorIndex].Bounds;
        }

        int left = GetSystemMetrics(SmXvirtualscreen);
        int top = GetSystemMetrics(SmYvirtualscreen);
        int width = GetSystemMetrics(SmCxvirtualscreen);
        int height = GetSystemMetrics(SmCyvirtualscreen);

        if (width > 0 && height > 0)
            return new Rectangle(left, top, width, height);

        return SystemInformation.VirtualScreen;
    }
}

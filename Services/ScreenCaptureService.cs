using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using ScreenAI.Models;

namespace ScreenAI.Services;

public class ScreenCaptureService
{
    private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    private const uint MONITORINFOF_PRIMARY = 1;

    public List<MonitorInfo> GetMonitors()
    {
        var result = new List<MonitorInfo>();
        int index = 0;

        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr _, ref RECT _, IntPtr _) =>
        {
            var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
            if (GetMonitorInfo(hMon, ref info))
            {
                bool isPrimary = (info.dwFlags & MONITORINFOF_PRIMARY) != 0;
                int width = Math.Max(1, info.rcMonitor.Right - info.rcMonitor.Left);
                int height = Math.Max(1, info.rcMonitor.Bottom - info.rcMonitor.Top);
                string title = isPrimary ? $"Экран {index + 1} (Основной)" : $"Экран {index + 1}";
                result.Add(new MonitorInfo
                {
                    Index = index,
                    Name = title,
                    Left = info.rcMonitor.Left,
                    Top = info.rcMonitor.Top,
                    Width = width,
                    Height = height,
                    IsPrimary = isPrimary
                });
                index++;
            }
            return true;
        }, IntPtr.Zero);

        if (result.Count == 0)
        {
            int w = Math.Max(1, (int)Math.Round(SystemParameters.PrimaryScreenWidth));
            int h = Math.Max(1, (int)Math.Round(SystemParameters.PrimaryScreenHeight));
            result.Add(new MonitorInfo
            {
                Index = 0,
                Name = "Экран 1 (Основной)",
                Left = 0,
                Top = 0,
                Width = w,
                Height = h,
                IsPrimary = true
            });
        }

        return result;
    }

    public byte[] CaptureJpegBytes(int monitorIndex = 0, long quality = 80L)
    {
        var monitors = GetMonitors();
        var monitor = monitors.FirstOrDefault(m => m.Index == monitorIndex) ?? monitors.First();

        int left = monitor.Left;
        int top = monitor.Top;
        int width = Math.Max(1, monitor.Width);
        int height = Math.Max(1, monitor.Height);

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(left, top, 0, 0, new System.Drawing.Size(width, height), CopyPixelOperation.SourceCopy);
        }

        var jpegEncoder = ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var stream = new MemoryStream();

        if (jpegEncoder is not null)
        {
            using var encoderParams = new EncoderParameters(1);
            encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, Math.Clamp(quality, 1L, 100L));
            bitmap.Save(stream, jpegEncoder, encoderParams);
        }
        else
        {
            bitmap.Save(stream, ImageFormat.Jpeg);
        }

        return stream.ToArray();
    }
}

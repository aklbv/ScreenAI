using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace ScreenAI.Services;

public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int IdScan = 9001;
    private const int IdHide = 9002;
    private const uint ModNorepeat = 0x4000;

    private readonly IntPtr _hwnd;
    private readonly HwndSource _source;

    public event Action? ScanPressed;
    public event Action? HidePressed;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public HotkeyService(IntPtr hwnd)
    {
        _hwnd = hwnd;
        _source = HwndSource.FromHwnd(_hwnd) ?? throw new InvalidOperationException("Не удалось получить HwndSource.");
        _source.AddHook(WndProc);
    }

    public (bool scanOk, bool hideOk) RegisterHotkeys(int scanVk, int hideVk)
    {
        UnregisterAll();
        bool scanOk = RegisterHotKey(_hwnd, IdScan, ModNorepeat, (uint)scanVk);
        bool hideOk = RegisterHotKey(_hwnd, IdHide, ModNorepeat, (uint)hideVk);
        return (scanOk, hideOk);
    }

    public void UnregisterAll()
    {
        UnregisterHotKey(_hwnd, IdScan);
        UnregisterHotKey(_hwnd, IdHide);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey)
        {
            int id = wParam.ToInt32();
            if (id == IdScan)
            {
                handled = true;
                ScanPressed?.Invoke();
            }
            else if (id == IdHide)
            {
                handled = true;
                HidePressed?.Invoke();
            }
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _source.RemoveHook(WndProc);
    }
}

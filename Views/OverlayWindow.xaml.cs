using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace ScreenAI.Views;

public partial class OverlayWindow : Window
{
    private const int GwlExstyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolwindow = 0x00000080;
    private bool _isClickThrough;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    public OverlayWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyWindowStyles();
    }

    public void ShowAnalyzing()
    {
        SetClickThrough(false);
        ClickThroughToggle.IsChecked = false;
        StatusText.Text = "Анализирую экран…";
        ResultTextBox.Text = "Отправляю снимок экрана в Gemini…";
        if (!IsVisible) Show();
        Topmost = true;
    }

    public void ShowResult(string text)
    {
        StatusText.Text = "ScreenAI — Ответ";
        ResultTextBox.Text = text;
        if (!IsVisible) Show();
        Topmost = true;
    }

    public void ShowError(string message)
    {
        SetClickThrough(false);
        ClickThroughToggle.IsChecked = false;
        StatusText.Text = "ScreenAI — Ошибка";
        ResultTextBox.Text = message;
        if (!IsVisible) Show();
        Topmost = true;
    }

    public void HideOverlay() => Hide();

    public void SetClickThrough(bool enable)
    {
        _isClickThrough = enable;
        ClickThroughToggle.IsChecked = enable;
        ApplyWindowStyles();
    }

    private void ApplyWindowStyles()
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        int exStyle = GetWindowLong(hwnd, GwlExstyle);
        exStyle |= WsExToolwindow;
        if (_isClickThrough) exStyle |= WsExTransparent;
        else exStyle &= ~WsExTransparent;
        SetWindowLong(hwnd, GwlExstyle, exStyle);
    }

    private void ClickThroughToggle_Changed(object sender, RoutedEventArgs e)
    {
        _isClickThrough = ClickThroughToggle.IsChecked == true;
        ApplyWindowStyles();
    }

    private void HideButton_Click(object sender, RoutedEventArgs e) => HideOverlay();

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_isClickThrough && e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }
}

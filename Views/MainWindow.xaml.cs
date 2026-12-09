using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using ScreenAI.Models;
using ScreenAI.Services;

namespace ScreenAI.Views;

public partial class MainWindow : Window
{
    private readonly SettingsService _settingsService;
    private readonly ScreenCaptureService _captureService = new();
    private readonly GeminiService _geminiService = new();
    private readonly OverlayWindow _overlayWindow = new();

    private AppSettings _settings;
    private HotkeyService? _hotkeyService;
    private CancellationTokenSource? _currentScanCts;
    private bool _isAnalyzing;
    private bool _isInitialized;

    public MainWindow(bool isPortable)
    {
        InitializeComponent();
        _settingsService = new SettingsService(isPortable);
        _settings = _settingsService.Load();
        LoadMonitors();
        ApplySettingsToUi();
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        _hotkeyService = new HotkeyService(hwnd);
        _hotkeyService.ScanPressed += OnScanHotkeyPressed;
        _hotkeyService.HidePressed += OnHideHotkeyPressed;
        RegisterConfiguredHotkeys();
        _isInitialized = true;

        string plainKey = SettingsService.UnprotectApiKey(_settings.EncryptedApiKey);
        if (!string.IsNullOrWhiteSpace(plainKey))
            _ = ConnectAndVerifyAsync(plainKey, GetSelectedModel());
    }

    private void LoadMonitors()
    {
        var monitors = ScreenCaptureService.GetMonitors();
        MonitorComboBox.Items.Clear();
        MonitorComboBox.Items.Add(new MonitorInfo { Index = -1, DisplayName = "Все мониторы (виртуальный экран)" });
        foreach (var m in monitors) MonitorComboBox.Items.Add(m);

        int targetIdx = _settings.SelectedMonitorIndex;
        MonitorComboBox.SelectedIndex = 0;
        for (int i = 0; i < MonitorComboBox.Items.Count; i++)
        {
            if (MonitorComboBox.Items[i] is MonitorInfo mi && mi.Index == targetIdx)
            {
                MonitorComboBox.SelectedIndex = i;
                break;
            }
        }
    }

    private void ApplySettingsToUi()
    {
        ApiKeyBox.Password = SettingsService.UnprotectApiKey(_settings.EncryptedApiKey);
        foreach (ComboBoxItem item in ModelComboBox.Items)
        {
            if (string.Equals(item.Content?.ToString(), _settings.ModelName, StringComparison.OrdinalIgnoreCase))
            {
                ModelComboBox.SelectedItem = item;
                break;
            }
        }
        SelectComboByTag(ScanKeyComboBox, _settings.ScanVirtualKey);
        SelectComboByTag(HideKeyComboBox, _settings.HideVirtualKey);
        ClickThroughCheckBox.IsChecked = _settings.ClickThroughByDefault;
        StartupCheckBox.IsChecked = _settings.RunOnStartup;

        if (!double.IsNaN(_settings.OverlayLeft)) _overlayWindow.Left = _settings.OverlayLeft;
        if (!double.IsNaN(_settings.OverlayTop)) _overlayWindow.Top = _settings.OverlayTop;
        if (_settings.OverlayWidth >= _overlayWindow.MinWidth) _overlayWindow.Width = _settings.OverlayWidth;
        if (_settings.OverlayHeight >= _overlayWindow.MinHeight) _overlayWindow.Height = _settings.OverlayHeight;
    }

    private static void SelectComboByTag(ComboBox box, int vk)
    {
        foreach (ComboBoxItem item in box.Items)
        {
            if (item.Tag != null && int.TryParse(item.Tag.ToString(), out int tagVk) && tagVk == vk)
            {
                box.SelectedItem = item;
                return;
            }
        }
    }

    private static int GetSelectedTagInt(ComboBox box, int fallback) =>
        box.SelectedItem is ComboBoxItem item && item.Tag != null && int.TryParse(item.Tag.ToString(), out int vk) ? vk : fallback;

    private string GetSelectedModel() => (ModelComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "gemini-2.5-flash";
    private int GetSelectedMonitorIndex() => (MonitorComboBox.SelectedItem as MonitorInfo)?.Index ?? -1;

    private void RegisterConfiguredHotkeys()
    {
        if (_hotkeyService is null) return;
        var (scanOk, hideOk) = _hotkeyService.RegisterHotkeys(GetSelectedTagInt(ScanKeyComboBox, 0x78), GetSelectedTagInt(HideKeyComboBox, 0x79));
        if (!scanOk || !hideOk)
            InfoText.Text = "Внимание: одна или обе горячие клавиши уже заняты другим приложением.";
    }

    private void HotkeySelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized) RegisterConfiguredHotkeys();
    }

    private async void ConnectButton_Click(object sender, RoutedEventArgs e) =>
        await ConnectAndVerifyAsync(ApiKeyBox.Password, GetSelectedModel());

    private async Task ConnectAndVerifyAsync(string apiKey, string model)
    {
        ConnectButton.IsEnabled = false;
        StatusLabel.Text = "Проверка...";
        StatusLabel.Foreground = System.Windows.Media.Brushes.Fuchsia;

        var (ok, message) = await _geminiService.ValidateKeyAsync(apiKey, model);
        if (ok)
        {
            StatusLabel.Text = "Подключено";
            StatusLabel.Foreground = System.Windows.Media.Brushes.LightGreen;
            _settings.EncryptedApiKey = SettingsService.ProtectApiKey(apiKey);
            _settings.ModelName = model;
            _settingsService.Save(_settings);
            InfoText.Text = message;
        }
        else
        {
            StatusLabel.Text = "Ошибка ключа";
            StatusLabel.Foreground = System.Windows.Media.Brushes.Salmon;
            InfoText.Text = message;
        }
        ConnectButton.IsEnabled = true;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.EncryptedApiKey = !string.IsNullOrWhiteSpace(ApiKeyBox.Password)
            ? SettingsService.ProtectApiKey(ApiKeyBox.Password) : string.Empty;
        _settings.ModelName = GetSelectedModel();
        _settings.SelectedMonitorIndex = GetSelectedMonitorIndex();
        _settings.ScanVirtualKey = GetSelectedTagInt(ScanKeyComboBox, 0x78);
        _settings.HideVirtualKey = GetSelectedTagInt(HideKeyComboBox, 0x79);
        _settings.ClickThroughByDefault = ClickThroughCheckBox.IsChecked == true;
        _settings.RunOnStartup = StartupCheckBox.IsChecked == true;

        _settingsService.Save(_settings);
        RegisterConfiguredHotkeys();
        InfoText.Text = "Настройки сохранены.";
    }

    private void TestCaptureButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            byte[] jpeg = _captureService.CaptureJpegBytes(GetSelectedMonitorIndex());
            InfoText.Text = $"Захват в памяти успешен: {jpeg.Length / 1024} КБ (JPEG), файл на диск не сохранялся.";
        }
        catch (Exception ex)
        {
            InfoText.Text = $"Ошибка захвата экрана: {ex.Message}";
        }
    }

    private async void OnScanHotkeyPressed()
    {
        if (_isAnalyzing)
        {
            _overlayWindow.ShowAnalyzing();
            return;
        }

        _isAnalyzing = true;
        _currentScanCts?.Cancel();
        _currentScanCts = new CancellationTokenSource();
        var ct = _currentScanCts.Token;
        _overlayWindow.ShowAnalyzing();

        try
        {
            int monitorIdx = GetSelectedMonitorIndex();
            byte[] jpegBytes = await Task.Run(() => _captureService.CaptureJpegBytes(monitorIdx), ct);

            string apiKey = !string.IsNullOrWhiteSpace(ApiKeyBox.Password)
                ? ApiKeyBox.Password.Trim()
                : SettingsService.UnprotectApiKey(_settings.EncryptedApiKey);

            string answer = await _geminiService.AnalyzeScreenAsync(apiKey, GetSelectedModel(), jpegBytes, ct);
            _overlayWindow.ShowResult(answer);
            if (_settings.ClickThroughByDefault) _overlayWindow.SetClickThrough(true);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { _overlayWindow.ShowError(ex.Message); }
        finally { _isAnalyzing = false; }
    }

    private void OnHideHotkeyPressed() => _overlayWindow.HideOverlay();

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _settings.OverlayLeft = _overlayWindow.Left;
        _settings.OverlayTop = _overlayWindow.Top;
        _settings.OverlayWidth = _overlayWindow.Width;
        _settings.OverlayHeight = _overlayWindow.Height;
        _settingsService.Save(_settings);
        _currentScanCts?.Cancel();
        _hotkeyService?.Dispose();
        _overlayWindow.Close();
    }
}

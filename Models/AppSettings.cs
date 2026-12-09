namespace ScreenAI.Models;

public sealed class AppSettings
{
    public string EncryptedApiKey { get; set; } = string.Empty;
    public string ModelName { get; set; } = "gemini-2.5-flash";
    public int ScanVirtualKey { get; set; } = 0x78;
    public int HideVirtualKey { get; set; } = 0x79;
    public int SelectedMonitorIndex { get; set; } = -1;
    public bool ClickThroughByDefault { get; set; } = false;
    public double OverlayLeft { get; set; } = double.NaN;
    public double OverlayTop { get; set; } = double.NaN;
    public double OverlayWidth { get; set; } = 440;
    public double OverlayHeight { get; set; } = 320;
    public bool RunOnStartup { get; set; } = false;
}

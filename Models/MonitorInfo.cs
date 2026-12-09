using System.Drawing;

namespace ScreenAI.Models;

public sealed class MonitorInfo
{
    public int Index { get; init; }
    public string DeviceName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public Rectangle Bounds { get; init; }
}

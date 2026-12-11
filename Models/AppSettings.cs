namespace MMD.Models;

public class MonitorProfile
{
    public bool IsSelected { get; set; }
    public int DimLevel { get; set; } = 50;
}

public class AppSettings
{
    public int MasterDimLevel { get; set; } = 50;
    public bool LinkMonitorDimLevels { get; set; } = false;
    public int WarmTintLevel { get; set; } = 0;
    public int FadeDurationMs { get; set; } = 200;
    public bool MinimizeToTrayOnClose { get; set; } = false;
    public string ThemeMode { get; set; } = "FluentDark"; // "FluentDark" or "RetroDos"
    public uint HotkeyModifiers { get; set; } = 0x0002; // MOD_CONTROL
    public uint HotkeyVirtualKey { get; set; } = 0x28; // VK_DOWN
    public Dictionary<string, MonitorProfile> MonitorProfiles { get; set; } = new();
}

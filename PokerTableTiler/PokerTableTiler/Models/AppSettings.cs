using System.Collections.ObjectModel;

namespace PokerTableTiler.Models;

public enum OverflowBehavior
{
    LeaveExtraWindows,
    ReuseSlotsFromStart
}

public sealed class HotkeySettings
{
    public bool TileAllEnabled { get; set; } = true;
}

public sealed class WindowBounds
{
    public double Left { get; set; } = 100;
    public double Top { get; set; } = 100;
    public double Width { get; set; } = 1120;
    public double Height { get; set; } = 720;
}

public sealed class AppSettings
{
    public ObservableCollection<string> AllowedProcesses { get; set; } = new()
    {
        "PokerStars.exe",
        "AmericasCardroom.exe",
        "BlackChipPoker.exe",
        "GGPoker.exe",
        "YAPoker.exe"
    };

    public string ActiveLayoutName { get; set; } = "Primary 2x2";
    public ObservableCollection<TableLayout> Layouts { get; set; } = new();
    public HotkeySettings Hotkeys { get; set; } = new();
    public OverflowBehavior OverflowBehavior { get; set; } = OverflowBehavior.LeaveExtraWindows;
    public string TableMonitor1DeviceName { get; set; } = string.Empty;
    public string TableMonitor2DeviceName { get; set; } = string.Empty;
    public string LobbyMonitorDeviceName { get; set; } = string.Empty;
    public bool AutoPlaceNewTables { get; set; } = false;
    public bool OverlaysEnabled { get; set; } = true;
    public bool SafeMode { get; set; } = true;
    public bool TestModeUseNotepad { get; set; } = false;
    public WindowBounds MainWindowBounds { get; set; } = new();
}

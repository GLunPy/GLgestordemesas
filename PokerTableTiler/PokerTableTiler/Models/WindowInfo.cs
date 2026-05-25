using System;

namespace PokerTableTiler.Models;

public sealed class WindowInfo
{
    public IntPtr Handle { get; init; }
    public string Title { get; init; } = string.Empty;
    public string ProcessName { get; init; } = string.Empty;
    public int ProcessId { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }
    public bool IsMinimized { get; init; }

    public string HandleHex => $"0x{Handle.ToInt64():X}";
    public string BoundsText => $"{X}, {Y}, {Width}x{Height}";
}

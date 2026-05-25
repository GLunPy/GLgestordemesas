namespace PokerTableTiler.Models;

public sealed class DisplayMonitor
{
    public string DeviceName { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public bool IsPrimary { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }

    public string BoundsText => $"{X}, {Y}, {Width}x{Height}";
}

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PokerTableTiler.Models;

public sealed class LayoutSlot : INotifyPropertyChanged
{
    private string _assignedWindow = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Index { get; set; }
    public string Monitor { get; set; } = "Primary";
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }

    public string AssignedWindow
    {
        get => _assignedWindow;
        set
        {
            if (_assignedWindow == value)
            {
                return;
            }

            _assignedWindow = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AssignedWindow)));
        }
    }
}

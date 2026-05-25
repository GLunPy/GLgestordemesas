using System.Collections.ObjectModel;

namespace PokerTableTiler.Models;

public sealed class TableLayout
{
    public string Name { get; set; } = "Primary 2x2";
    public ObservableCollection<LayoutSlot> Slots { get; set; } = new();
}

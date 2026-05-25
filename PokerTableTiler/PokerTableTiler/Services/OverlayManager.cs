using PokerTableTiler.Models;
using System;
using System.Collections.Generic;

namespace PokerTableTiler.Services;

public sealed class OverlayManager
{
    private readonly Dictionary<IntPtr, OverlayWindow> _overlays = new();

    public event EventHandler<string>? Log;

    public void ShowOrMove(IntPtr handle, LayoutSlot slot, string title)
    {
        if (!_overlays.TryGetValue(handle, out var overlay))
        {
            overlay = new OverlayWindow();
            overlay.MoveToSlot(slot);
            overlay.Show();
            _overlays[handle] = overlay;
            Log?.Invoke(this, $"Overlay created: {title} -> slot {slot.Index}.");
            return;
        }

        if ((int)overlay.Left != slot.X
            || (int)overlay.Top != slot.Y
            || (int)overlay.Width != slot.Width
            || (int)overlay.Height != slot.Height)
        {
            overlay.MoveToSlot(slot);
            Log?.Invoke(this, $"Overlay moved: {title} -> slot {slot.Index}.");
        }
    }

    public void Close(IntPtr handle, string title)
    {
        if (!_overlays.Remove(handle, out var overlay))
        {
            return;
        }

        overlay.Close();
        Log?.Invoke(this, $"Overlay closed: {title}.");
    }

    public void CloseAll()
    {
        foreach (var item in _overlays)
        {
            item.Value.Close();
        }

        _overlays.Clear();
        Log?.Invoke(this, "All overlays closed.");
    }
}

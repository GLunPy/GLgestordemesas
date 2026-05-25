using PokerTableTiler.Models;
using System;
using System.ComponentModel;

namespace PokerTableTiler.Services;

public sealed class WindowMover
{
    public bool IsWindowAlive(IntPtr handle) => handle != IntPtr.Zero && NativeMethods.IsWindow(handle);

    public void MoveToSlot(IntPtr handle, LayoutSlot slot)
    {
        if (handle == IntPtr.Zero)
        {
            throw new ArgumentException("Window handle is empty.", nameof(handle));
        }

        if (NativeMethods.IsIconic(handle))
        {
            NativeMethods.ShowWindow(handle, NativeMethods.SwRestore);
        }

        var moved = NativeMethods.SetWindowPos(
            handle,
            IntPtr.Zero,
            slot.X,
            slot.Y,
            slot.Width,
            slot.Height,
            NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);

        if (!moved)
        {
            throw new Win32Exception();
        }
    }

}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Interop;

namespace PokerTableTiler.Services;

public sealed class HotkeyManager : IDisposable
{
    public const int TileAllHotkeyId = 100;

    private readonly Dictionary<int, Action> _actions = new();
    private HwndSource? _source;
    private IntPtr _windowHandle;

    public event EventHandler<string>? RegistrationFailed;

    public void Attach(IntPtr windowHandle)
    {
        _windowHandle = windowHandle;
        _source = HwndSource.FromHwnd(windowHandle);
        _source?.AddHook(WndProc);
    }

    public void RegisterTileAll(Action action)
    {
        Register(TileAllHotkeyId, NativeMethods.ModControl | NativeMethods.ModAlt, (uint)System.Windows.Forms.Keys.T, action, "Ctrl+Alt+T");
    }

    public void UnregisterAll()
    {
        foreach (var id in _actions.Keys)
        {
            NativeMethods.UnregisterHotKey(_windowHandle, id);
        }

        _actions.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        _source?.RemoveHook(WndProc);
    }

    private void Register(int id, uint modifiers, uint key, Action action, string label)
    {
        if (_windowHandle == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.UnregisterHotKey(_windowHandle, id);
        if (!NativeMethods.RegisterHotKey(_windowHandle, id, modifiers, key))
        {
            RegistrationFailed?.Invoke(this, $"Could not register hotkey {label}: {new Win32Exception().Message}");
            return;
        }

        _actions[id] = action;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmHotkey && _actions.TryGetValue(wParam.ToInt32(), out var action))
        {
            action();
            handled = true;
        }

        return IntPtr.Zero;
    }
}

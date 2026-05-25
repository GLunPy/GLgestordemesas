using PokerTableTiler.Models;
using System;
using System.Windows;
using System.Windows.Interop;

namespace PokerTableTiler.Services;

public sealed class OverlayWindow : Window
{
    public OverlayWindow()
    {
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        ShowInTaskbar = false;
        Topmost = true;
        WindowStyle = WindowStyle.None;
        IsHitTestVisible = false;
        Content = new System.Windows.Controls.Border
        {
            BorderBrush = System.Windows.Media.Brushes.LimeGreen,
            BorderThickness = new Thickness(4),
            Background = System.Windows.Media.Brushes.Transparent
        };
    }

    public void MoveToSlot(LayoutSlot slot)
    {
        Left = slot.X;
        Top = slot.Y;
        Width = slot.Width;
        Height = slot.Height;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        // This style is applied only to GLun Table Tiler overlay windows.
        // It makes the border transparent to mouse input and prevents focus steals.
        var style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlExStyle).ToInt64();
        style |= NativeMethods.WsExTransparent | NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GwlExStyle, new IntPtr(style));
    }
}

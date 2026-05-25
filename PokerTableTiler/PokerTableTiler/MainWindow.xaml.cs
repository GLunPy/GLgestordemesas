using PokerTableTiler.Services;
using PokerTableTiler.ViewModels;
using System;
using System.Windows;
using System.Windows.Interop;

namespace PokerTableTiler;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();
    private readonly HotkeyManager _hotkeyManager = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;

        Left = _viewModel.Settings.MainWindowBounds.Left;
        Top = _viewModel.Settings.MainWindowBounds.Top;
        Width = _viewModel.Settings.MainWindowBounds.Width;
        Height = _viewModel.Settings.MainWindowBounds.Height;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _hotkeyManager.Attach(handle);
        _hotkeyManager.RegistrationFailed += (_, message) => _viewModel.ReportHotkeyRegistrationFailure(message);

        if (_viewModel.Settings.Hotkeys.TileAllEnabled)
        {
            _hotkeyManager.RegisterTileAll(_viewModel.TileTables);
        }
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _hotkeyManager.Dispose();
        _viewModel.Shutdown();

        if (WindowState == WindowState.Normal)
        {
            _viewModel.Settings.MainWindowBounds.Left = Left;
            _viewModel.Settings.MainWindowBounds.Top = Top;
            _viewModel.Settings.MainWindowBounds.Width = Width;
            _viewModel.Settings.MainWindowBounds.Height = Height;
        }

        _viewModel.SaveSettings();
    }
}

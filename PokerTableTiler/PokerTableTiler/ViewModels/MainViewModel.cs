using PokerTableTiler.Models;
using PokerTableTiler.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Threading;

namespace PokerTableTiler.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly WindowEnumerator _windowEnumerator;
    private readonly WindowMover _windowMover;
    private readonly LayoutManager _layoutManager;
    private readonly SettingsService _settingsService;
    private readonly OverlayManager _overlayManager;
    private readonly DispatcherTimer _autoPlaceTimer;
    private readonly Dictionary<IntPtr, TableAssignment> _assignments = new();
    private readonly HashSet<IntPtr> _seenTableHandles = new();
    private readonly HashSet<IntPtr> _loggedLobbyHandles = new();
    private readonly AppSettings _settings;
    private WindowInfo? _selectedWindow;
    private LayoutSlot? _selectedSlot;
    private string? _selectedProcessFilter;
    private DisplayMonitor? _selectedTableMonitor1;
    private DisplayMonitor? _selectedTableMonitor2;
    private DisplayMonitor? _selectedLobbyMonitor;
    private TableLayout? _activeLayout;
    private string _newProcessFilter = string.Empty;
    private string _statusText = "Ready.";

    public MainViewModel()
    {
        _layoutManager = new LayoutManager();
        _settingsService = new SettingsService(_layoutManager);
        _settings = _settingsService.Load();
        _windowEnumerator = new WindowEnumerator();
        _windowMover = new WindowMover();
        _overlayManager = new OverlayManager();
        _overlayManager.Log += (_, message) => AddLog(message);

        Windows = new ObservableCollection<WindowInfo>();
        LogEntries = new ObservableCollection<string>();
        Monitors = new ObservableCollection<DisplayMonitor>(_layoutManager.GetMonitors());
        ProcessFilters = _settings.AllowedProcesses;
        if (_settings.TestModeUseNotepad)
        {
            EnsureNotepadFilter(true);
        }

        SelectConfiguredMonitors();
        GenerateEightSlotLayout();
        LogDetectedMonitors();

        RefreshWindowsCommand = new RelayCommand(_ => RefreshWindows());
        TileTablesCommand = new RelayCommand(_ => TileTables());
        AddProcessFilterCommand = new RelayCommand(_ => AddProcessFilter());
        RemoveProcessFilterCommand = new RelayCommand(_ => RemoveProcessFilter(), _ => SelectedProcessFilter is not null);
        ApplyMonitorConfigCommand = new RelayCommand(_ => ApplyMonitorConfig());

        _autoPlaceTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _autoPlaceTimer.Tick += (_, _) => AutoPlaceTick();
        if (_settings.SafeMode)
        {
            _settings.AutoPlaceNewTables = false;
            _settings.OverlaysEnabled = false;
            AddLog("Safe Mode active: Auto Place and overlays are disabled.");
        }

        if (_settings.AutoPlaceNewTables && !_settings.SafeMode)
        {
            _autoPlaceTimer.Start();
        }

        RefreshWindows();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<WindowInfo> Windows { get; }
    public ObservableCollection<string> LogEntries { get; }
    public ObservableCollection<DisplayMonitor> Monitors { get; }
    public ObservableCollection<string> ProcessFilters { get; }

    public ICommand RefreshWindowsCommand { get; }
    public ICommand TileTablesCommand { get; }
    public ICommand AddProcessFilterCommand { get; }
    public ICommand RemoveProcessFilterCommand { get; }
    public ICommand ApplyMonitorConfigCommand { get; }

    public AppSettings Settings => _settings;

    public WindowInfo? SelectedWindow
    {
        get => _selectedWindow;
        set => SetField(ref _selectedWindow, value);
    }

    public LayoutSlot? SelectedSlot
    {
        get => _selectedSlot;
        set => SetField(ref _selectedSlot, value);
    }

    public string? SelectedProcessFilter
    {
        get => _selectedProcessFilter;
        set
        {
            if (SetField(ref _selectedProcessFilter, value))
            {
                (RemoveProcessFilterCommand as RelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public DisplayMonitor? SelectedTableMonitor1
    {
        get => _selectedTableMonitor1;
        set
        {
            if (SetField(ref _selectedTableMonitor1, value))
            {
                UpdateMonitorSettings();
            }
        }
    }

    public DisplayMonitor? SelectedTableMonitor2
    {
        get => _selectedTableMonitor2;
        set
        {
            if (SetField(ref _selectedTableMonitor2, value))
            {
                UpdateMonitorSettings();
            }
        }
    }

    public DisplayMonitor? SelectedLobbyMonitor
    {
        get => _selectedLobbyMonitor;
        set
        {
            if (SetField(ref _selectedLobbyMonitor, value))
            {
                UpdateMonitorSettings();
            }
        }
    }

    public bool AutoPlaceNewTables
    {
        get => _settings.AutoPlaceNewTables;
        set
        {
            if (_settings.SafeMode && value)
            {
                AddLog("Safe Mode blocked Auto Place New Tables.");
                _settings.AutoPlaceNewTables = false;
                OnPropertyChanged();
                return;
            }

            if (_settings.AutoPlaceNewTables == value)
            {
                return;
            }

            _settings.AutoPlaceNewTables = value;
            OnPropertyChanged();
            if (value)
            {
                _autoPlaceTimer.Start();
                AddLog("Auto Place New Tables enabled.");
                AutoPlaceTick();
            }
            else
            {
                _autoPlaceTimer.Stop();
                AddLog("Auto Place New Tables disabled.");
            }

            SaveSettings();
        }
    }

    public bool TestModeUseNotepad
    {
        get => _settings.TestModeUseNotepad;
        set
        {
            if (_settings.TestModeUseNotepad == value)
            {
                return;
            }

            _settings.TestModeUseNotepad = value;
            OnPropertyChanged();
            EnsureNotepadFilter(value);
            AddLog(value ? "Test mode enabled: Notepad.exe is treated as a table process." : "Test mode disabled.");
            SaveSettings();
            RefreshWindows();
        }
    }

    public bool OverlaysEnabled
    {
        get => _settings.OverlaysEnabled;
        set
        {
            if (_settings.SafeMode && value)
            {
                AddLog("Safe Mode blocked overlays.");
                _settings.OverlaysEnabled = false;
                OnPropertyChanged();
                return;
            }

            if (_settings.OverlaysEnabled == value)
            {
                return;
            }

            _settings.OverlaysEnabled = value;
            OnPropertyChanged();
            if (value)
            {
                AddLog("Overlays enabled.");
                RefreshAssignedOverlays();
            }
            else
            {
                _overlayManager.CloseAll();
                AddLog("Overlays disabled.");
            }

            SaveSettings();
        }
    }

    public bool SafeMode
    {
        get => _settings.SafeMode;
        set
        {
            if (_settings.SafeMode == value)
            {
                return;
            }

            _settings.SafeMode = value;
            OnPropertyChanged();
            if (value)
            {
                _settings.AutoPlaceNewTables = false;
                _settings.OverlaysEnabled = false;
                _autoPlaceTimer.Stop();
                _overlayManager.CloseAll();
                AddLog("Safe Mode enabled: only manual Refresh Windows and Tile Tables remain active.");
            }
            else
            {
                AddLog("Safe Mode disabled: optional overlays and Auto Place can be enabled manually.");
            }

            OnPropertyChanged(nameof(AutoPlaceNewTables));
            OnPropertyChanged(nameof(OverlaysEnabled));
            SaveSettings();
        }
    }

    public TableLayout? ActiveLayout
    {
        get => _activeLayout;
        set
        {
            if (SetField(ref _activeLayout, value) && value is not null)
            {
                _settings.ActiveLayoutName = value.Name;
                OnPropertyChanged(nameof(Slots));
                UpdateStatus();
            }
        }
    }

    public ObservableCollection<LayoutSlot> Slots => ActiveLayout?.Slots ?? new ObservableCollection<LayoutSlot>();

    public string NewProcessFilter
    {
        get => _newProcessFilter;
        set => SetField(ref _newProcessFilter, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public void RefreshWindows()
    {
        try
        {
            Windows.Clear();
            var result = _windowEnumerator.EnumerateWindowsWithDiagnostics(ProcessFilters);
            ReplaceWindowList(result.MatchedWindows);
            RemoveGoneSeenHandles(result.MatchedWindows);
            ReleaseClosedSlots(result.MatchedWindows);

            AddLog($"Refresh: found {result.VisibleTitledWindowCount} visible titled window(s); {Windows.Count} matched filter(s); {result.FilteredOutWindows.Count} filtered out.");
            foreach (var window in result.MatchedWindows)
            {
                AddLog($"Matched: {window.ProcessName} | {window.Title} | {window.BoundsText} | {window.HandleHex}");
            }

            foreach (var window in result.FilteredOutWindows.Take(40))
            {
                AddLog($"Filtered out: {window.ProcessName} | {window.Title}");
            }

            if (result.FilteredOutWindows.Count > 40)
            {
                AddLog($"Filtered out: {result.FilteredOutWindows.Count - 40} more window(s) hidden from log.");
            }

            StatusText = $"Detected {Windows.Count} matching window(s). Active layout: 8 slots.";
        }
        catch (Exception ex)
        {
            StatusText = $"Refresh failed: {ex.Message}";
            AddLog(StatusText);
        }
    }

    public void TileTables()
    {
        try
        {
            RefreshWindows();
            GenerateEightSlotLayout();
            ClearAssignmentsAndOverlays();
            var slots = Slots.ToList();
            if (slots.Count == 0)
            {
                StatusText = "No table slots are available.";
                AddLog(StatusText);
                return;
            }

            var candidates = GetPlaceableWindows(Windows).ToList();
            AddLog($"Tile Tables: {candidates.Count} table window(s) eligible; lobby monitor {SelectedLobbyMonitor?.DeviceName ?? "not set"} will not be moved.");
            var moved = 0;
            for (var index = 0; index < candidates.Count; index++)
            {
                if (index >= slots.Count && _settings.OverflowBehavior == OverflowBehavior.LeaveExtraWindows)
                {
                    AddLog($"Skipped: {candidates[index].ProcessName} | {candidates[index].Title} | no free 8-slot table layout slot.");
                    if (candidates.Count - index > 1)
                    {
                        AddLog($"Skipped: {candidates.Count - index - 1} additional window(s) because the table layout has only {slots.Count} slots.");
                    }

                    break;
                }

                var slot = slots[index % slots.Count];
                var window = candidates[index];
                try
                {
                    _windowMover.MoveToSlot(window.Handle, slot);
                    AssignWindowToSlot(window, slot);
                    moved++;
                    AddLog($"Moved: {window.ProcessName} | {window.Title} -> slot {slot.Index} ({slot.X},{slot.Y},{slot.Width}x{slot.Height}).");
                }
                catch (Exception ex)
                {
                    AddLog($"SetWindowPos failed: {window.ProcessName} | {window.Title} | {window.HandleHex} -> slot {slot.Index}: {ex.Message}");
                }
            }

            StatusText = $"Moved {moved} window(s) using 8 slots across table monitors.";
            RefreshWindows();
        }
        catch (Exception ex)
        {
            StatusText = $"Tile failed: {ex.Message}";
            AddLog(StatusText);
        }
    }

    public void SaveSettings()
    {
        try
        {
            _settingsService.Save(_settings);
            StatusText = $"Settings saved to {_settingsService.SettingsPath}.";
            AddLog(StatusText);
        }
        catch (Exception ex)
        {
            StatusText = $"Save settings failed: {ex.Message}";
            AddLog(StatusText);
        }
    }

    public void ReportHotkeyRegistrationFailure(string message)
    {
        StatusText = message;
        AddLog(message);
    }

    public void Shutdown()
    {
        _autoPlaceTimer.Stop();
        _overlayManager.CloseAll();
    }

    private void AddProcessFilter()
    {
        var processName = NewProcessFilter.Trim();
        if (string.IsNullOrWhiteSpace(processName))
        {
            return;
        }

        if (!processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            processName += ".exe";
        }

        if (!ProcessFilters.Contains(processName, StringComparer.OrdinalIgnoreCase))
        {
            ProcessFilters.Add(processName);
            NewProcessFilter = string.Empty;
            StatusText = $"Added process filter {processName}.";
            AddLog(StatusText);
            SaveSettings();
            RefreshWindows();
        }
    }

    private void RemoveProcessFilter()
    {
        if (SelectedProcessFilter is null)
        {
            return;
        }

        ProcessFilters.Remove(SelectedProcessFilter);
        StatusText = $"Removed process filter {SelectedProcessFilter}.";
        AddLog(StatusText);
        SelectedProcessFilter = null;
        SaveSettings();
        RefreshWindows();
    }

    private void UpdateStatus()
    {
        StatusText = $"Detected {Windows.Count} matching window(s). Active layout: 8 slots.";
    }

    private void AddLog(string message)
    {
        LogEntries.Insert(0, $"{DateTime.Now:HH:mm:ss} {message}");
        while (LogEntries.Count > 250)
        {
            LogEntries.RemoveAt(LogEntries.Count - 1);
        }
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private void SelectConfiguredMonitors()
    {
        SelectedTableMonitor1 = FindMonitor(_settings.TableMonitor1DeviceName) ?? Monitors.FirstOrDefault();
        SelectedTableMonitor2 = FindMonitor(_settings.TableMonitor2DeviceName)
            ?? Monitors.FirstOrDefault(monitor => monitor.DeviceName != SelectedTableMonitor1?.DeviceName)
            ?? SelectedTableMonitor1;
        SelectedLobbyMonitor = FindMonitor(_settings.LobbyMonitorDeviceName)
            ?? Monitors.FirstOrDefault(monitor =>
                monitor.DeviceName != SelectedTableMonitor1?.DeviceName
                && monitor.DeviceName != SelectedTableMonitor2?.DeviceName)
            ?? Monitors.FirstOrDefault();
        UpdateMonitorSettings();
    }

    private DisplayMonitor? FindMonitor(string deviceName)
    {
        return Monitors.FirstOrDefault(monitor =>
            string.Equals(monitor.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
    }

    private void UpdateMonitorSettings()
    {
        _settings.TableMonitor1DeviceName = SelectedTableMonitor1?.DeviceName ?? string.Empty;
        _settings.TableMonitor2DeviceName = SelectedTableMonitor2?.DeviceName ?? string.Empty;
        _settings.LobbyMonitorDeviceName = SelectedLobbyMonitor?.DeviceName ?? string.Empty;
    }

    private void ApplyMonitorConfig()
    {
        UpdateMonitorSettings();
        GenerateEightSlotLayout();
        ClearAssignmentsAndOverlays();
        SaveSettings();
        AddLog($"Monitor roles: Tables={SelectedTableMonitor1?.DeviceName ?? "none"}, {SelectedTableMonitor2?.DeviceName ?? "none"}; Lobby={SelectedLobbyMonitor?.DeviceName ?? "none"}.");
        RefreshWindows();
    }

    private void GenerateEightSlotLayout()
    {
        var first = SelectedTableMonitor1?.DeviceName;
        var second = SelectedTableMonitor2?.DeviceName;
        if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(second))
        {
            ActiveLayout = _layoutManager.GeneratePrimaryTwoByTwo();
        }
        else
        {
            ActiveLayout = _layoutManager.GenerateTwoMonitorEightSlotLayout(first, second);
        }

        _settings.ActiveLayoutName = ActiveLayout.Name;
        _settings.Layouts = new ObservableCollection<TableLayout> { ActiveLayout };
        _settings.OverflowBehavior = OverflowBehavior.LeaveExtraWindows;
        OnPropertyChanged(nameof(Slots));
    }

    private void LogDetectedMonitors()
    {
        AddLog($"Detected {Monitors.Count} monitor(s).");
        foreach (var monitor in Monitors)
        {
            AddLog($"{monitor.DisplayName} | {monitor.BoundsText}");
        }

        AddLog($"Monitor roles: Tables={SelectedTableMonitor1?.DeviceName ?? "none"}, {SelectedTableMonitor2?.DeviceName ?? "none"}; Lobby={SelectedLobbyMonitor?.DeviceName ?? "none"}.");
    }

    private IEnumerable<WindowInfo> GetPlaceableWindows(IEnumerable<WindowInfo> windows)
    {
        foreach (var window in windows)
        {
            if (_layoutManager.IsWindowOnMonitor(window, SelectedLobbyMonitor?.DeviceName ?? string.Empty))
            {
                if (_loggedLobbyHandles.Add(window.Handle))
                {
                    AddLog($"Skipped lobby monitor window: {window.ProcessName} | {window.Title}.");
                }

                continue;
            }

            yield return window;
        }
    }

    private void AutoPlaceTick()
    {
        if (_settings.SafeMode || !_settings.AutoPlaceNewTables)
        {
            return;
        }

        try
        {
            var result = _windowEnumerator.EnumerateWindowsWithDiagnostics(ProcessFilters);
            ReplaceWindowList(result.MatchedWindows);
            RemoveGoneSeenHandles(result.MatchedWindows);
            ReleaseClosedSlots(result.MatchedWindows);
            var currentHandles = result.MatchedWindows.Select(window => window.Handle).ToHashSet();
            foreach (var window in GetPlaceableWindows(result.MatchedWindows))
            {
                if (_assignments.ContainsKey(window.Handle))
                {
                    continue;
                }

                if (_seenTableHandles.Add(window.Handle))
                {
                    AddLog($"New table detected: {window.ProcessName} | {window.Title} | {window.HandleHex}.");
                }

                var slot = FindFreeSlot();
                if (slot is null)
                {
                    AddLog($"No free slot for new table: {window.ProcessName} | {window.Title}.");
                    continue;
                }

                try
                {
                    _windowMover.MoveToSlot(window.Handle, slot);
                    AssignWindowToSlot(window, slot);
                    AddLog($"Auto placed: {window.ProcessName} | {window.Title} -> slot {slot.Index}.");
                }
                catch (Exception ex)
                {
                    AddLog($"SetWindowPos failed: {window.ProcessName} | {window.Title} | {window.HandleHex} -> slot {slot.Index}: {ex.Message}");
                }
            }

            foreach (var assignment in _assignments.Values.Where(assignment => currentHandles.Contains(assignment.Handle)).ToList())
            {
                var window = result.MatchedWindows.FirstOrDefault(item => item.Handle == assignment.Handle);
                if (window is not null && _settings.OverlaysEnabled && !_settings.SafeMode)
                {
                    _overlayManager.ShowOrMove(window.Handle, assignment.Slot, window.Title);
                }
            }
        }
        catch (Exception ex)
        {
            AddLog($"Auto Place failed: {ex.Message}");
        }
    }

    private void ReleaseClosedSlots(IReadOnlyList<WindowInfo> currentWindows)
    {
        var currentHandles = currentWindows.Select(window => window.Handle).ToHashSet();
        foreach (var assignment in _assignments.Values.ToList())
        {
            if (currentHandles.Contains(assignment.Handle) && _windowMover.IsWindowAlive(assignment.Handle))
            {
                continue;
            }

            assignment.Slot.AssignedWindow = string.Empty;
            _assignments.Remove(assignment.Handle);
            AddLog($"Slot released: slot {assignment.Slot.Index} from {assignment.Title}.");
            _overlayManager.Close(assignment.Handle, assignment.Title);
        }
    }

    private void RemoveGoneSeenHandles(IReadOnlyList<WindowInfo> currentWindows)
    {
        var currentHandles = currentWindows.Select(window => window.Handle).ToHashSet();
        _seenTableHandles.RemoveWhere(handle => !currentHandles.Contains(handle));
        _loggedLobbyHandles.RemoveWhere(handle => !currentHandles.Contains(handle));
    }

    private void ReplaceWindowList(IEnumerable<WindowInfo> windows)
    {
        Windows.Clear();
        foreach (var window in windows)
        {
            Windows.Add(window);
        }
    }

    private LayoutSlot? FindFreeSlot()
    {
        var usedSlots = _assignments.Values.Select(assignment => assignment.Slot.Index).ToHashSet();
        return Slots.FirstOrDefault(slot => !usedSlots.Contains(slot.Index));
    }

    private void AssignWindowToSlot(WindowInfo window, LayoutSlot slot)
    {
        slot.AssignedWindow = $"{window.ProcessName}: {window.Title}";
        _assignments[window.Handle] = new TableAssignment(window.Handle, slot, window.Title);
        AddLog($"Slot assigned: {window.ProcessName} | {window.Title} -> slot {slot.Index}.");
        if (_settings.OverlaysEnabled && !_settings.SafeMode)
        {
            _overlayManager.ShowOrMove(window.Handle, slot, window.Title);
        }
    }

    private void ClearAssignmentsAndOverlays()
    {
        foreach (var slot in Slots)
        {
            slot.AssignedWindow = string.Empty;
        }

        _assignments.Clear();
        _overlayManager.CloseAll();
        AddLog("Assignments cleared.");
    }

    private void RefreshAssignedOverlays()
    {
        if (!_settings.OverlaysEnabled || _settings.SafeMode)
        {
            return;
        }

        foreach (var assignment in _assignments.Values)
        {
            _overlayManager.ShowOrMove(assignment.Handle, assignment.Slot, assignment.Title);
        }
    }

    private void EnsureNotepadFilter(bool enabled)
    {
        const string notepad = "Notepad.exe";
        var existing = ProcessFilters.FirstOrDefault(process =>
            string.Equals(process, notepad, StringComparison.OrdinalIgnoreCase));
        if (enabled && existing is null)
        {
            ProcessFilters.Add(notepad);
            AddLog("Added Notepad.exe process filter for test mode.");
        }
        else if (!enabled && existing is not null)
        {
            ProcessFilters.Remove(existing);
            AddLog("Removed Notepad.exe process filter.");
        }
    }

    private sealed record TableAssignment(IntPtr Handle, LayoutSlot Slot, string Title);
}

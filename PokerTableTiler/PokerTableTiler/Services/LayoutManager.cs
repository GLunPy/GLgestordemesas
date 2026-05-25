using PokerTableTiler.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Forms = System.Windows.Forms;

namespace PokerTableTiler.Services;

public sealed class LayoutManager
{
    public IReadOnlyList<DisplayMonitor> GetMonitors()
    {
        return Forms.Screen.AllScreens
            .Select((screen, index) => new DisplayMonitor
            {
                DeviceName = screen.DeviceName,
                DisplayName = $"Monitor {index + 1}: {screen.DeviceName}{(screen.Primary ? " (Primary)" : string.Empty)}",
                IsPrimary = screen.Primary,
                X = screen.WorkingArea.Left,
                Y = screen.WorkingArea.Top,
                Width = screen.WorkingArea.Width,
                Height = screen.WorkingArea.Height
            })
            .ToList();
    }

    public IReadOnlyList<string> GetMonitorNames()
    {
        return GetMonitors()
            .Select(monitor => monitor.DisplayName)
            .ToList();
    }

    public TableLayout GenerateGridLayout(string name, int columns, int rows, string? monitorDeviceName = null)
    {
        columns = Math.Max(1, columns);
        rows = Math.Max(1, rows);

        var screen = ResolveScreen(monitorDeviceName);
        var area = screen.WorkingArea;
        var slotWidth = area.Width / columns;
        var slotHeight = area.Height / rows;
        var layout = new TableLayout { Name = name };

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var index = row * columns + column + 1;
                var isLastColumn = column == columns - 1;
                var isLastRow = row == rows - 1;

                layout.Slots.Add(new LayoutSlot
                {
                    Index = index,
                    Monitor = screen.DeviceName,
                    X = area.Left + column * slotWidth,
                    Y = area.Top + row * slotHeight,
                    Width = isLastColumn ? area.Right - (area.Left + column * slotWidth) : slotWidth,
                    Height = isLastRow ? area.Bottom - (area.Top + row * slotHeight) : slotHeight
                });
            }
        }

        return layout;
    }

    public TableLayout GeneratePrimaryTwoByTwo() => GenerateGridLayout("Primary 2x2", 2, 2);

    public TableLayout GenerateTwoMonitorEightSlotLayout(string tableMonitor1DeviceName, string tableMonitor2DeviceName)
    {
        var first = GenerateGridLayout("Tables Monitor 1", 2, 2, tableMonitor1DeviceName);
        var second = GenerateGridLayout("Tables Monitor 2", 2, 2, tableMonitor2DeviceName);
        var layout = new TableLayout { Name = "Two Monitors 8 Slots" };

        foreach (var slot in first.Slots.Concat(second.Slots))
        {
            layout.Slots.Add(new LayoutSlot
            {
                Index = layout.Slots.Count + 1,
                Monitor = slot.Monitor,
                X = slot.X,
                Y = slot.Y,
                Width = slot.Width,
                Height = slot.Height
            });
        }

        return layout;
    }

    public bool IsWindowOnMonitor(WindowInfo window, string monitorDeviceName)
    {
        if (string.IsNullOrWhiteSpace(monitorDeviceName))
        {
            return false;
        }

        var screen = ResolveScreen(monitorDeviceName);
        var centerX = window.X + window.Width / 2;
        var centerY = window.Y + window.Height / 2;
        return centerX >= screen.WorkingArea.Left
            && centerX < screen.WorkingArea.Right
            && centerY >= screen.WorkingArea.Top
            && centerY < screen.WorkingArea.Bottom;
    }

    public TableLayout? FindActiveLayout(AppSettings settings)
    {
        return settings.Layouts.FirstOrDefault(layout =>
            string.Equals(layout.Name, settings.ActiveLayoutName, StringComparison.OrdinalIgnoreCase));
    }

    public ObservableCollection<TableLayout> CreateDefaultLayouts()
    {
        return new ObservableCollection<TableLayout>
        {
            GenerateGridLayout("Primary 2 tables", 2, 1),
            GenerateGridLayout("Primary 2x2", 2, 2),
            GenerateGridLayout("Primary 6 tables", 3, 2),
            GenerateGridLayout("Primary 8 tables", 4, 2),
            GenerateGridLayout("Primary 9 tables", 3, 3),
            GenerateGridLayout("Primary 12 tables", 4, 3)
        };
    }

    private static Forms.Screen ResolveScreen(string? monitorDeviceName)
    {
        if (!string.IsNullOrWhiteSpace(monitorDeviceName))
        {
            var normalized = monitorDeviceName.Split(' ')[0];
            var match = Forms.Screen.AllScreens.FirstOrDefault(screen =>
                string.Equals(screen.DeviceName, normalized, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                return match;
            }
        }

        return Forms.Screen.PrimaryScreen ?? Forms.Screen.AllScreens.First();
    }
}

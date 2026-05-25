using PokerTableTiler.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace PokerTableTiler.Services;

public sealed class WindowEnumerator
{
    public WindowEnumerationResult EnumerateWindowsWithDiagnostics(IEnumerable<string> allowedProcesses)
    {
        // Only visible top-level window metadata is collected: title, process name,
        // handle, position, and size. No screenshots, pixels, memory, or client
        // internals are inspected.
        var filters = allowedProcesses
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(NormalizeProcessName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var windows = new List<WindowInfo>();
        var filteredOut = new List<WindowInfo>();
        var visibleTitledWindowCount = 0;

        NativeMethods.EnumWindows((hWnd, _) =>
        {
            try
            {
                if (!NativeMethods.IsWindowVisible(hWnd))
                {
                    return true;
                }

                var titleLength = NativeMethods.GetWindowTextLengthW(hWnd);
                if (titleLength <= 0)
                {
                    return true;
                }

                var titleBuilder = new StringBuilder(titleLength + 1);
                NativeMethods.GetWindowTextW(hWnd, titleBuilder, titleBuilder.Capacity);
                var title = titleBuilder.ToString();
                if (string.IsNullOrWhiteSpace(title))
                {
                    return true;
                }

                NativeMethods.GetWindowThreadProcessId(hWnd, out var processId);
                var processName = GetProcessName((int)processId);
                if (string.IsNullOrWhiteSpace(processName))
                {
                    return true;
                }

                if (!NativeMethods.GetWindowRect(hWnd, out var rect))
                {
                    return true;
                }

                visibleTitledWindowCount++;
                var window = new WindowInfo
                {
                    Handle = hWnd,
                    Title = title,
                    ProcessId = (int)processId,
                    ProcessName = processName,
                    X = rect.Left,
                    Y = rect.Top,
                    Width = Math.Max(0, rect.Right - rect.Left),
                    Height = Math.Max(0, rect.Bottom - rect.Top),
                    IsMinimized = NativeMethods.IsIconic(hWnd)
                };

                if (filters.Count > 0 && !filters.Contains(NormalizeProcessName(processName)))
                {
                    filteredOut.Add(window);
                    return true;
                }

                windows.Add(window);
            }
            catch
            {
                // Some windows vanish or deny access during enumeration. Skip and continue.
            }

            return true;
        }, IntPtr.Zero);

        return new WindowEnumerationResult(
            visibleTitledWindowCount,
            SortWindows(windows),
            SortWindows(filteredOut));
    }

    public IReadOnlyList<WindowInfo> EnumerateWindows(IEnumerable<string> allowedProcesses)
    {
        return EnumerateWindowsWithDiagnostics(allowedProcesses).MatchedWindows;
    }

    private static IReadOnlyList<WindowInfo> SortWindows(IEnumerable<WindowInfo> windows)
    {
        return windows
            .OrderBy(window => window.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(window => window.Title, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string GetProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? process.ProcessName
                : $"{process.ProcessName}.exe";
        }
        catch
        {
            return string.Empty;
        }
    }

    private static string NormalizeProcessName(string processName)
    {
        var trimmed = processName.Trim();
        return trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? trimmed : $"{trimmed}.exe";
    }
}

public sealed record WindowEnumerationResult(
    int VisibleTitledWindowCount,
    IReadOnlyList<WindowInfo> MatchedWindows,
    IReadOnlyList<WindowInfo> FilteredOutWindows);

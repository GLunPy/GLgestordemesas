using PokerTableTiler.Models;
using System;
using System.IO;
using System.Text.Json;

namespace PokerTableTiler.Services;

public sealed class SettingsService
{
    private readonly LayoutManager _layoutManager;
    private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

    public SettingsService(LayoutManager layoutManager)
    {
        _layoutManager = layoutManager;
    }

    public string SettingsPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PokerTableTiler",
        "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
                if (settings is not null)
                {
                    EnsureDefaults(settings);
                    return settings;
                }
            }
        }
        catch
        {
            // Fall back to a valid default config if JSON is corrupt or unavailable.
        }

        var defaultSettings = new AppSettings();
        EnsureDefaults(defaultSettings);
        return defaultSettings;
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        var json = JsonSerializer.Serialize(settings, _jsonOptions);
        File.WriteAllText(SettingsPath, json);
    }

    private void EnsureDefaults(AppSettings settings)
    {
        settings.AllowedProcesses ??= new();
        settings.Layouts ??= new();
        settings.Hotkeys ??= new();
        settings.MainWindowBounds ??= new();

        if (settings.Layouts.Count == 0)
        {
            settings.Layouts = _layoutManager.CreateDefaultLayouts();
        }

        if (string.IsNullOrWhiteSpace(settings.ActiveLayoutName))
        {
            settings.ActiveLayoutName = "Primary 2x2";
        }
    }
}

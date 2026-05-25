# Poker Table Tiler

Poker Table Tiler is a small Windows desktop app that detects visible poker table windows and arranges them into 8 slots across two table monitors. A third monitor can be reserved for lobbies.

It is only a visual window organizer. It does not read cards, buttons, action state, client memory, OCR output, or game data. It does not click poker clients and it does not automate poker decisions, sitout prevention, or timebank behavior.

## Requirements

- Windows
- .NET 8 SDK
- A desktop session with normal Win32 windows

## Build

From this folder:

```powershell
dotnet build
```

## Run

```powershell
dotnet run --project .\PokerTableTiler\PokerTableTiler.csproj
```

## Publish Portable Executable

```powershell
dotnet publish .\PokerTableTiler\PokerTableTiler.csproj -c Release -r win-x64 --self-contained true
```

The published files will be under:

```text
PokerTableTiler\bin\Release\net8.0-windows\win-x64\publish
```

## How To Use

1. Open poker client table windows.
2. Start Poker Table Tiler.
3. Choose monitor roles:
   - `Tables 1`
   - `Tables 2`
   - `Lobby`
4. Click `Apply Monitors`.
5. Add or edit process filters in the left panel. Examples:
   - `PokerStars.exe`
   - `AmericasCardroom.exe`
   - `BlackChipPoker.exe`
   - `GGPoker.exe`
   - `YAPoker.exe`
6. Click `Refresh Windows`.
7. Click `Tile Tables` or press `Ctrl+Alt+T`.
8. Enable `Auto Place New Tables` after the monitor roles and filters look correct.

Process names are user-editable. The app does not assume the examples are correct for every installation.

Safe Mode is enabled by default. In Safe Mode, overlays and Auto Place are disabled; only manual refresh and manual tiling are active.

## Layout

The current MVP generates 8 slots:

- 4 slots on `Tables 1` as a 2x2 grid
- 4 slots on `Tables 2` as a 2x2 grid
- `Lobby` is reserved and skipped by the mover

Each slot stores:

- `x`
- `y`
- `width`
- `height`
- `monitor`

## Configuration

Settings are saved as JSON at:

```text
%APPDATA%\PokerTableTiler\settings.json
```

Saved values include:

- allowed process filters
- selected table monitors
- selected lobby monitor
- active 8-slot layout
- Auto Place New Tables on/off
- overlays on/off
- Safe Mode on/off
- Notepad test mode on/off
- hotkey enable flags
- last main window position

## Hotkeys

Implemented:

- `Ctrl+Alt+T`: tile all detected windows

The hotkey never sends input to poker clients. It only runs the same manual tiling command as the `Tile Tables` button.

If Windows reports that a hotkey is already in use, the status bar shows a clear registration failure.

## On-Screen Logs

The right panel shows simple logs for:

- detected monitors
- selected monitor roles
- how many visible titled windows were found
- which windows matched the process filters
- which windows were filtered out
- which slot each moved window used
- new table detection
- released slots when a table closes
- overlay create/move/close events
- `SetWindowPos` failures

## Test Mode With Notepad

Before testing with poker clients, enable `Test Mode: Notepad.exe`.

Then open multiple Notepad windows and use them as fake tables:

```powershell
notepad
notepad
notepad
```

Click `Refresh Windows`, then `Tile Tables`. With `Auto Place New Tables` enabled, newly opened Notepad windows should move into free table slots. Closing a Notepad window should release its slot and close its overlay.

## Known Limitations

- Some poker clients may block resizing or enforce minimum table dimensions.
- Elevated poker clients may require running Poker Table Tiler with matching privileges.
- DPI scaling is handled through Win32 screen/window coordinates, but mixed-DPI monitor setups may still need manual slot adjustment.
- The MVP filters windows by process name and visible title only.
- Auto place uses visible window handles; if a client destroys/recreates table windows, the app treats them as new tables.
- Safe Mode is recommended unless the user has confirmed that optional Auto Place and visual overlays are allowed by the poker room.
- The app intentionally does not inspect poker content or interact with game controls.

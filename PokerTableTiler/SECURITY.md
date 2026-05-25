# Security and Compliance Notes

## What The App Does

GLun Table Tiler is a transparent Windows desktop window organizer. It:

- enumerates visible top-level Windows desktop windows
- reads window title and process name only for identification
- reads window position and size
- detects monitors
- moves and resizes windows into user-selected slots
- optionally draws external click-through border overlays
- saves local configuration as JSON
- supports a global hotkey for manual tiling

## What The App Does Not Do

The app does not:

- use OCR
- capture screenshots or table pixels
- read cards, buttons, stacks, pot, positions, actions, bounties, or strategy state
- detect action required
- scrape poker clients
- read process memory
- inject DLLs or code
- install hooks into poker clients
- click poker clients
- move the mouse
- send keystrokes to poker clients
- automate fold, call, bet, timebank, sit-in, sitout, or seat selection
- read hand histories in real time for decisions
- provide HUD, equity, ICM, range, or strategy calculations
- communicate with poker servers
- sniff network traffic
- bypass protections
- hide the app, rename its process, install drivers, or install services
- send telemetry or auto-update silently

## Windows APIs Used

- `EnumWindows`: enumerate top-level desktop windows.
- `IsWindowVisible`: ignore hidden windows.
- `GetWindowTextLengthW` / `GetWindowTextW`: read visible window titles for user identification.
- `GetWindowThreadProcessId`: get process id so .NET can resolve the process name.
- `GetWindowRect`: read window bounds for logging and monitor assignment.
- `IsIconic` / `ShowWindow(SW_RESTORE)`: restore minimized windows before moving them.
- `SetWindowPos`: move and resize windows into slots without clicking or activating them.
- `RegisterHotKey` / `UnregisterHotKey`: register `Ctrl+Alt+T` without invasive keyboard hooks.
- `IsWindow`: detect closed windows and release slots.
- `GetWindowLongPtr` / `SetWindowLongPtr`: applied only to this app's overlay windows so borders are click-through and non-activating.

## APIs Explicitly Avoided

- `ReadProcessMemory`
- `WriteProcessMemory`
- `OpenProcess` with invasive permissions
- `CreateRemoteThread`
- `SetWindowsHookEx`
- `GetAsyncKeyState` polling
- `SendInput`
- `mouse_event`
- `keybd_event`
- `BitBlt`
- `PrintWindow`
- Desktop Duplication API
- OCR libraries
- computer vision libraries
- scraping libraries
- sockets, HTTP clients, packet capture, or network sniffing
- admin elevation manifests
- drivers and Windows services

## Safe Mode

Safe Mode is enabled by default. It:

- disables overlays
- disables Auto Place New Tables
- stops the automatic timer
- leaves only manual `Refresh Windows` and `Tile Tables`
- allows `Ctrl+Alt+T` for manual tiling only

Safe Mode is the recommended mode when testing a new poker room or when the user wants the most conservative behavior.

## Limitations and Residual Risk

Even a simple window organizer may still be considered third-party software by a poker room. The app is designed to be conservative and transparent, but there is no absolute guarantee of acceptance by every site.

Users should review the Terms and Conditions, prohibited software policy, and support guidance for each poker room before use.

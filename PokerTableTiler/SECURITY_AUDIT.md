# Security Audit Report

## Scope

This audit covers the GLun Table Tiler source code in this repository. The target behavior is limited to window organization, monitor-slot assignment, optional external visual borders, local settings, and transparent local logs.

## Summary

No code paths were found for OCR, screenshot capture, pixel reading, poker-client memory access, process injection, keyboard/mouse automation, network communication, telemetry, stealth, drivers, services, or poker decision support.

The project uses normal Windows desktop APIs for visible-window enumeration, monitor detection, window movement, hotkeys, and this app's own click-through overlay windows.

## Findings

### Low Risk: Window Titles In Logs

The app logs visible window titles because they are needed for user transparency and debugging. Some poker clients may include table names or stakes in titles. Logs are local only and do not include cards, stacks, action state, screenshots, pixels, memory, or network data.

Mitigation: logs remain in-memory UI logs only. Users should treat visible window titles as local operational data.

### Low Risk: Auto Place New Tables

Auto Place uses a timer to detect newly visible windows matching the user's process filters and move them to free visual slots. It does not click, send keys, inspect content, or detect game state.

Mitigation: Safe Mode is enabled by default and disables Auto Place. Users must manually enable Auto Place after confirming room rules.

### Low Risk: Visual Overlays

Overlays draw external borders around assigned slots. They are topmost, click-through, and non-activating. They do not read pixels or capture input.

Mitigation: Safe Mode disables overlays. Users can also disable overlays globally.

## Changes Made During Audit

- Added Safe Mode, enabled by default.
- Safe Mode disables Auto Place and overlays.
- Added global `Overlays Enabled` control.
- Ensured overlays are not created while Safe Mode is active.
- Added Compliance / Safety screen inside the app.
- Added `SECURITY.md`.
- Added `COMPLIANCE_CHECKLIST.md`.
- Removed unnecessary `AllowUnsafeBlocks` from the project file.
- Added source comments explaining why Win32 APIs are used and what is intentionally avoided.

## Win32 APIs Used

- `EnumWindows`
- `IsWindowVisible`
- `GetWindowTextLengthW`
- `GetWindowTextW`
- `GetWindowThreadProcessId`
- `GetWindowRect`
- `IsIconic`
- `ShowWindow`
- `SetWindowPos`
- `RegisterHotKey`
- `UnregisterHotKey`
- `IsWindow`
- `GetWindowLongPtr` / `SetWindowLongPtr` for this app's own overlays only

## Prohibited APIs Searched

The codebase was searched for:

- `ReadProcessMemory`
- `WriteProcessMemory`
- `OpenProcess`
- `CreateRemoteThread`
- `SetWindowsHookEx`
- `GetAsyncKeyState`
- `SendInput`
- `mouse_event`
- `keybd_event`
- `BitBlt`
- `PrintWindow`
- Desktop Duplication API
- OCR and computer vision libraries
- sockets and HTTP clients
- admin elevation manifests

No prohibited implementation was found in application code.

## Final Recommendation

Use Safe Mode by default. Before enabling Auto Place or overlays, verify the Terms and Conditions and prohibited-software policy of each poker room. Do not use this app on any site that prohibits third-party window organizers or overlays.

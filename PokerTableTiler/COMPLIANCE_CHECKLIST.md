# Compliance Checklist

## Window Management

- Uses normal Windows APIs to enumerate visible top-level windows.
- Reads only title, process name, handle, position, and size.
- Moves/resizes windows only through `SetWindowPos`.
- Does not inspect poker-client content.

## Hotkeys

- Uses `RegisterHotKey`.
- Does not use keyboard hooks.
- Does not send keystrokes to poker clients.
- `Ctrl+Alt+T` only triggers manual tiling.

## Overlays

- Optional and disabled in Safe Mode.
- Draw external visual borders only.
- Click-through and non-activating.
- Do not read pixels.
- Do not capture input.
- Can be globally disabled.

## Data Collection

- Local logs only.
- Logs app actions such as detected windows, moves, slot assignment, and overlay lifecycle.
- Does not log cards, stacks, actions, or visual table content.
- Saves settings locally in JSON.

## Poker Client Interaction

- No clicks.
- No mouse movement.
- No keyboard automation.
- No OCR.
- No screenshot capture.
- No memory reads.
- No DLL or process injection.
- No action-required detection.
- No strategy, HUD, equity, ICM, or range logic.

## Network Activity

- No internet connections.
- No telemetry.
- No auto-update.
- No communication with poker servers.
- No network sniffing.

## Process Permissions

- Designed to run without administrator privileges.
- Does not request elevation.
- Does not install services, drivers, scheduled tasks, or registry hooks.
- Does not modify poker-client files or settings.

## User Controls

- User manually chooses process filters.
- User manually chooses table and lobby monitors.
- User can enable Safe Mode.
- User can disable overlays.
- User can disable Auto Place New Tables.
- Test mode uses `Notepad.exe` for validation before poker clients.

## Known Risks

- Some poker rooms may restrict any third-party window organizer.
- Window titles may contain table names or stakes; logs remain local but should still be treated as local operational data.
- Auto Place is limited to window positioning, but users should verify whether automatic table arrangement is permitted by their poker room.
- Overlay borders are visual only, but users should disable them if a room has strict overlay policies.

## Final Recommendation

Use Safe Mode first. Verify the poker room's Terms and Conditions. If allowed, enable only the minimal optional features needed for personal window organization.

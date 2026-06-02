# Tray Double Click Opens Settings

## Goal

Remove the empty overlay panel as the default tray entry point. The tray icon
double-click should open the settings window, while the overlay remains reserved
for real session, approval, question, and completion content.

## What I Already Know

* The user considers the empty panel useless for production use.
* Current quiet startup already hides the empty overlay by default.
* `TrayIconService` currently registers tray double-click as
  `commandService.TogglePanel`.
* The tray context menu already has a localized settings item and a localized
  show/hide panel item.
* `ApplicationCommandService.ShowSettings()` is the existing service boundary
  for opening settings.

## Requirements

* Tray icon double-click opens the settings window.
* Tray icon double-click must not toggle or reveal an empty overlay panel.
* The overlay itself is not removed from the app; it remains available for real
  runtime content and explicit visual fixtures.
* The tray context menu may keep the explicit show/hide panel command as a
  low-frequency manual command.
* Existing localization and service boundaries remain unchanged.

## Acceptance Criteria

* [x] Tray double-click calls `IApplicationCommandService.ShowSettings()`.
* [x] Tray double-click no longer calls `IApplicationCommandService.TogglePanel()`.
* [x] Tray menu command routing still covers settings, show/hide panel, hooks,
  diagnostics, updates, and quit.
* [x] App build and app tests pass.

## Definition Of Done

* Unit tests updated for the new double-click behavior.
* WPF app build passes.
* App test suite passes.
* Task notes are committed and archived without including `.idea/`.

## Technical Approach

* Change `TrayIconService.StartOnDispatcher()` to pass
  `commandService.ShowSettings` as the tray double-click action.
* Update `TrayIconServiceTests` expected call order so double-click records
  `settings` rather than `toggle-panel`.
* Preserve the tray context menu "show/hide panel" command for explicit manual
  overlay inspection.

## Decision

**Context**: The empty overlay has no useful production content and should not
be the default user entry point.

**Decision**: Tray double-click opens settings. Overlay toggle remains explicit
through the menu and shortcut.

**Consequences**: New users get the configuration surface when interacting with
the tray icon, while live overlay behavior stays available for real events.

## Out Of Scope

* Removing the overlay window implementation.
* Removing explicit `COPILOTISLAND_SURFACE` visual fixtures.
* Redesigning the settings page.
* Changing global shortcut defaults.

## Technical Notes

* Relevant files inspected:
  * `src/CopilotIsland.App/Services/TrayIconService.cs`
  * `src/CopilotIsland.App/Services/ApplicationCommandService.cs`
  * `src/CopilotIsland.App/Services/Interfaces/IApplicationCommandService.cs`
  * `tests/CopilotIsland.App.Tests/TrayIconServiceTests.cs`
* Verification completed:
  * `dotnet test .\tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --no-restore --filter TrayIconServiceTests` passed, 4/4.
  * `dotnet build .\src\CopilotIsland.App\CopilotIsland.App.csproj --no-restore` passed, 0 warnings, 0 errors.
  * `dotnet test .\tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --no-restore` passed, 109/109.

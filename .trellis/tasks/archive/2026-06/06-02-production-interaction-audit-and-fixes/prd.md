# Production Interaction Audit And Fixes

## Goal

Make the Windows port usable as a real desktop application instead of a demo overlay. The app must start quietly, avoid leaking design-time fixture sessions into normal runtime, expose reliable close/hide/settings commands, and prevent empty-state hover behavior from turning the notch panel into a large always-on-top interruption.

## What I Already Know

* The user is running this as a formal build for daily use, not as a visual fixture or demo.
* The current main window is intentionally an overlay: `WindowStyle=None`, `ShowInTaskbar=False`, `Topmost=True`, transparent, and taskbar-hidden.
* Before this fix, startup called `overlay.Show()` directly, so the overlay appeared immediately.
* Runtime state currently initializes with `DesignTimeIslandState.Create(surfaceName)`. With no `COPILOTISLAND_SURFACE`, that returns a `SessionList` fixture containing four fake sessions.
* Before this fix, the top-strip `S`, `G`, and `Q` buttons were visual-only buttons without commands.
* Tray menu has settings, reinstall hooks, diagnostics, updates, and quit commands.
* Overlay hover currently expands both `Collapsed` and `Idle` surfaces into a `SessionList`, which makes an empty/no-session panel become a large 620px panel when the pointer sits near the top of the screen.

## Requirements

* Normal runtime with no `COPILOTISLAND_SURFACE` must start from a real empty idle state, not from design-time fake sessions.
* Normal runtime with no sessions must start quietly by default; the empty overlay should not occupy the desktop unless the user explicitly disables `HideWhenNoSession`.
* Design-time surface fixtures must remain available for smoke/capture scripts through explicit `COPILOTISLAND_SURFACE` values.
* The overlay top-strip controls must be real commands:
  * sound toggles notification sounds;
  * settings opens the settings window;
  * quit exits the app;
  * sound control must not appear as a dead button.
* Empty idle state must stay compact on hover. It must not expand into a 620px session list unless there is actual session content.
* A collapsed state with sessions may still expand on hover to show session details.
* The app must remain controllable through the tray menu, including hide/show and quit.
* User-facing behavior must remain localized through the existing localization service.
* Changes must preserve the existing MVVM/service boundary. XAML controls call ViewModel commands; ViewModel commands call `IApplicationCommandService`.

## Acceptance Criteria

* [x] Starting the app without `COPILOTISLAND_SURFACE` produces idle state with no sessions and compact width.
* [x] New installs default to `HideWhenNoSession=true`, so an empty production startup does not show a topmost panel.
* [x] Explicit `COPILOTISLAND_SURFACE` fixtures and settings capture still show the overlay for visual automation.
* [x] Explicit fixtures are not overwritten by persisted sessions or hidden by `HideWhenNoSession`.
* [x] Setting `COPILOTISLAND_SURFACE=session-list`, `approval`, `question`, or `completion` still produces the existing fixture states for visual tests.
* [x] Overlay settings and quit buttons call their command service methods.
* [x] Overlay sound control is wired to a real command.
* [x] Hover over idle/no-session state does not expand to `SessionList` or width `620`.
* [x] Hover over collapsed state with sessions still expands to session list.
* [x] Tray double-click continues to toggle the overlay.
* [x] Unit tests cover runtime initial state, hover behavior, and overlay command routing.
* [x] WPF build, app tests, core tests, smoke surface capture, and visual baseline comparison pass.

## Definition Of Done

* Code changes are limited to the app/core interaction surface required for production behavior.
* Unit tests are updated for changed behavior.
* WPF visual smoke/capture scripts pass.
* Visual baseline updates are promoted only if reviewed and expected.
* Trellis task notes and any relevant spec learning are recorded.
* Work is committed without including unrelated `.idea/`.

## Technical Approach

* Add a production-safe empty state factory in Core and make `IslandStateService` use it when `COPILOTISLAND_SURFACE` is absent or blank.
* Make `HideWhenNoSession` the production default and let startup skip the overlay when the initial state has no user-visible activity.
* Keep `DesignTimeIslandState` as an explicit fixture-only factory for visual tests and scripted captures.
* Add relay commands to `OverlayViewModel` for settings, quit, and hide/toggle.
* Replace dead overlay buttons with wired icon buttons, including a real sound toggle.
* Restrict hover expansion to compact surfaces that actually have sessions, avoiding idle/no-session expansion.
* Update tests to encode the new production contract.

## Decision

**Context**: The current app mixes visual fixtures and production startup. That is acceptable for development screenshots but unacceptable for a released Windows desktop tool because it creates fake sessions and a large topmost panel immediately.

**Decision**: Runtime startup uses real idle state by default and does not show the empty overlay on new installs. Fixture states are opt-in through `COPILOTISLAND_SURFACE`. Overlay commands are wired through `OverlayViewModel` and `IApplicationCommandService`.

**Consequences**: Visual scripts remain deterministic because they already pass explicit surface names. Normal users get tray-first quiet startup, event-driven overlay restore, and reliable close/settings controls. Future sound toggling can add a real command without leaving dead UI in the production surface.

## Out Of Scope

* Redesigning provider hook protocols.
* Changing Buddy or Remote SSH behavior.
* Replacing the WPF overlay architecture.
* Adding a full onboarding wizard.
* Implementing automatic hook install on startup in this task.

## Technical Notes

* Relevant specs read:
  * `.trellis/spec/frontend/component-guidelines.md`
  * `.trellis/spec/frontend/state-management.md`
  * `.trellis/spec/frontend/quality-guidelines.md`
  * `.trellis/spec/backend/integration-contracts.md`
* Implementation notes:
  * Added `IslandViewState.Empty` and made `IslandStateService` use it when `COPILOTISLAND_SURFACE` is absent.
  * Added `IOverlayWindowService`, `OverlayWindowService`, and `OverlayAutoHideService` to centralize overlay visibility and make `HideWhenNoSession` real.
  * Changed `HideWhenNoSession` to the production default and made `ApplicationHostService` skip showing an empty overlay unless there is explicit fixture/capture configuration, user-visible activity, or the setting is disabled.
  * Kept explicit `COPILOTISLAND_SURFACE` fixtures isolated from persisted-session restore and auto-hide so smoke/capture states stay deterministic.
  * Routed overlay sound/settings/quit buttons through `OverlayViewModel` relay commands; sound now toggles `Sound.Enabled`.
  * Added a tray "show/hide panel" menu item while preserving tray double-click toggle.
* Existing visual evidence contract requires:
  * `scripts/smoke-wpf-surfaces.ps1`
  * `scripts/capture-wpf-surfaces.ps1`
  * `scripts/compare-wpf-visual-baselines.ps1`
  * `scripts/capture-wpf-fullscreen.ps1 -Surface approval` for full desktop composition checks after overlay changes.
* Verification completed:
  * `dotnet build .\src\CopilotIsland.App\CopilotIsland.App.csproj --no-restore` passed.
  * `dotnet test .\tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --no-restore` passed, 109/109.
  * `dotnet test .\tests\CopilotIsland.Core.Tests\CopilotIsland.Core.Tests.csproj --no-restore` passed, 54/54.
  * `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passed for 6 surfaces.
  * `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1` passed for 7 captures.
  * `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1` passed after reviewing and promoting the normal settings capture baseline.
  * `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval` passed.

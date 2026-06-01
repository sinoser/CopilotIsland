# Windows WPF Full Migration Plan

## 1. Migration Principles

1. Full parity is the target. Do not collapse the product into a tray utility or mock dashboard.
2. UI fidelity is a hard requirement. The Windows app must feel like the same product: black top island, pixel mascots, dense mono text, compact cards, and the same state priority.
3. Swift/AppKit code is reference material, not portable implementation. C# modules should preserve behavior while using Windows-native APIs.
4. Core behavior must be separated from platform services. Reducers, event parsing, provider definitions, transcript parsing, and protocol framing should not depend on WPF.
5. Platform-specific gaps must be explicit. If Windows cannot support exact terminal tab detection for a host, implement best-effort app/window fallback and document the limitation.
6. Milestones must be reviewable and runnable. Full functional migration does not mean one giant change.

## 2. Target Architecture

Current implementation note:

* The initial plan below listed future capability areas as separate projects. The active architecture has since been consolidated to four projects and is the current source of truth:
  * `src/CopilotIsland.App`
  * `src/CopilotIsland.Core`
  * `src/CopilotIsland.Windows`
  * `src/CopilotIsland.Bridge`
* Do not recreate the removed placeholder projects until there is a concrete deployment, dependency, framework, or test-isolation reason.
* Detailed current boundaries are recorded in `.trellis/spec/backend/directory-structure.md`.

### 2.1 Solution Layout

```text
CopilotIsland.sln
src/
  CopilotIsland.App/
    WPF application, overlay window, settings window, tray, startup.
  CopilotIsland.Core/
    Models, reducer, event normalization, question/permission models, source metadata.
  CopilotIsland.Hooks/
    Provider definitions, config installers, config parsers/writers, verify/repair.
  CopilotIsland.Ipc/
    Named Pipe server/client, request framing, blocking response handling.
  CopilotIsland.Bridge/
    Console bridge executable invoked by provider hooks.
  CopilotIsland.Windows/
    Win32 interop, monitors, DPI, global hotkeys, process/window APIs, startup registration.
  CopilotIsland.Terminals/
    Windows Terminal/console/IDE activation and smart-suppress adapters.
  CopilotIsland.Remote/
    SSH host model, tunnel management, remote hook installer.
  CopilotIsland.Buddy/
    ESP32/Buddy protocol, BLE/serial manager, frame publisher.
  CopilotIsland.Diagnostics/
    Logs, diagnostics zip export, crash/error collection.
tests/
  CopilotIsland.Core.Tests/
  CopilotIsland.Hooks.Tests/
  CopilotIsland.Ipc.Tests/
  CopilotIsland.Windows.Tests/
  CopilotIsland.App.Tests/
tools/
  fixtures/
    hook-payloads/
    transcripts/
    ui-states/
```

### 2.2 Module Mapping

| macOS reference | Windows target | Notes |
|---|---|---|
| `CodeIslandApp.swift`, `AppDelegate.swift` | `CopilotIsland.App` startup service | Start IPC before hook repair, then overlay, discovery, remote, Buddy, sounds, shortcuts. |
| `NotchPanelView.swift` | WPF overlay views/controls | Preserve layout, states, buttons, cards, grouping, hover behavior. |
| `NotchAnimation.swift` | WPF animation token dictionary | Approximate SwiftUI springs with custom easing/storyboards. |
| `PanelWindowController.swift` | `OverlayWindowController` in `CopilotIsland.Windows` | Borderless transparent topmost window, DPI, monitor changes, fullscreen/game suppression. |
| `IslandSurface.swift` | `IslandSurface` enum/view model state | Same state priority and session association. |
| `SessionSnapshot.swift`, `Models.swift`, `EventNormalizer.swift` | `CopilotIsland.Core` | Direct behavior port with unit tests. |
| `AppState.swift` extensions | `AppStateService` plus focused services | Split queues, persistence, reducer effects, discovery, transcript tail, Codex app-server. |
| `HookServer.swift` | `HookServer` in `CopilotIsland.Ipc` | Named Pipe transport, same routing and blocking semantics. |
| `CodeIslandBridge/main.swift` | `copilotisland-bridge.exe` | Windows process ancestry/env enrichment and pipe client. |
| `ConfigInstaller.swift` | `ProviderHookInstaller` | JSON/YAML/TOML/JSONC writers, provider matrix, verify/repair. |
| `TerminalActivator.swift` | `TerminalActivationService` | Windows-native app/window/tab adapters. |
| `TerminalVisibilityDetector.swift` | `TerminalVisibilityService` | Foreground app/window detection plus best-effort terminal adapter checks. |
| `Settings.swift`, `SettingsView.swift` | WPF settings window + settings store | Preserve pages and settings defaults. |
| `StatusItemController.swift` | Windows tray controller | NotifyIcon/menu integration. |
| `RemoteManager.swift`, `RemoteInstaller.swift`, `SSHForwarder.swift` | `CopilotIsland.Remote` | OpenSSH process management and remote hook installation. |
| `ESP32Protocol.swift`, `ESP32BridgeManager.swift` | `CopilotIsland.Buddy` | Preserve wire protocol; replace CoreBluetooth. |
| `SoundManager.swift` | `SoundService` | WAV resources plus custom sound paths. |
| `DiagnosticsExporter.swift` | `DiagnosticsExporter` | Zip metadata, settings, state, configs, logs. |
| `UpdateChecker.swift` | Windows update service | Replace Sparkle with Windows updater. |
| `L10n.swift` | localization resource provider | Preserve language set. |

## 3. Feature Parity Matrix

| Area | Parity Target | Priority | Verification |
|---|---|---:|---|
| Top island overlay | Collapsed, idle, session list, approval, question, completion | P0 | Screenshot baselines and manual UI review |
| Visual tokens | Colors, fonts, spacing, radii, shape, dashed separator | P0 | Token snapshot and screenshot diff |
| Animations | Open, close, pop, micro, blur/fade, morph text | P0 | Timed manual capture plus screenshot states |
| Mascots | Source/status routing and crisp pixel rendering | P0 | Fixture grid screenshot |
| Core reducer | Event-to-state behavior and side effects | P0 | Unit tests ported from Swift behavior |
| Hook server | Event/permission/question routing | P0 | Integration tests with pipe client |
| Bridge | Provider stdin JSON to IPC request/response | P0 | CLI-level bridge tests with fixture JSON |
| Provider install | Built-in and custom CLIs | P0/P1 | File mutation tests and real CLI smoke tests |
| Permission UI | Allow, always allow, deny, dismiss, queue | P0 | Integration test plus manual provider test |
| Question UI | Options, multi-select, free text, Other, back/skip/confirm | P0 | Integration test plus fixture UI |
| Session discovery | Process/store/transcript discovery | P1 | Provider fixture stores and live smoke tests |
| Terminal jump | App/window/tab activation | P1 | Manual matrix across terminals |
| Smart suppress | Avoid popup when session visible | P1 | Foreground-window tests and manual terminal tests |
| Tray/settings | Tray menu, pages, persisted settings | P1 | UI smoke tests |
| Sounds | Event sounds, volume, custom sounds | P2 | Manual and unit mapping tests |
| Remote | SSH connect, install hooks, forward events, reconnect | P2 | Local SSH/server fixture or manual host |
| Buddy | BLE/serial pairing and frames | P2 | Protocol unit tests plus device smoke test |
| Diagnostics | Zip export with state/logs/configs | P2 | Archive content test |
| Updates/package | Installer and update flow | P2 | CI artifact and install/uninstall smoke |

## 4. Windows Replacement Matrix

| macOS mechanism | Windows replacement |
|---|---|
| `NSPanel` floating non-activating panel | WPF `Window` with `WindowStyle=None`, `AllowsTransparency=true`, `Topmost=true`, Win32 extended styles as needed. |
| `NSScreen` and notch/menu bar metrics | Win32 monitor APIs, WPF DPI transforms, user-configurable island height/offset. |
| `NSStatusItem` | Windows tray icon/menu, likely `System.Windows.Forms.NotifyIcon` hosted from WPF. |
| `SMAppService` launch at login | Startup registry key, Startup folder shortcut, or installer-managed startup task. |
| Unix socket `/tmp/codeisland-uid.sock` | Named Pipe `\\.\pipe\copilotisland-{sid}` for local hooks. |
| Unix socket remote forwarding | Loopback TCP listener or SSH-compatible local endpoint for remote events. |
| Darwin process APIs | Windows process APIs, WMI/CIM, ToolHelp snapshots, NtQueryInformationProcess where needed. |
| AppleScript terminal control | Windows Terminal CLI/fragment identifiers if available, UI Automation, window title/process matching, app-level fallback. |
| `NSWorkspace` frontmost/running apps | `GetForegroundWindow`, `GetWindowThreadProcessId`, `EnumWindows`, process executable inspection. |
| CoreBluetooth | Windows BLE APIs, with optional serial fallback. |
| Sparkle | Velopack/Squirrel/MSIX/AppInstaller-style update path after packaging decision. |
| `NSSound` | WPF `MediaPlayer`, `SoundPlayer`, or dedicated audio library if custom formats require it. |
| macOS unified logs | rolling structured file logs plus Windows EventLog/ETW where useful. |

## 5. Implementation Milestones

### Milestone 0: Repository And Build Foundation

Deliverables:

* Create `CopilotIsland.sln`.
* Add .NET 10 WPF app and class library projects.
* Add shared `Directory.Build.props`, analyzers, nullable/reference settings, formatting config.
* Copy or convert resources: logo, CLI icons, WAV files.
* Add initial CI build for Windows.

Acceptance:

* `dotnet build` passes.
* App starts with an empty transparent overlay host or fixture window.
* Resource loading is tested.

### Milestone 1: WPF Island Visual Parity Harness

Deliverables:

* Top-center overlay window.
* Per-monitor DPI placement.
* Island shape custom control.
* Collapsed and idle states.
* Expanded session list using fixture sessions.
* Approval, question, and completion cards using fixture payloads.
* Design token dictionaries for color, font, spacing, radii, dimensions, animation timings.
* Fixture-state switcher hidden behind debug mode.

Acceptance:

* Screenshot set exists for collapsed, idle, session list, approval, question, completion.
* Session list matches `Example/docs/images/notch-panel.png` in density and composition.
* No blurry text/mascots at 100%, 125%, 150%, and mixed-DPI monitor setups.

### Milestone 2: Core Model And Reducer Port

Deliverables:

* Port `AgentStatus`, `SessionSnapshot`, `HookEvent`, `SideEffect`, source normalization, `EventNormalizer`, question/permission models, tool history, subagent model.
* Port reducer behavior from `SessionSnapshot.swift`.
* Port tool description extraction from `Models.swift`.
* Add fixtures for common provider payloads.

Acceptance:

* Unit tests cover event aliases, source aliases, state transitions, side effects, tool descriptions, subagent routing, completion enqueue triggers.
* UI harness binds to real core models instead of ad hoc fixture DTOs.

### Milestone 3: App State Service And Persistence

Deliverables:

* Implement `AppStateService` for sessions, active session, queues, completion queue, derived summary, rotation, idle cleanup.
* Implement settings store.
* Implement session persistence and restore.
* Implement transcript tail service abstraction.
* Implement recent hook diagnostics ring.

Acceptance:

* Session restore works after app restart.
* Cleanup and rotation behavior match Swift reference.
* Transcript tail fixture updates recent messages incrementally.

### Milestone 4: IPC Hook Server And Windows Bridge

Deliverables:

* Named Pipe server with payload cap and request framing.
* `copilotisland-bridge.exe` console app reading stdin and writing provider-compatible stdout response.
* Bridge metadata enrichment: source, event, session ID fallback, cwd, process IDs, environment, terminal hints where available.
* Blocking permission/question response path.
* Peer disconnect cleanup.
* Webhook forwarding.
* Cwd exclusion.
* Auto-approve tools.
* Plugin sub-session merge/hide/separate behavior.

Acceptance:

* Bridge fixture tests send JSON and receive `{}` for normal events.
* Permission request blocks until approval/deny and returns correct provider response.
* Peer disconnect drains queue safely.
* Hook server can process 1 MB max payload boundary cases.

### Milestone 5: Provider Hook Installer

Deliverables:

* Provider registry with all source names and config formats.
* JSON, JSONC, YAML, TOML, Copilot, Kiro-agent, Cline file-hook writers.
* Managed hook markers.
* Install, uninstall, verify, repair.
* Custom CLI UI and persistence.
* Windows path resolution for provider config roots.

Acceptance:

* Config writer tests cover empty files, existing hooks, partial managed hooks, comments where supported, malformed files, uninstall.
* Install/verify/repair works for providers available on the test machine.
* Existing user config content is preserved outside managed blocks.

### Milestone 6: Real Session Discovery And Transcript Stores

Deliverables:

* Process discovery service for supported CLI executables.
* Provider transcript/store path discovery for Windows.
* `FileSystemWatcher` plus offset tailer for JSONL/transcript updates.
* Codex subagent metadata routing.
* Model extraction helpers.
* Native app/session discovery where providers expose stores or app-server equivalents.

Acceptance:

* Fixture stores produce expected sessions and recent messages.
* Live smoke tests cover at least Claude, Codex, Gemini, Cursor/Cursor CLI, Copilot, OpenCode, and one Claude-like fork if installed.
* Missing provider store fails silently and does not block startup.

### Milestone 7: Terminal And Client Integration

Deliverables:

* Activation adapters:
  * Windows Terminal
  * console host
  * PowerShell/CMD process/window
  * WSL-hosted shells where feasible
  * VS Code/Cursor-family apps
  * provider-native desktop apps
* Smart suppress foreground detection.
* Best-effort tab/pane visibility adapters for terminals with accessible APIs.
* Failed jump validation and shake/sound feedback.

Acceptance:

* App-level activation works for known native clients.
* Window-level activation works for common terminal windows.
* Smart suppress does not auto-expand when the active session window is frontmost.
* Unsupported tab-level cases are documented with fallback behavior.

### Milestone 8: Settings, Tray, Shortcuts, Localization

Deliverables:

* Tray icon/menu.
* Settings window pages matching macOS functional coverage.
* Global hotkeys.
* Launch-at-login setting.
* Appearance/behavior/sound/hook/remote/Buddy/about pages.
* Localization resources for English, Chinese, Japanese, Korean, Turkish.

Acceptance:

* Settings persist and apply live where expected.
* Hotkeys trigger panel toggle, approve, always approve, deny, skip, jump.
* Tray menu can open settings, reinstall hooks, export diagnostics, check updates, quit.

### Milestone 9: Remote Monitoring

Deliverables:

* Remote host model and persistence.
* SSH process wrapper using Windows OpenSSH.
* Remote hook upload/install for Python and OpenCode plugin.
* Forwarding strategy compatible with Windows local IPC.
* Auto-connect and reconnect backoff.
* UI page and status messages.

Acceptance:

* Add/connect/disconnect/remove remote host works.
* Remote hook events reach local app.
* Reconnect backoff state is visible and bounded.
* Remote sessions are removed on disconnect.

### Milestone 10: Buddy Companion Device

Deliverables:

* Port `ESP32Protocol` exactly.
* Buddy frame builder and parser tests.
* BLE manager for scanning, selection, pairing, write queue, notify events, reconnect.
* Optional serial fallback only if BLE reliability or packaging creates a real blocker.
* Buddy settings page.
* Focus request and approve/deny/skip command handling.

Acceptance:

* Protocol unit tests match Swift expectations.
* Real Buddy can pair, receive status frames, and send control commands.
* Android watch compatibility is not broken because wire protocol is unchanged.

### Milestone 11: Diagnostics, Logging, Updates, Packaging

Deliverables:

* Structured rolling logs.
* Diagnostics zip exporter.
* Windows installer.
* Auto-update strategy.
* CI artifact publishing.
* Smoke test checklist for install/start/hook/install/uninstall/update.

Acceptance:

* Diagnostics archive contains metadata, settings, sessions, hook events, provider configs, IPC status, logs, OS info.
* Installer installs and uninstalls cleanly.
* Update check path is functional or explicitly staged behind packaging decision.
* CI produces signed or sign-ready artifacts.

## 6. Test Strategy

### 6.1 Unit Tests

* Source normalization and aliases.
* Hook event parser field aliases and nested payloads.
* Event normalizer.
* Reducer state transitions.
* Side effects.
* Permission/question response JSON.
* Tool description extraction.
* Config file writers for JSON/YAML/TOML/JSONC.
* JSONL/transcript scanning and tailing logic.
* Buddy protocol frame encoding/decoding.
* Remote reconnect delay.

### 6.2 Integration Tests

* Bridge stdin to pipe server to app-state reducer.
* Permission request round trip.
* AskUserQuestion round trip.
* Hook installer verify/repair against temp home directories.
* Transcript fixture discovery.
* Diagnostics archive content.

### 6.3 Visual Tests

Fixture states:

* collapsed idle
* collapsed active thinking
* collapsed running tool
* idle no-session hover
* expanded session list
* approval Bash
* approval Edit
* approval generic MCP tool
* question single choice
* question multi-select
* question free text
* completion card
* settings pages
* mascot source/status grid

Viewports/DPI:

* 100% primary monitor
* 125% scale
* 150% scale
* mixed-DPI multi-monitor
* narrow display width

### 6.4 Manual Provider Smoke Matrix

Each provider should be verified with:

* hook install
* hook verify
* user prompt event
* tool start
* tool finish/failure
* permission approval if supported
* question if supported
* stop/completion
* transcript/recent message if available
* uninstall

## 7. Key Risks And Mitigations

| Risk | Impact | Mitigation |
|---|---|---|
| WPF transparent topmost windows can have rendering/performance quirks | UI stutter or blur | Build overlay harness first, test DPI and animation early. |
| Windows terminals vary widely in automation support | Tab-level jump/suppress parity may be partial | Adapter interface plus app/window fallback; document per terminal. |
| Provider hook paths/config formats may differ on Windows | Hook installation gaps | Use temp-home tests and real provider smoke matrix; keep provider registry data-driven. |
| Named Pipe not convenient for some plugin ecosystems | Hook scripts become complex | Provide loopback HTTP/WebSocket fallback where justified. |
| Remote SSH forwarding to local Named Pipe is not direct | Remote monitoring may need transport adjustment | Use loopback listener for remote path while keeping Named Pipe local. |
| BLE API access may depend on packaging/capabilities | Buddy feature may lag | Keep protocol portable; implement BLE and serial fallback behind same service interface. |
| Visual mismatch due to text metrics | UI feels unlike original | Use tokens, screenshot baselines, monospaced font selection, and pixel-tolerance review. |
| Full parity scope is large | Long feedback cycle | Milestone each area with running app and tests. |

## 8. First Implementation Commit Plan

When implementation starts, the first reviewable unit should not attempt every feature. It should create the foundation needed for all later parity work:

1. Add solution/projects and build configuration.
2. Add resource loading and design-token placeholders.
3. Add WPF overlay host with top-center placement.
4. Add fixture state models sufficient to render collapsed/expanded states.
5. Add screenshot capture/debug harness.
6. Add initial unit test project.

This is not a scope reduction. It is the base layer required before provider hooks and platform integrations can be validated against the real UI.

## 9. Done Criteria For The Whole Migration

* Windows app installs, launches, and runs as a background overlay/tray companion.
* Hook events from real Windows CLI providers drive the island UI.
* Permission and question prompts can be answered from the island.
* Session list, completion, sounds, settings, shortcuts, diagnostics, remote, and Buddy features work or have documented Windows fallback behavior.
* Visual states remain close to the macOS reference across DPI settings.
* CI builds/tests/packages the app.
* User config files are modified only through managed entries and can be repaired/uninstalled safely.

## 10. Implementation Progress

### 2026-05-29: Milestone 0/1 Foundation Slice

Completed:

* Created the .NET 10 solution and project structure for App/Core/Windows/Ipc/Bridge/Hooks/Terminals/Remote/Buddy/Diagnostics plus Core tests.
* Added shared build settings and ignored .NET build/test artifacts.
* Added portable Core fixture models for `AgentStatus`, `IslandSurface`, `SessionSnapshot`, source normalization, and design-time island state.
* Added WPF `net10.0-windows` overlay app with explicit startup, transparent borderless topmost window, top-center positioning, Per-Monitor V2 DPI manifest, and Win32 monitor work-area helper.
* Added WPF island visual tokens, compact top strip, dashed separator, dense session rows, monospaced text, provider accents, and reference CLI icon/WAV resource links from `example/`.
* Fixed WPF startup visibility issue caused by `Run.Text` attempting to bind read-only computed properties as TwoWay; bindings are now explicit OneWay.
* Marked `CopilotIsland.Terminals` as `net10.0-windows` because it references the Windows integration project.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 11 tests.
* Runtime smoke passes: `CopilotIsland.App.exe` creates a visible 620x560 top-center window at `(458, 0)` on the current 1536px-wide primary display.
* Screenshot smoke captured a nonblank island overlay with fixture sessions and provider icons.

Not yet done:

* Collapsed/idle/approval/question/completion dedicated fixture views.
* Real hook server/bridge state flow.
* Tray/settings/shortcuts/sound actions.
* Screenshot baseline harness committed to the repo.
* Pixel mascot animation parity beyond static CLI icon rendering.

### 2026-05-29: Milestone 1 Surface Fixture Slice

Completed:

* Added fixture-backed `IslandSurfaceKind.Idle` plus explicit collapsed, session list, approval, question, and completion fixture creation.
* Added prompt snapshot contracts for permission approvals and user questions so WPF can render blocking states without coupling to future IPC implementation.
* Added `COPILOTISLAND_SURFACE` runtime selector for smoke-testing individual states:
  * `collapsed`
  * `idle`
  * `session-list`
  * `approval`
  * `question`
  * `completion`
* Reworked the WPF overlay to switch the body by `Surface.Kind` while preserving one shared compact strip.
* Added approval card fixture with Bash command detail and action buttons.
* Added question card fixture with options, free-text placeholder, skip, and confirm controls.
* Added completion card fixture reusing session presentation.
* Tightened top-strip and session-row width constraints so dense rows remain inside the 620px island frame.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 19 tests.
* Runtime smoke passes for all six fixture states. Each starts a visible top-center 620x560 WPF window.
* `PrintWindow` smoke captured a contact sheet at `%TEMP%\copilotisland-surface-final-sheet.png`; direct `CopyFromScreen` is not reliable for this transparent/layered WPF window, so visual smoke uses window capture instead.

Not yet done:

* Committed screenshot baseline harness under repo-controlled tooling.
* Real hover delay/collapse-on-leave state transition behavior.
* Animation token implementation for spring/pop/blur-fade/morph text.
* Real approval/question queue integration through Named Pipe hook server.
* Pixel mascot animation frames; current WPF surface still uses CLI icons/fallback initials.

### 2026-05-29: Modern .NET Architecture Slice

Completed:

* Refactored WPF startup to use the .NET Generic Host via `Host.CreateApplicationBuilder`.
* Added DI registrations for `MainWindow`, `OverlayViewModel`, island state service, and overlay placement service.
* Added Options-based overlay placement configuration through `OverlayOptions` with data annotation validation.
* Added structured logging providers through `Microsoft.Extensions.Logging` debug/console integration.
* Added CommunityToolkit.Mvvm and introduced `OverlayViewModel : ObservableObject` as the WPF binding surface.
* Moved WPF presentation projection (`PanelWidth`, compact title/detail/source, visible session list, selected prompt/session values) out of Core and into the App ViewModel.
* Replaced direct `Environment.GetEnvironmentVariable` startup logic with configuration-backed `DesignTimeIslandStateService`.
* Replaced direct `PrimaryMonitor` use from `MainWindow` with `IOverlayPlacementService`.
* Added `tests/CopilotIsland.App.Tests` to cover configuration-driven state selection, ViewModel projection, and derived-property change notifications.
* Updated App/test NuGet packages to current .NET 10-compatible versions available from NuGet during this slice.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 29 tests total (`CopilotIsland.Core.Tests`: 19, `CopilotIsland.App.Tests`: 10).
* Runtime smoke passes for all six fixture states (`collapsed`, `idle`, `session-list`, `approval`, `question`, `completion`) using Win32 top-level window enumeration by process ID. Each starts one visible top-level WPF window, process remains responsive, and stderr is empty.
* `dotnet list ... package --outdated` reports no updates for `CopilotIsland.App`, `CopilotIsland.App.Tests`, or `CopilotIsland.Core.Tests`.
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passes.

Architecture notes:

* Current architecture now follows the modern .NET desktop baseline: Host + DI + Options + Logging + MVVM Toolkit.
* Core still owns domain/fixture snapshot data; WPF presentation-only state belongs to `CopilotIsland.App.ViewModels`.
* `CopilotIsland.Windows` remains the platform interop boundary; App consumes it through an injectable service instead of calling Win32 helpers from Window code-behind.

Not yet done:

* Real state stream service for hook/bridge events; `DesignTimeIslandStateService` is still fixture-backed.
* View decomposition of the large `MainWindow.xaml` into resource dictionaries/user controls.
* Tray/settings/shortcut/sound service registrations.
* Repository-controlled screenshot baseline harness.

### 2026-05-29: WPF App Organization And Host Startup Refinement

Completed:

* Reorganized `CopilotIsland.App` to follow a mature WPF shell layout:
  * `Views/` for WPF windows.
  * `ViewModels/` for MVVM binding models.
  * `Services/` and `Services/Interfaces/` for app services and contracts.
  * `Converters/` for XAML value converters.
  * `Composition/` for DI registration.
  * `Hosting/` for Generic Host lifecycle services.
  * `Resources/Styles/` for style and token dictionaries.
* Moved `MainWindow` to `CopilotIsland.App.Views`.
* Moved source icon/initial converters to `CopilotIsland.App.Converters`.
* Moved app service interfaces to `CopilotIsland.App.Services.Interfaces`.
* Added `ApplicationHostService : IHostedService` to create, show, activate, and register the overlay window with `Application.Current.MainWindow`.
* Added `ServiceCollectionExtensions.AddCopilotIslandApp(...)` as the app composition root so `App.xaml.cs` only creates/configures the Host and starts/stops it.
* Kept the current .NET 10 Host/Options/Logging configuration; this adopts MinoChat's useful organization and hosted startup pattern without copying its heavier `App.xaml.cs` or forced-process-exit behavior.
* Added an app composition regression test that verifies core App services, ViewModel, hosted startup service, and `MainWindow` registration.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 30 tests total (`CopilotIsland.Core.Tests`: 19, `CopilotIsland.App.Tests`: 11).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passes.

### 2026-05-29: Project Structure Consolidation

Completed:

* Consolidated the solution from ten `src` projects down to four projects with real current boundaries:
  * `CopilotIsland.App` for WPF UI, Host/DI, MVVM, options, app services, resources.
  * `CopilotIsland.Core` for pure domain/session/prompt/source snapshot contracts and fixtures.
  * `CopilotIsland.Windows` for Windows-specific platform interop and system integration.
  * `CopilotIsland.Bridge` for the future separate provider/hook bridge executable.
* Removed empty placeholder projects:
  * `CopilotIsland.Buddy`
  * `CopilotIsland.Diagnostics`
  * `CopilotIsland.Hooks`
  * `CopilotIsland.Ipc`
  * `CopilotIsland.Remote`
  * `CopilotIsland.Terminals`
* Removed the stale `CopilotIsland.Bridge` project reference to the deleted `CopilotIsland.Ipc` project.
* Verified there were no source references to the removed placeholder namespaces before deletion.

Architecture notes:

* This is a consolidation of premature assembly boundaries, not a feature cut.
* Future Buddy, diagnostics, hooks, IPC, remote, and terminal code should first land inside the nearest real boundary (`App`, `Core`, `Windows`, or `Bridge`) and only split out when there is a concrete deployment, dependency, or test isolation reason.

### 2026-05-29: Bridge-Driven State Flow Skeleton

Completed:

* Replaced the fixture-only state service with `IslandStateService`, which still uses `COPILOTISLAND_SURFACE` for the initial smoke state but now owns an `IslandStateStore` that accepts runtime events.
* Added shared bridge defaults in `CopilotIsland.Core` so the app listener and bridge executable use one pipe-name constant.
* Added a polymorphic `IslandEvent` contract with JSON discriminator `type` for:
  * `session-updated`
  * `session-removed`
  * `surface-changed`
  * `approval-requested`
  * `approval-resolved`
  * `question-requested`
  * `question-resolved`
  * `session-completed`
* Added `IslandEventSerializer` with source-generated `System.Text.Json` metadata, camel-case JSON, camel-case enum strings, and base-type serialization so the `type` discriminator is emitted.
* Added `IslandStateReducer` and `IslandStateStore` as the current pure state mutation path for bridge events.
* Added `IslandBridgeListenerService` as a hosted background service in the WPF app. It listens on the Named Pipe, reads JSONL events, deserializes them, and applies valid events through `IIslandStateService`.
* Updated `OverlayViewModel` to subscribe to `IIslandStateService.StateChanged` and marshal state replacement back to the WPF dispatcher when bridge events arrive on the listener thread.
* Replaced the placeholder bridge executable with a working JSONL sender:
  * `CopilotIsland.Bridge sample` sends a sample `SessionUpdatedEvent`.
  * redirected stdin validates each JSONL line as an `IslandEvent` and sends it to the app pipe.
* Added Trellis code-spec coverage for the bridge/event protocol in `.trellis/spec/backend/ipc-guidelines.md`.

Verified before this note was written:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 36 tests total (`CopilotIsland.Core.Tests`: 23, `CopilotIsland.App.Tests`: 13).
* Bridge smoke passes: app starts from `COPILOTISLAND_SURFACE=idle`, one visible WPF overlay exists, `CopilotIsland.Bridge sample` exits with code 0, the app remains responsive, and stderr is empty.

Architecture notes:

* This is the first real bridge-driven state stream, but it is not the complete hook server yet.
* Blocking permission/question responses, provider-compatible stdout response JSON, peer-disconnect cleanup, payload caps, hook installers, tray, shortcuts, sound, settings, and full diagnostics are still pending.
* `MainWindow.xaml` is still intentionally large while surface parity is being mapped; the spec allows decomposition once the compact strip, session rows, approval, question, and completion inputs stabilize.

### 2026-05-29: Platform Service Boundary Slice

Completed:

* Added a real `CopilotIslandSettings` model that mirrors the reference defaults for general behavior, display, sound, tray, and shortcut categories.
* Added `SettingsService` with JSON persistence under a configurable `SettingsStore:FilePath`; default storage is `%LOCALAPPDATA%\CopilotIsland\settings.json`.
* Added `IIslandSoundService` and `IslandSoundService` with the macOS reference event mapping:
  * `SessionStart` -> `8bit_start`
  * `TaskRoundComplete` / `Stop` -> `8bit_complete`
  * `PostToolUseFailure` -> `8bit_error`
  * `PermissionRequest` and question requests -> `8bit_approval`
  * `UserPromptSubmit` -> `8bit_submit`
  * boot -> `8bit_boot`
* Preserved the reference default that sound effects are disabled until settings enable them.
* Added `IApplicationCommandService` as the shared command target for shortcuts, tray, and future UI buttons.
* Added `GlobalShortcutService` as a hosted service. It reads settings-backed shortcut bindings and uses `RegisterHotKey` against the WPF window handle.
* Added `TrayIconService` as a hosted service, with the WinForms `NotifyIcon` implementation isolated behind `IWindowsTrayIcon` in `CopilotIsland.Windows`.
* Kept App free of direct WinForms references so the WPF DPI manifest remains the authority for overlay DPI behavior.
* Registered settings, sound, tray, shortcut, and command services through `Composition/ServiceCollectionExtensions.cs`.
* Updated Trellis architecture specs so future tray/shortcut/sound/settings work follows the same service and platform-adapter boundaries.

Verified in this slice:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors after moving the tray platform adapter to `CopilotIsland.Windows`.

Not yet done:

* Full settings window UI.
* Full tray menu commands behind reinstall hooks, diagnostics export, updates, and settings window.
* Full approval/question response commands.
* Terminal/client jump implementation.

### 2026-05-30: WPF View Decomposition Slice

Completed:

* Split the large overlay XAML into focused UserControls while preserving the existing `OverlayViewModel` binding surface:
  * `CompactStripView`
  * `SessionListView`
  * `ApprovalCardView`
  * `QuestionCardView`
  * `CompletionCardView`
* Reduced `MainWindow.xaml` to the transparent top-level overlay shell, island chrome, row layout, dashed divider, and composition of child controls.
* Moved shared XAML resources out of the window into `Resources/Styles/IslandTemplates.xaml`:
  * source icon converters;
  * surface visibility styles;
  * session card/status/prompt styles;
  * source badge template;
  * session row template;
  * question option template.
* Updated frontend component guidelines so future WPF sections use the same UserControl + shared ResourceDictionary pattern.

Verified in this slice:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors after the XAML split.

Not yet done:

* UserControls still inherit the parent `OverlayViewModel`; dedicated sub-view models are intentionally deferred until a section needs independent commands or state.
* Approval/question buttons are still fixture UI only; they do not yet send blocking responses back through the bridge.
* Repository-controlled screenshot baseline harness is still pending.

## Next Slice Planned: Blocking Approval/Question Response Flow

Goal:

* Upgrade the current one-way bridge event stream into the first interactive business flow: a bridge client can submit an approval or question request, wait for the WPF UI command, and receive a provider-compatible response before the bridge process exits.

Scope:

* Add shared Core response contracts for approval and question prompts.
* Extend the local pipe protocol from JSONL fire-and-forget events to support a request/response frame for blocking prompts while keeping existing JSONL event input working.
* Add an App-side pending prompt coordinator that stores waiters, applies `ApprovalRequestedEvent` / `QuestionRequestedEvent`, and resolves them from UI commands.
* Wire approval/question buttons through `IApplicationCommandService` or dedicated prompt commands instead of leaving them as fixture-only buttons.
* Extend `CopilotIsland.Bridge` with sample blocking commands for approval/question smoke tests.
* Add unit/integration tests for prompt response contracts, timeout/cancellation behavior where practical, and ViewModel/UI command wiring.

Non-goals for this slice:

* Full provider hook installer.
* Full provider-specific permission JSON variants beyond a minimal compatible response envelope.
* Transcript/session discovery.
* Terminal/client jump.
* Full settings UI.

Required verification:

* `dotnet build CopilotIsland.slnx`
* `dotnet test CopilotIsland.slnx`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
* Six-surface WPF runtime smoke.
* Bridge blocking approval/question smoke proving the bridge process waits and exits after the UI-side response is supplied.

### 2026-05-30: Blocking Approval/Question Response Flow

Completed:

* Added shared Core prompt response contracts:
  * `ApprovalDecision`
  * `ApprovalResponseSnapshot`
  * `QuestionResponseSnapshot`
  * `PromptResponseFactory`
* Added a bridge request/response protocol alongside the existing raw `IslandEvent` JSONL input:
  * message discriminator: `kind`
  * request kinds: `event`, `approval-request`, `question-request`
  * response command kinds: `approval-response-command`, `question-response-command`
  * response kinds: `ack`, `approval-response`, `question-response`, `error`
* Kept the existing one-way JSONL event path working for `CopilotIsland.Bridge sample` and redirected stdin.
* Changed the app-side Named Pipe listener to `PipeDirection.InOut` and `NamedPipeServerStream.MaxAllowedServerInstances`.
* Changed `IslandBridgeListenerService` to accept pipe clients concurrently so a blocking approval/question request does not prevent a second responder client from connecting.
* Added `PromptResponseService` as the pending prompt coordinator:
  * applies `ApprovalRequestedEvent` / `QuestionRequestedEvent`
  * waits by session id
  * resolves from UI/command responses
  * clears the prompt through `ApprovalResolvedEvent` / `QuestionResolvedEvent`
* Registered `IPromptResponseService` in the App composition root.
* Wired approval/question UI actions through `OverlayViewModel` `[RelayCommand]` methods and `IApplicationCommandService`.
* Extended `ApplicationCommandService` so global shortcuts and UI commands can resolve pending approval/question prompts through the same service boundary.
* Extended `CopilotIsland.Bridge` with blocking smoke commands:
  * `approval-sample`
  * `question-sample`
  * `respond-approval <sessionId> <allow|alwaysAllow|deny>`
  * `respond-question <sessionId>`
* Added tests for:
  * bridge message discriminator serialization and response round trip;
  * prompt response provider JSON;
  * pending approval/question wait and resolution;
  * ViewModel command forwarding;
  * DI registration for `IPromptResponseService`.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 45 tests total (`CopilotIsland.Core.Tests`: 25, `CopilotIsland.App.Tests`: 20).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passes.
* Six-surface WPF runtime smoke passes:
  * `collapsed`
  * `idle`
  * `session-list`
  * `approval`
  * `question`
  * `completion`
  * each state starts one visible responsive top-level WPF window.
* Ordinary bridge event smoke passes:
  * app starts from `COPILOTISLAND_SURFACE=idle`;
  * `CopilotIsland.Bridge sample` exits with code 0;
  * the app remains visible and responsive.
* Blocking bridge smoke passes:
  * `approval-sample` remains blocked until `respond-approval bridge-approval allow` connects;
  * approval responder exits 0;
  * approval sample exits 0 and prints `{"decision":"allow"}`;
  * `question-sample` remains blocked until `respond-question bridge-question` connects;
  * question responder exits 0;
  * question sample exits 0 and prints `{"skipped":false,"selectedOptions":["Blocking pipe"],"freeText":""}`.

Architecture notes:

* The bridge now has the first real bidirectional business flow. This is no longer only fixture-backed UI or fire-and-forget state streaming.
* The listener must remain concurrent. A blocking request occupies one pipe connection while waiting for UI resolution; responder clients need another pipe server instance.
* The response JSON is intentionally minimal and provider-compatible enough for the current bridge smoke path. Full provider-specific variants are still pending.
* Question confirmation is still minimal: the current UI command selects the first option. Full option selection, multi-select, free text, and "Other" parity remain pending.

Still pending after this slice:

* Full provider hook installer and verify/repair.
* Provider-specific permission/question response variants.
* Transcript/session discovery.
* Terminal/client jump and smart suppress.
* Full settings window UI.
* Repository-controlled screenshot baseline harness.

## Next Slice Planned: Repository-Controlled Runtime Smoke Scripts

Goal:

* Move the current WPF surface smoke, ordinary bridge smoke, and blocking approval/question smoke out of ad hoc chat-time PowerShell and into repo-controlled scripts so every future slice can re-run the same evidence.

Scope:

* Add a PowerShell verification script under `scripts/` for the six fixture island surfaces.
* Add a PowerShell verification script under `scripts/` for bridge event and blocking prompt flows.
* Scripts must build on the already compiled Debug outputs and fail fast with actionable errors when outputs are missing.
* Runtime scripts must clean up `CopilotIsland.App` / `CopilotIsland.Bridge` child processes they start.
* Surface smoke must continue to use Win32 top-level window enumeration by process id, not `Process.MainWindowHandle`.
* Bridge smoke must prove:
  * `sample` exits 0 while the app remains visible/responsive;
  * `approval-sample` blocks until `respond-approval` connects and then prints provider JSON;
  * `question-sample` blocks until `respond-question` connects and then prints provider JSON.
* Update Trellis quality/spec docs so future agents run the scripts instead of reconstructing inline PowerShell.

Non-goals for this slice:

* Screenshot pixel baselines or image comparison.
* Real provider hook installer.
* Full provider-specific response JSON variants.
* CI workflow wiring.

Required verification:

* `dotnet build CopilotIsland.slnx`
* `dotnet test CopilotIsland.slnx`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`

### 2026-05-30: Provider Hook, Terminal, Buddy, Remote, and Packaging Slice

Completed:

* Added `HookPayloadParser` in `CopilotIsland.Core` to normalize provider
  stdin payload aliases for event name, session id, tool name, tool input,
  workspace/cwd, model, prompt, and assistant response fields.
* Extended `CopilotIsland.Bridge` so redirected stdin can accept top-level
  `--source`, `--event`, and `--session` arguments, trim a leading UTF-8 BOM,
  and route provider approval/question payloads through the blocking bridge
  request/response path.
* Fixed Bridge top-level named argument parsing so provider stdin invocations do
  not lose `--source`, `--event`, or `--session` when no subcommand is present.
* Added `WindowsProviderHookInstaller` plus registry/options/report types in
  `CopilotIsland.Windows.ProviderHooks` to install/verify/repair managed hook
  entries across Claude-like JSON, nested JSON, flat JSON, Copilot JSON, Kiro
  agent JSON, Kimi TOML, and Cline file hooks.
* Wired hook reinstall/verify through `HookManagementService` and exposed the
  latest reinstall report at `%LOCALAPPDATA%\CopilotIsland\last-hook-reinstall.txt`.
* Added `WindowsTerminalActivationService` and
  `WindowsTerminalVisibilityService` in `CopilotIsland.Windows.TerminalActivation`
  for best-effort app/window matching and smart suppress foreground detection.
* Extended `IslandStateService` so completion auto-expand queueing and smart
  suppress remain App-service behavior, not Core reducer behavior.
* Added `BuddyProtocol` in `CopilotIsland.Core` with BLE UUIDs, frame builders,
  uplink decoding, brightness/orientation/model/stats/event/time/tool-history
  encoding, and source-to-mascot mapping.
* Added `RemoteMonitoring` contracts in `CopilotIsland.Core` for OpenSSH
  forward plans, reconnect backoff, and remote-session disconnect cleanup.
* Expanded diagnostics export to include metadata, settings, state, IPC status,
  provider config summaries, hook reports, and log snapshots without copying raw
  provider config contents.
* Added `scripts/publish-windows.ps1` and `.github/workflows/windows-dotnet.yml`
  to produce and upload a portable Windows package containing both the WPF app
  and the bridge executable.
* Updated settings and App service surfaces for hook, remote, and Buddy
  categories plus command routing for terminal jump, reinstall hooks, export
  diagnostics, and update-check commands.
* Added and updated tests for provider hook installation, Bridge payload
  parsing, Buddy protocol framing, remote monitoring, diagnostics export, App
  command routing, settings persistence, and island smart-suppress behavior.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 94 tests total (`CopilotIsland.Core.Tests`: 48, `CopilotIsland.App.Tests`: 46).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passes with bounds:
  * `collapsed`: `236x37`
  * `idle`: `190x37`
  * `session-list`: `620x411`
  * `approval`: `620x186`
  * `question`: `620x354`
  * `completion`: `620x199`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1` passes with the updated provider hook smoke:
  * `BridgeSampleExitCode = 0`
  * `ProviderHookWasBlocking = True`
  * `ProviderHookOutput = {"decision":"allow"}`
  * `ApprovalWasBlocking = True`
  * `ApprovalOutput = {"decision":"allow"}`
  * `QuestionWasBlocking = True`
  * `QuestionOutput = {"skipped":false,"selectedOptions":["Fire and forget"],"freeText":"manual smoke"}`
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64` passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip`.
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passes after the final spec/task updates.

Still pending after this slice:

* Real provider-specific plugin merge support for OpenCode and full TraeCli YAML.
* Real remote SSH process orchestration and hook upload/install.
* Real Buddy device manager and BLE/serial transport.
* More precise terminal tab/pane activation and visibility detection.
* Full question option selection/free-text parity beyond the current smoke path.
* Multi-DPI visual capture matrix and visual baseline promotion.

### 2026-05-30: Custom CLI Hook Definition Wiring

Completed:

* Added `CustomCliDefinition.Enabled` so custom provider definitions can be
  disabled independently from built-in source enablement.
* Added `WindowsProviderHookRegistry.CreateCustomProvider(...)` to turn
  settings-defined custom CLI rows into installer definitions with supported
  formats:
  * `claude` / `claude-json`
  * `nested` / `nested-json`
  * `flat` / `flat-json`
  * `copilot`
  * `kimi` / `kimi-toml` / `toml`
  * `kiro` / `kiro-agent`
  * `cline` / `cline-files` / `files`
* Extended `WindowsHookInstallerOptions` with `CustomProviders` and made
  `WindowsProviderHookInstaller` install/verify both built-in and custom
  providers.
* Updated `HookManagementService` so enabled custom CLI definitions are passed
  to the installer and added to `EnabledSources`; disabled custom definitions
  are filtered out.
* Updated diagnostics provider config summaries so custom CLI config paths are
  included as safe metadata summaries.
* Added tests covering custom provider installation and HookManagementService
  custom provider mapping/filtering.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 96 tests total (`CopilotIsland.Core.Tests`: 48, `CopilotIsland.App.Tests`: 48).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passes for all six fixture surfaces.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1` passes, including provider stdin blocking approval smoke.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64` passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip` (`1,926,564` bytes in the latest run).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passes.

Still pending after this slice:

* UI editing for custom CLI rows; this slice wires model/service/installer
  behavior only.
* OpenCode JSONC plugin merge and TraeCli YAML writer.

### 2026-05-30: TraeCli YAML And OpenCode Plugin Hook Installer Slice

Completed:

* Promoted TraeCli from a staged provider format to a real
  `WindowsHookFormat.TraeCliYaml` installer path.
* Added the TraeCli event matrix from the macOS reference:
  `session_start`, `session_end`, `user_prompt_submit`, `pre_tool_use`,
  `post_tool_use`, `post_tool_use_failure`, `permission_request`,
  `notification`, `subagent_start`, `subagent_stop`, `stop`, `pre_compact`,
  and `post_compact`.
* Implemented TraeCli YAML merge behavior:
  * emits a single managed `type: command` hook with multiple `matchers`;
  * preserves existing user hooks and comments;
  * replaces existing managed CopilotIsland/CodeIsland command blocks;
  * converts `hooks: []` into a list form;
  * preserves existing hook-list indentation where possible;
  * remains idempotent across repeated reinstall runs.
* Promoted OpenCode from a staged provider format to a real
  `WindowsHookFormat.OpenCodePlugin` installer path.
* Implemented OpenCode plugin installation:
  * writes `~/.config/opencode/plugins/copilotisland-opencode.js`;
  * registers the plugin as a `file://` reference;
  * prefers existing `opencode.jsonc`, otherwise uses `opencode.json`;
  * adds `$schema` when missing;
  * preserves JSONC comments, unrelated keys, and unrelated plugin refs;
  * removes old `codeisland` and `vibe-island` managed plugin refs;
  * refuses malformed or non-object OpenCode configs without overwriting them.
* Added a Windows bridge-forwarding OpenCode plugin scaffold. It is enough to
  launch `CopilotIsland.Bridge` for OpenCode events and blocking prompt events;
  deeper OpenCode runtime reply parity remains a future live-provider smoke
  target.
* Updated diagnostics provider summaries so OpenCode reports the active config
  target (`opencode.jsonc` when present, otherwise `opencode.json`) without
  copying raw config or plugin contents.
* Added installer tests for TraeCli YAML preservation/idempotence/flow-sequence
  handling and OpenCode JSONC merge/malformed-refusal/deduplication behavior.
* Updated backend specs with the executable TraeCli/OpenCode provider-hook
  contracts and diagnostics behavior.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 103 tests total
  (`CopilotIsland.Core.Tests`: 48, `CopilotIsland.App.Tests`: 55).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x354`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes, including provider stdin blocking approval smoke.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
  passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip`
  (`1,937,444` bytes in the latest run).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
  passes.
* `git diff --check` exits 0; Git reports only existing LF-to-CRLF conversion
  warnings for dirty files.

Still pending after this slice:

* Live provider smoke against installed TraeCli and OpenCode on a real Windows
  user profile.
* Full OpenCode runtime reply parity beyond the current bridge-forwarding
  scaffold.
* UI editing for custom CLI rows.
* Real remote SSH process orchestration and hook upload/install.
* Real Buddy device manager and BLE/serial transport.

### 2026-05-30: Custom CLI Settings UI Slice

Completed:

* Replaced the settings window's custom CLI count-only snapshot with an editable
  Hooks tab.
* Added `SettingsWindowViewModel` and `CustomCliEditorRowViewModel` in the App
  MVVM layer.
* Added custom CLI row editing for:
  * enabled state;
  * display name;
  * source id;
  * provider config path;
  * hook format;
  * config key.
* Added Add, Remove, and Save commands. Save persists through
  `ISettingsService.Update` and updates `Hooks.CustomClis`; the window does not
  write settings JSON or provider configs directly.
* Added trimming/default normalization for saved custom CLI definitions:
  * whitespace is trimmed from editable string fields;
  * blank format defaults to `claude`;
  * blank config key defaults to `hooks`.
* Updated `SettingsWindowService` to construct the settings ViewModel instead
  of passing a raw settings snapshot into the WPF window.
* Added ViewModel tests for projecting existing custom CLIs, add/save
  persistence, and remove-neighbor selection behavior.
* Updated frontend state-management specs with the settings-window custom CLI
  editing contract.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 106 tests total
  (`CopilotIsland.Core.Tests`: 48, `CopilotIsland.App.Tests`: 58).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x354`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes, including provider stdin blocking approval smoke.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
  passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip`
  (`1,948,356` bytes in the latest run).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
  passes.
* `git diff --check` exits 0; Git reports only existing LF-to-CRLF conversion
  warnings for dirty files.

Still pending after this slice:

* Real provider smoke against user-installed custom CLIs.
* Hook-source enable/disable editing UI for built-in providers.
* Full settings pages for remote hosts, Buddy devices, shortcuts, sound files,
  and appearance controls.
* Real remote SSH process orchestration and Buddy BLE/serial device manager.

### 2026-05-30: Repository-Controlled Runtime Smoke Scripts

Completed:

* Added `scripts/smoke-wpf-surfaces.ps1`.
  * Verifies `collapsed`, `idle`, `session-list`, `approval`, `question`, and `completion`.
  * Uses Win32 `EnumWindows` by process id instead of `Process.MainWindowHandle`.
  * Requires the Debug WPF executable to already exist.
  * Fails fast if `CopilotIsland.App` or `CopilotIsland.Bridge` is already running.
  * Cleans up the app process it starts.
* Added `scripts/smoke-bridge.ps1`.
  * Starts the app in `idle`.
  * Verifies `CopilotIsland.Bridge sample` exits 0 while the app stays visible and responsive.
  * Verifies `approval-sample` blocks until `respond-approval bridge-approval allow`, then prints `{"decision":"allow"}`.
  * Verifies `question-sample` blocks until `respond-question bridge-question`, then prints `{"skipped":false,"selectedOptions":["Blocking pipe"],"freeText":""}`.
  * Uses `System.Diagnostics.ProcessStartInfo` for bridge child processes so stdout, stderr, and exit codes are deterministic under Windows PowerShell.
  * Requires exclusive runtime access because the current pipe name is fixed.
* Updated backend quality guidelines with the repository-controlled smoke commands and the sequential runtime-smoke requirement.
* Updated IPC guidelines with the bridge smoke script and fixed-pipe exclusivity rule.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 45 tests total (`CopilotIsland.Core.Tests`: 25, `CopilotIsland.App.Tests`: 20).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passes for all six surfaces.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1` passes:
  * `BridgeSampleExitCode = 0`
  * `ApprovalWasBlocking = True`
  * `ApprovalOutput = {"decision":"allow"}`
  * `QuestionWasBlocking = True`
  * `QuestionOutput = {"skipped":false,"selectedOptions":["Blocking pipe"],"freeText":""}`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passes.

Architecture notes:

* Runtime smoke scripts must be run sequentially until the pipe name becomes session/process scoped.
* The scripts intentionally do not build. They verify the outputs produced by `dotnet build`, making build failures and runtime failures separate signals.
* This is still not a screenshot baseline harness; it is a deterministic startup/IPC smoke layer for future migration slices.

Still pending after this slice:

* Screenshot capture/baseline harness.
* Session/process-scoped pipe names for parallel integration tests.
* Full provider hook installer and verify/repair.
* Provider-specific response JSON variants.
* Full question UI selection/free-text parity.

## Next Slice Planned: Screenshot Capture Baseline Harness

Goal:

* Add a repo-controlled visual capture harness for the six WPF island fixture states so UI parity work has durable PNG evidence instead of one-off temp screenshots.

Scope:

* Add a PowerShell script under `scripts/` that starts the app for each `COPILOTISLAND_SURFACE` value and captures the visible overlay window.
* Use Win32 window enumeration by process id to locate the WPF overlay handle.
* Use a window capture path that works for the transparent/layered WPF overlay; direct full-screen `CopyFromScreen` is not reliable for this window style.
* Write one PNG per surface plus a contact sheet under `artifacts/visual-baselines/current/`.
* Fail if any capture is blank or smaller than the expected overlay bounds.
* Require exclusive runtime access just like the smoke scripts.
* Update quality/frontend specs with the capture command and visual evidence expectations.

Non-goals for this slice:

* Pixel-diff assertions against a blessed baseline.
* CI screenshot comparison.
* Multi-DPI capture matrix.
* Fixing visual mismatches discovered by the screenshots.

Required verification:

* `dotnet build CopilotIsland.slnx`
* `dotnet test CopilotIsland.slnx`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`

### 2026-05-30: Screenshot Capture Baseline Harness

Completed:

* Added `scripts/capture-wpf-surfaces.ps1`.
  * Starts the WPF app once per fixture surface.
  * Uses `COPILOTISLAND_SURFACE` values:
    * `collapsed`
    * `idle`
    * `session-list`
    * `approval`
    * `question`
    * `completion`
  * Locates the visible top-level WPF window by process id via Win32 `EnumWindows`.
  * Captures the overlay window with `PrintWindow`.
  * Rejects blank captures.
  * Rejects unexpectedly small capture bounds.
  * Cleans up the app process after each surface.
  * Requires exclusive runtime access, matching the smoke scripts.
* Writes generated visual evidence under `artifacts/visual-baselines/current/`:
  * one PNG per surface;
  * `contact-sheet.png` for review.
* Added `artifacts/` to `.gitignore` so generated PNG evidence does not pollute source control before a deliberate baseline-promotion workflow exists.
* Updated backend quality guidelines with the capture command, generated output path, and `PrintWindow` requirement.
* Updated frontend component guidelines so WPF visual/layout changes require screenshot capture and contact-sheet review.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 45 tests total (`CopilotIsland.Core.Tests`: 25, `CopilotIsland.App.Tests`: 20).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passes for all six surfaces.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1` passes and writes:
  * `artifacts/visual-baselines/current/collapsed.png`
  * `artifacts/visual-baselines/current/idle.png`
  * `artifacts/visual-baselines/current/session-list.png`
  * `artifacts/visual-baselines/current/approval.png`
  * `artifacts/visual-baselines/current/question.png`
  * `artifacts/visual-baselines/current/completion.png`
  * `artifacts/visual-baselines/current/contact-sheet.png`
* Manual contact-sheet review confirms the capture is not blank and all six states are visible.

Visual observations:

* Captured bounds are currently 620x560 for every state.
* `collapsed` and `idle` visually occupy only the compact top strip inside a larger transparent window area. This is now visible in the contact sheet and should be handled in a later layout/window-sizing parity slice, not hidden by the capture harness.

Still pending after this slice:

* Blessed baseline promotion and pixel-diff assertions.
* Multi-DPI capture matrix.
* Collapsed/idle tight visual/window bounds parity.
* Full visual parity tuning against `example/docs/images/notch-panel.png`.

## Next Slice Planned: Collapsed/Idle Tight Window Bounds

Goal:

* Make compact states use compact real window bounds instead of rendering inside the expanded 620x560 window canvas.

Scope:

* Add App ViewModel projection for panel height, keeping sizing logic out of Core.
* Bind `MainWindow` width and height to ViewModel dimensions.
* Reposition the overlay after the WPF window size changes so the island remains top-centered.
* Keep expanded states (`session-list`, `approval`, `question`, `completion`) at the current expanded panel bounds.
* Update smoke/capture scripts so they report and validate per-surface window dimensions.
* Update tests for collapsed, idle, and expanded dimensions plus derived property notifications.
* Update Trellis docs with the compact/expanded sizing contract.

Non-goals for this slice:

* Hover expansion/collapse behavior.
* Animation timing.
* Pixel-diff baseline promotion.
* Final visual tuning against the macOS reference.

Required verification:

* `dotnet build CopilotIsland.slnx`
* `dotnet test CopilotIsland.slnx`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`

### 2026-05-31: Runtime Parity Completion Slice

Completed:

* Added `TranscriptReader` in Core.
  * Reads only transcript tails.
  * Extracts model plus recent user/assistant messages from Codex
    `event_msg` / `response_item` JSONL and Claude-like `message.role`
    transcript shapes.
* Added `ISessionDiscoveryService` and `SessionDiscoveryService`.
  * Watches enabled provider store roots when they exist.
  * Scans recent JSONL/NDJSON/JSON/log files.
  * Applies discovered transcript-backed sessions through
    `IIslandStateService.Apply(new SessionUpdatedEvent(..., Activate:false))`.
  * Exposes discovery snapshots for diagnostics without copying raw transcript
    contents.
* Added `ISessionPersistenceService` and `SessionPersistenceService`.
  * Restores non-fixture sessions from
    `%LOCALAPPDATA%\CopilotIsland\sessions.json`.
  * Skips stale sessions outside the configured timeout.
  * Debounces runtime state saves and filters design fixture sessions.
* Added `BridgeEventDispatcher` so local Named Pipe and remote relay traffic use
  one App-side prompt/state/sound dispatch path.
* Added `RemoteHookRelayService`.
  * Listens on `127.0.0.1:41092`.
  * Accepts remote provider JSON payloads over the SSH reverse-forward target.
  * Blocks for approval/question responses and returns provider-compatible JSON.
* Extended remote monitoring.
  * Added OpenSSH reverse forward planning with `-R`.
  * Starts remote SSH reverse forwards to the local relay.
  * Uploads generated Python and OpenCode remote hook scripts.
  * Runs bounded remote configure commands for Claude-like, Codex, TraeCli, and
    OpenCode hook installation.
  * Records remote hook install snapshots alongside connection snapshots.
* Extended `HookPayloadParser` so remote payloads can carry `source` and
  `remoteHostId`; resulting sessions are marked `IsRemote=true` and can be
  removed by remote disconnect cleanup.
* Added `IBuddyTransport` and `BuddyTransport`.
  * Supports `serial:COMx` / `COMx` targets via `System.IO.Ports` reflection so
    the app does not require a hard serial package dependency.
  * Supports `file:<path>` frame logging for transport diagnostics.
  * Keeps physical transport details outside Core and behind
    `BuddyDeviceService`.
* Extended diagnostics archive entries:
  * `remote-hook-installs.json`;
  * `session-discovery.json`;
  * `session-persistence.json`;
  * existing `remote-monitoring.json` and `buddy.json` now include the new
    runtime snapshots.
* Updated composition and unit-test surfaces for the new services and Core
  contracts.
* Updated backend specs for session discovery/persistence, remote reverse
  forwarding/install/relay, Buddy transport, and diagnostics.

Validation:

* Deferred by request. The user explicitly asked to stop testing until all
  migration implementation work is completed end-to-end.

Next verification pass:

* `dotnet build CopilotIsland.slnx`
* `dotnet test CopilotIsland.slnx`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`

### 2026-05-31: Built-in Provider Source Settings UI Slice

Completed:

* Added built-in provider source rows to `SettingsWindowViewModel`, projected
  from `WindowsProviderHookRegistry.BuiltInProviders`.
* Added per-provider enable/disable state and an
  `EnabledProviderSourceCount` derived property with row-level change
  notifications.
* Updated `SaveCommand` so one settings save persists both:
  * sorted distinct built-in provider source ids to `Hooks.EnabledSources`;
  * custom CLI rows to `Hooks.CustomClis`.
* Kept custom CLI source enablement out of `Hooks.EnabledSources`; enabled
  custom providers are still merged by `HookManagementService` during hook
  reinstall.
* Updated the Hooks tab with a dense built-in provider table above the custom
  CLI editor table.
* Updated the Summary tab hook-source count to show enabled built-in providers
  against the built-in provider total.
* Added ViewModel tests for:
  * built-in provider projection from the registry;
  * honoring existing `Hooks.EnabledSources`;
  * provider toggle notifications;
  * save persistence for built-in source toggles without forcing custom CLI
    sources into `Hooks.EnabledSources`.
* Updated frontend state-management specs with the settings-window hook editing
  contract.
* Updated backend quality specs with the WPF build/test sequential-execution
  constraint after confirming concurrent `dotnet build` and App test runs can
  create transient `CS2012` file-lock failures.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test tests/CopilotIsland.App.Tests/CopilotIsland.App.Tests.csproj --filter SettingsWindowViewModelTests`
  passes: 6 tests.
* `dotnet test CopilotIsland.slnx` passes: 109 tests total
  (`CopilotIsland.Core.Tests`: 48, `CopilotIsland.App.Tests`: 61).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x354`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes, including provider stdin blocking approval, approval response, and
  question response smoke paths.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
  passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip`
  (`1,950,464` bytes in the latest run).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
  passes.
* `git diff --check` exits 0; Git reports only existing LF-to-CRLF conversion
  warnings for dirty files.

Still pending after this slice:

* Full settings pages for remote hosts, Buddy devices, shortcuts, sound files,
  and appearance controls.
* Real provider smoke against user-installed custom CLIs and built-in provider
  configs.
* Real remote SSH process orchestration and Buddy BLE/serial device manager.

### 2026-05-31: Settings Multi-Page Editing Slice

Completed:

* Expanded `SettingsWindowViewModel` from hook-only editing to multi-section
  settings editing for:
  * general settings;
  * behavior settings;
  * display/appearance settings;
  * sound settings and custom sound paths;
  * tray enablement;
  * shortcut bindings;
  * remote hosts;
  * Buddy companion settings.
* Kept settings editing as App presentation state. Each editor projects from
  immutable settings records and converts back through `ISettingsService.Update`
  on one global save.
* Added settings value normalization on save:
  * string settings trim surrounding whitespace;
  * positive intervals/counts floor to a safe minimum;
  * sound volume clamps to `0..100`;
  * Buddy brightness clamps to `10..100`;
  * mascot speed clamps to `10..300`;
  * collapsed width scale clamps to `50..200`;
  * non-positive remote ports fall back to `22`;
  * invalid shortcut modifier text falls back to `ShortcutModifiers.None`.
* Added remote host add/remove commands with neighbor selection and
  `RemoteHostCount` notifications.
* Reworked `SettingsWindow.xaml` into editable tabs:
  * Summary;
  * General;
  * Behavior;
  * Display;
  * Sound;
  * Keys;
  * Remote;
  * Buddy;
  * Hooks.
* Moved Save to a window-level command so every settings tab shares one
  persistence boundary.
* Added ViewModel tests for scalar settings round-trip, trim/clamp behavior,
  sound custom paths, shortcut persistence, and remote host add/remove behavior.
* Updated frontend state-management specs with the settings-window section
  editing contract.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test tests/CopilotIsland.App.Tests/CopilotIsland.App.Tests.csproj --filter SettingsWindowViewModelTests`
  passes: 8 tests.
* `dotnet test CopilotIsland.slnx` passes: 111 tests total
  (`CopilotIsland.Core.Tests`: 48, `CopilotIsland.App.Tests`: 63).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x354`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes, including provider stdin blocking approval, approval response, and
  question response smoke paths.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
  passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip`
  (`1,984,506` bytes in the latest run).

Still pending after this slice:

* Real settings actions behind some pages remain future integration work:
  remote SSH process orchestration, Buddy BLE/serial scanning/pairing, and
  shortcut registration UI validation.
* Real provider smoke against user-installed custom CLIs and built-in provider
  configs.
* Settings screenshot/baseline coverage is not yet part of the repo-controlled
  visual capture harness, which currently covers only island fixture surfaces.

### 2026-05-31: Update Check Feed Completion Slice

Completed:

* Replaced the remaining `UpdateCheckService` placeholder with a real GitHub
  Releases update check:
  * default repository is `sinoser/CopilotIsland`;
  * stable checks call GitHub's latest-release endpoint;
  * prerelease-inclusive checks call the releases list and skip draft releases;
  * tag comparison normalizes a leading `v` and compares against the current
    assembly informational version;
  * 404, timeout, HTTP, invalid JSON, and empty release-list cases produce
    command-safe status messages instead of escaping to tray command callers.
* Added `UpdateSettings` to persisted settings:
  * `Repository`;
  * `FeedUrl`;
  * `IncludePrerelease`;
  * `CheckTimeoutSeconds`.
* Added an editable `Updates` page and summary rows to the WPF settings
  ViewModel/XAML. Save remains the single `ISettingsService.Update` boundary.
* Extended `IUpdateCheckService` with `GetSnapshot()` and added
  `update-check.json` to diagnostics export.
* Added unit-test contracts for stable endpoint selection, prerelease list
  selection, draft skipping, missing-feed handling, update settings
  trim/clamp persistence, and diagnostics archive membership.
* Updated backend/frontend Trellis specs with the Windows update-check and
  diagnostics contracts.

Validation:

* Deferred by user instruction: implementation work is being completed first,
  then build/test/smoke validation will run as one pass.

### 2026-05-31: Remote Runner And Buddy App Service Slice

Completed:

* Added `IRemoteMonitoringService` and `RemoteMonitoringService`.
  * Runs as an App hosted service.
  * Reads `RemoteSettings` and starts one OpenSSH forward process for each
    enabled auto-connect remote host.
  * Uses `RemoteForwardPlanner` for structured executable/argument/env
    planning instead of shell command concatenation.
  * Derives deterministic local forward ports per host id and forwards to the
    current remote hook port.
  * Captures connection snapshots including status, local/remote ports, command
    preview, last message, exit code, and start time.
  * Clears remote sessions through `RemoteSessionCleanup` when a forward exits
    or a host is disconnected.
  * Schedules bounded reconnects while global and per-host auto-connect remain
    enabled.
* Added `IBuddyDeviceService` and `BuddyDeviceService`.
  * Runs as an App hosted service.
  * Listens to settings and island state changes.
  * Converts active session state into `BuddyProtocol` frames for brightness,
    orientation, stats, mascot/status/tool, workspace, model, messages, tool
    history, subagent count, and event hints.
  * Maintains a bounded recent-frame buffer for diagnostics.
  * Routes Buddy uplink approve/deny/skip commands through
    `IApplicationCommandService`.
* Registered both services in the App composition root.
* Extended diagnostics export with:
  * `remote-monitoring.json`;
  * `buddy.json`.
* Updated backend integration specs with the Remote runner, Buddy App service,
  and diagnostics contracts.

Validation:

* Deferred by request. The user explicitly asked to stop testing until the
  remaining migration implementation is completed end-to-end.

Still pending after this slice:

* Physical Buddy BLE/serial transport behind `IBuddyDeviceService`.
* Remote hook upload/install orchestration and remote event listener endpoint.
* Session discovery/transcript tailing for real provider stores.
* Settings screenshot/baseline coverage.
* Real provider smoke against installed Windows CLIs.

### 2026-05-30: Animation Token And Transition Skeleton

Completed:

* Added `Resources/Styles/IslandAnimations.xaml` with WPF animation resources
  mapped from the macOS reference:
  * open: `420ms` plus `BackEase`;
  * close: `380ms` plus `QuadraticEase`;
  * pop: `300ms` plus `BackEase`;
  * micro: `120ms` plus `CubicEase`;
  * blur/fade radius: `5`;
  * compact text morph blur radius: `4`.
* Merged the animation resource dictionary from `App.xaml` after the base visual
  tokens and before templates.
* Added `IslandAnimationTokens` as the WPF-only resource lookup/helper boundary
  for duration, double, easing, and `DoubleAnimation` application.
* Updated `MainWindow` to animate:
  * real shell/window width changes from `OverlayViewModel.PanelWidth`;
  * compact-to-expanded scale;
  * expanded divider/body blur-fade on surface transitions.
* Updated `CompactStripView` to run short blur/fade morph transitions for
  compact title/detail changes by observing ViewModel property notifications.
* Added `IslandAnimationResourceTests` so animation XAML resources are covered
  by executable tests without exposing internal helper APIs.
* Updated frontend specs with the animation resource and code-behind boundary
  contract.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 52 tests total
  (`CopilotIsland.Core.Tests`: 25, `CopilotIsland.App.Tests`: 27).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x348`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
  passes and writes refreshed captures plus `contact-sheet.png`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval`
  passes and records desktop composition at `620x186` on the current
  `1536x864` screen.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes:
  * `BridgeSampleExitCode = 0`;
  * `ApprovalWasBlocking = True`;
  * `ApprovalOutput = {"decision":"allow"}`;
  * `QuestionWasBlocking = True`;
  * `QuestionOutput = {"skipped":false,"selectedOptions":["Blocking pipe"],"freeText":""}`.
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
  passes.

Notes:

* Do not run `capture-wpf-surfaces.ps1` and `smoke-bridge.ps1` concurrently.
  Both scripts require exclusive access to CopilotIsland runtime processes and
  the shared Named Pipe; running them in parallel can break a responder client
  even when the bridge implementation is correct.

Still pending after this slice:

* More faithful spring physics beyond WPF easing approximations.
* Completion pop/auto-expand queue behavior.
* Real question selection/free-text interaction parity.
* Pixel-diff baseline promotion and multi-DPI capture matrix.

### 2026-05-30: Interactive Question, Completion Queue, And Command Entrypoints

Completed:

* Replaced fixture-only question confirmation with real App-side interaction
  state:
  * added `QuestionOptionViewModel`;
  * added single-select and multi-select toggle handling in `OverlayViewModel`;
  * added free-text binding for question prompts that allow text;
  * confirm now sends selected options and trimmed free text through
    `IApplicationCommandService.ResolveQuestion`;
  * skip still sends an empty skipped response.
* Changed `QuestionCardView` to bind to `OverlayViewModel.QuestionOptions` and
  a real `TextBox` instead of rendering inert fixture options and `Other...`
  placeholder text.
* Added `QuestionOptionMarkConverter` plus selected-state question option
  styling.
* Extended `CopilotIsland.Bridge respond-question`:
  * `respond-question <sessionId> [--select option] [--text text] [--skip]`;
  * bridge smoke now proves a custom selected option and free-text response.
* Added App-side completion auto-expand queueing in `IslandStateService`:
  * completion events wait behind pending approval/question cards;
  * completion events wait behind a visible completion card;
  * queued completions drain when the blocking/visible completion surface
    clears;
  * `Behavior.AutoExpandOnCompletion=false` suppresses completion popups.
* Added concrete command entrypoint services for tray/menu/global command
  actions that were previously log-only:
  * `ISettingsWindowService` with `SettingsWindow`;
  * `IDiagnosticsExportService` producing a zip containing `metadata.json`,
    `settings.json`, and `state.json`;
  * `IHookManagementService` writing a hook reinstall report without modifying
    provider files yet;
  * `IUpdateCheckService` returning a current-version status until a Windows
    update feed exists.
* Updated composition registrations and tests for the new service boundaries.
* Updated Trellis specs for:
  * `respond-question` bridge arguments;
  * question selection/free-text ViewModel ownership;
  * completion queue ownership;
  * command entrypoint service boundaries.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 62 tests total
  (`CopilotIsland.Core.Tests`: 27, `CopilotIsland.App.Tests`: 35).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x354`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
  passes and writes refreshed captures plus `contact-sheet.png`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface question`
  passes and records desktop composition at `620x354` on the current
  `1536x864` screen.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes when run alone:
  * `BridgeSampleExitCode = 0`;
  * `ApprovalWasBlocking = True`;
  * `ApprovalOutput = {"decision":"allow"}`;
  * `QuestionWasBlocking = True`;
  * `QuestionOutput = {"skipped":false,"selectedOptions":["Fire and forget"],"freeText":"manual smoke"}`.
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
  passes.

Notes:

* `capture-wpf-surfaces.ps1`, `smoke-wpf-surfaces.ps1`, and
  `smoke-bridge.ps1` still must not be run concurrently because they all start
  and stop app/bridge processes around the fixed local Named Pipe.

Still pending after this slice:

* Provider-specific permission/question response variants beyond the current
  provider-compatible JSON shape.
* Real hook installers that modify provider config files.
* Real Windows update feed/installer integration.
* Remote SSH monitoring, Buddy protocol/device manager, terminal activation,
  smart suppress, pixel-diff baselines, and multi-DPI capture matrix.

### 2026-05-30: Current Layout Contract After Full-Screen Height Bug Review

Current source of truth:

* Compact surfaces:
  * `collapsed`: real window `236x37`;
  * `idle`: real window `190x37`.
* Expanded surfaces:
  * width is `OverlayViewModel.PanelWidth` and currently `620`;
  * height is WPF content-driven via `MainWindow.SizeToContent=Height`;
  * `PanelHeight` is not part of the current MVVM contract;
  * fixed expanded `620x560` is not part of the current contract.
* Verification must include both:
  * per-window `PrintWindow` capture for content/bounds;
  * full-screen desktop composition capture for black-empty-region regressions.

Latest measured bounds:

* `collapsed`: `236x37`
* `idle`: `190x37`
* `session-list`: `620x411`
* `approval`: `620x186`
* `question`: `620x348`
* `completion`: `620x199`

Latest verification:

* `dotnet build CopilotIsland.slnx` passed with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passed: 51 tests total.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passed.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1` passed.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval` passed and recorded `620x186` on a `1536x864` screen.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1` passed.
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passed.

Next slice should continue from hover/animation or remaining service parity,
not from the superseded `PanelHeight` / fixed `620x560` approach.

### 2026-05-30: Content-Driven Expanded Height And Full-Screen Composition Evidence

Completed:

* Replaced the previous fixed expanded `620x560` sizing model with
  content-driven expanded height:
  * `collapsed`: real window `236x37`;
  * `idle`: real window `190x37`;
  * `session-list`: width `620`, measured height currently `411`;
  * `approval`: width `620`, measured height currently `186`;
  * `question`: width `620`, measured height currently `348`;
  * `completion`: width `620`, measured height currently `199`.
* Removed the `OverlayViewModel.PanelHeight` sizing source. The App ViewModel
  now owns only the width projection; WPF content measurement owns expanded
  height through `MainWindow.SizeToContent=Height`.
* Kept compact surfaces from measuring expanded body content by keeping the
  expanded body collapsed outside expanded surfaces.
* Added bottom safety margin to the expanded body so content-driven height does
  not visually press approval/completion content into the bottom edge.
* Added `scripts/capture-wpf-fullscreen.ps1`.
  * Starts a selected fixture surface.
  * Finds the visible overlay window by process id.
  * Captures the real desktop using Win32 `BitBlt` with `CAPTUREBLT`, rather
    than plain `CopyFromScreen`.
  * Fails when the captured overlay region is blank, so invalid desktop-only
    screenshots cannot be used as evidence.
  * Writes `fullscreen-<surface>.png` and `fullscreen-<surface>.json` under
    `artifacts/visual-baselines/current/`.
* Updated Trellis frontend/backend specs:
  * removed fixed expanded `620x560` as the current contract;
  * removed `PanelHeight` as the current MVVM sizing projection;
  * documented that full-screen desktop composition capture is required for
    black-empty-region regressions that `PrintWindow` alone can miss.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 51 tests total
  (`CopilotIsland.Core.Tests`: 25, `CopilotIsland.App.Tests`: 26).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with content-driven bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x348`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
  passes and writes the same measured bounds to
  `artifacts/visual-baselines/current/`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval`
  passes and records a real desktop-composition window of `620x186` on the
  current `1536x864` primary screen.
* Manual screenshot review confirms the old large black `620x560` approval
  rectangle is no longer the active window geometry. The dark background visible
  around the island in full-screen capture is the desktop/background, not a
  fixed-height WPF island canvas.

Superseded notes:

* The earlier `Collapsed/Idle Tight Window Bounds` note that described
  expanded states as `620x560` is no longer the current architecture.
* The earlier `OverlayViewModel.PanelHeight` projection is intentionally
  removed. Do not reintroduce it for normal expanded island height; only use a
  separate max-height policy if user settings require scroll/clamp behavior.
* The earlier note saying full-screen `CopyFromScreen` is not useful was too
  broad. Plain `CopyFromScreen` can miss layered WPF windows, but full-screen
  desktop composition must still be validated with a capture path that includes
  layered windows.

### 2026-05-30: Collapsed/Idle Tight Window Bounds

Completed:

* Added `OverlayViewModel.PanelHeight` as App-side UI projection.
* Kept sizing logic out of `CopilotIsland.Core`.
* Added derived property notification coverage for `PanelHeight`.
* Updated `MainWindow` to synchronize real WPF `Width` / `Height` from `OverlayViewModel.PanelWidth` / `PanelHeight`.
* Kept `MainWindow` code-behind scoped to WPF window-specific behavior:
  * apply window bounds;
  * reposition after source initialization, content rendering, and size changes;
  * detach ViewModel property handler on close.
* Updated `OverlayPlacementService` so it centers and constrains the current window size instead of forcing every state back to expanded dimensions.
* Updated `scripts/smoke-wpf-surfaces.ps1` to verify per-surface window bounds:
  * `collapsed`: `236x37`
  * `idle`: `190x37`
  * expanded states: `620x560`
* Updated `scripts/capture-wpf-surfaces.ps1` to validate per-surface capture bounds and allow compact 37px-tall captures.
* Updated frontend/backend Trellis specs with the window bounds contract and verification expectations.

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 51 tests total (`CopilotIsland.Core.Tests`: 25, `CopilotIsland.App.Tests`: 26).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passes with bounds:
  * `collapsed`: `236x37`
  * `idle`: `190x37`
  * `session-list`: `620x560`
  * `approval`: `620x560`
  * `question`: `620x560`
  * `completion`: `620x560`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1` passes and writes matching bounds into `artifacts/visual-baselines/current/`.
* Manual contact-sheet review confirms `collapsed` and `idle` are now compact window captures rather than compact content inside a `620x560` canvas.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1` passes:
  * `BridgeSampleExitCode = 0`
  * `ApprovalWasBlocking = True`
  * `ApprovalOutput = {"decision":"allow"}`
  * `QuestionWasBlocking = True`
  * `QuestionOutput = {"skipped":false,"selectedOptions":["Blocking pipe"],"freeText":""}`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion` passes.

Architecture notes:

* `OverlayViewModel` is now the source of truth for both panel width and panel height.
* `OverlayPlacementService` owns monitor/work-area centering only; it must not decide the visual state size.
* The previous `620x560` compact screenshot problem is fixed at the real window-boundary level, not hidden by crop logic.

Still pending after this slice:

* Hover delay, expand/collapse transitions, and animation parity.
* Pixel-diff baseline promotion.
* Multi-DPI visual capture matrix.
* Full visual tuning against `example/docs/images/notch-panel.png`.

## Next Slice Planned: Hover Expand/Collapse Interaction Skeleton

Goal:

* Add the first real compact-to-expanded interaction skeleton: compact surfaces expand after hover delay and return to the compact base state after mouse leave, without changing bridge/business state.

Scope:

* Add App ViewModel interaction state for hover-expanded presentation.
* Preserve Core state as the business source of truth; hover expansion is UI presentation only.
* Add commands/methods for pointer enter/leave so WPF code-behind only forwards UI events.
* Use a short hover delay before expanding.
* Collapse back to the underlying compact surface after mouse leave.
* Keep approval/question/completion business surfaces expanded and non-collapsible by hover leave while pending/completion state is active.
* Update ViewModel tests for hover delay, collapse, and prompt/completion non-collapse behavior.
* Update WPF smoke/capture expectations only if the fixture startup surface semantics change.

Non-goals for this slice:

* Spring/pop/blur/fade animation parity.
* Real mouse automation smoke.
* Completion auto-expand queue.
* Smart suppress.

Required verification:

* `dotnet build CopilotIsland.slnx`
* `dotnet test CopilotIsland.slnx`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`

### 2026-06-01: Current Validation Pass And Remaining Gaps

Verified:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 121 tests total
  (`CopilotIsland.App.Tests`: 67, `CopilotIsland.Core.Tests`: 54).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x354`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes:
  * provider stdin approval blocks and returns `{"decision":"allow"}`;
  * approval sample blocks and returns `{"decision":"allow"}`;
  * question sample blocks and returns selected option/free-text JSON.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
  passes and writes six surface captures plus `contact-sheet.png` under
  `artifacts/visual-baselines/current/`.
* Manual contact-sheet review confirms all six captured states are visible and
  nonblank.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval`
  passes with a `620x186` approval window on the current `1536x864` screen.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
  passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip`
  (`2,044,487` bytes in the latest run).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
  passes.
* `git diff --check` exits 0; Git reports only existing LF-to-CRLF conversion
  warnings for dirty files.

Still pending after this validation pass:

* Real provider smoke against installed Windows CLIs and user custom-provider
  configs. OpenCode runtime reply parity still needs a live provider smoke path
  beyond the current bridge-forwarding scaffold.
* OS tray/menu screenshot coverage is still not part of the repo-controlled
  visual capture harness. Current captures cover island fixture surfaces and
  the settings window; tray menu command coverage is executable through unit
  tests.
* Pixel-diff baseline promotion, CI screenshot comparison, multi-DPI visual
  capture matrix, and final visual tuning against `Example/docs/images/notch-panel.png`.
* Buddy functional completeness should be preserved through protocol, service,
  diagnostics, and transport-boundary tests. Real Buddy hardware smoke is not
  required for this migration pass.
* Remote SSH functional completeness should be preserved through forward
  planning, hook install planning, relay, diagnostics, and service tests. Real
  remote-host smoke is not required for this migration pass.
* Terminal tab/pane precision and live shortcut-registration validation beyond
  the current app/window fallback and unit-test coverage.
* Signed installer and automatic update installation path. Current packaging is
  a verified unsigned portable zip plus GitHub Releases update-check support.
* Commit/finish workflow. The working tree still contains the WPF conversion
  changes and needs an explicit task commit before `/trellis:finish-work`.

### 2026-06-01: Settings Capture Coverage Slice

Completed:

* Added a capture-only startup target:
  * `COPILOTISLAND_CAPTURE_TARGET=settings`;
  * `ApplicationHostService` opens `SettingsWindow` after the overlay starts
    when this target is present;
  * the normal product startup path is unchanged when the target is absent.
* Extended `scripts/capture-wpf-surfaces.ps1`:
  * captures the existing six island fixture surfaces;
  * also captures `settings.png`;
  * uses the largest visible top-level window for the settings target because
    both the overlay and settings window are visible in that process;
  * includes the settings window in `contact-sheet.png`.
* Updated frontend/backend Trellis specs so future visual checks treat the
  settings window as part of the repo-controlled capture set.

Validation:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 121 tests total
  (`CopilotIsland.App.Tests`: 67, `CopilotIsland.Core.Tests`: 54).
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
  passes and now captures:
  * the six island fixture surfaces;
  * `settings`: `880x720`.
* Manual contact-sheet review confirms the settings window is visible and
  nonblank in `contact-sheet.png`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes for the six original island fixture surfaces.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval`
  passes with a `620x186` approval window on the current `1536x864` screen.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes, including provider stdin approval, approval sample, and question
  sample blocking response paths.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
  passes and creates `artifacts/windows/CopilotIsland-windows-win-x64.zip`
  (`2,046,111` bytes in the latest run).

### 2026-06-01: Tray Menu Contract Coverage Slice

Completed:

* Added App-layer tray menu tests that verify:
  * tray startup respects `Tray.Enabled`;
  * menu order is Settings, Reinstall Hooks, Export Diagnostics, Check Updates,
    separator, Quit;
  * each menu item routes to the matching `IApplicationCommandService` method;
  * tray double-click routes to `TogglePanel`;
  * stop hides the tray icon.
* Kept OS tray rendering behind `IWindowsTrayIcon`; the test uses a fake tray
  icon instead of automating the Windows notification area.

Validation:

* `dotnet test tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --filter TrayIconServiceTests --verbosity minimal`
  passes: 3 tests.

### 2026-06-01: Buddy And Remote Functional Coverage Slice

Completed:

* Added Buddy App-service tests that verify:
  * disabled Buddy settings close the transport and publish a disabled snapshot;
  * enabled Buddy settings convert current island state into transport-written
    frames for brightness, orientation, stats, mascot, workspace, model, and
    event data;
  * recent frame snapshots stay aligned with written frames;
  * Buddy approve/deny/skip uplink commands route through
    `IApplicationCommandService.Execute`.
* Added Remote monitoring App-service tests that verify:
  * invalid auto-connect hosts are recorded as invalid without starting SSH;
  * missing-host hook install requests create a `missing` install report;
  * stopping the service removes connection snapshots.
* Confirmed current scope: Buddy and Remote are required to be functionally
  complete and covered by protocol/service/diagnostics tests, but real hardware
  and real remote-host smoke are not required for this migration pass.

Validation:

* `dotnet test tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --filter BuddyDeviceServiceTests --verbosity minimal`
  passes: 3 tests.
* `dotnet test tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --filter "BuddyDeviceServiceTests|RemoteMonitoringServiceTests" --verbosity minimal`
  passes: 6 tests.

### 2026-06-01: Final WPF Migration Quality Gate

Completed:

* Fixed `OverlayViewModel` test instability by removing the dependency on the
  global `System.Windows.Application.Current.Dispatcher` for state mutation.
  The ViewModel now captures the construction-time `SynchronizationContext` and
  uses that as the UI context boundary, falling back to synchronous execution in
  headless unit tests.
* Reviewed the refreshed `contact-sheet.png`; the six island surfaces and the
  settings window are visible and nonblank.
* Promoted the reviewed WPF visual baselines under
  `tests/visual-baselines/wpf/`, including the migrated settings window.
* Confirmed Buddy and Remote SSH remain in the required scope for this pass as
  functional code plus protocol/service/diagnostics/transport-boundary tests.
  Real Buddy hardware smoke and real remote-host SSH smoke are intentionally not
  part of this gate per current user direction.

Validation:

* `dotnet build CopilotIsland.slnx` passes with 0 warnings and 0 errors.
* `dotnet test CopilotIsland.slnx` passes: 130 tests total
  (`CopilotIsland.Core.Tests`: 54, `CopilotIsland.App.Tests`: 76).
* Regression filter for
  `OverlayViewModelTests.HoverCollapsedSurface_ExpandsAfterDelay` passes.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`
  passes with bounds:
  * `collapsed`: `236x37`;
  * `idle`: `190x37`;
  * `session-list`: `620x411`;
  * `approval`: `620x186`;
  * `question`: `620x354`;
  * `completion`: `620x199`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`
  passes and writes seven surface captures plus `contact-sheet.png`:
  * `collapsed.png`;
  * `idle.png`;
  * `session-list.png`;
  * `approval.png`;
  * `question.png`;
  * `completion.png`;
  * `settings.png` at `880x720`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1`
  passes for 7 surfaces with `ChangedPixelPercent=0`, `MeanChannelDelta=0`,
  and `MaxChannelDelta=0` for every surface.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval`
  passes with an approval window of `620x186` on the current `1536x864` screen.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1`
  passes:
  * `AppStarted = True`;
  * `BridgeSampleExitCode = 0`;
  * `ProviderHookWasBlocking = True` and returns `{"decision":"allow"}`;
  * `ApprovalWasBlocking = True` and returns `{"decision":"allow"}`;
  * `QuestionWasBlocking = True` and returns
    `{"skipped":false,"selectedOptions":["Fire and forget"],"freeText":"manual smoke"}`.
* `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
  passes and creates
  `artifacts/windows/CopilotIsland-windows-win-x64.zip` (`2,046,213` bytes).
* `python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion`
  passes for `implement.jsonl` and `check.jsonl`.
* `git diff --check` exits 0. Git reports only LF-to-CRLF conversion warnings
  for dirty files.

Remaining boundaries after this gate:

* Real provider smoke against installed Windows CLIs is still outside the
  repo-controlled automated gate.
* Real Buddy device smoke is deferred; current evidence is protocol/service and
  App command-routing tests.
* Real Remote SSH host smoke is deferred; current evidence is remote model,
  hook planning, relay/monitoring, diagnostics, and service tests.
* Signed installer and auto-update installation are not included; the current
  distributable is the verified portable `win-x64` zip.

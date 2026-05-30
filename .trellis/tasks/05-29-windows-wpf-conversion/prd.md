# Convert CodeIsland to a Windows WPF App

## Goal

Build a Windows-native version of CodeIsland with .NET 10 + WPF, using the macOS project in `Example/` as the feature and visual reference. The target is full functional parity, not a mock-only or UI-only port. The work must preserve the Dynamic Island-style top overlay, pixel-art visual identity, compact and expanded state behavior, approval/question/completion workflows, provider hook ecosystem, session discovery, terminal/client jump behavior, settings, diagnostics, sound, updates, remote monitoring, and Buddy companion-device integration as far as Windows platform APIs allow.

Full parity is the product target. Execution should still be split into reviewable milestones because this is a platform rewrite, not a source-to-source translation.

## Requirements

* Use `.NET 10 + WPF` as the primary Windows application stack.
* Target `net10.0-windows` with WPF enabled.
* Keep the Windows app native; do not use Electron, WebView-first UI, Swift, AppKit, or SwiftUI on Windows.
* Use a top-center virtual island overlay as the primary surface.
* Preserve the macOS visual language:
  * black island body
  * compact top strip
  * pixel-art mascots
  * monospaced dense text
  * dark session cards
  * CLI/provider color accents
  * green terminal/status badges
  * thin dashed separator between compact strip and expanded body
  * restrained radii and compact spacing
* Preserve the major panel states:
  * collapsed
  * idle/no-session indicator
  * expanded session list
  * approval card
  * question card
  * completion card
* Preserve the interaction model:
  * hover delay before expansion
  * collapse-on-leave behavior
  * completion auto-expand queue
  * approval/question cards taking priority over completion/session list
  * click-to-jump from session cards and approval cards
  * failed jump feedback using sound plus shake animation
  * global shortcuts for toggle, approve, always approve, deny, skip question, and jump to terminal/client
* Preserve animation feel from `NotchAnimation.swift`:
  * spring open
  * critically damped close
  * pop expansion
  * 120 ms micro interactions
  * blur/fade content transitions
  * morphing text updates
* Preserve session state behavior:
  * supported source normalization and aliases
  * `AgentStatus` states
  * `HookEvent` parsing and tolerant field aliases
  * pure reducer behavior and side effects
  * recent messages
  * tool history
  * subagent state
  * provider session IDs
  * remote session identity
  * session persistence and restore
  * idle cleanup
  * process lifecycle cleanup
  * active-session rotation
  * completion queueing
* Preserve provider support from `Example/Sources/CodeIsland/ConfigInstaller.swift` and `SessionSnapshot.swift`:
  * Claude Code
  * Codex
  * Gemini
  * Cursor and Cursor CLI
  * Trae, Trae CN, and TraeCli
  * GitHub Copilot
  * Qoder and Qoder CLI
  * Factory/Droid
  * CodeBuddy and CodyBuddyCN
  * StepFun
  * OpenCode
  * AntiGravity
  * WorkBuddy
  * Hermes
  * Qwen Code
  * Kimi Code CLI
  * Kiro
  * Cline
  * Pi
  * custom CLIs
* Recreate hook installation on Windows:
  * preserve per-provider config formats where the providers support them
  * use Windows-safe command paths and quoting
  * install a Windows bridge executable or wrapper
  * verify and repair hooks periodically
  * allow per-source enable/disable
  * support custom CLI definitions
* Replace macOS Unix socket IPC with a Windows-native transport:
  * primary recommendation: Named Pipe server using a session-scoped pipe name
  * optional fallback: localhost HTTP/WebSocket for plugin ecosystems where that is simpler or more reliable
  * blocking permission/question requests must keep the bridge process waiting until the UI replies or the peer disconnects
* Recreate hook server routing:
  * event route
  * permission route
  * question route
  * `AskUserQuestion` route
  * auto-approve tools
  * plugin sub-session merge/hide/separate behavior
  * cwd exclusion filter
  * webhook forwarding
  * recent hook diagnostics ring
  * peer-disconnect cleanup
* Recreate transcript/session discovery:
  * file discovery for provider stores on Windows
  * transcript tailing for appended JSONL/log files
  * model extraction where provider stores expose it
  * Codex subagent routing
  * native desktop/app session discovery where available
  * Codex app-server equivalent if a Windows Codex Desktop channel exists and exposes a compatible interface
* Recreate terminal/client activation on Windows:
  * Windows Terminal
  * classic console windows
  * PowerShell/CMD hosted sessions
  * WSL terminal sessions where practical
  * VS Code/Cursor/Trae/Qoder/CodeBuddy native app activation
  * best-effort tab/pane precision when the target terminal exposes automation
  * app-level fallback when tab-level precision is not reliable
* Recreate smart suppress:
  * app-level foreground detection
  * best-effort tab/pane visibility detection
  * avoid false suppress when only an inherited terminal env var is present
* Recreate tray/status integration:
  * tray icon
  * tray menu for settings, reinstall hooks, diagnostics, update check, quit
  * background companion behavior with `ShowInTaskbar=false`
* Recreate settings:
  * general
  * behavior
  * appearance
  * mascots
  * sound
  * shortcuts
  * remote hosts
  * hooks
  * Buddy
  * about/update/diagnostics
* Preserve localization model:
  * system language
  * English
  * Chinese
  * Japanese
  * Korean
  * Turkish
* Reuse visual/audio assets from `Example/` where licensing and format allow:
  * logo
  * CLI icons
  * WAV sound effects
  * mascot concepts and frame logic
* Recreate pixel mascots in WPF:
  * source-specific mascot routing
  * idle, processing/running, waiting approval, waiting question states
  * user-controlled speed
  * no blurry scaling
* Recreate Buddy companion-device support:
  * preserve `ESP32Protocol` wire contract
  * Windows BLE implementation if reliable
  * fallback serial transport can be added only as an additive compatibility path
  * support pairing, selection, reconnect, brightness, orientation, control commands
* Recreate remote monitoring:
  * persisted remote hosts
  * SSH tunnel/forwarding
  * remote hook upload/install
  * auto-connect and reconnect backoff
  * remote session cleanup on disconnect
* Recreate diagnostics:
  * archive metadata
  * settings
  * session snapshots
  * hook-event ring buffer
  * provider config copies where safe
  * socket/pipe status
  * app logs
  * Windows crash/error reports where available
* Recreate updates/packaging:
  * Windows installer
  * signed executable/installer if distribution requires it
  * auto-update mechanism replacing Sparkle
  * CI build and artifact publishing
* Verification must include:
  * normal build
  * unit tests for reducers/parsers/installers
  * integration tests for hook server and bridge
  * Windows-specific tests for process discovery and settings persistence where feasible
  * visual screenshot baselines for every island state
  * manual smoke tests against real CLI providers

## Acceptance Criteria

* [ ] The repo contains a .NET 10 solution with a WPF app and separated core/platform modules.
* [ ] A Windows top-center overlay renders the collapsed island with per-monitor DPI correctness.
* [ ] Expanded session list visually matches `Example/docs/images/notch-panel.png` in composition, density, colors, typography, and spacing within an agreed pixel tolerance.
* [ ] Approval, question, completion, and idle states render with fixture data and then real hook data.
* [ ] Pixel mascots render crisply at the compact bar size and support all source/status combinations planned for parity.
* [ ] `SessionSnapshot`, `HookEvent`, `AgentStatus`, event normalization, reducer behavior, tool history, subagents, and side effects are ported with unit-test parity against Swift behavior.
* [ ] Hook server receives events from a Windows bridge executable through Named Pipe or approved fallback IPC.
* [ ] Blocking permission/question requests return provider-compatible JSON responses.
* [ ] Provider hook installation works for the supported Windows-capable provider configs and does not corrupt existing user config files.
* [ ] Hook verify/repair can detect missing managed entries and reinstall them.
* [ ] Session discovery and transcript tailing populate recent user/assistant messages for the providers whose Windows stores are known.
* [ ] Tray menu, settings window, sound settings, shortcut settings, and hook management are functional.
* [ ] Terminal/client jump works at least at app/window level for common Windows terminals and IDE clients, with tab/pane precision added where provider APIs allow.
* [ ] Smart suppress prevents completion popups when the relevant session is visibly frontmost, with fallback behavior documented for terminals that do not expose tab state.
* [ ] Remote SSH monitoring can connect, upload hooks, forward events, reconnect, and clear remote sessions on disconnect.
* [ ] Buddy protocol frames are compatible with the existing firmware/watch contract.
* [ ] Diagnostics export produces a zip with enough state to debug hook routing, app state, settings, and logs.
* [ ] Windows packaging creates an installable artifact.
* [ ] CI builds and tests the Windows solution.

## Definition of Done

* All scoped parity features are implemented or explicitly documented with a Windows platform limitation and a fallback behavior.
* Build, tests, and packaging verification pass on Windows.
* UI screenshot baselines cover collapsed, idle, session list, approval, question, completion, settings, and tray/menu flows.
* Provider hook smoke tests are recorded for real CLIs available on the test machine.
* No macOS-only behavior remains in the Windows runtime path.
* Migration docs and Trellis task files reflect the final architecture.

## Technical Approach

Build a Windows-native rewrite with shared core logic separated from Windows integration. Treat Swift code as a behavioral and visual specification, not code to translate line-by-line.

Target project layout:

* `src/CopilotIsland.App` — WPF shell, app startup, overlay host, settings window, tray, resources.
* `src/CopilotIsland.Core` — session models, reducer, event normalization, question/permission models, transcript parsers, provider metadata.
* `src/CopilotIsland.Hooks` — provider hook definitions, config installers, config parsers/writers, verify/repair.
* `src/CopilotIsland.Bridge` — console bridge executable invoked by provider hooks.
* `src/CopilotIsland.Ipc` — Named Pipe server/client protocol, blocking response handling, message framing.
* `src/CopilotIsland.Windows` — Win32 interop, monitor/DPI/window positioning, process discovery, foreground-window detection, startup registration, shortcuts.
* `src/CopilotIsland.Terminals` — Windows Terminal, console, WSL, IDE/native app activation and visibility adapters.
* `src/CopilotIsland.Remote` — SSH remote host model, tunnel management, remote hook installer.
* `src/CopilotIsland.Buddy` — BLE/serial device manager and `ESP32Protocol` port.
* `src/CopilotIsland.Diagnostics` — logs, diagnostics export, crash/error report collection.
* `tests/CopilotIsland.*.Tests` — unit and integration tests.
* `tools/fixtures` — hook payloads, transcript samples, screenshot state fixtures.

Recommended core choices:

* MVVM with observable view models.
* Resource dictionaries for colors, typography, spacing, radii, and animation tokens.
* Custom WPF control or geometry for the island shell.
* Per-monitor DPI awareness from the first milestone.
* Named Pipes as default local IPC: `\\.\pipe\copilotisland-{sid}`.
* Windows EventLog or structured rolling file logs for diagnostics.
* MSIX, winget-compatible installer, or Squirrel/Velopack-style updater to replace Sparkle after packaging tradeoffs are confirmed.

## Decision (ADR-lite)

**Context**: CodeIsland's identity is the macOS notch/Dynamic Island surface, but Windows has no physical notch and none of the macOS AppKit/CoreBluetooth/Darwin APIs are portable.

**Decision**: Reimplement as a Windows-native .NET 10 WPF application with a top-center virtual island overlay and Windows-native replacements for platform services.

**Consequences**:

* UI parity is a first-class engineering requirement, not a cosmetic pass at the end.
* The core state reducer and provider parsing logic should be ported early so UI fixtures and real hook behavior share one model.
* macOS-only integration code must be replaced, not wrapped.
* Full parity must be delivered in milestones because provider hooks, terminal activation, BLE, remote SSH, packaging, and visual fidelity each need independent verification.

## Out of Scope

* Reusing SwiftUI/AppKit directly on Windows.
* Replacing the island with a conventional tray-only UI.
* Treating mock data as the final product.
* One giant unreviewable PR for the entire migration.
* Exact macOS physical notch detection on Windows. Windows uses a virtual top-center island with user-adjustable placement.
* Promising tab-level activation for terminals that do not expose a reliable Windows automation surface. Those cases get app/window-level fallback.

## Research References

* [`research/wpf-net10-ui-parity.md`](research/wpf-net10-ui-parity.md) — WPF/.NET/DPI notes and UI parity mapping.
* [`research/source-feature-inventory.md`](research/source-feature-inventory.md) — Feature inventory from the `Example/` macOS source tree.

## Technical Notes

* `Example/Package.swift`: current app is a Swift package with `CodeIslandCore`, `CodeIsland`, `codeisland-bridge`, and tests.
* `Example/Sources/CodeIsland/NotchPanelView.swift`: primary UI reference for panel states, dimensions, compact wings, approval/question/session cards, and the custom shape.
* `Example/Sources/CodeIsland/NotchAnimation.swift`: animation timing reference.
* `Example/Sources/CodeIsland/PanelWindowController.swift`: macOS floating panel behavior; replaced by a borderless transparent topmost WPF window plus Win32 positioning/DPI code.
* `Example/Sources/CodeIsland/AppState.swift`: app state, queues, reducer side-effect execution, process/session cleanup, discovery, completion queue, and smart suppress orchestration.
* `Example/Sources/CodeIslandCore/SessionSnapshot.swift`: supported sources, source aliases, state summary, side effects, and reducer.
* `Example/Sources/CodeIslandCore/Models.swift`: hook event parsing, tool description extraction, CLI process resolver.
* `Example/Sources/CodeIsland/HookServer.swift`: request routing, permission/question blocking responses, plugin sub-session routing, webhook forwarding, diagnostics ring.
* `Example/Sources/CodeIslandBridge/main.swift`: bridge behavior; Windows must replace Darwin process ancestry, Unix sockets, TTY detection, and POSIX alarms/signals.
* `Example/Sources/CodeIsland/ConfigInstaller.swift`: provider matrix, hook formats, install/verify/repair behavior.
* `Example/Sources/CodeIsland/TerminalActivator.swift` and `TerminalVisibilityDetector.swift`: macOS terminal activation/suppress behavior; Windows needs a new adapter layer.
* `Example/Sources/CodeIsland/RemoteManager.swift`, `RemoteInstaller.swift`, `SSHForwarder.swift`: remote SSH monitoring reference.
* `Example/Sources/CodeIslandCore/ESP32Protocol.swift` and `ESP32BridgeManager.swift`: Buddy protocol and CoreBluetooth manager reference.
* `Example/Sources/CodeIsland/Settings.swift` and `SettingsView.swift`: settings keys/defaults and pages.
* `Example/Sources/CodeIsland/DiagnosticsExporter.swift`: diagnostics archive content reference.
* `Example/Sources/CodeIsland/SoundManager.swift`: sound event mapping.
* `Example/Sources/CodeIsland/UpdateChecker.swift`: Sparkle-based update flow to replace on Windows.
* Local environment evidence: `dotnet --info` reports SDK `10.0.300`, host runtime `10.0.8`, and `Microsoft.WindowsDesktop.App 10.0.x` installed on Windows.

## Complexity

High. This is a full Windows-native product rewrite with strict visual parity and broad platform integration parity. The risk is manageable only if the migration is split into milestones with test fixtures, visual baselines, and real provider smoke tests.

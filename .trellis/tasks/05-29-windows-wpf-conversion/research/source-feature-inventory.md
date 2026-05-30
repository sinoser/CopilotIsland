# Source Feature Inventory

## Scope

Inventory of the macOS reference project under `Example/` for planning a full Windows .NET 10 + WPF migration.

## Package Shape

`Example/Package.swift` defines:

* `CodeIslandCore` — portable-ish models, reducer helpers, protocol code, JSONL tailing, Codex app-server client.
* `CodeIsland` — macOS app, SwiftUI/AppKit UI, hook server, settings, terminal integration, remote manager, BLE manager, diagnostics, updater, sounds/resources.
* `codeisland-bridge` — native hook bridge executable.
* `CodeIslandCoreTests` and `CodeIslandTests` — existing behavioral test references.

Dependencies:

* Sparkle for macOS updates.
* Yams for YAML editing.

## UI Surface

Important files:

* `Example/Sources/CodeIsland/NotchPanelView.swift`
* `Example/Sources/CodeIsland/NotchAnimation.swift`
* `Example/Sources/CodeIsland/PanelWindowController.swift`
* `Example/Sources/CodeIsland/IslandSurface.swift`
* `Example/docs/images/notch-panel.png`

Observed behavior:

* Primary surface is a black top-center island.
* States are collapsed, idle/no-session, session list, approval card, question card, completion card.
* Expanded width is roughly 580-620 px, bounded by screen width.
* Collapsed width derives from notch width plus side wings and optional tool status.
* Mascot size is `min(27, notchHeight - 6)`.
* Expanded shape uses top extension and a larger bottom radius.
* Compact strip contains left mascot/status area, optional grouping tabs, and right sound/settings/quit controls.
* Session list groups by all/status/CLI and uses dense dark rows with pixel mascots and terminal badges.
* Approval card renders tool-specific details for Bash/Edit/Write/Read/Grep/Glob and generic inputs.
* Question card supports legacy questions and multi-question `AskUserQuestion` flows with options, multi-select, free text, Other, back, skip, confirm.
* Completion card reuses session-list presentation for the completed session.
* Animations are spring open, damped close, pop, 120 ms micro, blur/fade, and morph text.

Windows migration implication:

* WPF must implement a transparent borderless topmost window, custom geometry, DPI-aware placement, WPF animations approximating SwiftUI springs, and screenshot baseline tests.

## State And Reducer

Important files:

* `Example/Sources/CodeIsland/AppState.swift`
* `Example/Sources/CodeIsland/AppState+ToolUseCache.swift`
* `Example/Sources/CodeIsland/AppState+TranscriptTailer.swift`
* `Example/Sources/CodeIsland/AppState+CodexAppServer.swift`
* `Example/Sources/CodeIslandCore/SessionSnapshot.swift`
* `Example/Sources/CodeIslandCore/Models.swift`
* `Example/Sources/CodeIslandCore/EventNormalizer.swift`

Observed behavior:

* `SessionSnapshot.supportedSources` includes Claude, Codex, Gemini, Cursor, Cursor CLI, Trae, Trae CN, TraeCli, Copilot, Qoder, Qoder CLI, Droid/Factory, CodeBuddy, CodyBuddyCN, StepFun, OpenCode, AntiGravity, WorkBuddy, Hermes, Qwen, Kimi, Pi, Kiro, and Cline.
* Source normalization handles aliases such as `factory -> droid`, `ag -> antigravity`, `qwen-code -> qwen`, `cursor-agent -> cursor-cli`, `qodercli -> qoder-cli`, `kiro-cli -> kiro`, and more.
* `AgentStatus` is idle, processing, running, waitingApproval, waitingQuestion.
* `HookEvent` accepts multiple field aliases for event name, session ID, tool name, tool use ID, tool input, and nested payloads.
* Reducer handles prompt submission, tool start/finish/failure, permissions, subagents, Cursor responses, task round complete/cancel, stop, session start/end, and completion side effects.
* `AppState` manages sessions, active session, permission queue, question queue, completion queue, process monitors, persistence, transcript tailers, diagnostics ring, and derived summary state.
* Session cleanup has distinct logic for monitored processes, orphaned processes, native app sessions, idle sessions, and stale tool-use cache entries.

Windows migration implication:

* Port core models/reducers first into `CopilotIsland.Core` and keep them unit-testable without WPF.
* Replace Darwin PID/process APIs with Windows process APIs and guard PID reuse with start time where possible.

## Hook Server And Bridge

Important files:

* `Example/Sources/CodeIsland/HookServer.swift`
* `Example/Sources/CodeIslandBridge/main.swift`
* `Example/Sources/CodeIslandCore/SocketPath.swift`

Observed behavior:

* macOS app listens on a per-user Unix socket.
* Bridge reads stdin JSON, normalizes provider-specific payloads, enriches with source/process/terminal metadata, sends to the app, and returns response data for blocking requests.
* Hook server caps payload size, parses `HookEvent`, records diagnostics, drops unknown sources, supports cwd exclusion, forwards optional webhooks, routes permission/question/event requests, and monitors peer disconnect.
* Permission and question requests keep the connection open until the UI responds.
* Plugin and Codex sub-session events can be separate, merged, or hidden.

Windows migration implication:

* Replace Unix socket with Named Pipes as the default transport.
* Bridge becomes `copilotisland-bridge.exe` plus optional `.cmd`/PowerShell wrappers only where a provider requires shell invocation.
* Blocking request/response behavior must be preserved exactly.

## Hook Installer Matrix

Important file:

* `Example/Sources/CodeIsland/ConfigInstaller.swift`

Observed built-in CLIs:

* Claude Code: `.claude/settings.json`, Claude format.
* Codex: `$CODEX_HOME/hooks.json` or `.codex/hooks.json`, nested format plus config flag enabling.
* Gemini: `.gemini/settings.json`, nested format.
* Cursor: `.cursor/hooks.json`, flat format.
* Trae and Trae CN: `.trae/hooks.json`, `.trae-cn/hooks.json`, flat format.
* TraeCli: `.trae/traecli.yaml`, YAML managed block.
* Qoder, Factory/Droid, CodeBuddy, CodyBuddyCN, StepFun, AntiGravity, WorkBuddy, Hermes: Claude-like format.
* Qwen Code: Claude-like format with millisecond timeouts.
* Copilot: `.copilot/hooks/codeisland.json`, Copilot format.
* Kimi Code CLI: `.kimi/config.toml`, TOML hook arrays.
* Kiro: `.kiro/agents/codeisland.json`, agent-scoped JSON.
* Cline: `Documents/Cline/Hooks/<EventName>`, file-based hooks.
* OpenCode: plugin under `.config/opencode/plugins` plus config JSON/JSONC merge.
* Custom CLIs: user-defined name/source/config/format.

Observed installer behavior:

* Install bridge binary and hook script.
* Remove legacy managed hooks.
* Preserve partial hooks where needed.
* Verify and repair managed entries.
* Avoid overwriting unparsable user configs in sensitive cases.
* Use minimal-diff editing for OpenCode plugin refs.

Windows migration implication:

* Each provider needs Windows path resolution, command quoting, and config preservation tests.
* YAML/TOML/JSON/JSONC should use structured parsers or minimal-edit helpers, not ad hoc string replacement when avoidable.

## Terminal And Smart Suppress

Important files:

* `Example/Sources/CodeIsland/TerminalActivator.swift`
* `Example/Sources/CodeIsland/TerminalVisibilityDetector.swift`
* `Example/Sources/CodeIsland/ProcessRunner.swift`
* `Example/Sources/CodeIslandCore/CLIProcessResolver.swift`

Observed behavior:

* macOS supports app activation and tab/pane targeting for iTerm2, Ghostty, Terminal.app, WezTerm/Kaku, kitty, Warp, tmux, Zellij, cmux, and native desktop apps.
* Smart suppress has fast app-level foreground detection and slower tab-level checks.
* IDE terminals and native app modes have source-specific fallbacks.

Windows migration implication:

* This layer must be rewritten. Target common Windows hosts first: Windows Terminal, console host, PowerShell, CMD, WSL, VS Code/Cursor-family apps, and provider-native desktop apps.
* Precision depends on what each terminal exposes. Some cases will only support app/window activation.

## Settings, Tray, Shortcuts, Localization

Important files:

* `Example/Sources/CodeIsland/Settings.swift`
* `Example/Sources/CodeIsland/SettingsView.swift`
* `Example/Sources/CodeIsland/StatusItemController.swift`
* `Example/Sources/CodeIsland/L10n.swift`
* `Example/Sources/CodeIsland/AppDelegate.swift`

Observed settings pages:

* General
* Behavior
* Appearance
* Mascots
* Sound
* Shortcuts
* Remote
* Hooks
* Buddy
* About

Observed settings keys:

* language
* launch at login
* display choice and horizontal drag
* fullscreen/no-session/smart suppress/collapse behavior
* completion auto-expand and session jump auto-collapse
* plugin sub-session mode
* session timeout and rotation interval
* panel height, visible sessions, content font size, reply lines, agent details, tool status, collapsed width scale
* sound enable/volume/event toggles/custom sounds
* shortcuts per action
* mascot speed/default source
* Buddy enable/heartbeat/brightness/orientation/selection
* auto-approve tools, cwd exclusions, webhook forwarding

Windows migration implication:

* Use an equivalent persisted settings abstraction, likely JSON under `%AppData%\CopilotIsland` or user-scoped .NET settings.
* Implement global hotkeys through Win32 `RegisterHotKey` or a tested library.
* Tray menu replaces macOS status item.

## Remote Monitoring

Important files:

* `Example/Sources/CodeIsland/RemoteManager.swift`
* `Example/Sources/CodeIsland/RemoteHost.swift`
* `Example/Sources/CodeIsland/RemoteInstaller.swift`
* `Example/Sources/CodeIsland/SSHForwarder.swift`
* `Example/Sources/CodeIsland/Resources/codeisland-remote-hook.py`
* `Example/Sources/CodeIsland/Resources/codeisland-opencode-remote.js`

Observed behavior:

* Remote hosts persist name, host, user, port, identity file, auto-connect, and optional `SSH_AUTH_SOCK`.
* SSH forwarder uses remote Unix socket forwarding.
* Manager auto-connects, reconnects with backoff, installs remote hooks after connect, and removes remote sessions on disconnect.
* Remote installer uploads Python hook and OpenCode plugin, configures Claude/Codex/CodeBuddy/TraeCli/OpenCode hooks.

Windows migration implication:

* Windows app can still use OpenSSH client if available.
* Local endpoint can be Named Pipe only for local bridge, but remote forwarding still needs a TCP or Unix-socket-compatible bridge strategy. A localhost loopback listener may be required for remote events.

## Codex App Server And Transcript Tail

Important files:

* `Example/Sources/CodeIslandCore/CodexAppServerClient.swift`
* `Example/Sources/CodeIsland/AppState+CodexAppServer.swift`
* `Example/Sources/CodeIslandCore/JSONLTailer.swift`
* `Example/Sources/CodeIsland/AppState+TranscriptTailer.swift`

Observed behavior:

* Codex Desktop app-server is spawned over stdio on macOS and speaks newline-delimited JSON-RPC.
* AppState handles `thread/started`, `thread/status/changed`, and `thread/closed`.
* JSONL tailer attaches at EOF, handles append, rename/delete/revoke, inode swaps, truncation, and partial trailing fragments.

Windows migration implication:

* Keep the JSON-RPC framing code portable.
* Check whether Windows Codex Desktop exposes the same executable path/transport before promising parity.
* File tailing should use `FileSystemWatcher` plus explicit offset reads and rotation handling.

## Buddy Companion Device

Important files:

* `Example/Sources/CodeIslandCore/ESP32Protocol.swift`
* `Example/Sources/CodeIsland/ESP32BridgeManager.swift`
* `Example/Sources/CodeIsland/ESP32StatePublisher.swift`
* `Example/Sources/CodeIsland/ESP32FocusCoordinator.swift`
* `Example/android-watch/*`
* `Example/hardware/*`

Observed behavior:

* BLE service and characteristic UUIDs are stable.
* Downlink frames fit in 20 bytes for mascot/status/tool, workspace, message previews, brightness, orientation, model, stats, subagents, events, time hints, tool history, pairing, and unpairing.
* Uplink frames carry focus request, approve, deny, skip, and pair responses.
* Pairing uses a 6-byte stable host ID and physical confirmation.
* Manager handles scanning, selection, pairing, reconnect, write queue, notifications, and recovery.

Windows migration implication:

* Preserve wire protocol exactly.
* Implement Windows BLE with `Windows.Devices.Bluetooth` if app packaging allows it, or add serial fallback as a separate compatibility path.

## Sound, Diagnostics, Update

Important files:

* `Example/Sources/CodeIsland/SoundManager.swift`
* `Example/Sources/CodeIsland/DiagnosticsExporter.swift`
* `Example/Sources/CodeIsland/UpdateChecker.swift`
* `Example/Sources/CodeIsland/Resources/*.wav`

Observed behavior:

* Sounds map to session start, task completion, tool/API error, permission request, prompt submit, and boot.
* Diagnostics export writes app metadata, sessions, recent hook events, selected CLI configs, socket status, system logs, OS info, and crash reports into a zip.
* Updates use Sparkle on macOS and skip Homebrew-managed installs.

Windows migration implication:

* Use WPF/MediaPlayer or NAudio-style playback for WAV and custom sound paths.
* Diagnostics should collect `%AppData%` settings/state, hook configs, pipe/listener status, logs, Windows version, and crash/error reports.
* Replace Sparkle with a Windows updater and installer strategy.

## Existing Test Surface

Reference tests exist under:

* `Example/Tests/CodeIslandCoreTests`
* `Example/Tests/CodeIslandTests`

Coverage themes:

* derived session state
* Codex native subagent routing
* Codex app-server client
* CLI process resolver
* chat message formatting
* JSONL tailer
* hook event tool-use IDs
* ESP32 protocol
* multiplexer env capture
* performance benchmarks
* session snapshot titles
* zellij pane parsing
* hook server cwd filter
* hook repair
* config installer
* permission/question flows
* transcript handling
* panel window controller
* notch panel view metrics
* localization
* session persistence
* remote manager

Windows migration implication:

* Port tests by behavior, not by framework. This test list is the minimum parity checklist for the C# solution.

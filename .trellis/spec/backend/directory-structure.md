# Directory Structure

> Solution and backend/platform module boundaries for CopilotIsland.

---

## Overview

CopilotIsland is a Windows-native WPF port that uses a small number of project
boundaries. Do not create one project per planned feature. Split a project only
when there is a concrete deployment, framework, dependency, or test isolation
reason.

The current approved solution shape is:

```text
src/
├── CopilotIsland.App/
├── CopilotIsland.Core/
├── CopilotIsland.Windows/
└── CopilotIsland.Bridge/

tests/
├── CopilotIsland.App.Tests/
└── CopilotIsland.Core.Tests/
```

## Project Contracts

| Project | Target | Contract |
| --- | --- | --- |
| `CopilotIsland.App` | `net10.0-windows`, WPF | WPF shell, Host startup, DI composition, MVVM view models, app services, XAML resources, UI-only converters. |
| `CopilotIsland.Core` | `net10.0` | Pure domain/session/prompt/source contracts, state snapshots, reducers/fixtures, logic that must not reference WPF or Win32. |
| `CopilotIsland.Windows` | `net10.0-windows` | Windows platform integration: monitor placement, Win32 interop, tray, shortcuts, sound, config install, terminal/platform APIs. |
| `CopilotIsland.Bridge` | `net10.0` executable | Separate provider/hook bridge process and CLI/agent adapter entry point. |

## Dependency Direction

Allowed references:

```text
CopilotIsland.App      -> CopilotIsland.Core, CopilotIsland.Windows
CopilotIsland.Windows  -> CopilotIsland.Core
CopilotIsland.Bridge   -> CopilotIsland.Core
tests/*.Tests          -> project under test
```

Forbidden references:

```text
CopilotIsland.Core     -> CopilotIsland.App
CopilotIsland.Core     -> CopilotIsland.Windows
CopilotIsland.Core     -> WPF / Win32 APIs
CopilotIsland.Windows  -> CopilotIsland.App
CopilotIsland.Bridge   -> CopilotIsland.App
```

## Where New Code Goes

- Domain records, state snapshots, source/session/prompt contracts: `CopilotIsland.Core`.
- WPF windows, view models, app composition, XAML resources, UI services: `CopilotIsland.App`.
- Win32, DPI, monitor, tray, hotkey, sound, Windows config installation: `CopilotIsland.Windows`.
- Provider hook installer definitions and terminal/client activation adapters
  also live in `CopilotIsland.Windows`; the App layer depends on them through
  service interfaces only.
- Local Named Pipe listener and app state stream services: `CopilotIsland.App` hosted services.
- Provider/hook side bridge process and pipe client runtime: `CopilotIsland.Bridge`.
- Shared pipe names, event payload contracts, serializers, and reducers: `CopilotIsland.Core`.
- Platform adapters such as WinForms tray icons, Win32 hotkeys, monitor/DPI,
  process/window APIs, and future terminal activation belong in
  `CopilotIsland.Windows`; `CopilotIsland.App` owns hosted-service lifecycle and
  command orchestration around those adapters.

## App Service Layout

`CopilotIsland.App` keeps application service contracts under
`Services/Interfaces/` and concrete services under `Services/`.

Current service boundaries:

| Service | Contract |
| --- | --- |
| `IIslandStateService` | Runtime island state source; initial fixture selection plus bridge event application. |
| `ISettingsService` | Loads, exposes, updates, and persists `CopilotIslandSettings`. |
| `IIslandSoundService` | Maps hook/island events to sound effects using settings. |
| `IApplicationCommandService` | Shared command target for tray, shortcuts, and future UI buttons. |
| `IShortcutService` | Exposes shortcut bindings; hosted implementation registers global hotkeys. |
| `ITrayService` | Hosted tray lifecycle wrapper over a Windows platform adapter. |
| `ISettingsWindowService` | Shows the WPF settings snapshot window. |
| `IDiagnosticsExportService` | Writes a diagnostics zip with metadata, settings, and current state. |
| `IHookManagementService` | Owns provider hook reinstall/report command behavior. |
| `IUpdateCheckService` | Checks the configured GitHub Releases feed, records the last update snapshot, and exposes it to tray commands and diagnostics. |
| `ISessionPersistenceService` | Restores and persists non-fixture runtime sessions under `%LOCALAPPDATA%\CopilotIsland\sessions.json`. |
| `ISessionDiscoveryService` | Scans provider transcript stores, tails changed JSONL/log files, and applies discovered sessions through `IIslandStateService`. |
| `IRemoteMonitoringService` | Runs OpenSSH reverse forwards, installs remote hooks, records connection/install snapshots, and clears remote sessions on disconnect. |
| `IBuddyDeviceService` | Publishes current island state as Buddy protocol frames and routes Buddy uplink controls. |
| `IBuddyTransport` | Hides physical Buddy transport details behind the App Buddy service; current Windows transports are serial-by-reflection and file target fallback. |

Hosted services must be registered through
`CopilotIsland.App.Composition.ServiceCollectionExtensions`, not directly in
`App.xaml.cs`.
- Future Buddy, diagnostics, remote, terminal, hooks, and IPC code must first land in the nearest existing project. Split into a new project only after the reason is concrete.

## Scenario: Windows Platform Adapters

### 1. Scope / Trigger

Trigger: any change to provider hook installation, hook verify/repair, terminal
activation, smart suppress visibility checks, or other Windows-only adapters
used by App services.

### 2. Signatures

Platform namespaces:

```text
CopilotIsland.Windows.ProviderHooks
CopilotIsland.Windows.TerminalActivation
```

App service boundaries:

```csharp
IWindowsProviderHookInstaller
ITerminalActivationService
ITerminalVisibilityService
```

### 3. Contracts

- `CopilotIsland.Windows.ProviderHooks` owns provider-specific config writers
  and hook registry data.
- The provider registry is data-driven and includes supported plus staged
  formats.
- Built-in provider formats currently include JSON hook families, Kimi TOML,
  Cline hook files, TraeCli YAML, and OpenCode plugin registration.
- Custom CLI hook definitions are converted through
  `WindowsProviderHookRegistry.CreateCustomProvider(...)` before they reach the
  installer.
- `CustomCliDefinition.Enabled=false` means the App service must not pass that
  custom provider to the installer.
- Enabled custom providers are added to the installer `EnabledSources` set
  because built-in defaults only contain known source ids.
- Unsupported/staged formats are represented explicitly and skipped rather than
  silently half-written.
- TraeCli YAML uses one managed `type: command` hook with multiple `matchers`;
  do not emit one hook per event because TraeCli may deduplicate by command and
  drop most events.
- OpenCode registration writes `plugins/copilotisland-opencode.js` and merges a
  `file://` plugin reference into `opencode.jsonc` when it exists, otherwise
  `opencode.json`. Existing JSONC comments and unrelated keys should be
  preserved; malformed or non-object config files fail that provider without
  overwriting user data.
- `CopilotIsland.App` calls the installer through `IHookManagementService`; it
  does not write provider config files directly.
- `CopilotIsland.Windows.TerminalActivation` owns app/window matching and
  foreground checks for jump/smart-suppress behavior.
- The App layer consumes activation/visibility through service interfaces and
  only handles commands, sound feedback, and shake behavior.

### 4. Validation & Error Matrix

| Condition | Required Action |
| --- | --- |
| provider config file is malformed JSON | fail that provider result without clobbering the file |
| OpenCode JSONC config is malformed or not a top-level object | fail the provider result and leave the config file unchanged |
| TraeCli config has existing user hooks/comments | preserve them while replacing only managed CopilotIsland/CodeIsland command blocks |
| provider format is staged/unsupported | report `Skipped` and leave the file alone |
| provider source is disabled in settings | skip the provider entry |
| config root is missing and creation is disabled | report `NotDetected` |
| terminal/client window cannot be matched | return `NotFound` and let App play failure feedback |
| terminal/client activation is refused by Windows | return `Failed` and keep the app responsive |

### 5. Good/Base/Bad Cases

- Good: `WindowsProviderHookInstaller` preserves user JSON/TOML content and
  rewrites only managed hook entries.
- Good: TraeCli reinstall is idempotent and leaves exactly one managed hook
  containing matchers for `permission_request`, `pre_tool_use`,
  `post_tool_use`, and `stop`.
- Good: OpenCode reinstall preserves other plugins and removes old
  `codeisland` / `vibe-island` plugin references before adding the current
  `copilotisland` plugin reference.
- Base: `WindowsTerminalActivationService` falls back to window-level matching
  on titles/processes when tab-level automation is unavailable.
- Bad: put provider config parsing into `CopilotIsland.App` code-behind.

### 6. Tests Required

- Installer tests for JSON, TOML, and file-hook formats.
- Installer tests for TraeCli YAML comments/user-hook preservation,
  `hooks: []` conversion, and idempotence.
- Installer tests for OpenCode JSONC comment preservation, managed plugin
  deduplication, and malformed config refusal.
- Composition tests for `IWindowsProviderHookInstaller`,
  `ITerminalActivationService`, and `ITerminalVisibilityService`.
- App service tests for hook reinstall command routing and jump-to-terminal
  failure feedback.

### 7. Wrong vs Correct

#### Wrong

```csharp
File.WriteAllText(providerConfigPath, generatedJson);
```

This overwrites user config content instead of preserving existing hooks and
managed markers.

#### Correct

Keep provider-specific write logic inside `CopilotIsland.Windows.ProviderHooks`
and call it through the hook management service boundary.

## Scenario: Adding A New Project

### 1. Scope / Trigger

Add a project only when at least one condition is true:

- It has a separate deployment artifact or process.
- It needs a different target framework.
- It introduces dependencies that must not leak into existing projects.
- It needs independent test isolation because its runtime is materially different.

### 2. Signatures

- New project file: `src/CopilotIsland.<Name>/CopilotIsland.<Name>.csproj`
- Solution entry: `CopilotIsland.slnx`
- At least one source file with real behavior, not only `AssemblyMarker.cs`.

### 3. Contracts

- Target framework must be explicit.
- Project references must obey Dependency Direction.
- Public contracts shared across projects belong in `CopilotIsland.Core`.

### 4. Validation & Error Matrix

| Condition | Required Action |
| --- | --- |
| Project is only a placeholder | Do not add it. |
| Project needs WPF or Win32 | Use `net10.0-windows`; keep it out of `Core`. |
| Project needs separate process lifecycle | Prefer `Bridge` or a new executable project with a documented reason. |
| Reference would create a cycle | Redesign the contract into `Core` or an interface boundary. |

### 5. Good/Base/Bad Cases

- Good: Add a future installer project because it targets a different runtime/toolchain.
- Base: Add provider hook runtime to `CopilotIsland.Bridge` first.
- Bad: Add `CopilotIsland.Diagnostics` with only an empty marker class.

### 6. Tests Required

- `dotnet build CopilotIsland.slnx` must pass.
- `dotnet test CopilotIsland.slnx` must pass.
- If the new project is executable or UI-affecting, add a smoke test or documented manual runtime check.

### 7. Wrong vs Correct

#### Wrong

```text
src/
├── CopilotIsland.Hooks/AssemblyMarker.cs
├── CopilotIsland.Ipc/AssemblyMarker.cs
└── CopilotIsland.Remote/AssemblyMarker.cs
```

#### Correct

```text
src/
├── CopilotIsland.Core/HookPayload.cs
├── CopilotIsland.Bridge/HookServer.cs
└── CopilotIsland.App/Services/IslandStateService.cs
```

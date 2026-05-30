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
| `IUpdateCheckService` | Owns Windows update-check command behavior until a distribution feed exists. |

Hosted services must be registered through
`CopilotIsland.App.Composition.ServiceCollectionExtensions`, not directly in
`App.xaml.cs`.
- Future Buddy, diagnostics, remote, terminal, hooks, and IPC code must first land in the nearest existing project. Split into a new project only after the reason is concrete.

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

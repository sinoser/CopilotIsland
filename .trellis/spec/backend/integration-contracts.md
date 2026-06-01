# Integration Contracts

> Executable contracts for non-UI integrations that are shared across services,
> bridge code, diagnostics, remote monitoring, and companion devices.

---

## Overview

Keep protocol and planning contracts in `CopilotIsland.Core` when they need to
be tested without WPF or Win32. Keep device/process/platform execution in
`CopilotIsland.Windows` or App services until there is a concrete reason to
split a new project.

## Scenario: Buddy Protocol Frames

### 1. Scope / Trigger

Trigger: changes to Buddy/ESP32 frame bytes, source-to-mascot mapping,
brightness/orientation settings, or uplink command decoding.

### 2. Signatures

Core contract:

```csharp
public static class BuddyProtocol
{
    public const string ServiceUuid = "0000beef-0000-1000-8000-00805f9b34fb";
    public const string WriteCharacteristicUuid = "0000beef-0001-1000-8000-00805f9b34fb";
    public const string NotifyCharacteristicUuid = "0000beef-0002-1000-8000-00805f9b34fb";

    public static byte[] EncodeMascotFrame(BuddyMascotId mascot, BuddyStatusCode status, string? toolName = null);
    public static byte[]? EncodeMascotFrame(string? source, AgentStatus status, string? toolName = null);
    public static BuddyUplinkEvent? DecodeUplink(ReadOnlySpan<byte> payload);
}
```

App service contract:

```csharp
public interface IBuddyDeviceService
{
    BuddyDeviceSnapshot GetSnapshot();
    IReadOnlyList<BuddyFrameSnapshot> GetRecentFrames();
    void PublishCurrentState();
    void HandleUplink(byte[] payload);
}

public interface IBuddyTransport
{
    BuddyTransportSnapshot GetSnapshot();
    void Configure(BuddySettings settings);
    void WriteFrame(BuddyFrameSnapshot frame);
    void Close();
}
```

### 3. Contracts

- Frame markers and byte limits are constants in `BuddyProtocol`.
- UTF-8 payloads are truncated to the protocol byte limit, not character count.
- Brightness clamps to `10..100`; invalid numeric values use the default.
- Host id frames pad or truncate to exactly six bytes.
- Source aliases must flow through `SourceRegistry.Normalize` before mascot
  mapping.
- Uplink decoding precedence is pair response, mascot focus, then control
  command.
- `BuddyDeviceService` owns App-side state-to-frame publishing. It listens to
  island state/settings changes, converts active session state into protocol
  frames, and exposes recent frame snapshots for diagnostics.
- Buddy uplink control commands route through `IApplicationCommandService`
  rather than mutating prompt state directly.
- Physical BLE/serial transport stays behind the Buddy device service boundary;
  Core must remain only the wire protocol and pure frame encoder.
- `IBuddyTransport` is the only place that opens or writes to a physical or
  fallback Buddy endpoint. `serial:COM3` / `COM3` targets are attempted through
  `System.IO.Ports` reflection so the app can still build without taking a hard
  package dependency; `file:<path>` appends hex frames for transport debugging.
- A disabled Buddy setting closes the active transport and must not keep writing
  frames.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| unknown source | return `null` mascot frame |
| tool/model/workspace text exceeds byte limit | truncate without throwing |
| brightness is `NaN` or infinite | use default brightness |
| uplink payload is empty or unknown | return `null` |
| source alias such as `cursor-agent` | map to the normalized mascot |
| Buddy setting is disabled | service snapshot reports disabled and does not publish session frames |
| Buddy sends approve/deny/skip command | route to the matching application command |
| selected Buddy target is empty | transport snapshot reports `not-selected` and frames are only retained for diagnostics |
| serial runtime is unavailable | transport snapshot reports `unavailable`; the App keeps running |
| file target cannot be written | transport snapshot reports `failed`; the frame is still retained in the recent-frame buffer |

### 5. Good/Base/Bad Cases

- Good: unit tests assert exact marker bytes and frame lengths.
- Base: UI or a future device manager maps current `IslandViewState` into
  frames through the Core encoder.
- Base: App service keeps recent frame snapshots so diagnostics can prove what
  would be sent to the device without copying raw BLE internals.
- Bad: a BLE manager hand-builds a different byte layout outside
  `BuddyProtocol`.

### 6. Tests Required

- Byte-level encoder tests for mascot, workspace, preview, brightness,
  orientation, model, stats, subagent, event, time, tool history, pair, and
  unpair frames.
- Uplink decode tests for pair responses, focus, approve/deny/skip commands,
  empty payloads, and unknown bytes.
- Alias mapping tests for every source routed to a mascot.
- App service tests for disabled publishing, state-to-frame conversion, recent
  frame retention, and uplink command routing.

### 7. Wrong vs Correct

#### Wrong

```csharp
Encoding.UTF8.GetBytes(toolName)[..17]
```

This can throw when the byte array is shorter than 17.

#### Correct

Use a truncation helper that takes at most the protocol byte limit and returns
an empty array for null/empty text.

## Scenario: Remote Monitoring Planning Contracts

### 1. Scope / Trigger

Trigger: changes to remote host settings, SSH forward planning, reconnect
backoff, or disconnect cleanup events.

### 2. Signatures

Core contract:

```csharp
public sealed record RemoteHostSnapshot;
public sealed record RemoteForwardPlan(string Executable, IReadOnlyList<string> Arguments, IReadOnlyDictionary<string, string> Environment);

public static class RemoteForwardPlanner
{
    public static RemoteForwardPlan CreateOpenSshForwardPlan(
        RemoteHostSnapshot host,
        int localPort,
        int remotePort);

    public static RemoteForwardPlan CreateOpenSshReverseForwardPlan(
        RemoteHostSnapshot host,
        int localPort,
        int remotePort);
}

public static class RemoteHookInstallerPlanner
{
    public const int DefaultRemoteHookPort = 41092;
    public static RemoteHookInstallPlan CreateInstallPlan(RemoteHostSnapshot host, int remotePort = DefaultRemoteHookPort);
}
```

App service contract:

```csharp
public interface IRemoteMonitoringService
{
    IReadOnlyList<RemoteConnectionSnapshot> GetConnections();
    IReadOnlyList<RemoteHookInstallSnapshot> GetInstallReports();
    void ReconnectAll();
    void Disconnect(string hostId);
    void InstallHooks(string hostId);
}
```

### 3. Contracts

- Planning stays pure in Core; process execution belongs in a Windows/App
  service.
- OpenSSH forward plans use `ssh -N`, `ExitOnForwardFailure=yes`,
  `ServerAliveInterval=30`, `ServerAliveCountMax=2`, `-p <port>`, and
  `-L 127.0.0.1:<local>:127.0.0.1:<remote>`.
- Remote hook events use an OpenSSH reverse forward plan with `ssh -N -T`,
  `BatchMode=yes`, `ExitOnForwardFailure=yes`, and
  `-R 127.0.0.1:<remote>:127.0.0.1:<local>` so hooks running on the remote host
  can connect to the local Windows relay through SSH.
- `IdentityFile` adds `-i <path>` only when non-empty.
- `SshAuthSock` becomes `SSH_AUTH_SOCK` only when non-empty.
- Reconnect delay starts at two seconds and caps at one minute by default.
- Disconnect cleanup emits `SessionRemovedEvent` for remote sessions matching
  the disconnected host id.
- `RemoteMonitoringService` is the App hosted process runner. It reads
  `RemoteSettings`, starts one OpenSSH process per enabled auto-connect host,
  and never renders the command as a shell string for execution.
- `RemoteHookRelayService` listens on `127.0.0.1:41092` and feeds remote hook
  payloads back through the same App prompt/state/sound dispatcher used by the
  Named Pipe bridge.
- `RemoteMonitoringService` uploads a generated Python remote hook and OpenCode
  plugin, then configures Claude-like, Codex, TraeCli, and OpenCode remote
  hooks by running bounded SSH commands.
- Local SSH process execution uses `ProcessStartInfo.ArgumentList`; remote
  scripts are base64-wrapped because the remote endpoint necessarily executes a
  shell command.
- SSH stdout/stderr are summarized into connection snapshots; raw remote output
  is not treated as provider event data.
- When a forward exits or a host is disconnected, remote sessions for that host
  are removed through `RemoteSessionCleanup`.
- Remote provider payloads must include `remoteHostId`; the core hook parser
  marks resulting sessions as `IsRemote=true` and stores the host id in
  `ProviderSessionId` so disconnect cleanup can remove them.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| host name is empty | throw argument validation error before process start |
| user is empty | throw argument validation error before process start |
| identity file has spaces | command-line rendering quotes that argument |
| repeated failures | exponential delay capped at max delay |
| reconnect succeeds | reset the backoff counter |
| remote host disconnects | remove matching remote sessions from state |
| remote host or user is blank | mark the connection invalid; do not start a process |
| ssh process exits | record exit code, clear remote sessions, and schedule reconnect when auto-connect is still enabled |
| remote hook upload fails | record a `failed` install report; keep the SSH forward lifecycle independent |
| remote provider sends permission/question payload | relay waits for the App prompt response and returns provider-compatible JSON |
| remote provider sends normal event payload | relay applies it and returns a short ack |

### 5. Good/Base/Bad Cases

- Good: unit tests assert both argument list shape and command-line rendering.
- Base: a future Windows remote runner wraps the forward plan in
  `ProcessStartInfo`.
- Base: App diagnostics expose connection status, local/remote ports, command
  line preview, last message, and last exit code.
- Bad: a runner concatenates an ssh command string and loses quoted paths.

### 6. Tests Required

- Forward plan argument tests including identity file and `SSH_AUTH_SOCK`.
- Reverse forward plan tests for `-R` argument shape.
- Remote hook install planner tests for host-specific script constants.
- Backoff tests for growth, cap, and reset.
- Disconnect cleanup tests for remote-only session removal.
- App service tests for invalid hosts, process-start failure, reconnect
  scheduling, disconnect cleanup, and settings reconciliation.

## Scenario: Session Discovery And Persistence

### 1. Scope / Trigger

Trigger: changes to provider transcript parsing, session-store paths,
FileSystemWatcher behavior, app session restore, or persisted session shape.

### 2. Signatures

Core parser:

```csharp
public static class TranscriptReader
{
    public static TranscriptSnapshot ReadFileTail(string path, string source, long maxBytes = TranscriptReader.DefaultTailBytes);
    public static TranscriptSnapshot ParseTail(string text, string source);
}
```

App services:

```csharp
public interface ISessionDiscoveryService
{
    IReadOnlyList<SessionDiscoverySnapshot> GetSnapshots();
    void Rescan();
}

public interface ISessionPersistenceService
{
    SessionPersistenceSnapshot GetSnapshot();
}
```

### 3. Contracts

- Transcript parsing stays in `CopilotIsland.Core`; it reads only the file tail
  and returns model plus recent `ChatMessage` values.
- Codex transcripts prefer `event_msg` user/agent messages and fall back to
  `response_item` content; Claude-like transcripts read `message.role` and
  `message.content`.
- `SessionDiscoveryService` owns Windows provider store roots and watches only
  directories that exist and are enabled by `Hooks.EnabledSources`.
- Discovery never mutates ViewModels directly. It applies `SessionUpdatedEvent`
  with `Activate=false` so real hook/prompt surfaces keep priority.
- Discovery snapshots are diagnostics metadata only; raw transcript contents are
  not copied into diagnostics.
- `SessionPersistenceService` stores non-fixture sessions under
  `%LOCALAPPDATA%\CopilotIsland\sessions.json`, restores only sessions inside
  the configured timeout window, and uses `IIslandStateService.Apply` for
  restore.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| provider store root is missing | skip it without startup failure |
| transcript file is locked or deleted during scan | ignore that file and continue |
| transcript has invalid JSON lines | skip invalid lines and keep valid tail content |
| discovered transcript has no model/messages | do not create a session |
| persisted session is older than timeout | do not restore it |
| persisted file is malformed | log warning and keep app running |

### 5. Tests Required

- Core parser tests for Codex `event_msg`/`response_item` and Claude-like
  `message.role` transcripts.
- App service tests for enabled-source root filtering, changed-file rescan, and
  `Activate=false` state application.
- Persistence tests for timeout filtering, fixture filtering, and malformed
  file handling.

### 7. Wrong vs Correct

#### Wrong

```csharp
var command = $"ssh -L {localPort}:localhost:{remotePort} {host.User}@{host.Host}";
```

This loses options, quoting, environment, and testable argument boundaries.

#### Correct

Build a `RemoteForwardPlan` with structured arguments and environment first;
only render a command line for diagnostics.

## Scenario: Diagnostics Export

### 1. Scope / Trigger

Trigger: changes to diagnostics archive contents, hook reports, provider config
summaries, IPC status, or app log export.

### 2. Signatures

App service contract:

```csharp
public interface IDiagnosticsExportService
{
    string Export();
}
```

Archive entries:

```text
metadata.json
settings.json
state.json
ipc-status.json
provider-configs.json
hook-report.json
logs.json
remote-monitoring.json
remote-hook-installs.json
session-discovery.json
session-persistence.json
update-check.json
buddy.json
```

### 3. Contracts

- Diagnostics export writes a zip under
  `%LOCALAPPDATA%\CopilotIsland\diagnostics`.
- Provider config diagnostics are safe summaries only: provider/source/format,
  path, existence, size, and last write time.
- OpenCode diagnostics should summarize the active config target:
  `opencode.jsonc` when present, otherwise `opencode.json`; the generated
  plugin JavaScript and raw config contents must not be copied into the
  archive.
- Do not copy raw provider config files into diagnostics by default because they
  can contain tokens, prompts, command history, or local paths.
- IPC status may probe the current Named Pipe with a short timeout.
- Hook report export may include a short preview of the last generated hook
  report.
- Remote monitoring diagnostics include connection snapshots only; do not copy
  SSH private keys or remote logs.
- Remote hook install diagnostics include status/message timestamps only, not
  uploaded script bodies or remote logs.
- Session discovery/persistence diagnostics include paths and summary metadata
  only, never raw transcript contents.
- Update-check diagnostics include only the configured feed/repository, current
  version, latest version/url, status, and checked timestamp. They must not
  copy raw HTTP responses or release assets into the archive.
- Buddy diagnostics include status and recent frame payload hex only; do not
  include raw BLE device secrets or OS pairing material.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| diagnostics directory missing | create it |
| pipe listener is unavailable | record `listenerReachable=false`, do not fail export |
| provider config missing | record `exists=false` |
| hook report missing | record path plus `exists=false` |
| log directory missing | return an empty log file list |
| remote service unavailable | export an empty remote connection list |
| session discovery service unavailable | export an empty discovery snapshot list |
| session persistence service unavailable | export an empty persistence snapshot |
| update check service unavailable | export an unavailable update-check snapshot |
| Buddy service unavailable | export null snapshot and an empty frame list |

### 5. Good/Base/Bad Cases

- Good: archive contains enough state to debug hook routing without secrets.
- Base: config summary shows a provider file exists and was recently modified.
- Bad: zip raw `.codex`, `.claude`, or provider settings contents.

### 6. Tests Required

- App unit test opens the zip and asserts every expected entry exists.
- Tests must verify `provider-configs.json`, `ipc-status.json`,
  `hook-report.json`, `logs.json`, `remote-monitoring.json`,
  `remote-hook-installs.json`, `session-discovery.json`,
  `session-persistence.json`, `update-check.json`, and `buddy.json` are
  present after export changes.
- Manual review is required before adding any raw file content entry.

### 7. Wrong vs Correct

#### Wrong

```csharp
archive.CreateEntryFromFile(providerConfigPath, "provider-config.json");
```

This can leak secrets and user prompt content.

#### Correct

Write a JSON summary containing path, exists, size, last write time,
provider/source, and format only.

## Scenario: Windows Update Check

### 1. Scope / Trigger

Trigger: changes to update feed settings, tray update commands, release
comparison, or diagnostics for update status.

### 2. Signatures

Settings contract:

```csharp
public sealed record UpdateSettings
{
    public string Repository { get; init; } = "sinoser/CopilotIsland";
    public string FeedUrl { get; init; } = "";
    public bool IncludePrerelease { get; init; }
    public int CheckTimeoutSeconds { get; init; } = 10;
}
```

App service contract:

```csharp
public interface IUpdateCheckService
{
    string Check();
    UpdateCheckSnapshot GetSnapshot();
}
```

### 3. Contracts

- The default feed is GitHub Releases for `sinoser/CopilotIsland`.
- Stable checks use GitHub's latest-release endpoint:
  `/repos/{owner}/{repo}/releases/latest`.
- Prerelease-inclusive checks use the releases list and pick the first
  non-draft release.
- `Check()` remains synchronous because tray/application commands are
  currently synchronous, but the service must keep network timeout bounded by
  `UpdateSettings.CheckTimeoutSeconds`.
- `UpdateCheckService` records a `UpdateCheckSnapshot` for diagnostics after
  each check and initializes a `not-checked` snapshot before any network call.
- HTTP errors, missing feeds, timeout, invalid JSON, and empty release lists
  must produce diagnostic status strings instead of throwing into the command
  caller.
- Settings UI edits update settings through `ISettingsService.Update`; it must
  not invoke the update service or write settings JSON directly.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| repository setting is blank | use `sinoser/CopilotIsland` |
| custom feed URL is blank | derive the GitHub Releases API URL from the repository |
| timeout is out of range | clamp to `1..60` seconds on save/check |
| latest stable release exists | compare normalized tag text with current assembly informational version |
| prerelease checks are enabled | use the release list and skip draft releases |
| feed returns 404 | record `not-found` and keep the app responsive |
| feed returns invalid JSON or times out | record `failed` with the exception summary |

### 5. Tests Required

- App service tests for stable latest endpoint shape, prerelease list shape,
  draft skipping, and missing-feed handling.
- Settings ViewModel tests for update setting trim/clamp persistence.
- Diagnostics export tests must include `update-check.json`.

# IPC Guidelines

> Bridge and local state-stream contracts for CopilotIsland.

---

## Overview

CopilotIsland uses a Windows Named Pipe for the current local bridge/app
protocol. The bridge process is a separate executable so provider hooks can
launch it without loading WPF. Shared payload contracts stay in
`CopilotIsland.Core`.

The protocol supports both legacy one-way event lines and bidirectional
request/response frames. Blocking permission/question requests must use the
same protocol; do not introduce a second transport or payload model.

## Scenario: Bridge-Driven Island Events

### 1. Scope / Trigger

Trigger: any change that sends provider/hook events from
`CopilotIsland.Bridge` into the WPF app or changes the serialized island event
shape.

The event data flow is:

```text
provider hook/stdin -> CopilotIsland.Bridge -> Named Pipe JSONL
  -> IslandBridgeListenerService -> IIslandStateService
  -> IslandStateStore/IslandStateReducer -> OverlayViewModel -> WPF
```

The blocking prompt data flow is:

```text
provider hook -> CopilotIsland.Bridge request frame -> Named Pipe
  -> IslandBridgeListenerService -> IPromptResponseService
  -> IIslandStateService.Apply(prompt-requested event) -> OverlayViewModel/WPF
  -> IApplicationCommandService -> IPromptResponseService.Resolve*
  -> bridge response frame -> provider-compatible stdout JSON
```

### 2. Signatures

Pipe name constant:

```csharp
public static class IslandBridgeDefaults
{
    public const string PipeName = "CopilotIsland.Bridge";
}
```

Bridge commands:

```text
CopilotIsland.Bridge sample
CopilotIsland.Bridge approval-sample
CopilotIsland.Bridge question-sample
CopilotIsland.Bridge respond-approval <sessionId> <allow|alwaysAllow|deny>
CopilotIsland.Bridge respond-question <sessionId> [--select option] [--text text] [--skip]
type events.jsonl | CopilotIsland.Bridge [--source source] [--event eventName] [--session sessionId]
```

App registration:

```csharp
services.AddHostedService<IslandBridgeListenerService>();
services.AddSingleton<IIslandStateService, IslandStateService>();
services.AddSingleton<IPromptResponseService, PromptResponseService>();
```

State service contract:

```csharp
public interface IIslandStateService
{
    event EventHandler<IslandViewState>? StateChanged;
    IslandViewState GetCurrentState();
    IslandViewState Apply(IslandEvent islandEvent);
}
```

Prompt response service contract:

```csharp
public interface IPromptResponseService
{
    Task<ApprovalResponseSnapshot> RequestApprovalAsync(
        ApprovalRequestedEvent islandEvent,
        CancellationToken cancellationToken);

    Task<QuestionResponseSnapshot> RequestQuestionAsync(
        QuestionRequestedEvent islandEvent,
        CancellationToken cancellationToken);

    bool ResolveApproval(string sessionId, ApprovalDecision decision);

    bool ResolveQuestion(
        string sessionId,
        IReadOnlyList<string> selectedOptions,
        string? freeText,
        bool skipped);
}
```

### 3. Contracts

Transport:

- Local transport is JSON Lines over `NamedPipeServerStream`.
- Raw legacy input: each non-empty line is one `IslandEvent`.
- Framed input: each non-empty line is one `BridgeMessage` with `kind`.
- Framed requests get exactly one `BridgeResponse` line written back to the
  same pipe connection.
- The app listener must use `PipeDirection.InOut`.
- The app listener must allow concurrent clients with
  `NamedPipeServerStream.MaxAllowedServerInstances`.
- The app listener must dispatch connected clients without awaiting each
  blocking prompt inline in the accept loop.
- Cancellation must be driven by the hosted-service `CancellationToken`.

Serialization:

- JSON uses camel-case property names.
- Enums use camel-case string values.
- Polymorphic events must include the discriminator property `type`.
- Polymorphic bridge messages/responses must include the discriminator property
  `kind`.
- Serialize through the base `IslandEvent` contract, not through the runtime
  derived type, so the `type` discriminator is emitted.

Current event discriminators:

```text
session-updated
session-removed
surface-changed
approval-requested
approval-resolved
question-requested
question-resolved
session-completed
```

Current bridge message discriminators:

```text
event
approval-request
question-request
approval-response-command
question-response-command
```

Current bridge response discriminators:

```text
ack
approval-response
question-response
error
```

Provider response JSON:

```json
{"decision":"allow"}
{"decision":"alwaysAllow"}
{"decision":"deny"}
{"skipped":true}
{"skipped":false,"selectedOptions":["Blocking pipe"],"freeText":""}
{"skipped":false,"selectedOptions":["Fire and forget"],"freeText":"manual smoke"}
```

Provider-style stdin payloads:

- `CopilotIsland.Bridge` first attempts to deserialize redirected stdin lines as
  internal `IslandEvent` JSON.
- If internal deserialization fails, it parses provider hook payload aliases via
  `HookPayloadParser.Parse(json, new HookPayloadParseContext(source, event,
  cwd, session))`.
- `--source`, `--event`, and `--session` are valid at the top-level stdin
  command position, not only after sample subcommands.
- Each stdin line must be trimmed for a leading UTF-8 BOM before parsing.
- Provider permission/question payloads use the blocking request/response pipe
  path and print only provider-compatible response JSON to stdout.
- Generic provider payloads convert to `IslandEvent` and use the event path.

Provider-specific variants can be added later, but the bridge command must
continue to print only the provider response JSON to stdout for blocking sample
requests.

Repo-controlled smoke:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1
```

Run bridge smoke sequentially with other runtime smoke scripts. The current pipe
name is fixed, so multiple running app instances can race for bridge clients.
The script must fail fast if `CopilotIsland.App` or `CopilotIsland.Bridge`
processes are already running before it starts.

Environment:

```text
COPILOTISLAND_SURFACE=<surface>
```

This env key is only the initial fixture/default state selector. Runtime updates
must enter through `IIslandStateService.Apply(IslandEvent)`.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| Empty JSONL line | Ignore it. |
| Invalid JSON or unknown event type | Log `Warning`; keep the listener running. |
| Bridge cannot connect to pipe | Bridge exits non-zero through the unhandled connection failure until retry/backoff is implemented. |
| App shutdown requested | Stop waiting/reading by honoring the cancellation token. |
| Event is valid | Apply it through `IIslandStateService`, never directly mutate the ViewModel. |
| `event` bridge message is valid | Apply it and return `ack`. |
| `approval-request` bridge message is valid | Apply the approval prompt state, wait for resolution, then return `approval-response`. |
| `question-request` bridge message is valid | Apply the question prompt state, wait for resolution, then return `question-response`. |
| `approval-response-command` has no pending session | Return `error`; log a warning. |
| `question-response-command` has no pending session | Return `error`; log a warning. |
| Duplicate approval/question request for same session id | Return `error`; do not overwrite the existing waiter. |
| Blocking prompt peer disconnects or app shutdown cancels | Remove the waiter in `finally`; do not leave stale pending waiters. |
| Blocking prompt request is waiting | The listener accept loop must still accept responder clients. |
| Another app instance is already running before bridge smoke | Stop it first; fixed pipe-name smoke requires exclusive access. |
| UI thread differs from listener thread | ViewModel marshals state replacement onto the WPF dispatcher. |

### 5. Good/Base/Bad Cases

- Good: `CopilotIsland.Bridge sample` sends a `session-updated` event and the
  overlay switches from idle to a session list through the reducer.
- Good: `CopilotIsland.Bridge approval-sample` blocks until
  `CopilotIsland.Bridge respond-approval bridge-approval allow` resolves the
  waiter, then prints `{"decision":"allow"}`.
- Good: `CopilotIsland.Bridge question-sample` blocks until
  `CopilotIsland.Bridge respond-question bridge-question --select "Fire and forget" --text "manual smoke"`
  resolves the waiter, then prints matching question provider JSON.
- Base: fixture startup still uses `COPILOTISLAND_SURFACE`, then live events
  replace state through the same `IIslandStateService`.
- Bad: `MainWindow.xaml.cs` reads a pipe or parses JSON directly.
- Bad: bridge and app each hard-code their own pipe names.
- Bad: the pipe listener awaits a blocking prompt request before accepting the
  next client. That deadlocks responder commands.

### 6. Tests Required

- Core serializer test asserts a round trip preserves derived event data and the
  JSON contains `type`.
- Core bridge serializer tests assert message/response round trips preserve
  derived payloads and the JSON contains `kind`.
- Core prompt response tests assert provider response JSON for approval and
  question decisions.
- Core reducer tests assert each event family changes `IslandViewState`.
- App service tests assert `IIslandStateService.Apply` updates current state and
  raises `StateChanged`.
- App prompt service tests assert request methods wait until resolved, return
  provider snapshots, and clear prompt state.
- ViewModel tests assert service `StateChanged` refreshes derived bindings.
- ViewModel command tests assert approval/question commands forward to
  `IApplicationCommandService`.
- Composition tests assert `IslandBridgeListenerService` is registered as an
  `IHostedService`.
- Runtime smoke must start the app and send `CopilotIsland.Bridge sample` to
  prove the executable can connect to the listener.
- Runtime smoke must prove `approval-sample` and `question-sample` remain
  blocked until a responder command connects, then exit 0 with provider JSON.
  Use `scripts/smoke-bridge.ps1`.
- Runtime smoke must also prove a provider-style stdin permission payload
  remains blocked when `--event PermissionRequest --session <id>` is supplied,
  then exits with provider JSON only after `respond-approval <id> allow`.
  Checking only the bridge exit code is not enough; it can hide top-level
  command-line parsing regressions.

### 7. Wrong vs Correct

#### Wrong

```csharp
var json = JsonSerializer.Serialize(new SessionUpdatedEvent("id", session));
```

This can omit the polymorphic `type` discriminator when the static type is the
derived record.

#### Correct

```csharp
IslandEvent islandEvent = new SessionUpdatedEvent("id", session);
var json = IslandEventSerializer.Serialize(islandEvent);
```

#### Wrong

```csharp
viewModel.State = IslandEventSerializer.Deserialize(line);
```

#### Correct

```csharp
var islandEvent = IslandEventSerializer.Deserialize(line);
stateService.Apply(islandEvent);
```

#### Wrong

```csharp
await pipe.WaitForConnectionAsync(stoppingToken);
await ProcessConnectionAsync(pipe, stoppingToken);
```

This serializes all clients. A blocking approval/question request prevents the
responder command from connecting.

#### Correct

```csharp
await pipe.WaitForConnectionAsync(stoppingToken);
_ = ProcessConnectionAsync(pipe, stoppingToken);
```

The connected client is processed independently and the accept loop can create
the next `NamedPipeServerStream` instance.

## Scenario: Provider-Style Stdin Hook Payloads

### 1. Scope / Trigger

Trigger: any change to `CopilotIsland.Bridge` stdin handling,
`HookPayloadParser`, provider hook command arguments, or smoke coverage for
provider hook input.

### 2. Signatures

Bridge stdin command:

```powershell
Get-Content payload.jsonl | CopilotIsland.Bridge --source codex --event PermissionRequest --session provider-approval
```

Core parser:

```csharp
public sealed record HookPayloadParseContext(
    string Source,
    string? EventName = null,
    string? Cwd = null,
    string? SessionId = null);

public static IslandEvent? HookPayloadParser.Parse(
    string json,
    HookPayloadParseContext context);
```

### 3. Contracts

- Alias fields are accepted for event name, session id, tool name, tool input,
  workspace/cwd, model, prompt, and assistant response fields.
- Context values fill missing payload values; payload values win when present.
- Event aliases `PermissionRequest`, `permission_request`, `PreToolUse`, and
  `pre_tool_use` produce `ApprovalRequestedEvent`.
- Event aliases `QuestionRequest`, `AskUserQuestion`, or tool
  `AskUserQuestion` produce `QuestionRequestedEvent`.
- Completion aliases `Stop`, `SessionEnd`, `TaskComplete`,
  `TaskRoundComplete`, and `session_end` produce `SessionCompletedEvent`.
- Unknown but valid provider payloads produce `SessionUpdatedEvent`.
- Invalid JSON or non-object JSON returns `null`; the bridge skips that line and
  keeps processing the next line.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| stdin line starts with UTF-8 BOM | trim the BOM before internal or provider parsing |
| `--source` is omitted | use `custom` |
| `--event` is omitted | parser falls back to event aliases, then `SessionUpdate` |
| `--session` is omitted | parser falls back to session aliases, workspace/cwd, then generated id |
| provider approval/question payload | block until the app resolves it and print provider JSON to stdout |
| provider generic payload | send event through the pipe and print no provider response |
| invalid provider payload | write a warning to stderr and continue |

### 5. Good/Base/Bad Cases

- Good: `{"toolName":"Bash","command":"dotnet test"}` with
  `--event PermissionRequest --session provider-approval` blocks until
  `respond-approval provider-approval allow`, then prints
  `{"decision":"allow"}`.
- Base: a provider payload containing its own `eventName` and `thread_id`
  should not need `--event` or `--session`.
- Bad: parse named arguments only after index `2`; top-level stdin invocations
  such as `CopilotIsland.Bridge --source codex` will silently lose context.

### 6. Tests Required

- Core unit tests for parser aliases, context source normalization, approval,
  question, completion, and generic event conversion.
- Bridge smoke must cover a provider-style stdin permission payload that blocks
  and returns provider JSON after a responder command.
- Bridge smoke must run sequentially with other runtime scripts because the pipe
  name is fixed.

### 7. Wrong vs Correct

#### Wrong

```csharp
for (var index = 2; index < arguments.Length; index++)
```

This loses `--source`, `--event`, and `--session` when the bridge is invoked as
a stdin hook command without a leading subcommand.

#### Correct

```csharp
for (var index = 0; index < arguments.Length; index++)
```

Top-level provider hook arguments and subcommand arguments share one named
argument parser.

# Logging Guidelines

> Host, configuration, options, and logging conventions for CopilotIsland.

---

## Overview

CopilotIsland uses the .NET Generic Host in the WPF app. `App.xaml.cs` creates
the Host, the composition root registers services, and hosted services perform
startup work that belongs to application lifecycle.

## Host Contract

Use `Host.CreateApplicationBuilder` for .NET 10 code:

```csharp
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ApplicationName = typeof(App).Assembly.GetName().Name,
    ContentRootPath = AppContext.BaseDirectory,
});
```

`App.xaml.cs` must:

- set `ShutdownMode`;
- create and start the Host in `OnStartup`;
- stop and dispose the Host in `OnExit`;
- avoid direct window construction and service registration lists.

## Composition Root

App-level registration belongs in `CopilotIsland.App.Composition`:

```csharp
builder.Services.AddCopilotIslandApp(builder.Configuration);
```

`AddCopilotIslandApp` must register the passed `IConfiguration` instance so the
extension can be tested outside a full Host:

```csharp
services.AddSingleton(configuration);
```

## Hosted Startup

Window startup belongs in `ApplicationHostService : IHostedService`:

```csharp
public Task StartAsync(CancellationToken cancellationToken)
{
    var overlay = serviceProvider.GetRequiredService<MainWindow>();
    System.Windows.Application.Current.MainWindow = overlay;
    overlay.Show();
    overlay.Activate();
    return Task.CompletedTask;
}
```

Do not resolve and show `MainWindow` directly in `App.xaml.cs`.

## Configuration Contract

Configuration sources for the WPF app:

```csharp
builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();
```

Do not clear default configuration sources unless there is a documented storage
reason. The fixture smoke selector uses the environment key
`COPILOTISLAND_SURFACE`, so environment variables must remain enabled.

## Options Contract

Use Options for structured app configuration:

```csharp
services.AddOptions<OverlayOptions>()
    .Bind(configuration.GetSection(OverlayOptions.SectionName))
    .ValidateDataAnnotations();
```

Options classes must:

- live under `CopilotIsland.App.Options`;
- expose a `SectionName` constant;
- use validation attributes for numeric/user-configurable values;
- avoid direct environment reads.

## Logging Contract

Use `ILogger<T>` and structured logging templates.

Current WPF development providers:

```csharp
builder.Logging.ClearProviders();
builder.Logging.AddDebug();
builder.Logging.AddConsole();
```

Allowed log examples:

```csharp
logger.LogInformation(
    "Loaded design-time island state {SurfaceKind} from {ConfigurationKey}={SurfaceName}",
    state.Surface.Kind,
    SurfaceConfigurationKey,
    surfaceName ?? "<default>");
```

## What To Log

- Host/window startup and shutdown at `Information`.
- State source selection and fixture surface selection at `Information`.
- Window placement values at `Debug`.
- Recoverable runtime integration failures at `Warning`.
- Unexpected exceptions at `Error` with exception object.

## What Not To Log

- Full user prompts unless explicitly needed for diagnostics.
- API keys, tokens, auth headers, environment secrets.
- Raw IPC payloads that may contain user content.
- High-frequency UI layout noise at `Information`.

## Scenario: Adding A New Hosted Service

### 1. Scope / Trigger

Use hosted services for application lifecycle work: overlay startup, bridge
startup, provider listener startup, tray lifetime, global shortcut registration,
sound boot hooks, or background state streams.

### 2. Signatures

```csharp
public sealed class SomeService(...) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken);
}
```

Registration:

```csharp
services.AddHostedService<SomeService>();
```

### 3. Contracts

- `StartAsync` must return after startup work is complete.
- Long-running loops must honor `CancellationToken`.
- UI object creation must run on the WPF application thread.
- Shutdown must not use `Environment.Exit(0)` as the normal path.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| Missing configuration | use validated options or fail during startup with clear error |
| Startup task throws | log `Error`; let Host fail startup unless explicitly recoverable |
| Shutdown task times out | log `Warning`; do not block indefinitely |
| UI window is needed | resolve it from DI in hosted startup, not via `new` |
| Win32/WinForms/platform API is needed | put the adapter in `CopilotIsland.Windows`; keep App as lifecycle/command orchestration |

### 5. Good/Base/Bad Cases

- Good: `ApplicationHostService` resolves and shows `MainWindow`.
- Base: state stream service starts a named pipe listener and stops with cancellation.
- Bad: `App.xaml.cs` manually constructs windows, starts provider processes, and catches all exceptions silently.

### 6. Tests Required

- Unit test composition registration without constructing WPF windows on an MTA test thread.
- Build and full test suite must pass.
- UI-affecting hosted services need runtime smoke.

### 7. Wrong vs Correct

#### Wrong

```csharp
var overlay = new MainWindow { DataContext = state };
overlay.Show();
```

#### Correct

```csharp
services.AddSingleton<MainWindow>();
services.AddHostedService<ApplicationHostService>();
```

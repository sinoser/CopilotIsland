# Directory Structure

> WPF shell file organization for `CopilotIsland.App`.

---

## Overview

`CopilotIsland.App` follows a WPF shell layout inspired by mature desktop apps,
but with a thin `App.xaml.cs` and explicit composition root. Keep behavior in
services/view models and keep XAML resources organized by purpose.

Approved structure:

```text
src/CopilotIsland.App/
├── App.xaml
├── App.xaml.cs
├── Composition/
│   └── ServiceCollectionExtensions.cs
├── Hosting/
│   └── ApplicationHostService.cs
├── Views/
│   └── MainWindow.xaml
│   └── MainWindow.xaml.cs
├── ViewModels/
│   └── OverlayViewModel.cs
├── Services/
│   ├── DesignTimeIslandStateService.cs
│   ├── OverlayPlacementService.cs
│   └── Interfaces/
│       ├── IIslandStateService.cs
│       └── IOverlayPlacementService.cs
├── Converters/
│   ├── SourceIconConverter.cs
│   └── SourceInitialConverter.cs
├── Options/
│   └── OverlayOptions.cs
└── Resources/
    └── Styles/
        └── IslandTokens.xaml
```

## Namespace Contracts

| Folder | Namespace |
| --- | --- |
| `Composition/` | `CopilotIsland.App.Composition` |
| `Hosting/` | `CopilotIsland.App.Hosting` |
| `Views/` | `CopilotIsland.App.Views` |
| `ViewModels/` | `CopilotIsland.App.ViewModels` |
| `Services/` | `CopilotIsland.App.Services` |
| `Services/Interfaces/` | `CopilotIsland.App.Services.Interfaces` |
| `Converters/` | `CopilotIsland.App.Converters` |
| `Options/` | `CopilotIsland.App.Options` |

## Required Startup Shape

`App.xaml.cs` must stay thin:

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    ShutdownMode = ShutdownMode.OnMainWindowClose;
    host = CreateHost(e.Args);
    host.Start();
}
```

DI registration belongs in `Composition/ServiceCollectionExtensions.cs`.
Window creation/show/activation belongs in `Hosting/ApplicationHostService`.

## Resource Organization

- Global tokens and styles go under `Resources/Styles/`.
- Provider icons go under `Resources/cli-icons/`.
- Built-in notification sounds go under `Resources/sounds/`.
- `CopilotIsland.App.csproj` must include App resources from inside
  `src/CopilotIsland.App/Resources/`; do not link build/runtime resources from
  the temporary `example/` reference project, because that directory is expected
  to be removable.
- XAML must reference resource dictionaries by their current folder path, for example:

```xml
<ResourceDictionary Source="Resources/Styles/IslandTokens.xaml" />
```

## View Organization

- Windows and user controls go under `Views/`.
- Code-behind is allowed for WPF-specific behavior: window sizing, animation, focus, drag, event wiring, and keyboard handling.
- Business state transitions and provider data handling must be in services or view models, not code-behind.

## Common Mistakes

### Common Mistake: Leaving WPF Types In Root Namespace

**Symptom**: XAML compiles but future controls are hard to locate and namespaces drift.

**Cause**: Moving files without updating `x:Class` and code-behind namespace.

**Fix**:

```xml
<Window x:Class="CopilotIsland.App.Views.MainWindow" ...>
```

```csharp
namespace CopilotIsland.App.Views;
```

**Prevention**: After moving WPF files, run `dotnet build CopilotIsland.slnx`.

### Common Mistake: Putting DI Registration In `App.xaml.cs`

**Symptom**: Startup file becomes a long list of registrations and is hard to review.

**Fix**: Add or update an extension method in `Composition/`.

```csharp
builder.Services.AddCopilotIslandApp(builder.Configuration);
```

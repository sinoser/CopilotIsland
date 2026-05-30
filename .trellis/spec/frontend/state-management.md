# State Management

> MVVM state conventions for the WPF shell.

---

## Overview

CopilotIsland uses CommunityToolkit.Mvvm for WPF binding state. Domain state is
owned by `CopilotIsland.Core`; presentation projection is owned by App
ViewModels.

## State Categories

| State | Owner |
| --- | --- |
| Domain/session/prompt/source snapshots | `CopilotIsland.Core` |
| UI projection: panel width, compact title/detail/source, selected surface/session | `CopilotIsland.App.ViewModels` |
| Runtime state source and fixture selection | `IIslandStateService` implementation |
| Window placement and monitor work area | `IOverlayPlacementService` implementation |
| Persisted app preferences | `ISettingsService` and `CopilotIslandSettings` |
| Tray/shortcut command actions | `IApplicationCommandService` |
| Question option/free-text selection | `OverlayViewModel` and `QuestionOptionViewModel` |

## MVVM Toolkit Syntax

Use the stable field-based source generator syntax:

```csharp
public sealed partial class OverlayViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PanelWidth))]
    private IslandViewState state;
}
```

Do not use partial property syntax until the project has verified generator
support across WPF temporary project builds.

Commands should use `[RelayCommand]` when behavior is added:

```csharp
[RelayCommand]
private void ToggleOverlay()
{
    IsExpanded = !IsExpanded;
}
```

## Derived State Contract

When a generated observable field affects derived binding properties, every
derived property must be listed with `[NotifyPropertyChangedFor]`.

Required example:

```csharp
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(Surface))]
[NotifyPropertyChangedFor(nameof(Sessions))]
[NotifyPropertyChangedFor(nameof(PanelWidth))]
private IslandViewState state;
```

Tests must assert that changing the root state raises notifications for derived
binding properties.

Height is not a ViewModel projection. Compact height is enforced by the WPF
shell layout (`37` top strip), and expanded height is content-driven through
`MainWindow.SizeToContent=Height`. Do not reintroduce `PanelHeight` unless the
window must support a real user-configured maximum-height policy.

## Core Boundary

`CopilotIsland.Core` must not contain WPF-only projections such as:

- `PanelWidth`
- compact display title/detail/source for the top strip
- `Visibility`
- WPF brushes/resources/converters
- view-specific sorting or layout hints

These belong in `CopilotIsland.App.ViewModels`.

## Service Boundary

ViewModels depend on service interfaces, not concrete services:

```csharp
public OverlayViewModel(IIslandStateService stateService)
{
    state = stateService.GetCurrentState();
}
```

Service interfaces live in `CopilotIsland.App.Services.Interfaces`.

Settings, tray, shortcut, and sound flows must also enter through service
interfaces. UI controls and tray menu items call `IApplicationCommandService`
or a ViewModel command; they do not call platform APIs directly.

Question prompt UI selection state is App presentation state. Keep the provider
request contract in `QuestionRequestSnapshot`, but keep transient selected
options and free text in `OverlayViewModel` / `QuestionOptionViewModel`. The
confirm command is the only boundary that turns UI selection into
`IApplicationCommandService.ResolveQuestion(sessionId, selectedOptions,
freeText, skipped)`.

Completion auto-expand queueing is also App service behavior, not Core reducer
state. `IslandStateService` queues `SessionCompletedEvent` when a blocking
approval/question or an existing completion card is visible, then drains the
queue after the blocking surface clears. `Behavior.AutoExpandOnCompletion=false`
must suppress completion popups.

## Common Mistakes

### Common Mistake: Fire-And-Forget Async In ViewModel Constructor

**Symptom**: initialization errors are swallowed or UI starts with inconsistent state.

**Cause**: constructor starts `_ = LoadAsync()` without lifecycle ownership.

**Fix**: use a hosted service, explicit initialization method, or state service
that owns async startup.

### Common Mistake: Root State Changes Without Derived Notifications

**Symptom**: the bound UI does not refresh after state replacement.

**Cause**: `[NotifyPropertyChangedFor]` missing for computed properties.

**Fix**: add notification attributes and a regression test:

```csharp
Assert.Contains(nameof(OverlayViewModel.PanelWidth), changedProperties);
```

### Common Mistake: UI Projection In Core

**Symptom**: Core starts referencing presentation concepts and becomes hard to
reuse in bridge/provider tests.

**Fix**: keep Core as pure records/contracts and project presentation in App
ViewModels.

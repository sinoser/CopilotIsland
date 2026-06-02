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
| Overlay window visibility | `IOverlayWindowService` and `OverlayAutoHideService` |
| Question option/free-text selection | `OverlayViewModel` and `QuestionOptionViewModel` |
| Settings window editing state | `SettingsWindowViewModel` and row-level editor view models |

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

Overlay show/hide/toggle behavior is a service boundary. Use
`IOverlayWindowService` for WPF window visibility, and route visible overlay
buttons through `OverlayViewModel` relay commands into
`IApplicationCommandService`. Do not leave fixture buttons in production UI:
every visible button on the overlay must have a command or be removed.

Production startup must not use design-time session fixtures. `IslandStateService`
uses `IslandViewState.Empty` when `COPILOTISLAND_SURFACE` is blank or missing;
`DesignTimeIslandState` is only for explicit fixture surfaces used by smoke,
capture, and tests. This prevents fake sessions from appearing in formal builds.

`Behavior.HideWhenNoSession` defaults to `true` for production startup and is
implemented by `ApplicationHostService` plus `OverlayAutoHideService`. When
enabled, startup skips showing the overlay for an empty production state, and
the auto-hide service hides the overlay only when there are no sessions,
prompts, or completion cards; it restores the overlay when session activity
appears or the setting is disabled. Explicit `COPILOTISLAND_SURFACE` fixtures
skip both auto-hide and persisted-session restore so visual automation remains
deterministic. Settings-window capture also shows the overlay. Tray toggle
remains the manual recovery path.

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

Smart suppress is also App service behavior, not Core reducer state.
`IslandStateService` may consult `ITerminalVisibilityService` when
`Behavior.SmartSuppress == true`; if the currently completed session appears
visibly frontmost, the completion popup is suppressed instead of expanding the
island.

## Scenario: Settings Window Section Editing

### 1. Scope / Trigger

Trigger: changes to settings-window pages for general, behavior, display,
sound, tray, shortcuts, remote hosts, Buddy settings, or update-check settings.

### 2. Signatures

ViewModel boundary:

```csharp
public sealed partial class SettingsWindowViewModel : ObservableObject
{
    public GeneralSettingsEditorViewModel General { get; }
    public BehaviorSettingsEditorViewModel Behavior { get; }
    public DisplaySettingsEditorViewModel Display { get; }
    public SoundSettingsEditorViewModel Sound { get; }
    public TraySettingsEditorViewModel Tray { get; }
    public RemoteSettingsEditorViewModel Remote { get; }
    public BuddySettingsEditorViewModel Buddy { get; }
    public UpdateSettingsEditorViewModel Updates { get; }
    public ObservableCollection<ShortcutEditorRowViewModel> Shortcuts { get; }
    public IRelayCommand AddRemoteHostCommand { get; }
    public IRelayCommand RemoveSelectedRemoteHostCommand { get; }
    public IRelayCommand SaveCommand { get; }
}
```

Persistence boundary:

```csharp
settingsService.Update(current => current with
{
    General = General.ToSettings(),
    Behavior = Behavior.ToSettings(),
    Display = Display.ToSettings(),
    Sound = Sound.ToSettings(),
    Tray = Tray.ToSettings(),
    Remote = Remote.ToSettings(),
    Buddy = Buddy.ToSettings(),
    Updates = Updates.ToSettings(),
    Shortcuts = shortcuts,
});
```

### 3. Contracts

- Settings pages bind to editor view models, not directly to platform services
  or raw file writers.
- `SaveCommand` is the only persistence boundary for settings-window edits.
- Editor view models convert from immutable settings records on construction
  and back to settings records on save.
- String fields that are persisted to settings should be trimmed; blank enum-
  like mode strings use the current default value for that setting.
- Numeric editor values clamp or floor to the service-safe range at save time:
  volume `0..100`, Buddy brightness `10..100`, mascot speed `10..300`,
  collapsed width scale `50..200`, positive intervals/counts at least `1`,
  remote port defaulting to `22` when non-positive, and update timeout
  clamped to `1..60`.
- Sound custom paths are row-level settings state. Keep known built-in sound
  names visible and persist only nonblank custom path rows.
- Shortcut editing keeps action identity read-only and edits enabled state,
  modifier text, and virtual key. Invalid modifier text falls back to
  `ShortcutModifiers.None` instead of throwing from the settings window.
- Remote host add/remove is App presentation state. A new host gets a generated
  stable id, default port `22`, and `AutoConnect=true`; removing a row selects a
  neighbor when one exists.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| user edits scalar settings and saves | persist through `ISettingsService.Update` in one settings snapshot |
| user enters surrounding whitespace in string settings | persist trimmed text |
| user enters out-of-range volume or brightness | clamp to the allowed range |
| user enters non-positive intervals, counts, or remote port | persist minimum safe value or default port `22` |
| user enters invalid update timeout | persist a timeout inside `1..60` seconds |
| custom sound path is blank | omit that sound from `Sound.CustomPaths` |
| shortcut modifier text is invalid | persist `ShortcutModifiers.None` without throwing |
| remote host row is removed | remove only that row and select a neighbor when one exists |

### 5. Good/Base/Bad Cases

- Good: all settings-window tabs maintain editable row/scalar state and persist
  one immutable `CopilotIslandSettings` snapshot through `ISettingsService`.
- Base: summary values read from the editor state so unsaved edits are visible
  inside the current settings window.
- Bad: a settings tab writes JSON directly, starts a remote process, scans BLE
  devices, or calls a platform service from `SettingsWindow.xaml.cs`.

### 6. Tests Required

- ViewModel test for scalar settings round-trip and trim/clamp behavior.
- ViewModel test for sound custom path row persistence.
- ViewModel test for shortcut row persistence and modifier parsing.
- ViewModel test for remote host add/remove selection and `RemoteHostCount`
  notification.
- Build must compile `SettingsWindow.xaml`; WPF startup smoke remains required
  after settings-window XAML changes.

### 7. Wrong vs Correct

#### Wrong

```csharp
File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings));
```

#### Correct

```csharp
Settings = settingsService.Update(current => current with
{
    General = General.ToSettings(),
    Remote = Remote.ToSettings(),
    Shortcuts = shortcuts,
});
```

## Scenario: Settings Window Hook Editing

### 1. Scope / Trigger

Trigger: changes to settings-window hook editing behavior, built-in provider
source enablement, custom CLI rows, or settings persistence from WPF controls.

### 2. Signatures

ViewModel boundary:

```csharp
public sealed partial class SettingsWindowViewModel : ObservableObject
{
    public ObservableCollection<ProviderSourceEditorRowViewModel> ProviderSources { get; }
    public ObservableCollection<CustomCliEditorRowViewModel> CustomClis { get; }
    public int ProviderSourceCount { get; }
    public int EnabledProviderSourceCount { get; }
    public IRelayCommand AddCustomCliCommand { get; }
    public IRelayCommand RemoveSelectedCustomCliCommand { get; }
    public IRelayCommand SaveCommand { get; }
}
```

Service boundary:

```csharp
settingsService.Update(current => current with
{
    Hooks = current.Hooks with
    {
        EnabledSources = enabledSources,
        CustomClis = customClis,
    },
});
```

### 3. Contracts

- `SettingsWindow` binds to `SettingsWindowViewModel`, not directly to
  platform services or provider installers.
- Built-in provider source editing state is row-level App presentation state.
  Rows are projected from `WindowsProviderHookRegistry.BuiltInProviders`; the
  persisted value is `Hooks.EnabledSources`.
- Custom CLI editing state is row-level App presentation state. Each editable
  row converts to/from `CustomCliDefinition`.
- `SaveCommand` is the only boundary that persists built-in source toggles and
  custom CLI row edits; it must call `ISettingsService.Update`.
- `EnabledProviderSourceCount` is derived from `ProviderSources.Enabled` and
  must raise property-change notification when any provider row is toggled.
- `Hooks.EnabledSources` contains built-in provider sources selected in the
  settings UI. Custom CLI sources are not forced into that list; enabled custom
  CLI providers are added later by `HookManagementService` during reinstall.
- Row conversion trims `Name`, `Source`, `ConfigPath`, `Format`, and
  `ConfigKey`; blank `Format` defaults to `claude`, and blank `ConfigKey`
  defaults to `hooks`.
- Supported format text should stay aligned with
  `WindowsProviderHookRegistry.CreateCustomProvider(...)` parser aliases.
- `SettingsWindow` must not call `WindowsProviderHookInstaller` or write
  settings JSON directly.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| settings contain enabled built-in sources | initialize matching provider rows as enabled |
| user toggles a built-in provider row | update `EnabledProviderSourceCount` immediately |
| user saves built-in provider toggles | persist sorted distinct built-in source ids to `Hooks.EnabledSources` |
| user adds a custom CLI row | create an enabled row with a unique local source id and default `claude` format |
| user removes the selected row | remove only that row and select a neighbor when one exists |
| user saves rows with surrounding whitespace | persist trimmed values |
| user leaves format blank | persist `claude` |
| user leaves config key blank | persist `hooks` |
| custom CLI source is enabled | keep it in `Hooks.CustomClis`; do not add it to `Hooks.EnabledSources` from the settings ViewModel |
| installer cannot create a provider from a saved row | `HookManagementService` filters it through `CreateCustomProvider(...)` rather than failing the settings UI |

### 5. Good/Base/Bad Cases

- Good: Settings UI edits built-in provider toggles and custom CLI rows, saves
  through `ISettingsService.Update`, and hook reinstall later receives selected
  built-in providers plus enabled custom providers through `HookManagementService`.
- Base: Summary tab shows counts from the current settings snapshot while the
  Hooks tab owns editable provider row and custom CLI row state.
- Bad: button click handlers mutate the JSON settings file or provider config
  files directly from `SettingsWindow.xaml.cs`.

### 6. Tests Required

- ViewModel test for projecting `WindowsProviderHookRegistry.BuiltInProviders`
  and honoring existing `Hooks.EnabledSources`.
- ViewModel test for provider enabled toggles raising
  `EnabledProviderSourceCount`.
- ViewModel test for saving built-in sources without forcing custom CLI sources
  into `Hooks.EnabledSources`.
- ViewModel test for projecting existing `Hooks.CustomClis`.
- ViewModel test for add, remove, save, and trimmed persistence.
- Build must compile `SettingsWindow.xaml`; WPF startup smoke remains required
  after settings-window XAML changes.

### 7. Wrong vs Correct

#### Wrong

```csharp
File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings));
```

#### Correct

```csharp
settingsService.Update(current => current with
{
    Hooks = current.Hooks with
    {
        EnabledSources = enabledSources,
        CustomClis = customClis,
    },
});
```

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

### Common Mistake: ViewModel Dispatch Through Global WPF Application

**Symptom**: a ViewModel unit test becomes order-dependent or hangs only when
another test has created `System.Windows.Application.Current`.

**Cause**: the ViewModel uses `Application.Current.Dispatcher` as a global UI
thread boundary. In tests, that global dispatcher can be created by unrelated
WPF startup paths and does not necessarily represent the ViewModel's owning
view context.

**Fix**: capture `SynchronizationContext.Current` when the ViewModel is
constructed and route state mutations through that captured context. If there
is no context, execute synchronously so headless unit tests stay deterministic.

```csharp
private readonly SynchronizationContext? viewContext = SynchronizationContext.Current;

private void RunOnViewContext(Action action)
{
    if (viewContext is null || ReferenceEquals(SynchronizationContext.Current, viewContext))
    {
        action();
        return;
    }

    viewContext.Send(_ => action(), null);
}
```

Regression tests for delayed UI actions, such as hover expansion, must pass
without relying on `Application.Current` or a WPF message pump.

### Common Mistake: UI Projection In Core

**Symptom**: Core starts referencing presentation concepts and becomes hard to
reuse in bridge/provider tests.

**Fix**: keep Core as pure records/contracts and project presentation in App
ViewModels.

### Common Mistake: Design-Time Fixture Leaks Into Runtime Startup

**Symptom**: launching the app shows a large always-on-top session list with
fake Claude/Codex/Gemini sessions even though no real agent is running.

**Cause**: runtime state initialization calls `DesignTimeIslandState.Create()`
without an explicit capture/smoke fixture selector.

**Fix**: initialize normal runtime with `IslandViewState.Empty`, and only call
`DesignTimeIslandState.Create(surfaceName)` when `COPILOTISLAND_SURFACE` is
present. Do not show the empty overlay on production startup when
`Behavior.HideWhenNoSession=true`; tray and shortcut commands are the manual
entry points until real session activity arrives.

### Common Mistake: Smart Suppress In Core

**Symptom**: completion behavior depends on foreground-window checks in the
domain reducer.

**Cause**: moving `ITerminalVisibilityService` or foreground detection into Core
because it "feels like" part of session state.

**Fix**: keep the completion event in Core and let `IslandStateService`
conditionally suppress the popup in App service code based on
`Behavior.SmartSuppress`.

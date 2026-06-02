# Component Guidelines

> WPF view and XAML component conventions for CopilotIsland.

---

## Overview

The WPF UI prioritizes visual parity with the macOS reference. Use XAML for
visual structure and resources; use code-behind only for view-specific behavior
that is naturally WPF-only.

## View Contract

WPF views live in `CopilotIsland.App.Views`:

```xml
<Window x:Class="CopilotIsland.App.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
```

```csharp
namespace CopilotIsland.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(OverlayViewModel viewModel, IOverlayPlacementService placementService)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
```

## Code-Behind Boundaries

Allowed in code-behind:

- `InitializeComponent()`.
- Assigning `DataContext` from constructor-injected ViewModel.
- WPF event wiring for window placement, animation, focus, keyboard handling, drag, or purely visual state.
- Calling UI-specific services such as `IOverlayPlacementService`.

Forbidden in code-behind:

- Domain state mutation.
- Provider/hook/IPC parsing.
- Raw environment/config reads.
- Direct `new` of ViewModels or services.
- Direct Win32 calls; wrap them in `CopilotIsland.Windows` and app services.
- Overlay show/hide/quit behavior in button click handlers; route visible
  controls through ViewModel commands and `IApplicationCommandService`.

## XAML Binding Contract

- Bind windows to ViewModels, not Core records directly.
- Use explicit `Mode=OneWay` for read-only or computed properties in `Run.Text`.
- Use explicit `Mode=OneWay` for read-only indexer bindings such as
  `Text[SettingsOverview]`. WPF may otherwise infer `TwoWay` for writable
  dependency properties such as `Window.Title`, `Button.Content`, or
  `DataGridColumn.Header` and throw when the indexer has no setter.
- Keep fixed-format overlay dimensions stable with width/max-width constraints.
- Keep body state switching driven by `Surface.Kind` until dedicated controls are introduced.

Example:

```xml
<Run Text="{Binding ActiveSessionCount, Mode=OneWay}" />
```

## Resource Contract

- Global colors, fonts, brushes, and repeated styles live in resource dictionaries.
- Current visual token dictionary: `Resources/Styles/IslandTokens.xaml`.
- Animation timing, easing, blur, and morph constants live in
  `Resources/Styles/IslandAnimations.xaml`; keep them out of Core records and
  out of scattered code-behind literals.
- Converters live under `Converters/` and are referenced with their namespace:

```xml
xmlns:converters="clr-namespace:CopilotIsland.App.Converters"
```

```xml
<converters:SourceIconConverter x:Key="SourceIconConverter" />
```

## Decomposition Rule

`MainWindow.xaml` is the overlay shell only. Stable island sections live in
focused user controls:

- `CompactStripView`
- `SessionListView`
- `ApprovalCardView`
- `QuestionCardView`
- `CompletionCardView`
  - `QuestionCardView` binds to `OverlayViewModel.QuestionOptions`, not raw
    `PendingQuestion.Options`, so it can show selected state and preserve
    single-select/multi-select semantics.

Shared styles, converters, and templates live in resource dictionaries:

- `Resources/Styles/IslandTokens.xaml` for colors, brushes, fonts, and base
  button styles.
- `Resources/Styles/IslandAnimations.xaml` for open, close, pop, micro,
  blur/fade, and morph text animation tokens.
- `Resources/Styles/IslandTemplates.xaml` for source badges, session rows,
  prompt buttons, question option templates, visibility styles, and repeated
  data templates.

Do not re-inline these resources into individual controls. Do not split a
section further unless its inputs are stable and the extraction improves review
or testing.

## Animation Contract

`MainWindow.xaml.cs` may run WPF-only visual transitions for the overlay shell:

- width interpolation from `OverlayViewModel.PanelWidth`;
- compact-to-expanded open scale;
- expanded divider/body blur-fade;
- compact title/detail morph fade/blur in `CompactStripView`.

The animation layer must not mutate domain state, parse hook data, or decide
which business surface is active. Those decisions stay in Core reducers,
services, and `OverlayViewModel`; code-behind only reacts to ViewModel property
changes and resource tokens.

Animation token keys are:

- `IslandAnimationOpenMilliseconds`
- `IslandAnimationCloseMilliseconds`
- `IslandAnimationPopMilliseconds`
- `IslandAnimationMicroMilliseconds`
- `IslandAnimationBlurFadeRadius`
- `IslandAnimationMorphBlurRadius`
- `IslandAnimationOpenEase`
- `IslandAnimationCloseEase`
- `IslandAnimationPopEase`
- `IslandAnimationMicroEase`

When adding or changing animation resources, update
`IslandAnimationResourceTests` so the XAML resource contract is executable.
After shell animation changes, run both `PrintWindow` captures and at least one
full-screen composition capture because transparent layered WPF windows can pass
unit tests while still showing stale black or transparent regions on the
desktop.

## Visual Evidence Contract

WPF visual/layout changes must produce durable screenshot evidence through the
repo-controlled capture script:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1
```

When a bug is visible only in real desktop composition, also capture the full
screen. `PrintWindow` proves the window content and bounds; full-screen capture
proves the user-visible desktop composition does not contain a stale transparent
or black window region:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval
```

The overlay expands on pointer hover for compact surfaces. Visual automation
must move the cursor away from the top overlay region before starting each
surface process; otherwise `idle` or `collapsed` can become a hover-expanded
`session-list` during the 1.5-1.8s capture wait and falsely fail the
`190x37` / `236x37` bounds checks. The repo-controlled smoke and capture
scripts do this with Win32 `SetCursorPos` plus `GetSystemMetrics`; do not
replace that with WPF `SystemParameters`, because PowerShell script hosts do
not always load WPF assemblies.

Review the generated contact sheet:

```text
artifacts/visual-baselines/current/contact-sheet.png
```

The generated `artifacts/` directory is ignored by git. Tracked baselines live
under `tests/visual-baselines/wpf/`. Promote only after reviewing the current
contact sheet:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\promote-wpf-visual-baselines.ps1
```

Then compare fresh captures against the tracked baseline:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1
```

Diff images and `visual-diff-report.json` are generated under
`artifacts/visual-baselines/diff/` and must not be committed.

The current capture set is:

- `collapsed`
- `idle`
- `session-list`
- `approval`
- `question`
- `completion`
- `settings`

`settings` is opened by setting `COPILOTISLAND_CAPTURE_TARGET=settings` for
the capture run. The capture script must select the settings window rather than
the smaller overlay window when both are visible.
When `settings` is captured through `PrintWindow`, the app may force WPF
software rendering for that capture-only environment key. Without that guard,
the window can contain a valid UI Automation tree while the captured client
area is blank white. The capture script must reject settings captures that lack
dark client-area pixels; a title bar alone is not valid visual evidence.

Do not claim visual parity from build/tests alone. Build/tests prove the UI can
load; the contact sheet proves the visible state is inspectable.

Visible overlay controls are part of the production interaction contract, not
fixtures. Any button rendered in `CompactStripView` or another overlay surface
must have a command binding and a covered service path. Remove staged controls
until their command exists.

## Window Bounds Contract

The overlay window uses the ViewModel width projection plus WPF content
measurement as the source of truth:

| Surface | Window Bounds |
| --- | --- |
| `collapsed` | `236x37` |
| `idle` | `190x37` |
| `session-list` | width `620`, content-driven height |
| `approval` | width `620`, content-driven height |
| `question` | width `620`, content-driven height |
| `completion` | width `620`, content-driven height |

`OverlayViewModel.PanelWidth` controls width. Expanded height must come from
`MainWindow` content measurement (`SizeToContent=Height`), not a ViewModel
`PanelHeight` projection and not a fixed `620x560` rectangle. The black island
background must wrap measured content; compact states must collapse expanded
content so the body does not participate in measure.

`MainWindow` may synchronize its `Width` in code-behind because that is WPF
window-specific behavior. Domain state stays in the ViewModel; placement
services must not force every state back to expanded dimensions or impose
visual-state height.

After any sizing change, both scripts must pass:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval
```

## Scenario: Adding A New WPF View/UserControl

### 1. Scope / Trigger

Add a view/user control when a UI section has stable inputs or repeated use.

### 2. Signatures

```csharp
namespace CopilotIsland.App.Views;

public partial class SomeControl : UserControl
{
    public SomeControl()
    {
        InitializeComponent();
    }
}
```

If it needs a ViewModel, inject it and register both in composition.

### 3. Contracts

- `x:Class` must match code-behind namespace.
- Shared converters/resources must use existing dictionaries.
- New controls must not bypass the ViewModel/service boundary.
- UserControls that represent sections of the overlay inherit the parent
  `DataContext`; do not assign a new DataContext in their code-behind.

### 4. Validation & Error Matrix

| Condition | Required Action |
| --- | --- |
| XAML namespace changed | run `dotnet build` |
| New service dependency | register it in `Composition/ServiceCollectionExtensions.cs` |
| New read-only binding in `Run.Text` | set `Mode=OneWay` |
| New visual state | add fixture or smoke selector coverage when possible |
| Visual/layout change | run runtime smoke and screenshot capture |
| Window sizing change | update ViewModel width tests and per-surface script expectations |

### 5. Good/Base/Bad Cases

- Good: extract `SessionRowControl` after the row input contract stabilizes.
- Base: add a new state card as a `UserControl` once it has a stable binding
  contract.
- Bad: parse hook JSON inside `MainWindow.xaml.cs`.

### 6. Tests Required

- Build must pass.
- ViewModel or service behavior gets unit tests.
- UI-affecting changes get runtime smoke for relevant `COPILOTISLAND_SURFACE`.
- Visual/layout changes get screenshot capture and contact-sheet review.

### 7. Wrong vs Correct

#### Wrong

```csharp
var state = DesignTimeIslandState.Create(Environment.GetEnvironmentVariable("COPILOTISLAND_SURFACE"));
DataContext = state;
```

#### Correct

```csharp
public MainWindow(OverlayViewModel viewModel, IOverlayPlacementService placementService)
{
    InitializeComponent();
    DataContext = viewModel;
}
```

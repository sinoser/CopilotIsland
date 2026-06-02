# Quality Guidelines

> WPF/MVVM quality standards for CopilotIsland.App.

---

## Overview

UI quality is a product requirement for this port. Visual parity work must keep
layout stable, bindings explicit, and state projection testable.

## Required Patterns

- Bind XAML to ViewModels, not raw Core fixture records.
- Keep visual constants in resources or ViewModel projection, not scattered literals.
- Use `Mode=OneWay` for read-only computed properties in `Run.Text`.
- Use `Mode=OneWay` for read-only localization/indexer bindings on writable
  WPF dependency properties.
- Keep fixed overlay sections constrained with explicit width/max-width/min-width values.
- Use converter classes only for small display transformations.
- Put state transitions and provider data flow in services/ViewModels.

## Forbidden Patterns

- Business logic in `MainWindow.xaml.cs`.
- Direct environment/config reads in views.
- Direct Win32 calls in views.
- XAML bindings to properties that moved out of Core without tests.
- Moving resource dictionaries without updating `App.xaml`.
- Adding buttons without commands/handlers once the feature is no longer a fixture.

## Visual Stability Checklist

Before declaring a WPF UI change done:

- Text fits inside compact top strip and prompt cards.
- Session rows do not overflow the 620px frame.
- Collapsed and idle widths remain compact.
- Approval/question/completion bodies switch only on `Surface.Kind`.
- Provider icons render or fall back to initials.
- No overlapping controls at the smoke-test window size.

## Test Requirements

| UI Change | Test |
| --- | --- |
| ViewModel computed property | unit test expected value |
| Root state replacement | unit test `PropertyChanged` notifications |
| New service registration | composition test |
| XAML namespace/resource move | `dotnet build` |
| Localization/indexer binding change | build + settings-window startup capture |
| Animation token resource change | resource dictionary test |
| Surface-specific UI change | runtime smoke for relevant surface |

## Common Mistakes

### Common Mistake: Binding To Removed Core Projection

**Symptom**: build passes but UI shows empty values.

**Cause**: XAML still binds to a property that was moved from Core to ViewModel.

**Fix**: search for the property across XAML and tests:

```powershell
rg "PanelWidth|CompactTitle|CompactDetail|CompactSource" src tests
```

### Common Mistake: Read-Only Indexer Binding Defaults To TwoWay

**Symptom**: `SettingsWindow.Show()` starts successfully until layout, then the
process exits with `InvalidOperationException` saying WPF cannot create a
`TwoWay` or `OneWayToSource` binding for a read-only `Item` property.

**Cause**: A read-only indexer binding such as `Text[Save]` is used on a
writable property like `Button.Content`, `Window.Title`, or
`DataGridColumn.Header` without an explicit binding mode.

**Fix**: make the binding one-way:

```xml
<Button Content="{Binding Text[Save], Mode=OneWay}" />
```

For data-grid column headers that use a proxy, the header binding also needs
the explicit mode:

```xml
<DataGridTextColumn Header="{Binding Data.Text[Name], Source={StaticResource SettingsViewModelProxy}, Mode=OneWay}" />
```

### Common Mistake: Window Construction In MTA Unit Tests

**Symptom**: `The calling thread must be STA`.

**Fix**: do not instantiate `Window` in ordinary xUnit tests. Test DI
registration through service descriptors, or use a dedicated STA test harness.

### Common Mistake: Copying Mature App Patterns Blindly

**Symptom**: `App.xaml.cs` grows into a large registration and startup script.

**Fix**: copy the useful pattern only:

- file organization;
- hosted startup;
- MVVM Toolkit syntax.

Do not copy forced process exit, fire-and-forget ViewModel initialization, or a
large all-in-one startup method.

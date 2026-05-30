# Type Safety

> C# and WPF type-safety contracts for CopilotIsland.App.

---

## Overview

The project targets .NET 10 with nullable reference types and latest language
features enabled. Prefer strongly typed records, service interfaces, and options
objects over strings and ad hoc dictionaries.

## Required Language Settings

Shared build settings:

```xml
<ImplicitUsings>enable</ImplicitUsings>
<Nullable>enable</Nullable>
<LangVersion>latest</LangVersion>
<AnalysisLevel>latest</AnalysisLevel>
```

Project-specific target frameworks must remain explicit:

- WPF/Windows projects: `net10.0-windows`
- Pure contracts/process projects: `net10.0`

## Type Organization

- Core state contracts: `CopilotIsland.Core`.
- App ViewModels: `CopilotIsland.App.ViewModels`.
- App services interfaces: `CopilotIsland.App.Services.Interfaces`.
- App options: `CopilotIsland.App.Options`.

## Validation

Use Options validation for configuration values:

```csharp
public sealed class OverlayOptions
{
    public const string SectionName = "Overlay";

    [Range(320, 2048)]
    public double ExpandedWidth { get; init; } = 620;
}
```

Bind and validate:

```csharp
services.AddOptions<OverlayOptions>()
    .Bind(configuration.GetSection(OverlayOptions.SectionName))
    .ValidateDataAnnotations();
```

## C# Patterns

Allowed:

```csharp
public sealed record IslandSurface(IslandSurfaceKind Kind, string? SessionId = null);
```

```csharp
public sealed class OverlayPlacementService(...) : IOverlayPlacementService;
```

```csharp
public IReadOnlyList<SessionSnapshot> Sessions => [.. State.Sessions.Values];
```

Avoid:

- `dynamic`.
- `object` payloads where a record can define the contract.
- nullable suppression (`!`) unless a WPF lifecycle invariant is documented.
- magic strings for configuration keys outside the owning service/options type.

## XAML Type Safety

- Use `x:Static` for enum comparisons in triggers.
- Use `DataType` on data templates when the model type is known.
- Keep converter classes sealed unless WPF requires inheritance.

Example:

```xml
<DataTrigger Binding="{Binding Surface.Kind}"
             Value="{x:Static core:IslandSurfaceKind.ApprovalCard}">
```

## Common Mistakes

### Common Mistake: Raw String State Instead Of Enum

**Symptom**: XAML triggers or ViewModel switches silently miss a state.

**Fix**: add the value to `IslandSurfaceKind` and bind against the enum.

### Common Mistake: Options Without Validation

**Symptom**: invalid config produces impossible window sizes at runtime.

**Fix**: add validation attributes and keep `ValidateDataAnnotations()`.

### Common Mistake: MTA Unit Test Constructs WPF Window

**Symptom**: test fails with STA requirement.

**Fix**: composition tests should assert `MainWindow` registration by service
descriptor or use an explicit STA test harness.

# Quality Guidelines

> Backend/platform quality standards for CopilotIsland.

---

## Overview

Every structural or code change must leave the solution buildable and testable.
The project is a Windows WPF application with cross-layer state flow, so changes
must preserve project boundaries and runtime smoke behavior.

## Required Checks

Run after code changes:

```powershell
dotnet build CopilotIsland.slnx
dotnet test CopilotIsland.slnx
python .\.trellis\scripts\task.py validate .trellis\tasks\05-29-windows-wpf-conversion
pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64
```

Run build and test commands sequentially for this WPF solution. Do not start
`dotnet build` and `dotnet test` for `CopilotIsland.App` at the same time:
temporary WPF projects can try to write the same `obj\...\CopilotIsland.App.dll`
and fail with `CS2012` file-lock errors even when the code is correct.

Run runtime smoke after WPF startup, resource, placement, or binding changes:

- `COPILOTISLAND_SURFACE=collapsed`
- `COPILOTISLAND_SURFACE=idle`
- `COPILOTISLAND_SURFACE=session-list`
- `COPILOTISLAND_SURFACE=approval`
- `COPILOTISLAND_SURFACE=question`
- `COPILOTISLAND_SURFACE=completion`

For transparent `ShowInTaskbar=False` WPF overlay windows, do not rely only on
`Process.MainWindowHandle`; enumerate visible top-level windows by process ID or
use a reliable window capture method.

Repo-controlled runtime smoke scripts:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-bridge.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1
```

Run these scripts sequentially. The current bridge uses a fixed local Named
Pipe, so concurrent runtime smoke scripts can connect to the wrong app instance
and produce false failures. Scripts must fail fast if `CopilotIsland.App` or
`CopilotIsland.Bridge` processes are already running.

The capture script writes PNG evidence under
`artifacts/visual-baselines/current/`. This directory is generated output and
is ignored by git. Reviewed baselines live under `tests/visual-baselines/wpf/`
and must be updated only through:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\promote-wpf-visual-baselines.ps1
```

Fresh captures are compared against the tracked baselines through:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1
```

Generated diff images and `visual-diff-report.json` live under
`artifacts/visual-baselines/diff/` and are not source files.

Portable Windows packaging is verified with:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64
```

The script must create `artifacts/windows/CopilotIsland-windows-win-x64.zip`
and stage both `CopilotIsland.App` and `CopilotIsland.Bridge` outputs inside
the portable package. The GitHub Actions workflow `windows-dotnet.yml` must
mirror the local release path with build, test, publish, and artifact upload
steps.
The workflow also exposes a `workflow_dispatch` input named
`run_visual_baselines`; when enabled, it performs a Debug build, captures WPF
surfaces, compares them against `tests/visual-baselines/wpf/`, and uploads the
generated visual evidence. Keep this opt-in unless the hosted runner desktop
session is proven stable enough for mandatory PR visual capture.

## Forbidden Patterns

- Empty placeholder projects with only `AssemblyMarker.cs`.
- `App.xaml.cs` containing long service registration lists.
- Direct `new MainWindow`, direct ViewModel construction in views, or direct fixture state assignment in startup.
- Raw `Environment.GetEnvironmentVariable(...)` outside an owning service/configuration boundary.
- Core project references to WPF/Win32/platform projects.
- Silent catch-all shutdown/startup failures.
- `Environment.Exit(0)` as the normal shutdown path.

## Required Patterns

- Use Generic Host and DI for application startup.
- Use service interfaces at ViewModel/service boundaries.
- Keep Win32 interop inside `CopilotIsland.Windows` and app-facing wrappers.
- Keep Core pure and presentation-free.
- Register services through `Composition/ServiceCollectionExtensions.cs`.
- Add or update tests for new service contracts and ViewModel projections.

## Testing Requirements

| Change Type | Required Tests |
| --- | --- |
| Core model/contract change | Core unit tests |
| ViewModel projection change | App unit tests asserting computed values and notifications |
| Composition/DI change | App composition test |
| WPF XAML/resource/startup change | build + runtime smoke |
| WPF visual/layout change | build + runtime smoke + screenshot capture |
| Window placement/platform change | unit test where practical + runtime smoke |
| New project/reference | build + dependency-direction review |

## Code Review Checklist

- Does the change obey the allowed project dependency direction?
- Did app registration stay in `Composition/`?
- Did startup lifecycle stay in `Hosting/`?
- Are options validated?
- Are logs structured and free of secrets/user content?
- Are XAML namespaces aligned with file namespaces?
- Did tests cover the boundary that changed?

## Scenario: Runtime Smoke For Overlay Startup

### 1. Scope / Trigger

Run after changes touching Host startup, `ApplicationHostService`, `MainWindow`,
resource dictionaries, converters, overlay placement, or fixture surface
selection.

### 2. Signatures

Environment key:

```text
COPILOTISLAND_SURFACE=<surface>
```

Allowed values:

```text
collapsed | idle | session-list | approval | question | completion
```

Script:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1
```

### 3. Contracts

- App process starts without stderr.
- One visible top-level WPF window exists for the process.
- Process remains responsive.
- Window bounds match the surface sizing contract:
  - `collapsed`: `236x37`
  - `idle`: `190x37`
  - expanded surfaces: width `620`, content-driven height within the script's
    expected range
- Window is closed/killed by the smoke script after verification.

### 4. Validation & Error Matrix

| Condition | Failure Meaning |
| --- | --- |
| process exits before window appears | startup/config/resource failure |
| zero visible windows | Host/window lifecycle failure or transparent overlay capture issue |
| wrong width/height | sizing projection, window binding, or placement regression |
| stderr non-empty | inspect logs before retrying |
| WPF binding exception | fix binding mode/type before continuing |
| existing `CopilotIsland.App` / `CopilotIsland.Bridge` process | stop it before smoke; the script requires exclusive runtime access |

### 5. Good/Base/Bad Cases

- Good: every surface starts one visible window and no stderr.
- Base: build/test pass but smoke reveals a bad resource path.
- Bad: only run `dotnet build` after moving `MainWindow.xaml`.

### 6. Tests Required

- Full build and test suite.
- Runtime smoke for all six fixture states through
  `scripts/smoke-wpf-surfaces.ps1`.

### 7. Wrong vs Correct

#### Wrong

```powershell
Get-Process CopilotIsland.App | Select-Object MainWindowHandle
```

#### Correct

Use Win32 `EnumWindows` by process ID for this overlay style, or `PrintWindow`
when visual capture is required.

## Scenario: Screenshot Capture For Visual Evidence

### 1. Scope / Trigger

Run after changes touching WPF layout, visual tokens, templates, dimensions,
state cards, icon rendering, or capture harness behavior.

### 2. Signatures

Script:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1
```

Full-screen composition script:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval
```

Output:

```text
artifacts/visual-baselines/current/<surface>.png
artifacts/visual-baselines/current/contact-sheet.png
artifacts/visual-baselines/current/fullscreen-<surface>.png
artifacts/visual-baselines/current/fullscreen-<surface>.json
tests/visual-baselines/wpf/<surface>.png
tests/visual-baselines/wpf/baseline-manifest.json
artifacts/visual-baselines/diff/<surface>.diff.png
artifacts/visual-baselines/diff/visual-diff-report.json
```

### 3. Contracts

- Captures all six fixture island surfaces plus the settings window.
- Each output PNG must be nonblank.
- Each capture must be at least the minimum expected overlay bounds.
- The script must use visible-window enumeration by process id before capture.
- Settings capture starts the app with `COPILOTISLAND_CAPTURE_TARGET=settings`
  and captures the largest visible top-level window for that process, because
  the overlay and settings window are both visible.
- The script must clean up the app process after each surface.
- The script must require exclusive runtime access.
- Full-screen capture must use a desktop capture path that includes layered
  windows and must fail if the overlay region is not visible in the captured
  desktop image.
- Baseline promotion copies only reviewed surface PNGs from
  `artifacts/visual-baselines/current/` into `tests/visual-baselines/wpf/`;
  do not commit generated `artifacts/` output.
- Baseline comparison fails on dimension mismatches or pixel deltas above the
  configured tolerance and writes failed-surface diffs under
  `artifacts/visual-baselines/diff/`.

### 4. Validation & Error Matrix

| Condition | Failure Meaning |
| --- | --- |
| `PrintWindow` fails | capture path is incompatible with current window style |
| output image is blank | transparent/layered-window capture is broken |
| capture bounds too small | wrong window handle or placement failure |
| contact sheet missing | visual review evidence was not generated |
| full-screen overlay region is blank | desktop composition capture did not include the overlay |

### 5. Good/Base/Bad Cases

- Good: capture script writes six island surface PNGs, `settings.png`, and one
  contact sheet.
- Base: smoke passes but capture reveals a clipped state, or full-screen
  capture reveals black area outside the measured window bounds.
- Bad: rely on one `%TEMP%` screenshot from a prior session.

### 6. Tests Required

- `scripts/smoke-wpf-surfaces.ps1`
- `scripts/capture-wpf-surfaces.ps1`
- `scripts/compare-wpf-visual-baselines.ps1` after a reviewed baseline exists
- `scripts/capture-wpf-fullscreen.ps1 -Surface approval` for composition
  regressions such as black empty desktop regions.
- Manual review of `artifacts/visual-baselines/current/contact-sheet.png`
  and the generated full-screen screenshot when the bug was only visible in a
  real desktop capture.

### 7. Wrong vs Correct

#### Wrong

```powershell
$graphics.CopyFromScreen(...)
```

Plain `CopyFromScreen` can miss transparent/layered WPF overlays and produce a
desktop-only image.

#### Correct

Use `PrintWindow` against the visible top-level window handle discovered by
process id for per-window visual evidence. Use the full-screen capture script's
`BitBlt` + `CAPTUREBLT` path when validating real desktop composition.

## Scenario: Windows Portable Package And CI Artifact

### 1. Scope / Trigger

Trigger: changes to the release packaging script, Windows workflow, bridge
executable packaging, or the artifact published from CI.

### 2. Signatures

Packaging script:

```powershell
pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64
```

Workflow:

```yaml
name: Windows .NET
```

Output artifact:

```text
artifacts/windows/CopilotIsland-windows-win-x64.zip
```

### 3. Contracts

- The package is a portable zip, not an installer.
- `CopilotIsland.App` and `CopilotIsland.Bridge` are both published and copied
  into the package root.
- The package includes a README describing that it is unsigned and portable.
- The workflow runs `dotnet build`, `dotnet test`, and the release publish
  script before uploading the zip artifact.
- CI artifact name must remain `CopilotIsland-windows-win-x64`.
- The opt-in visual baseline workflow path must run capture before comparison
  and upload `artifacts/visual-baselines/` for review when it is enabled.
- The workflow exposes a `workflow_dispatch` input named
  `run_visual_baselines`. When enabled, it performs a Debug build, captures WPF
  surfaces, compares them against `tests/visual-baselines/wpf/`, and uploads
  generated visual evidence. Keep this opt-in unless the runner desktop session
  is proven stable enough for mandatory PR visual capture.
- The opt-in `run_visual_baselines` workflow path must build Debug, run
  `capture-wpf-surfaces.ps1`, run `compare-wpf-visual-baselines.ps1`, and
  upload `artifacts/visual-baselines`.

### 4. Validation & Error Matrix

| Condition | Required Behavior |
| --- | --- |
| publish script cannot find output folders | fail fast; do not emit a partial zip |
| app publish succeeds but bridge publish fails | fail the script, because the package is incomplete |
| zip path missing after publish | fail the workflow upload step |
| workflow omits the release publish step | the CI artifact no longer proves the portable package path |

### 5. Good/Base/Bad Cases

- Good: local release publish creates a zip and the workflow uploads the same
  shape of artifact.
- Base: build/test pass, but packaging fails because the bridge executable was
  not copied into the portable package.
- Bad: commit generated `artifacts/` output into source control.

### 6. Tests Required

- `dotnet build CopilotIsland.slnx`
- `dotnet test CopilotIsland.slnx`
- `pwsh -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish-windows.ps1 -Configuration Release -Runtime win-x64`
- CI workflow inspection to ensure the release publish step is present before
  artifact upload

### 7. Wrong vs Correct

#### Wrong

```powershell
Copy-Item -Path (Join-Path $appPublish '*') -Destination $packageApp -Recurse -Force
```

This alone packages the WPF app but forgets the bridge executable and runtime
support files.

#### Correct

Copy both publish outputs into the portable package and include the bridge
exe/dll/deps/runtimeconfig files before zipping.

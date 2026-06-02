# 内置 example 引用资源

## Goal

Make `CopilotIsland.App` self-contained for resources that are currently linked from `example/`, because `example/` is a temporary reference project and should be removable later without breaking the Windows WPF app build or runtime assets.

## Requirements

* Move the resource files actually referenced by `src/CopilotIsland.App/CopilotIsland.App.csproj` into the current app project tree.
* Update the app project file so WPF resources are included from `src/CopilotIsland.App/Resources/...`, not from `example/...`.
* Do not copy unrelated macOS/Swift reference files such as `Assets.car`, `AppIcon.icns`, hook scripts, or Swift sources unless current project code references them.
* Keep resource logical paths stable for existing code: `Resources/cli-icons/*.png` and `Resources/sounds/*.wav`.
* Leave README cleanup and final `example/` deletion for a later task unless this task proves no references remain.

## Acceptance Criteria

* [x] `rg "example[\\/]" src tests scripts -g "!example/**"` has no current build/runtime resource references.
* [x] `dotnet build src/CopilotIsland.App/CopilotIsland.App.csproj --no-restore` passes.
* [x] Relevant App tests pass.
* [x] WPF smoke still passes, proving moved icons/sounds do not break resource loading.
* [x] WPF visual baseline comparison passes for all captured surfaces after promoting the resource-localized captures.

## Technical Approach

Copy `example/Sources/CodeIsland/Resources/cli-icons/*.png` to `src/CopilotIsland.App/Resources/cli-icons/` and `example/Sources/CodeIsland/Resources/*.wav` to `src/CopilotIsland.App/Resources/sounds/`. Then update `CopilotIsland.App.csproj` resource includes to point at those local directories.

## Out of Scope

* Deleting `example/` in this task.
* Rewriting README from macOS CodeIsland wording.
* Migrating unreferenced macOS assets or scripts.

## Technical Notes

* Current external resource references are in `src/CopilotIsland.App/CopilotIsland.App.csproj`.
* Relevant specs: `.trellis/spec/frontend/component-guidelines.md`, `.trellis/spec/frontend/quality-guidelines.md`.

## Verification

* `rg -n "example[\\/]|example\\|example/|\\.\\./example" src tests scripts -g "!example/**"`: no matches.
* `dotnet build .\src\CopilotIsland.App\CopilotIsland.App.csproj --no-restore`: passed, 0 warnings, 0 errors.
* `dotnet test .\tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --no-restore`: passed, 76 tests.
* `dotnet test .\tests\CopilotIsland.Core.Tests\CopilotIsland.Core.Tests.csproj --no-restore`: passed, 54 tests.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1`: passed for 6 overlay surfaces.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1`: captured 7 surfaces including settings.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1`: passed for 7 surfaces with 0 changed pixels.

# Remove Visual Studio src Solution Folder

## Goal

Remove the extra `src` solution-folder level shown in Visual Studio while keeping the physical project files under `src/`.

## Requirements

* `CopilotIsland.App`, `CopilotIsland.Bridge`, `CopilotIsland.Core`, and `CopilotIsland.Windows` should appear at the solution root in Visual Studio.
* Test projects may remain grouped under the existing `tests` solution folder.
* Do not move physical project directories or change project references.
* Do not touch unrelated IDE-generated files such as `.idea/`.

## Acceptance Criteria

* [ ] `CopilotIsland.slnx` has no `/src/` solution folder entry.
* [ ] `dotnet build CopilotIsland.slnx` passes.
* [ ] Working tree changes are limited to this task plus pre-existing untracked IDE files.

## Out of Scope

* Moving project files out of `src/`.
* Renaming projects or changing namespaces.
* Changing Visual Studio test project grouping.

## Technical Notes

* Visual Studio shows `src` because `CopilotIsland.slnx` explicitly wraps app projects in `<Folder Name="/src/">`.
* The fix is solution metadata only: move those `<Project Path="src/..." />` entries directly under `<Solution>`.

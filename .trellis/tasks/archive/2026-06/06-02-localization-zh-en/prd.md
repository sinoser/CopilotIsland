# 中英文适配

## Goal

Add Chinese/English localization for the Windows WPF app, with Chinese as the default user-facing language. The app already has a `GeneralSettings.AppLanguage` setting, but it is currently only persisted as a raw string and most UI text is hard-coded in English. This task makes that setting functional and routes primary user-visible app copy through a shared localization layer.

## What I Already Know

* User explicitly requested Chinese/English adaptation and said the default should be Chinese.
* `GeneralSettings.AppLanguage` already exists in `src/CopilotIsland.App/Settings/CopilotIslandSettings.cs`, currently defaulting to `"system"`.
* `SettingsWindow.xaml` contains many hard-coded English labels, titles, subtitles, button contents, and grid headers.
* `TrayIconService` has hard-coded English menu items.
* `OverlayViewModel` has a small set of user-visible fallback labels such as `idle`, `0 sessions`, `permission request`, and `task complete`.
* Settings are saved through `ISettingsService`, and services can react to `SettingsChanged`.

## Requirements

* Default app language must be Chinese, not system/English.
* Support two explicit language values:
  * `zh-CN` for simplified Chinese.
  * `en-US` for English.
* Keep compatibility for existing persisted values:
  * `zh`, `zh-CN`, `zh-Hans`, and `chinese` resolve to Chinese.
  * `en`, `en-US`, and `english` resolve to English.
  * `system`, empty, unknown, or null-like values resolve to Chinese for this MVP.
* Add a shared localization service or equivalent app-layer abstraction so UI code does not scatter language dictionaries through individual views.
* Settings page must display translated text for:
  * window title;
  * sidebar labels and save button;
  * tab names;
  * page titles/subtitles;
  * section labels;
  * major data-grid headers;
  * Add/Remove buttons and supported custom format summary.
* Settings page must expose a real language selector with Chinese and English display names instead of a raw text box for `AppLanguage`.
* Saving settings after changing language must update open settings-window text without requiring app restart.
* Tray menu items must use localized text when the tray is started.
* Overlay fallback labels must use localized text and refresh when the language setting changes.
* Preserve existing settings persistence, hook, remote, buddy, update, sound, shortcut, and visual behavior.

## Acceptance Criteria

* [x] New `CopilotIslandSettings().General.AppLanguage` defaults to `zh-CN`.
* [x] Localization resolution maps known aliases to `zh-CN` or `en-US`, and falls back to `zh-CN`.
* [x] SettingsWindowViewModel exposes localized labels for settings UI and language choices.
* [x] Settings save persists `zh-CN` / `en-US` normalized values.
* [x] Settings page can switch from Chinese to English and update visible labels in the same open window after save.
* [x] Tray menu test verifies Chinese default labels and English labels when configured.
* [x] OverlayViewModel test verifies Chinese default fallback labels and English configured fallback labels.
* [x] `dotnet build .\src\CopilotIsland.App\CopilotIsland.App.csproj --no-restore` passes.
* [x] App tests pass.
* [x] WPF smoke/capture/visual baseline compare pass after expected localized baseline updates.

## Definition of Done

* Tests added/updated for language default, language normalization, settings ViewModel projection/save, tray menu labels, and overlay fallback labels.
* Build and relevant tests pass.
* WPF visual smoke and captures pass, with baselines updated only after reviewing the generated contact sheet.
* `.idea/` remains untracked and out of commits.

## Technical Approach

Implement a small app-layer localization service under `src/CopilotIsland.App/Services` with an interface in `Services/Interfaces`. The service reads `ISettingsService.Current.General.AppLanguage`, normalizes it to a supported language, exposes a typed/string-key lookup API, and raises an event when effective language changes.

Inject the localization service into:

* `SettingsWindowViewModel`, which exposes label properties and language choices for XAML binding.
* `SettingsWindowService`, so a settings window gets a localized ViewModel.
* `TrayIconService`, so tray menu labels come from the current language.
* `OverlayViewModel`, so fallback overlay labels come from localization and refresh on language changes.

Update `SettingsWindow.xaml` to bind user-visible copy to ViewModel label properties and replace the language raw field with a two-item `ComboBox`.

## Decision (ADR-lite)

**Context**: WPF `.resx` localization is powerful, but this project currently has a compact MVVM shell and no existing resource-localization pipeline. Most strings needing localization live in one settings XAML file plus a few services/ViewModels.

**Decision**: Use a lightweight app-layer localization service with explicit Chinese/English dictionaries and ViewModel bindings for this MVP.

**Consequences**:

* The implementation stays simple, testable, and consistent with existing DI/MVVM patterns.
* Runtime language switching for the settings page and overlay can be implemented without restarting the app.
* Future migration to `.resx` remains possible if more languages or platform-level localization become necessary.

## Out of Scope

* Automatic OS language detection beyond alias compatibility; `system` resolves to Chinese in this MVP.
* Translating provider names, source IDs, custom CLI format IDs, file paths, executable tokens, environment variable names, or protocol fields.
* Translating persisted runtime data coming from providers, sessions, prompts, terminal output, or hook payloads.
* Adding third or later languages.
* Reworking layout/design beyond text binding changes needed for localization.

## Technical Notes

* Relevant specs:
  * `.trellis/spec/frontend/index.md`
  * `.trellis/spec/frontend/component-guidelines.md`
  * `.trellis/spec/frontend/directory-structure.md`
  * `.trellis/spec/frontend/quality-guidelines.md`
  * `.trellis/spec/frontend/state-management.md`
* Likely touched files:
  * `src/CopilotIsland.App/Settings/CopilotIslandSettings.cs`
  * `src/CopilotIsland.App/Composition/ServiceCollectionExtensions.cs`
  * `src/CopilotIsland.App/Services/Interfaces/*.cs`
  * `src/CopilotIsland.App/Services/*.cs`
  * `src/CopilotIsland.App/ViewModels/SettingsWindowViewModel.cs`
  * `src/CopilotIsland.App/ViewModels/OverlayViewModel.cs`
  * `src/CopilotIsland.App/Views/SettingsWindow.xaml`
  * `src/CopilotIsland.App/Services/TrayIconService.cs`
  * `tests/CopilotIsland.App.Tests/*.cs`

## Verification

* `dotnet build .\src\CopilotIsland.App\CopilotIsland.App.csproj --no-restore` passed with 0 warnings and 0 errors.
* `dotnet test .\tests\CopilotIsland.App.Tests\CopilotIsland.App.Tests.csproj --no-restore` passed: 95/95.
* `dotnet test .\tests\CopilotIsland.Core.Tests\CopilotIsland.Core.Tests.csproj --no-restore` passed: 54/54.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\smoke-wpf-surfaces.ps1` passed for 6 overlay surfaces.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-surfaces.ps1` passed for 7 captures after reviewing `artifacts/visual-baselines/current/contact-sheet.png`.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\compare-wpf-visual-baselines.ps1` passed after promoting expected Chinese baseline updates.
* `powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\capture-wpf-fullscreen.ps1 -Surface approval` passed with approval window `620x186`.

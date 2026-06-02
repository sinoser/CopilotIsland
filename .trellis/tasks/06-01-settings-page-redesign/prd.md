# 设置页重构

## Goal

把 Windows WPF 设置页从当前横向 TabControl + 密集表单重构为接近参考项目 `example/Sources/CodeIsland/SettingsView.swift` 的现代设置体验：左侧分组导航，右侧 grouped form 内容区，视觉更精致、扫描效率更高，同时保留现有设置编辑与保存语义。

## What I Already Know

* 用户明确认为当前设置页太丑，要求完全重构，并以参考项目设置页为审美和信息架构参照。
* 当前 WPF 设置页在 `src/CopilotIsland.App/Views/SettingsWindow.xaml`，使用横向 `TabControl`，页面拥挤且缺少现代设置页层级。
* 参考项目在 `example/Sources/CodeIsland/SettingsView.swift`，核心结构是 `NavigationSplitView` 左侧 sidebar + 右侧 grouped `Form`。
* WPF 设置编辑状态已经集中在 `SettingsWindowViewModel`，`SaveCommand` 是唯一持久化边界。
* Buddy 和 Remote 是高级/可选功能，本次只完善配置页体验，不要求实机闭环。

## Requirements

* 使用左侧导航栏替代顶部横向 TabControl。
* 导航分组参考 SwiftUI：常规/行为/外观/声音/快捷键作为基础设置，Remote/Hooks/Buddy/Updates/About 作为 CopilotIsland 相关设置。
* 右侧内容区采用分区式设置表单，减少裸 DataGrid 和密集两列表单带来的粗糙感。
* 保留所有现有可编辑设置项和绑定路径。
* 保留 `SaveCommand` 单一保存边界，不从 XAML/code-behind 写配置文件或调用 hook installer。
* 不引入新的外部 UI 框架。
* 不处理 Buddy/Remote 实机测试，本次只保证设置编辑功能完整。

## Acceptance Criteria

* [ ] `SettingsWindow.xaml` 编译通过。
* [ ] 设置页默认打开时有清晰标题、左侧导航和右侧详情页。
* [ ] Summary/General/Behavior/Display/Sound/Keys/Remote/Buddy/Updates/Hooks 的功能入口仍可访问。
* [ ] 保存现有设置仍通过 `SettingsWindowViewModel.SaveCommand`。
* [ ] 现有 settings ViewModel 测试通过。
* [ ] 至少运行项目构建；如环境允许，运行 app 测试或 WPF capture/smoke。

## Definition of Done

* Code compiles.
* Relevant tests/build commands run and results are recorded.
* No unrelated dirty files are modified or reverted.
* Task artifacts reflect the implemented scope.

## Technical Approach

Use WPF-native controls and existing resources. Keep `SettingsWindowViewModel` as the data context. Prefer XAML-only visual restructuring where possible. If navigation selection needs state, add minimal MVVM state to the settings ViewModel rather than code-behind logic.

## Decision (ADR-lite)

Context: Current WPF settings view is functionally broad but visually flat and crowded. The reference SwiftUI view uses sidebar navigation and grouped forms.

Decision: Rebuild the settings window around a left navigation list and a right-side grouped content area. Keep persistence and editor row models unchanged.

Consequences: This improves visual hierarchy without risking config persistence behavior. The trade-off is a larger XAML diff, but it remains contained to the settings surface.

## Out of Scope

* Real Buddy device testing.
* Real Remote SSH testing.
* Signed installer or update-install flow.
* Replacing WPF with a third-party UI toolkit.
* Changing provider hook installation semantics.

## Technical Notes

* Relevant specs: `.trellis/spec/frontend/component-guidelines.md`, `.trellis/spec/frontend/state-management.md`, `.trellis/spec/frontend/quality-guidelines.md`.
* Reference: `example/Sources/CodeIsland/SettingsView.swift`.
* Current WPF file: `src/CopilotIsland.App/Views/SettingsWindow.xaml`.

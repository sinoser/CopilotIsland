# 设置窗口 copy-creator 化重构 — 实现计划

> **For agentic workers:** 用 superpowers:executing-plans 逐任务执行。步骤用 `- [ ]` 勾选。

**Goal:** 把 CopilotIsland 设置窗口全面重构为 copy-creator 视觉(蓝色强调、Apple 风、浅+深双主题、Segoe UI),含运行时主题切换、cc 风格可拖拽/收起侧边栏、全部 10 个分区控件 cc 化,并运行做像素级验收。

**Architecture:** 新增语义画刷资源体系(Tokens + Light/Dark),`DynamicResource` 消费实现运行时换肤;`IThemeService` + 可注入 `IThemeResourceApplier` 负责切换/持久化/启动应用;重模板化现有 `TabControl` 实现 cc 侧边栏;新建控件样式字典统一 cc 外观。与旧 `IslandTokens` 并存,overlay 不动。

**Tech Stack:** WPF .NET 10、xUnit、CommunityToolkit.Mvvm、DWM interop。

**参考:** 规格 `Docs/Design/specs/2026-06-06-settings-cc-redesign-design.md`(§6 含全部画刷值);copy-creator 源码 `C:/Users/zhouh/Downloads/copy-creator-main/copy-creator-main/copy-creator`。

---

### Task 1: 主题无关 token 字典 `Resources/Themes/Tokens.xaml`
- [ ] 创建:CornerRadius(Xs6/Sm8/Md12/Lg16/Xl20)、FontSize(Xs10.5..Xxl24)、FontFamily(Segoe UI)、Duration(ms 150/200/300/400)、缓动(CubicEase/BackEase)、Thickness pads
- [ ] 测试 `ThemeResourceTests.Tokens_*`:加载 pack uri,断言 `FontSizeBase==14d`、`CornerRadiusMd` 等
- [ ] build + test + commit

### Task 2: 语义画刷字典 `Light.xaml` / `Dark.xaml`
- [ ] 创建两文件,键集见规格 §6(+ Button/Panel/InputFocus/Close/GridAlt 等),两文件同键不同值
- [ ] 测试:断言 Light `BgPrimaryBrush`==#FFF2F2F7、`AccentBrush`==#FF007AFF;Dark `BgPrimaryBrush`==#FF000000、`TextPrimaryBrush`==#FFFFFFFF
- [ ] build + test + commit

### Task 3: `GeneralSettings.Theme` 字段
- [ ] 测试:默认 `"light"`;`Update` 持久化 `"dark"` 往返
- [ ] 在 `Settings/CopilotIslandSettings.cs` 的 `GeneralSettings` 加 `public string Theme { get; init; } = "light";`
- [ ] build + test + commit

### Task 4: `IThemeService` + `ThemeService` + `IThemeResourceApplier`
- [ ] 测试(假 applier + 临时 SettingsService):`Apply(Dark)` → applier 收到 Dark、settings 存 "dark"、触发事件;`Toggle` 翻转;`ApplyInitial` 读持久化
- [ ] 实现接口与 `ThemeService`;实现 `ThemeResourceApplier`(操作 `Application.Current.Resources.MergedDictionaries`,运行时验证)
- [ ] build + test + commit

### Task 5: DI 注册 + `App.xaml` 合并 + 启动 `ApplyInitial`
- [ ] 测试:`AddCopilotIslandApp` 注册 `IThemeService`、`IThemeResourceApplier`
- [ ] `App.xaml` 合并 Tokens + Light(初始);`ServiceCollectionExtensions` 注册;启动后(`ApplicationHostService`/`App.OnStartup`,UI 线程)调用 `ApplyInitial`
- [ ] build + test + commit

### Task 6: DWM 标题栏明暗 `CopilotIsland.Windows/WindowThemeInterop.cs`
- [ ] `DwmSetWindowAttribute` P/Invoke + `ApplyTitleBarTheme(Window, bool dark)`(try/catch 降级)
- [ ] build + commit

### Task 7: `Resources/Styles/Sidebar.xaml` — cc 侧边栏/导航样式
- [ ] TabControl 模板(Header/Nav 滚动/Footer/右缘 12px resize Thumb);TabItem 模板(图标容器28+标签13,active/hover/collapsed 态,左3px强条);footer 按钮 + 主题开关样式
- [ ] build + commit

### Task 8: 控件样式 `Cards.xaml` / `Inputs.xaml` / `Buttons.xaml` / `DataGrids.xaml`
- [ ] 用语义画刷 + tokens 定义 cc 风格:卡片、PageTitle/Subtitle/SectionTitle/Label/Value、TextBox、ComboBox、CheckBox、Toggle、Primary/Secondary/Action 按钮、DataGrid/Header/Cell
- [ ] build + commit

### Task 9: 重写 `Views/SettingsWindow.xaml`
- [ ] 窗口 bg/fg 改语义 `DynamicResource`;套用 Sidebar TabControl 样式;10 分区控件改用 Task8 样式;删除本地硬编码深色画刷;每区加 Segoe Fluent Icons 图标;Footer = 主题开关 + 保存;统计卡迁入 Summary
- [ ] build + commit

### Task 10: 交互接线 `SettingsWindow.xaml.cs` + `SettingsWindowService` + VM
- [ ] Thumb DragDelta → 宽度钳制 60–200,≤80 收起态;VM 加 `ToggleThemeCommand`/`IsDark`/glyph;`SettingsWindowService` 注入 `IThemeService` 传入 VM/Window;窗口加载 + 主题变更时调 DWM
- [ ] build + test + commit

### Task 11: 构建 · 运行 · 像素级验收
- [ ] `dotnet build CopilotIsland.slnx`;`dotnet test`(全绿,不回归)
- [ ] 运行 App,打开设置窗口,浅/深各分区截图
- [ ] 跑 copy-creator(`pnpm dev`)→ Playwright 截图;并排比对配色/圆角/间距/字号/控件形态
- [ ] 列差异 → 迭代修正 → 复测至肉眼难分

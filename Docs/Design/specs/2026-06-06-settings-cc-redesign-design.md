# 设置窗口 copy-creator 化重构 — 设计规格

- **日期**: 2026-06-06
- **范围**: 本轮 = Phase 1 主题基础设施 + 设置窗口侧边栏导航重构
- **状态**: 已通过设计评审,待写实现计划
- **参考**: `Docs/Design/`(设计系统文档)、`Docs/Design/design-system.json`(token)、copy-creator 源码

---

## 1. 背景与目标

CopilotIsland 当前的设置窗口(`SettingsWindow.xaml`)是**纯黑终端风、仅深色、`StaticResource` 不可换肤**:黑底 `#08090A`、终端绿强调 `#66FF80`、Cascadia Mono 字体,导航用 `TabControl`(固定 200px 左侧栏 + 10 个文字 Tab)。

目标:把设置窗口重构成与参考项目 **copy-creator 视觉一致**的现代 Apple/iOS 风格,并搭起可运行时切换的浅/深双主题基础设施。本轮聚焦**主题基础设施**与**侧边栏导航**两块;各分区内部控件外观留待下一轮。

## 2. 已确认决策

| # | 决策点 | 结论 |
|---|--------|------|
| 1 | 视觉方向 | **完全对齐 copy-creator**:蓝色强调 `#007AFF`、Apple/iOS 风格、浅+深双主题、Segoe UI |
| 2 | 主题默认 | **浅色默认**,选择持久化;侧边栏底部太阳/月亮开关切换 |
| 3 | 导航形态 | **完整可拖拽 + 收起**:侧栏 60–200px,默认展开 200,宽度 ≤80px 自动收起为纯图标(带 Tooltip) |
| 4 | 本期范围 | **基础 + 导航重构**:Phase 1 资源字典 + 主题切换 + 设置窗口侧边栏导航 cc 化 |
| 5 | 图标方案 | **Segoe Fluent Icons**(Win11 内置字体图标,无需素材) |
| 6 | 窗口外壳 | 保留标准可调边框 chrome,仅做 DWM 标题栏明暗同步;自定义无边框 chrome 与 Mica/真毛玻璃留作后续增强 |

## 3. 范围

> **范围升级(用户指令)**:由"仅基础+导航"扩为**全部 10 个分区控件全部 cc 化**,并在完成后**运行应用对照 copy-creator 做像素级验收**。

### 3.1 本轮交付
- 新主题资源体系(语义画刷 + 浅/深主题字典 + 主题无关 token)
- `IThemeService`:运行时切换 + 持久化 + 启动应用 + DWM 标题栏同步
- 设置窗口侧边栏导航重构为 cc 风格(Header / Nav / Footer + 拖拽 + 收起)
- **全部 10 个分区的内部控件 cc 化**:PageTitle/Subtitle、卡片(SettingsSectionCard)、TextBox、ComboBox、CheckBox、Toggle、DataGrid、按钮(Primary/Secondary/Action)等,统一改用语义画刷 + cc 圆角/间距/字号/字重
- 整个设置窗口一律用 `DynamicResource` 消费语义画刷,浅/深**实时**切换
- **运行 WPF 应用 + 像素级验收**:浅/深双主题下逐分区运行截图,与 copy-creator 实际渲染并排比对,迭代收敛视觉差异

### 3.2 明确不做(本轮)
- 岛屿 overlay 及其它窗口的任何改动(继续用 `IslandTokens`,不受影响)
- Mica / Acrylic 真背景模糊;自定义无边框窗口 chrome
- 侧栏宽度的跨会话持久化(本轮仅会话内记忆)
- copy-creator 独有但本应用无对应数据的页面(剪贴板/短语/翻译)——仅复用其控件视觉语言,不照搬其业务页面

## 4. 架构

### 4.1 主题资源体系

**新增文件**
```
src/CopilotIsland.App/Resources/Themes/Tokens.xaml   # 主题无关 token
src/CopilotIsland.App/Resources/Themes/Light.xaml     # 语义画刷(浅色值)
src/CopilotIsland.App/Resources/Themes/Dark.xaml      # 语义画刷(深色值)
src/CopilotIsland.App/Resources/Styles/Sidebar.xaml   # cc 风格侧边栏/导航控件样式
```

**原则**
- **语义画刷键**(等价 cc 的 CSS 变量):`Light.xaml` 与 `Dark.xaml` 定义**完全相同的键**、不同的值。键名见 §6。
- **主题无关 token**(圆角、间距、字号、字重、动效时长/缓动)放 `Tokens.xaml`,两主题共用,不进主题文件。
- 颜色值从 `design-system.json` 取,`rgba(r,g,b,a)` → WPF `#AARRGGBB`(A = round(a×255) 的十六进制)。
- 消费方**一律用 `DynamicResource`** 引用语义画刷——这是能运行时换肤的前提(`StaticResource` 加载即固化,无法切换)。
- 与现有 `IslandTokens.xaml` / `Island*` 键**并存**:语义键全部用新命名(`BgPrimaryBrush` 等),不与 `Island*` 冲突;overlay 继续用 `Island*`,不受影响。

**`App.xaml` 合并顺序**(初始为浅色)
```xml
<ResourceDictionary.MergedDictionaries>
    <ResourceDictionary Source="Resources/Themes/Tokens.xaml" />
    <ResourceDictionary Source="Resources/Themes/Light.xaml" />   <!-- 运行时被 IThemeService 替换 -->
    <ResourceDictionary Source="Resources/Styles/IslandTokens.xaml" />
    <ResourceDictionary Source="Resources/Styles/IslandAnimations.xaml" />
    <ResourceDictionary Source="Resources/Styles/IslandTemplates.xaml" />
    <ResourceDictionary Source="Resources/Styles/Sidebar.xaml" />
</ResourceDictionary.MergedDictionaries>
```

### 4.2 主题切换服务

**新增** `IThemeService` / `ThemeService`(`src/CopilotIsland.App/Services/`):

```csharp
public enum AppTheme { Light, Dark }

public interface IThemeService
{
    AppTheme Current { get; }
    event EventHandler<AppTheme>? ThemeChanged;
    void ApplyInitial();          // 启动时读持久化设置并应用
    void Apply(AppTheme theme);   // 切换 + 持久化
    void Toggle();                // Light <-> Dark
}
```

- **换肤实现**:在 `Application.Current.Resources.MergedDictionaries` 中,移除当前主题字典、加入目标主题字典(`Light.xaml` / `Dark.xaml`)。`DynamicResource` 消费方随即实时更新。
- **持久化**:`settingsService.Update(s => s with { General = s.General with { Theme = theme.ToString().ToLowerInvariant() } })`(沿用现有不可变更新 + 自动落盘路径)。
- **设置字段**:`GeneralSettings` 新增 `public string Theme { get; init; } = "light";`。取值 `"light"` / `"dark"`(本轮不实现 `"system"`,字段保留向后兼容)。
- **启动接入**:DI 注册 `IThemeService`(单例);在应用启动、UI 线程就绪后调用 `ApplyInitial()`(读 `settings.General.Theme`;默认 `light` 时因 `App.xaml` 已默认合并 `Light.xaml`,仅当为 `dark` 时才换字典)。接入点:`ApplicationHostService` 启动流程内派发到 UI 线程,或 `App.OnStartup` host 启动后——具体由实现计划择一。
- **DWM 标题栏同步**:新增 Windows 互操作 `DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE=20, ref int useDark, 4)`,放入 `CopilotIsland.Windows`(与 `PrimaryMonitor` 等一致)。设置窗口加载时及主题变更时调用,使标准标题栏明暗跟随主题。

### 4.3 侧边栏导航重构

**手法**:重新模板化现有 `TabControl` 与 `TabItem`。**10 个分区的内容(`TabItem` 的 body)原样保留**,只替换导航外壳——风险最低,且把内部控件 cc 化自然推到下一轮。

**三段式结构**(对标 cc 的 `.sidebar-header / .sidebar-nav / .sidebar-footer`):
- **Header**:logo(28×28,圆角 8)+ 品牌字 "CopilotIsland"。收起态仅居中显示 logo,品牌字淡出。
- **Nav**(可滚动):每个 `TabItem` = 图标容器(28×28,圆角 8)+ 标签(13px)。
  - 激活态:图标容器底色变深、图标转白、左侧 3px 强调条(`AccentBrush`);
  - 悬停态:`NavItemHoverBgBrush`;默认色 `NavItemColorBrush`;
  - 收起态(宽度 ≤80px):隐藏标签、图标居中、`ToolTip` 显示全称。
- **Footer**:太阳/月亮**主题切换按钮**(调 `IThemeService.Toggle()`)+ **保存按钮**(沿用现有 `SaveCommand`)。原侧栏底部的"来源/自定义 CLI 数量"统计卡迁入 Summary 分区内容,保持 Footer 简洁(对标 cc)。

**图标(Segoe Fluent Icons glyph,可在实现时微调)**

| 分区 | glyph | 分区 | glyph |
|------|-------|------|-------|
| 概览 Summary | `&#xE80F;` | 快捷键 Keys | `&#xE765;` |
| 通用 General | `&#xE713;` | 远程 Remote | `&#xE839;` |
| 行为 Behavior | `&#xE945;` | 伙伴 Buddy | `&#xE772;` |
| 显示 Display | `&#xE7F4;` | 更新 Updates | `&#xE777;` |
| 声音 Sound | `&#xE767;` | 钩子 Hooks | `&#xE71B;` |

> glyph 用 `\uXXXX` 码点表示;XAML 中写作 `&#xE80F;`。均为建议值,实现时按观感微调。

**拖拽 + 收起**
- 侧栏列宽由 `GridLength`(或侧栏 `Border.Width`)驱动,默认 200,范围 60–200。
- 右缘 12px `Thumb`,`DragDelta` 实时改宽度(钳制 60–200)。
- 宽度 ≤80px → `DataTrigger`/`VisualState` 切收起态(隐藏文字、居中图标、显示 Tooltip);> 80px → 展开态。
- 宽度本轮仅会话内记忆(不持久化)。

## 5. 文件清单

**新增**
- `Resources/Themes/Tokens.xaml`、`Light.xaml`、`Dark.xaml`
- `Resources/Styles/Sidebar.xaml`(侧边栏/导航)
- `Resources/Styles/Cards.xaml`、`Inputs.xaml`、`Buttons.xaml`、`DataGrids.xaml`(分区内控件 cc 样式)
- `Services/Interfaces/IThemeService.cs`、`Services/ThemeService.cs`
- `CopilotIsland.Windows/` 下 DWM 互操作辅助类(如 `WindowThemeInterop.cs`)

**修改**
- `App.xaml`(合并新字典)
- `Settings/CopilotIslandSettings.cs`(`GeneralSettings.Theme`)
- `Composition/ServiceCollectionExtensions.cs`(注册 `IThemeService`)
- `App.xaml.cs` 或 `Hosting/ApplicationHostService.cs`(启动调用 `ApplyInitial`)
- `Views/SettingsWindow.xaml`(导航壳改 cc 风格、窗口/侧栏/文字改语义 `DynamicResource`)
- `Views/SettingsWindow.xaml.cs`(拖拽/收起交互、DWM 调用、主题开关接线)
- `ViewModels/SettingsWindowViewModel.cs`(主题切换命令/状态,如需)

## 6. 语义画刷键 → design-system.json 映射

两主题文件均定义下列键(值取自 `design-system.json`,此处为核心集,完整以 json 为准)。

| 画刷键 | 浅色 | 深色 |
|--------|------|------|
| `BgPrimaryBrush` | `#F2F2F7` | `#000000` |
| `CardBgBrush` | `#B3FFFFFF`(白70%) | `#0DFFFFFF`(白5%) |
| `CardHoverBgBrush` | `#E6FFFFFF` | `#1AFFFFFF` |
| `TextPrimaryBrush` | `#1C1C1E` | `#FFFFFF` |
| `TextSecondaryBrush` | `#8E8E93` | `#A1A1A6` |
| `TextTertiaryBrush` | `#C7C7CC` | `#48484A` |
| `SeparatorBrush` | `#14000000` | `#14FFFFFF` |
| `AccentBrush` | `#007AFF` | `#007AFF` |
| `AccentBgBrush` | `#1A007AFF` | `#1A007AFF` |
| `DangerBrush` | `#FF3B30` | `#FF453A` |
| `SidebarBgBrush` | `#E0F2F2F7`(≈88%) | `#C71E1E1E`(≈78%) |
| `SidebarBorderBrush` | `#0F000000` | `#0FFFFFFF` |
| `NavItemColorBrush` | `#803C3C43` | `#66FFFFFF` |
| `NavItemHoverBgBrush` | `#0A000000` | `#0FFFFFFF` |
| `NavItemActiveBgBrush` | `#0F000000` | `#1AFFFFFF` |
| `NavItemActiveColorBrush` | `#E63C3C43` | `#E6FFFFFF` |
| `NavIconActiveBgBrush` | `#D9333333` | `#E0FFFFFF` |
| `NavIconActiveFgBrush` | `#FFFFFF` | `#333333` |
| `InputBgBrush` | `#0A000000` | `#0FFFFFFF` |
| `InputBorderBrush` | `#14000000` | `#0FFFFFFF` |
| `InputFocusBorderBrush` | `#40000000` | `#66FFFFFF` |

主题无关 token(`Tokens.xaml`):圆角 `Radius.Sm=8 / Radius=12 / Radius.Lg=16`(及 6/10/20/24);间距 4/8/12/16/20/24/32;字号 10.5/12/14/15/17/20/24;字重 Light300…Bold700;字体 `Segoe UI`;动效时长 0.15/0.2/0.3/0.4s 与缓动。

## 7. 构建顺序

1. `Tokens.xaml` + `Light.xaml` + `Dark.xaml`(语义画刷,§6)。
2. `IThemeService` + `ThemeService` + DI 注册 + `GeneralSettings.Theme` + 启动 `ApplyInitial` + DWM 标题栏同步。
3. `Sidebar.xaml`:cc 风格 `TabControl`/`TabItem` 模板 + 图标 + Footer 主题开关。
4. 拖拽/收起交互(`Thumb` + 宽度绑定 + `DataTrigger`)。
5. `SettingsWindow` 窗口背景/侧栏/导航文字改用语义 `DynamicResource`;实测浅↔深实时切换、收起/展开、拖拽。

## 8. 验收标准

- 设置窗口在浅色下呈现 cc 风格(`#F2F2F7` 底、白卡、`#007AFF` 强调、Segoe UI)。
- 点击 Footer 太阳/月亮可在浅/深间**实时**切换,无需重启;标准标题栏明暗跟随。
- 主题选择重启后保持(持久化生效)。
- 侧栏可拖拽 60–200px;宽度 ≤80px 自动收起为纯图标 + Tooltip;> 80px 展开显示标签。
- 10 个分区导航项含图标 + 激活态(图标变深底白字 + 左强条);分区内容功能与改造前一致。
- **全部 10 个分区内部控件**(卡片/TextBox/ComboBox/CheckBox/Toggle/DataGrid/按钮/标题)呈 cc 视觉;无残留终端绿/纯黑硬编码、无 `StaticResource` 主题色残留。
- **像素级验收**:运行应用,浅/深双主题下逐分区截图,与 copy-creator 实际渲染并排比对,配色/圆角/间距/字号/控件形态差异收敛至肉眼难分。
- 岛屿 overlay 外观与行为不受影响。
- 解决方案编译通过,现有测试不回归。

## 9. 假设与未决项

- **Logo 素材**:Header 需一枚 28×28 logo;若暂无现成素材,先用占位(应用图标或纯色圆角块),后续替换。
- **图标 glyph**:§4.3 表中 glyph 为建议值,实现时按实际观感微调。
- **启动接入点**:`ApplyInitial` 放 `ApplicationHostService` 还是 `App.OnStartup`,由实现计划按现有启动时序择优(要求:在设置窗口首次显示前、UI 线程上完成)。
- **`"system"` 跟随系统主题**:本轮不实现,`Theme` 字段已为将来留好扩展位。

## 10. 风险与对策

| 风险 | 对策 |
|------|------|
| `StaticResource` 残留导致换肤不生效 | 设置窗口在用范围内统一改 `DynamicResource`;评审时全文搜检。 |
| 新语义键与 `Island*` 命名冲突 | 新键一律新命名,不复用 `Island*`;overlay 不动。 |
| 重构 `TabControl` 模板影响分区内容 | 只改导航外壳与 `TabItem` 头模板,不动 `TabItem` 内容;逐分区目检。 |
| DWM 调用在非 Win11 失败 | `DwmSetWindowAttribute` 包 try/catch,失败仅降级(不同步标题栏),不影响主流程。 |
| 拖拽宽度与收起状态抖动 | 用阈值 80px 的迟滞判断 + `DragDelta` 钳制;释放时定稿状态。 |

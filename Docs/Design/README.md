# CopilotIsland UI 设计系统文档

## 概述

本设计系统基于 **copy-creator** 项目的现代化设计风格，为 CopilotIsland（WPF 应用）提供完整的 UI 设计规范和实现指南。

设计理念：**现代、简洁、流畅**
- 毛玻璃效果与半透明背景
- 流畅的动画与过渡
- 清晰的视觉层次
- 优雅的交互反馈

## 文档结构

### 1. [设计系统核心](./design-system.json)
完整的设计 token 定义，包括：
- 🎨 **颜色系统**：浅色/深色主题完整色板
- 📐 **圆角规范**：6-24px 系统化定义
- 📏 **间距系统**：4-32px 标准间距
- 🔤 **排版系统**：字体家族、大小、字重
- 🌫️ **阴影系统**：内外阴影、毛玻璃效果
- ⚡ **动画系统**：过渡时长与缓动函数

### 2. [侧边栏导航设计](./sidebar-navigation.md)
可调节宽度的垂直导航系统：
- ✅ 可拖拽调整宽度（60-200px）
- ✅ 自动收缩/展开（阈值 80px）
- ✅ 毛玻璃背景效果
- ✅ 平滑动画过渡
- ✅ 图标 + 文字双重导航
- ✅ 底部操作区（设置、主题切换等）

**关键特性**：
- 拖拽手柄（右边缘 12px）
- 收缩状态下仅显示图标
- 悬停/激活状态清晰反馈

### 3. [按钮交互设计](./button-interactions.md)
5 种按钮类型，完整交互状态：
- 🔵 **Primary Button**：主要操作，蓝色或深灰
- ⚪ **Secondary Button**：次要操作，半透明
- 🔘 **Icon Button**：工具栏图标按钮
- 🛠️ **Tool Button**：工具栏文字按钮
- 🏷️ **Chip Button**：标签/过滤器按钮

**交互状态**：
- Hover：提升、阴影、颜色变化
- Pressed：缩放反馈（scale 0.95-0.98）
- Disabled：透明度 0.3-0.4
- Loading：旋转指示器

### 4. [输入组件设计](./input-components.md)
8 种输入控件，统一视觉风格：
- 📝 **TextBox**：单行文本输入
- 📄 **TextArea**：多行文本输入
- 🔍 **Search Input**：带图标的搜索框
- 📋 **ComboBox/Select**：下拉选择
- ☑️ **CheckBox**：复选框
- 🔘 **Radio Button**：单选按钮
- 🎚️ **Toggle Switch**：开关切换
- 🎛️ **Slider**：滑块调节

**视觉特点**：
- 统一圆角（8-10px）
- 聚焦时边框高亮
- 错误状态红色边框 + 阴影
- 内阴影增强质感

### 5. [卡片组件设计](./card-components.md)
多种卡片样式，适应不同场景：
- 📦 **基础卡片**：通用内容容器
- 🔔 **通知卡片**：带色条的交互卡片
- ⚙️ **设置卡片**：Grid 布局配置卡片
- 📋 **列表卡片**：带分隔线的列表容器
- 🗑️ **空状态卡片**：无数据提示

**交互特性**：
- 悬停时提升 + 阴影增强
- 色条向右移动 + 发光
- 内容区渐进式移动
- 操作按钮淡入显示
- 进入动画（堆叠延迟）

### 6. [对话框与弹窗设计](./dialog-components.md)
模态交互组件：
- 🪟 **Modal Dialog**：居中模态对话框
- 📱 **Window Panel**：内联窗口面板
- 💬 **Toast**：轻提示通知

**视觉特性**：
- 毛玻璃遮罩（blur 8-24px）
- 弹性进入动画（BackEase）
- 居中对齐 + 阴影强化
- ESC/点击遮罩关闭

## 色彩系统速查

### 浅色主题关键颜色
```
背景主色   #F2F2F7
卡片背景   #FFFFFF (0.7-0.9 alpha)
文字主色   #1C1C1E
文字次色   #8E8E93
强调色     #007AFF
危险色     #FF3B30
分隔线     rgba(0, 0, 0, 0.08)
```

### 深色主题关键颜色
```
背景主色   #000000
卡片背景   rgba(255, 255, 255, 0.05-0.1)
文字主色   #FFFFFF
文字次色   #A1A1A6
强调色     #007AFF
危险色     #FF453A
分隔线     rgba(255, 255, 255, 0.08)
```

## 圆角系统速查

```
小圆角    6-8px   （CheckBox、Chip、Footer 按钮）
默认      8-10px  （Input、ComboBox、大部分按钮）
中圆角    12px    （基础卡片、Empty 图标）
大圆角    16px    （通知卡片、Dialog）
超大      20-24px （Window、主容器底部）
圆形      50%     （图标按钮、关闭按钮）
```

## 间距系统速查

```
xs   4px    元素内微间距
sm   8px    相关元素间距
md   12px   段落/组间距
lg   16px   卡片内边距
xl   20px   大容器内边距
xxl  24px   区块间距
xxxl 32px   大区块间距
```

## 动画时长速查

```
快速   0.15s   悬停、按下
标准   0.2s    大部分状态变化
慢速   0.3s    复杂动画
弹性   0.4s    进入动画（配合 BackEase）
```

## 缓动函数速查

```
ease                              默认
cubic-bezier(0.83, 0, 0.17, 1)   按钮悬停
cubic-bezier(0.22, 1, 0.36, 1)   卡片动画
cubic-bezier(0.34, 1.56, 0.64, 1) 弹性动画
```

## WPF 实现要点

### 1. 资源字典组织
建议创建以下资源文件：
```
Resources/
├── Colors.xaml           # 颜色定义
├── Brushes.xaml          # 画刷（包含透明度）
├── Typography.xaml       # 字体样式
├── Geometry.xaml         # 圆角、间距
├── Animations.xaml       # 动画模板
├── Buttons.xaml          # 按钮样式
├── Inputs.xaml           # 输入控件样式
├── Cards.xaml            # 卡片样式
└── Dialogs.xaml          # 对话框样式
```

### 2. 毛玻璃效果实现
```xml
<!-- 方案 1: BlurEffect (性能开销大) -->
<Border.Effect>
    <BlurEffect Radius="20"/>
</Border.Effect>

<!-- 方案 2: 半透明 + 多层 Border 模拟 (推荐) -->
<Border Background="{StaticResource TranslucentBackgroundBrush}">
    <Border.Effect>
        <DropShadowEffect ShadowDepth="0" BlurRadius="1" Opacity="0.5" Color="White"/>
    </Border.Effect>
</Border>
```

### 3. 平滑动画实现
```xml
<!-- 使用 Storyboard + EasingFunction -->
<Storyboard>
    <DoubleAnimation Storyboard.TargetProperty="Opacity"
                   From="0" To="1" Duration="0:0:0.2">
        <DoubleAnimation.EasingFunction>
            <CubicEase EasingMode="EaseOut"/>
        </DoubleAnimation.EasingFunction>
    </DoubleAnimation>
</Storyboard>
```

### 4. 主题切换支持
```xml
<!-- 使用 DynamicResource 绑定颜色 -->
<ResourceDictionary>
    <!-- Light Theme -->
    <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="Themes/Light.xaml"/>
    </ResourceDictionary.MergedDictionaries>
</ResourceDictionary>

<!-- 代码切换主题 -->
var lightTheme = new ResourceDictionary { Source = new Uri("Themes/Light.xaml", UriKind.Relative) };
Application.Current.Resources.MergedDictionaries.Clear();
Application.Current.Resources.MergedDictionaries.Add(lightTheme);
```

### 5. 性能优化建议
- ✅ 优先使用 `RenderTransform` 而非 `LayoutTransform`
- ✅ 动画仅操作 `Opacity` 和 `Transform` 属性
- ✅ 避免频繁使用 `BlurEffect`（CPU 密集）
- ✅ 使用 `VirtualizingStackPanel` 处理长列表
- ✅ 缓存复杂的 `ControlTemplate`
- ✅ 使用 `Freezable` 冻结不变的资源

## 设计原则

### 1. 一致性
- 所有组件遵循统一的视觉语言
- 交互方式保持一致
- 动画时长和缓动统一

### 2. 层次感
- 使用阴影和透明度区分层级
- 毛玻璃效果增强景深
- 悬停时提升元素

### 3. 反馈明确
- 所有交互都有视觉反馈
- 按下时缩放反馈
- 加载状态明确指示

### 4. 流畅动画
- 动画时长适中（0.15-0.4s）
- 使用合适的缓动函数
- 避免生硬的状态切换

### 5. 无障碍支持
- 足够的颜色对比度（≥4.5:1）
- 完整的键盘导航支持
- 屏幕阅读器友好

## 设计 Token 使用示例

### XAML 资源定义
```xml
<ResourceDictionary>
    <!-- Colors -->
    <Color x:Key="AccentColor">#007AFF</Color>
    <Color x:Key="DangerColor">#FF3B30</Color>
    
    <!-- Brushes -->
    <SolidColorBrush x:Key="AccentBrush" Color="{StaticResource AccentColor}"/>
    <SolidColorBrush x:Key="CardBackgroundBrush" Color="#B3FFFFFF" Opacity="0.7"/>
    
    <!-- Geometry -->
    <CornerRadius x:Key="DefaultCornerRadius">10</CornerRadius>
    <CornerRadius x:Key="CardCornerRadius">16</CornerRadius>
    <Thickness x:Key="DefaultPadding">12</Thickness>
    
    <!-- Typography -->
    <FontFamily x:Key="DefaultFont">Segoe UI</FontFamily>
    <system:Double x:Key="FontSizeBase">14</system:Double>
    <system:Double x:Key="FontSizeLarge">17</system:Double>
</ResourceDictionary>
```

### 应用到组件
```xml
<Border Background="{StaticResource CardBackgroundBrush}"
        CornerRadius="{StaticResource CardCornerRadius}"
        Padding="{StaticResource DefaultPadding}">
    <TextBlock Text="Hello, World!"
               FontFamily="{StaticResource DefaultFont}"
               FontSize="{StaticResource FontSizeBase}"/>
</Border>
```

## 下一步行动

### Phase 1: 资源准备（1-2天）
1. 创建资源字典文件（Colors, Brushes, Typography, Geometry）
2. 定义所有设计 token 为 XAML 资源
3. 实现浅色/深色主题切换机制

### Phase 2: 基础组件（3-5天）
1. 实现按钮样式（Primary, Secondary, Icon, Tool, Chip）
2. 实现输入组件样式（TextBox, ComboBox, CheckBox, Toggle）
3. 实现卡片组件（基础卡片、通知卡片、设置卡片）

### Phase 3: 布局组件（2-3天）
1. 实现侧边栏导航（可拖拽宽度、收缩/展开）
2. 实现窗口面板（Header + Body）
3. 实现对话框（Modal + Toast）

### Phase 4: 动画优化（1-2天）
1. 为所有组件添加进入动画
2. 优化交互动画（悬停、按下、激活）
3. 实现骨架屏加载动画

### Phase 5: 整合测试（1-2天）
1. 应用新样式到现有界面
2. 测试浅色/深色主题切换
3. 性能优化和无障碍测试

## 参考资源

- **copy-creator 源码**: 参考项目的 CSS 实现
- **Microsoft Fluent Design**: WPF 官方设计系统
- **Material Design**: 动画和交互参考
- **Apple Human Interface Guidelines**: macOS 风格参考

## 贡献与反馈

如有设计建议或实现问题，请：
1. 查阅具体组件的详细设计文档
2. 参考 WPF 实现示例
3. 在项目中创建 Issue 讨论

---

**最后更新**: 2026-06-06
**设计版本**: 1.0.0
**适用平台**: WPF (.NET 10+)

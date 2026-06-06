# UI 设计规范速查表

## 🎨 颜色速查

### 浅色主题
| 用途 | 颜色值 | 示例 |
|-----|--------|------|
| 背景主色 | `#F2F2F7` | 页面背景 |
| 卡片背景 | `#FFFFFF` (70-90% alpha) | 卡片、面板 |
| 文字主色 | `#1C1C1E` | 标题、正文 |
| 文字次色 | `#8E8E93` | 辅助文字 |
| 文字三级 | `#C7C7CC` | 占位符、禁用 |
| 强调色 | `#007AFF` | 链接、按钮 |
| 成功色 | `#34C759` | 成功提示 |
| 警告色 | `#FF9500` | 警告提示 |
| 危险色 | `#FF3B30` | 错误、删除 |
| 分隔线 | `rgba(0,0,0,0.08)` | 边框、分隔 |

### 深色主题
| 用途 | 颜色值 | 示例 |
|-----|--------|------|
| 背景主色 | `#000000` | 页面背景 |
| 卡片背景 | `rgba(255,255,255,0.05-0.1)` | 卡片、面板 |
| 文字主色 | `#FFFFFF` | 标题、正文 |
| 文字次色 | `#A1A1A6` | 辅助文字 |
| 文字三级 | `#48484A` | 占位符、禁用 |
| 强调色 | `#007AFF` | 链接、按钮 |
| 成功色 | `#34C759` | 成功提示 |
| 警告色 | `#FF9500` | 警告提示 |
| 危险色 | `#FF453A` | 错误、删除 |
| 分隔线 | `rgba(255,255,255,0.08)` | 边框、分隔 |

---

## 📐 尺寸速查

### 圆角（CornerRadius）
```
6-8px   → CheckBox、Chip、小按钮
8-10px  → TextBox、ComboBox、按钮
10-12px → SearchInput
12px    → 空状态图标
16px    → 卡片
20-24px → Window、大容器
50%     → 圆形按钮
```

### 间距（Margin/Padding）
```
4px   → 元素内微间距
8px   → 相关元素
12px  → 段落/组
16px  → 卡片内边距
20px  → 大容器内边距
24px  → 区块间距
32px  → 大区块间距
```

### 高度
```
26-28px → 小按钮、Chip
30px    → 默认按钮、ComboBox
36px    → TextBox、SearchInput
44px    → 大按钮、最小触控区域
```

### 宽度
```
侧边栏: 60px (收缩) ~ 200px (展开)
Dialog: 300px (默认) / 360px (大)
TextBox 最小宽度: 120px
按钮最小宽度: 86px
```

---

## 🔤 排版速查

### 字体家族
```xaml
<FontFamily x:Key="DefaultFont">Segoe UI, -apple-system, sans-serif</FontFamily>
<FontFamily x:Key="MonoFont">Cascadia Code, Consolas, monospace</FontFamily>
<FontFamily x:Key="BrandFont">Segoe UI Black, Segoe UI Semibold, sans-serif</FontFamily>
```

### 字体大小
```
10.5px → xs   极小文字（辅助信息）
12px   → sm   小文字（标签、提示）
14px   → base 正文（默认）
15px   → md   中等（面板标题）
17px   → lg   大文字（对话框标题）
20px   → xl   超大（页面标题）
24px   → xxl  特大（品牌标题）
```

### 字重
```
300 → Light     导航文字
400 → Normal    正文
500 → Medium    标签、按钮
600 → Semibold  标题
700 → Bold      强调
800 → Black     品牌
```

---

## ⚡ 动画速查

### 时长
```
0.15s → 快速  悬停、按下
0.2s  → 标准  状态变化
0.3s  → 慢速  复杂动画
0.4s  → 弹性  进入动画
```

### 缓动函数
```xaml
<!-- 默认 -->
<CubicEase EasingMode="EaseOut"/>

<!-- 按钮悬停 -->
<!-- cubic-bezier(0.83, 0, 0.17, 1) -->

<!-- 卡片动画 -->
<!-- cubic-bezier(0.22, 1, 0.36, 1) -->

<!-- 弹性动画 -->
<BackEase EasingMode="EaseOut" Amplitude="0.3-0.5"/>
```

### 常用动画
```
Hover:   translateY(-1px) + shadow
Press:   scale(0.96)
CardIn:  translateY(12px) + scale(0.97) → 0
PageIn:  translateY(8px) + opacity 0 → 1
Dialog:  scale(0.8) + translateX(-20px) → 1,0
```

---

## 🎯 组件速查

### 按钮样式
```xaml
<!-- Primary Button -->
Background: #007AFF
Foreground: White
Padding: 8,18
Height: 30
CornerRadius: 10

<!-- Secondary Button -->
Background: rgba(0,0,0,0.05) / rgba(255,255,255,0.08)
Foreground: Secondary Text
Padding: 8,18
CornerRadius: 10

<!-- Icon Button -->
Width/Height: 28
CornerRadius: 50% (圆形)
Icon Size: 14-16px

<!-- Chip Button -->
Background: #FAFAFFAF / rgba(255,255,255,0.05)
Padding: 5,14
CornerRadius: 7
Border: 0.5px
```

### 输入框样式
```xaml
<!-- TextBox -->
Background: rgba(0,0,0,0.04) / rgba(255,255,255,0.06)
BorderBrush: rgba(0,0,0,0.08) / rgba(255,255,255,0.06)
BorderThickness: 1
Padding: 12,0
Height: 36
CornerRadius: 10

<!-- Focus -->
BorderBrush: rgba(0,0,0,0.25) / rgba(255,255,255,0.4)
Background: rgba(0,0,0,0.02) / rgba(255,255,255,0.04)

<!-- Error -->
BorderBrush: #FF3B30
Effect: DropShadow, BlurRadius=3, Color=#1FFF3B30
```

### 卡片样式
```xaml
<!-- Base Card -->
Background: rgba(255,255,255,0.7) / rgba(255,255,255,0.05)
BorderBrush: rgba(0,0,0,0.04) / rgba(255,255,255,0.06)
BorderThickness: 1
CornerRadius: 16
Padding: 16

<!-- Notification Card -->
Color Bar: 1.5-3px, 左侧 8px margin
Title Padding: 10.4,8,6.4,16
Body Padding: 0,16,10.4,16
```

### 侧边栏样式
```xaml
<!-- Sidebar -->
Width: 60 (收缩) ~ 200 (展开)
Background: rgba(242,242,247,0.88) / rgba(30,30,30,0.78)
BorderThickness: 0,0,0.5,0

<!-- Nav Item -->
Padding: 9,10
CornerRadius: 8
Icon Container: 28x28, CornerRadius 8
Icon: 16x16, StrokeThickness 1.8

<!-- Footer Item -->
Padding: 6,10
CornerRadius: 6
Icon Container: 26x26, CornerRadius 7
Icon: 14x14
```

---

## 🔧 WPF 快速代码片段

### 定义资源
```xaml
<SolidColorBrush x:Key="AccentBrush" Color="#007AFF"/>
<SolidColorBrush x:Key="CardBgBrush" Color="#B3FFFFFF"/>
<CornerRadius x:Key="CardCorner">16</CornerRadius>
<system:Double x:Key="FontBase">14</system:Double>
```

### 应用圆角
```xaml
<Border CornerRadius="{StaticResource CardCorner}"/>
```

### 透明度
```xaml
<!-- 方法1: Color Alpha -->
<SolidColorBrush Color="#B3FFFFFF"/> <!-- B3 = 70% -->

<!-- 方法2: Opacity -->
<Border Background="White" Opacity="0.7"/>
```

### 渐变动画
```xaml
<Storyboard>
    <DoubleAnimation Storyboard.TargetProperty="Opacity"
                   From="0" To="1" Duration="0:0:0.2">
        <DoubleAnimation.EasingFunction>
            <CubicEase EasingMode="EaseOut"/>
        </DoubleAnimation.EasingFunction>
    </DoubleAnimation>
</Storyboard>
```

### Transform 动画
```xaml
<!-- 平移 -->
<TranslateTransform x:Name="transform"/>
<DoubleAnimation Storyboard.TargetName="transform"
               Storyboard.TargetProperty="Y"
               To="-1" Duration="0:0:0.2"/>

<!-- 缩放 -->
<ScaleTransform x:Name="scale" ScaleX="1" ScaleY="1"/>
<DoubleAnimation Storyboard.TargetName="scale"
               Storyboard.TargetProperty="ScaleX"
               To="0.96" Duration="0:0:0.1"/>
```

### Trigger 状态
```xaml
<Style.Triggers>
    <!-- Hover -->
    <Trigger Property="IsMouseOver" Value="True">
        <Setter Property="Background" Value="{StaticResource HoverBrush}"/>
    </Trigger>
    
    <!-- Pressed -->
    <Trigger Property="IsPressed" Value="True">
        <Setter Property="RenderTransform">
            <ScaleTransform ScaleX="0.96" ScaleY="0.96"/>
        </Setter>
    </Trigger>
    
    <!-- Disabled -->
    <Trigger Property="IsEnabled" Value="False">
        <Setter Property="Opacity" Value="0.4"/>
    </Trigger>
</Style.Triggers>
```

### 自定义滚动条
```xaml
<ScrollViewer>
    <ScrollViewer.Resources>
        <Style TargetType="ScrollBar">
            <!-- Width/Height for Thumb -->
            <Setter Property="Width" Value="4"/> <!-- Vertical -->
            <Setter Property="Height" Value="4"/> <!-- Horizontal -->
            <!-- 自定义 Template... -->
        </Style>
    </ScrollViewer.Resources>
</ScrollViewer>
```

---

## 📱 响应式断点

```
最小窗口尺寸: 780x620
侧边栏收缩阈值: 80px
触控最小点击区域: 44x44px
桌面最小点击区域: 28x28px
```

---

## ♿ 无障碍速查

### 颜色对比度
```
WCAG AA 标准:
- 正文 (14-18px): ≥ 4.5:1
- 大文字 (>18px): ≥ 3:1
- 图形元素: ≥ 3:1
```

### 键盘导航
```
Tab          → 下一个元素
Shift+Tab    → 上一个元素
Enter/Space  → 激活
Esc          → 关闭对话框
Arrow Keys   → 列表/Slider 导航
```

### AutomationProperties
```xaml
<Button AutomationProperties.Name="关闭窗口"
        AutomationProperties.HelpText="点击关闭当前窗口"
        AutomationProperties.AcceleratorKey="Alt+F4"/>
```

---

## 🐛 常见问题

### 1. 圆角不显示
```xml
<!-- 确保 ClipToBounds -->
<Border CornerRadius="16" ClipToBounds="True">
    <Image Source="..."/>
</Border>
```

### 2. 动画卡顿
```xml
<!-- 使用 RenderTransform 而非直接修改属性 -->
<Border.RenderTransform>
    <ScaleTransform x:Name="scale"/>
</Border.RenderTransform>
```

### 3. 毛玻璃效果性能差
```xml
<!-- 方案1: 使用半透明替代 -->
<Border Background="#B3FFFFFF"/>

<!-- 方案2: 预渲染 + 模糊 -->
<!-- 仅在静态背景上使用 BlurEffect -->
```

### 4. 主题切换闪烁
```xml
<!-- 使用 DynamicResource 而非 StaticResource -->
<Border Background="{DynamicResource CardBgBrush}"/>
```

---

## 📚 参考链接

- [完整设计系统](./design-system.json)
- [侧边栏设计](./sidebar-navigation.md)
- [按钮设计](./button-interactions.md)
- [输入组件设计](./input-components.md)
- [卡片设计](./card-components.md)
- [对话框设计](./dialog-components.md)
- [实施检查清单](./implementation-checklist.md)

---

**提示**: 将本文档打印或保存为 PDF，开发时随时查阅！

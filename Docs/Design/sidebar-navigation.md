# 侧边栏导航设计规范

## 概述

侧边栏导航采用可调节宽度的垂直布局，支持收缩/展开状态，参考 copy-creator 的现代化设计风格。

## 布局规范

### 尺寸
- **默认宽度**: 200px
- **最小宽度**: 60px
- **最大宽度**: 200px
- **收缩阈值**: 80px（低于此宽度自动收缩）
- **高度**: 100vh（全屏高度）

### 结构
```
┌─────────────────────┐
│   Header (Logo)     │  - 品牌标识区
├─────────────────────┤
│                     │
│   Navigation Items  │  - 主导航项
│                     │
│                     │
├─────────────────────┤
│   Footer Actions    │  - 底部操作（设置、主题等）
└─────────────────────┘
```

## 颜色规范

### 浅色主题
- **背景色**: `rgba(242, 242, 247, 0.88)` + 毛玻璃效果
- **边框色**: `rgba(0, 0, 0, 0.06)` 右边框 0.5px
- **导航项默认颜色**: `rgba(60, 60, 67, 0.5)`
- **导航项悬停**:
  - 背景: `rgba(0, 0, 0, 0.04)`
  - 文字: `rgba(60, 60, 67, 0.85)`
- **导航项激活**:
  - 背景: `transparent`
  - 文字: `rgba(60, 60, 67, 0.9)`
  - 图标背景: `rgba(51, 51, 51, 0.85)`
  - 图标颜色: `#FFFFFF`

### 深色主题
- **背景色**: `rgba(30, 30, 30, 0.78)` + 毛玻璃效果
- **边框色**: `rgba(255, 255, 255, 0.06)`
- **导航项默认颜色**: `rgba(255, 255, 255, 0.4)`
- **导航项悬停**:
  - 背景: `rgba(255, 255, 255, 0.06)`
  - 文字: `rgba(255, 255, 255, 0.8)`
- **导航项激活**:
  - 背景: `transparent`
  - 文字: `rgba(255, 255, 255, 0.9)`
  - 图标背景: `rgba(255, 255, 255, 0.88)`
  - 图标颜色: `#333333`

## 组件规范

### Header（顶部品牌区）
- **内边距**: `14px 8px 6px 18px`
- **Logo 尺寸**: 28x28px
- **Logo 圆角**: 8px
- **品牌文字**:
  - 字体大小: 11px
  - 字重: 300 (Light)
  - 行高: 1.15
  - 透明度: 0.65
- **收缩状态**: Logo 居中，品牌文字透明度为 0

### Navigation Item（导航项）
- **内边距**: `9px 10px`
- **间距**: 10px（项之间）
- **圆角**: 8px
- **图标容器**:
  - 尺寸: 28x28px
  - 圆角: 8px
  - 背景色（浅色）: `#FFFFFF`
  - 背景色（深色）: `rgba(255, 255, 255, 0.08)`
- **图标**:
  - 尺寸: 16x16px
  - 描边宽度: 1.8px
- **文字**:
  - 字体大小: 13px
  - 字重: 300 (Light)
  - 字间距: -0.05px
- **过渡动画**: 0.15s ease
- **交互**:
  - 悬停: 背景色变化 + 文字颜色变化
  - 点击: `transform: scale(0.98)`
  - 激活: 图标背景变深色，图标变白色

### Footer（底部操作区）
- **位置**: 固定在底部
- **内边距**: `8px 10px 10px`
- **顶部边框**: 0.5px solid separator
- **相对偏移**: `top: -14px`（视觉调整）
- **项目间距**: 2px

#### Footer Item
- **内边距**: `6px 10px`
- **圆角**: 6px
- **图标容器**:
  - 尺寸: 26x26px
  - 圆角: 7px
  - 背景色（浅色）: `rgba(0, 0, 0, 0.05)`
  - 背景色（深色）: `rgba(255, 255, 255, 0.08)`
- **图标**:
  - 尺寸: 14x14px
  - 描边宽度: 1.8px
- **文字**:
  - 字体大小: 11.5px
  - 字重: 300 (Light)

### Resize Handle（拖拽调整）
- **位置**: 右边缘 -6px
- **宽度**: 12px
- **指示器**:
  - 宽度: 2px
  - 位置: 右侧 5px
  - 圆角: 1px
  - 默认: 透明
  - 悬停（浅色）: `rgba(51, 51, 51, 0.12)`
  - 悬停（深色）: `rgba(255, 255, 255, 0.1)`
- **过渡**: 0.2s ease

## 收缩状态

当侧边栏宽度 ≤ 80px 时：

1. **Header**:
   - Logo 居中对齐
   - 品牌文字隐藏（透明度 0，max-width 0）
   - 内边距: `14px 0 6px`

2. **Navigation Items**:
   - 项目居中对齐
   - 文字隐藏（透明度 0，max-width 0）
   - 内边距: `9px 0`
   - 只显示图标

3. **Footer Items**:
   - 项目居中对齐
   - 文字隐藏
   - 内边距: `6px 0`

## 动画效果

### 宽度调整动画
- **触发**: 拖拽时实时调整
- **过渡**: 无（实时）
- **释放**: 判断宽度是否超过阈值，决定收缩/展开

### 文字淡入淡出
- **属性**: opacity, max-width
- **时长**: 0.2s ease
- **时机**: 收缩/展开时同步

### 图标背景变化
- **属性**: background, color
- **时长**: 0.2s ease
- **时机**: 悬停、激活状态切换

## 毛玻璃效果

### 浅色主题
- **filter**: `blur(40px) saturate(180%)`
- **-webkit-backdrop-filter**: `blur(40px) saturate(180%)`

### 深色主题
- **filter**: `blur(40px) saturate(180%)`
- **-webkit-backdrop-filter**: `blur(40px) saturate(180%)`

## WPF 实现要点

### XAML 结构
```xml
<Border Background="{透明或半透明背景}"
        BorderBrush="{边框颜色}"
        BorderThickness="0,0,0.5,0"
        Effect="{毛玻璃效果}">
    
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/> <!-- Header -->
            <RowDefinition Height="*"/>    <!-- Navigation -->
            <RowDefinition Height="Auto"/> <!-- Footer -->
        </Grid.RowDefinitions>
        
        <!-- Header -->
        <StackPanel Grid.Row="0"/>
        
        <!-- Navigation Items -->
        <ScrollViewer Grid.Row="1">
            <ItemsControl ItemsSource="{Binding NavItems}"/>
        </ScrollViewer>
        
        <!-- Footer -->
        <StackPanel Grid.Row="2"/>
        
        <!-- Resize Handle -->
        <Border HorizontalAlignment="Right" Width="12" Cursor="SizeWE"/>
    </Grid>
</Border>
```

### 关键属性
- 使用 `Thumb` 或 `Border` + `MouseDown/Move/Up` 实现拖拽
- 使用 `DoubleAnimation` 实现平滑过渡
- 使用 `VisualStateManager` 管理收缩/展开状态
- 使用 `DataTrigger` 响应宽度变化

## 无障碍支持

- 所有导航项支持键盘导航（Tab/Enter）
- 提供 Tooltip 显示完整文字（收缩状态）
- 支持高对比度模式
- 图标使用语义化 SVG 路径

# 卡片组件设计规范

## 概述

卡片是承载内容的基础容器，采用毛玻璃效果、微妙阴影和流畅动画，营造现代、层次分明的视觉体验。

## 基础卡片样式

### 尺寸规范
- **最小宽度**: 240px
- **最小高度**: 80px
- **内边距**: 16-20px
- **外边距**: 8-16px（卡片之间）

### 视觉样式（浅色主题）
- **背景色**: `rgba(255, 255, 255, 0.7)` 或 `rgba(255, 255, 255, 0.78)`
- **边框**: 1px solid `rgba(0, 0, 0, 0.04)`
- **圆角**: 16px
- **内阴影**: `0 0.5px 0 0 rgba(255, 255, 255, 0.35) inset`
- **外阴影**: 无（默认）
- **毛玻璃**: `backdrop-filter: blur(20px)`

### 视觉样式（深色主题）
- **背景色**: `rgba(255, 255, 255, 0.05)`
- **边框**: 1px solid `rgba(255, 255, 255, 0.06)`
- **内阴影**: `0 0.5px 0 0 rgba(255, 255, 255, 0.05) inset`

## 交互卡片（Notification Card）

### 结构
```
┌──────────────────────────────────────┐
│ │  Title                       [×][✎]│
│ │                                     │
│ │  Body content...                   │
│ │  Multiple lines support            │
│ │                                     │
└──────────────────────────────────────┘
  └─ Color bar (3px, left side)
```

### 样式规范

#### 尺寸
- **宽度**: 100%（容器宽度）
- **最小高度**: 100px
- **圆角**: 16px
- **内边距**: 见下方详细说明

#### 视觉元素

##### 色条（Color Bar）
- **宽度**: 1.5px 或 3px
- **位置**: 左侧内边距 8px
- **高度**: 内容区高度 - 20px（上下各 10px margin）
- **圆角**: 1px
- **颜色**: 动态（根据卡片类型）
  - Info: `#32A6FF`
  - Success: `#34C759`
  - Warning: `#FF9500`
  - Error: `#FF3B30`
  - Default: `#007AFF`
- **阴影**: `0 0 3px color-mix(in srgb, var(--color) 20%, transparent)`
- **悬停**: `transform: translateX(2px)` + 阴影增强

##### 标题区（Title）
- **内边距**: `0.65rem 0.5rem 0.4rem 1rem`（上 右 下 左）
- **字体大小**: 12px
- **字重**: 500 (Medium)
- **颜色**: 继承色条颜色
- **布局**: Flex，左右对齐
- **过渡**: `transform 300ms ease`
- **悬停**: `transform: translateX(0.15rem)`

##### 内容区（Body）
- **内边距**: `0 1rem 0.65rem`（上 右 下 左）
- **字体大小**: 14px
- **行高**: 1.5
- **最小高度**: `calc(2 * 1.5 * 14px)`（两行文字）
- **文字颜色**: 主要文字颜色
- **文字断行**: `word-break: break-all`
- **过渡**: `transform 300ms ease`
- **悬停**: `transform: translateX(0.25rem)`

##### 操作按钮
- **位置**: 标题区右侧
- **尺寸**: 28x28px
- **默认透明度**: 0
- **悬停时透明度**: 0.5（容器悬停时显示）
- **按钮悬停透明度**: 1
- **图标尺寸**: 15x15px
- **间距**: -4px（重叠优化）

### 交互状态

#### 默认状态
- 无外阴影
- 色条有微弱阴影
- 操作按钮隐藏

#### Hover（悬停）
- **外阴影**: 
  - 浅色: `0 8px 30px rgba(0, 0, 0, 0.08), 0 0.5px 0 0 rgba(255,255,255,0.5) inset`
  - 深色: `0 8px 30px rgba(0, 0, 0, 0.35), 0 0.5px 0 0 rgba(255,255,255,0.08) inset`
- **边框色**: 
  - 浅色: `rgba(0, 0, 0, 0.1)`
  - 深色: `rgba(255, 255, 255, 0.12)`
- **色条**: 
  - 向右移动 2px
  - 阴影增强: `0 0 12px color-mix(in srgb, var(--color) 50%, transparent)`
- **标题**: 向右移动 0.15rem
- **内容**: 向右移动 0.25rem
- **操作按钮**: 透明度 0.5，显示

#### Pressed（按下）
- 无缩放效果（保持稳定）
- 可选: 微弱的透明度变化（0.95）

#### Skeleton（骨架屏）
- **指针**: default
- **事件**: none
- **动画**: 无
- **阴影**: 无
- **色条**: 灰色，无悬停效果

### 进入动画
```css
@keyframes cardEnter {
  from {
    opacity: 0;
    transform: translateY(12px) scale(0.97);
  }
  to {
    opacity: 1;
    transform: translateY(0) scale(1);
  }
}
```
- **时长**: 0.45s
- **缓动**: `cubic-bezier(0.22, 1, 0.36, 1)`
- **延迟**: `calc(var(--enter-delay, 0) * 55ms)`（堆叠动画）

## 设置卡片（Settings Card）

### 样式规范
- **背景色（浅色）**: `#FF15171A`
- **背景色（深色）**: `#FF1A1C20`
- **边框**: 1px solid separator
- **圆角**: 8px
- **内边距**: 18px
- **外边距**: 0 0 16px 0

### 内容布局

#### Grid 布局
```
┌────────────┬──────────┐
│ Label      │ Value    │
├────────────┼──────────┤
│ Label      │ Value    │
└────────────┴──────────┘
```

#### 元素样式

##### Label（标签）
- **字体大小**: 12px
- **颜色**: 次要文字颜色
- **垂直对齐**: Center
- **外边距**: `0 18px 10px 0`（最后一行无下边距）

##### Value（值）
- **字体大小**: 12px 或 18px（重要信息）
- **颜色**: 主要文字颜色
- **垂直对齐**: Center
- **文字省略**: CharacterEllipsis

## WPF 实现要点

### 基础卡片样式
```xml
<Style x:Key="CardStyle" TargetType="Border">
    <Setter Property="Background" Value="{StaticResource CardBackgroundBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource CardBorderBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="CornerRadius" Value="16"/>
    <Setter Property="Padding" Value="16"/>
</Style>
```

## 无障碍支持

### 键盘导航
- Tab 键导航到卡片
- Enter/Space 激活卡片

### 屏幕阅读器
- 卡片类型声明（信息、警告、错误）
- 状态变化通知

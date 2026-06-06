# 按钮交互设计规范

## 概述

按钮设计遵循现代化、简洁的原则，提供清晰的视觉反馈和流畅的交互体验。

## 按钮类型

### 1. Primary Button（主要按钮）
用于主要操作（如保存、确认、提交）。

#### 样式规范
- **背景色**: `#007AFF`（蓝色）或 `rgba(51, 51, 51, 0.85)`（深灰）
- **文字颜色**: `#FFFFFF`
- **圆角**: 10px
- **内边距**: 8px 18px
- **字体大小**: 12px
- **字重**: 600 (Semibold)
- **最小宽度**: 86px
- **高度**: 30px

#### 交互状态
- **默认**: 背景色 + 无阴影
- **悬停**:
  - `transform: translateY(-1px)`
  - 阴影: `0 4px 12px rgba(0, 122, 255, 0.3)`
  - 过渡: 0.2s cubic-bezier(0.83, 0, 0.17, 1)
- **按下**:
  - `transform: scale(0.96)`
  - 持续时间: 0.1s
- **禁用**:
  - 透明度: 0.4
  - 鼠标: not-allowed

### 2. Secondary Button（次要按钮）
用于次要操作（如取消、返回）。

#### 样式规范
- **背景色（浅色）**: `rgba(0, 0, 0, 0.05)`
- **背景色（深色）**: `rgba(255, 255, 255, 0.08)`
- **文字颜色**: 继承次要文字颜色
- **圆角**: 10px
- **内边距**: 8px 18px
- **字体大小**: 12px
- **字重**: 500 (Medium)

#### 交互状态
- **默认**: 背景色
- **悬停**:
  - 背景色（浅色）: `rgba(0, 0, 0, 0.08)`
  - 背景色（深色）: `rgba(255, 255, 255, 0.12)`
- **按下**:
  - `transform: scale(0.96)`
- **禁用**:
  - 透明度: 0.3

### 3. Icon Button（图标按钮）
用于工具栏、卡片操作等。

#### 样式规范
- **尺寸**: 28x28px
- **圆角**: 50%（圆形）或 6px（圆角矩形）
- **背景色**: 透明或半透明
- **图标尺寸**: 14-16px
- **描边宽度**: 1.8-2px

#### 交互状态
- **默认**:
  - 透明度: 0.5-0.6
  - 背景: 透明
- **悬停**:
  - 透明度: 1
  - 背景（浅色）: `rgba(0, 0, 0, 0.04)`
  - 背景（深色）: `rgba(255, 255, 255, 0.06)`
  - `transform: scale(1.1)`（仅关闭按钮）
- **按下**:
  - `transform: scale(0.95)`

#### 特殊类型：关闭按钮
- **默认背景（浅色）**: `rgba(0, 0, 0, 0.05)`
- **默认背景（深色）**: `rgba(255, 255, 255, 0.06)`
- **悬停背景**: `rgba(255, 59, 48, 0.12)` 或 `rgba(255, 59, 48, 0.15)`
- **悬停颜色**: `#FF3B30`（浅色）/ `#FF453A`（深色）

### 4. Tool Button（工具按钮）
用于工具栏中的常规操作。

#### 样式规范
- **圆角**: 8px
- **内边距**: 8px 12px
- **背景色（浅色）**: `rgba(0, 0, 0, 0.06)`
- **背景色（深色）**: `rgba(255, 255, 255, 0.08)`
- **文字颜色**: 次要颜色

#### 交互状态
- **悬停**:
  - 背景色（浅色）: `rgba(0, 0, 0, 0.1)`
  - 背景色（深色）: `rgba(255, 255, 255, 0.14)`
  - 文字颜色变深
- **激活**:
  - 背景色（浅色）: `rgba(0, 0, 0, 0.08)`
  - 背景色（深色）: `rgba(255, 255, 255, 0.12)`
- **按下**:
  - `transform: scale(0.98)`

### 5. Chip Button（标签按钮）
用于分类、过滤器等。

#### 样式规范
- **圆角**: 7px
- **内边距**: 5px 14px
- **边框**: 0.5px solid separator
- **背景色（浅色）**: `#FAFAFFAF`
- **背景色（深色）**: `rgba(255, 255, 255, 0.05)`
- **字体大小**: 12px
- **字重**: 500 (Medium)

#### 交互状态
- **默认**:
  - 文字颜色: 次要颜色
  - 背景: 半透明
- **悬停**:
  - 背景色（浅色）: `rgba(0, 0, 0, 0.08)`
  - 边框色: `rgba(0, 0, 0, 0.1)`
- **激活**:
  - 背景色: `#333333`
  - 文字颜色: `#FFFFFF`
  - 边框色: `#333333`
  - 阴影: `0 2px 8px rgba(0, 0, 0, 0.12)`
- **激活（深色主题）**:
  - 背景色: `rgba(255, 255, 255, 0.18)`
  - 文字颜色: `#FFFFFF`
  - 边框色: `rgba(255, 255, 255, 0.25)`
  - 阴影: `0 0 0 1px rgba(255, 255, 255, 0.1)`
- **按下**:
  - `transform: scale(0.95)`

## 通用交互规范

### 动画时长
- **快速**: 0.15s（悬停、按下）
- **标准**: 0.2s（大部分状态变化）
- **慢速**: 0.3s（复杂动画）
- **弹性**: 0.4s cubic-bezier(0.34, 1.56, 0.64, 1)（进入动画）

### 缓动函数
- **ease**: 默认
- **cubic-bezier(0.83, 0, 0.17, 1)**: 主要按钮悬停
- **cubic-bezier(0.22, 1, 0.36, 1)**: 卡片动画

### 按下反馈
所有可点击按钮在按下时应用：
```css
transform: scale(0.95-0.98);
```
持续时间约 0.1s。

### 焦点状态
- **键盘焦点**: 2px 实线边框，使用 accent 颜色
- **焦点环偏移**: 2px
- **过渡**: 0.15s ease

## 按钮尺寸规范

### 高度
- **Small**: 26-28px
- **Default**: 30-36px
- **Large**: 40-44px

### 最小点击区域
- **触控设备**: 44x44px
- **桌面设备**: 28x28px

### 内边距
- **X轴（水平）**: 12-18px（根据尺寸）
- **Y轴（垂直）**: 6-10px（根据尺寸）

## 按钮状态指示

### Loading（加载中）
- 显示 Spinner（旋转加载指示器）
- 按钮文字透明度: 0
- 禁用点击
- Spinner 尺寸: 14-16px
- 动画: 匀速旋转 1s

### Success（成功）
- 背景色变为绿色: `#34C759`
- 显示勾选图标 200ms
- 2秒后恢复默认状态

### Error（错误）
- 背景色变为红色: `#FF3B30` / `#FF453A`
- 抖动动画
- 2秒后恢复默认状态

## WPF 实现要点

### Button 样式模板
```xml
<Style x:Key="PrimaryButtonStyle" TargetType="Button">
    <Setter Property="Background" Value="#007AFF"/>
    <Setter Property="Foreground" Value="White"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="Padding" Value="18,8"/>
    <Setter Property="FontSize" Value="12"/>
    <Setter Property="FontWeight" Value="SemiBold"/>
    <Setter Property="MinWidth" Value="86"/>
    <Setter Property="Height" Value="30"/>
    <Setter Property="Cursor" Value="Hand"/>
    
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="Button">
                <Border x:Name="border"
                        Background="{TemplateBinding Background}"
                        CornerRadius="10"
                        BorderThickness="0">
                    <Border.RenderTransform>
                        <ScaleTransform x:Name="scaleTransform" ScaleX="1" ScaleY="1"/>
                    </Border.RenderTransform>
                    
                    <ContentPresenter HorizontalAlignment="Center"
                                    VerticalAlignment="Center"/>
                </Border>
                
                <ControlTemplate.Triggers>
                    <!-- Hover State -->
                    <Trigger Property="IsMouseOver" Value="True">
                        <Trigger.EnterActions>
                            <BeginStoryboard>
                                <Storyboard>
                                    <DoubleAnimation Storyboard.TargetName="border"
                                                   Storyboard.TargetProperty="(RenderTransform).(TranslateTransform.Y)"
                                                   To="-1"
                                                   Duration="0:0:0.2"/>
                                </Storyboard>
                            </BeginStoryboard>
                        </Trigger.EnterActions>
                    </Trigger>
                    
                    <!-- Pressed State -->
                    <Trigger Property="IsPressed" Value="True">
                        <Setter TargetName="scaleTransform" Property="ScaleX" Value="0.96"/>
                        <Setter TargetName="scaleTransform" Property="ScaleY" Value="0.96"/>
                    </Trigger>
                    
                    <!-- Disabled State -->
                    <Trigger Property="IsEnabled" Value="False">
                        <Setter Property="Opacity" Value="0.4"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

### 关键技术
1. **ControlTemplate**: 自定义按钮外观
2. **Storyboard**: 实现动画效果
3. **Trigger**: 响应状态变化
4. **RenderTransform**: 应用变换效果
5. **DropShadowEffect**: 添加阴影（性能敏感，谨慎使用）

### 阴影实现
在 WPF 中，阴影可以使用：
- `Effect` 属性 + `DropShadowEffect`（实时渲染，性能开销大）
- 预渲染的半透明 Border（性能更好）
- 使用 BlurEffect 的多层 Border 模拟

推荐使用预渲染方案或仅在关键按钮上使用 Effect。

## 无障碍支持

### 键盘导航
- 支持 Tab 键导航
- 支持 Enter/Space 触发
- 焦点状态清晰可见

### 屏幕阅读器
- 提供 `AutomationProperties.Name`
- 提供 `AutomationProperties.HelpText`
- 状态变化时发出通知

### 高对比度
- 在高对比度模式下使用系统颜色
- 保持足够的对比度（WCAG AA: 4.5:1）

## 响应式设计

### 触控优化
- 增大按钮尺寸（至少 44x44px）
- 增加按钮间距（至少 8px）
- 按下反馈更明显（scale(0.92)）

### 小屏幕适配
- 使用 `SizeToContent` 或相对尺寸
- 考虑使用图标替代文字
- 堆叠布局替代水平排列

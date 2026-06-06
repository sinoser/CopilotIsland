# 输入组件设计规范

## 概述

输入组件遵循现代化、简洁的设计原则，提供清晰的视觉反馈和良好的用户体验。

## 1. TextBox（文本输入框）

### 样式规范

#### 尺寸
- **默认高度**: 36px
- **大尺寸**: 44px
- **小尺寸**: 30px
- **最小宽度**: 120px

#### 视觉样式（浅色主题）
- **背景色**: `rgba(0, 0, 0, 0.04)`
- **边框**: 1px solid `rgba(0, 0, 0, 0.08)`
- **圆角**: 10px
- **内边距**: 0 12px
- **字体大小**: 13-14px
- **文字颜色**: 主要文字颜色
- **占位符颜色**: 次要文字颜色
- **内阴影**: `0 0.5px 0 0 rgba(255,255,255,0.25) inset`

#### 视觉样式（深色主题）
- **背景色**: `rgba(255, 255, 255, 0.06)`
- **边框**: 1px solid `rgba(255, 255, 255, 0.06)`
- **内阴影**: `0 0.5px 0 0 rgba(255,255,255,0.03) inset`

### 交互状态

#### Focus（聚焦）
- **边框色（浅色）**: `rgba(0, 0, 0, 0.25)`
- **边框色（深色）**: `rgba(255, 255, 255, 0.4)`
- **背景色（浅色）**: `rgba(0, 0, 0, 0.02)`
- **背景色（深色）**: `rgba(255, 255, 255, 0.04)`
- **光标颜色**: Accent 颜色（#007AFF）
- **过渡**: 0.2s ease

#### Hover（悬停）
- **边框色**: 略微加深
- **过渡**: 0.15s ease

#### Disabled（禁用）
- **透明度**: 0.5
- **光标**: not-allowed
- **背景色**: 保持但更淡

#### Error（错误）
- **边框色**: `#FF3B30` 或 `#FF453A`
- **边框宽度**: 1px
- **外阴影**: `0 0 0 3px rgba(255, 59, 48, 0.12)`（浅色）
- **外阴影**: `0 0 0 3px rgba(255, 59, 48, 0.2)`（深色）

## 2. TextArea（多行文本框）

### 样式规范

#### 尺寸
- **最小高度**: 100px
- **最大高度**: 无限制或 400px
- **内边距**: 10px 12px

#### 视觉样式
- 继承 TextBox 的基础样式
- **行高**: 1.5
- **滚动条**: 自定义样式

### 调整大小
- **resize**: vertical（仅垂直调整）
- **最小高度**: 60px
- **拖拽手柄**: 右下角，subtle 样式

## 3. Search Input（搜索框）

### 样式规范

#### 结构
```
┌─────────────────────────────┐
│ [🔍] Search...         [×] │
└─────────────────────────────┘
```

#### 尺寸
- **高度**: 36px
- **圆角**: 10px

#### 视觉样式
- **背景色（浅色）**: `rgba(255, 255, 255, 0.78)`
- **背景色（深色）**: `rgba(255, 255, 255, 0.05)`
- **边框**: 1px solid separator
- **内阴影**: 同 TextBox

#### 组件元素

##### 搜索图标
- **位置**: 左侧
- **尺寸**: 14x14px
- **容器**: 36x36px
- **颜色**: 次要文字颜色
- **点击**: 可选（提交搜索）

##### 清除按钮
- **位置**: 右侧
- **尺寸**: 14x14px
- **容器**: 36x36px
- **显示**: 仅当有内容时
- **动画**: 淡入淡出 0.15s
- **悬停**: 放大 1.1x

## 4. ComboBox / Select（下拉选择框）

### 样式规范

#### Trigger（触发器）
- **高度**: 30px（小）/ 36px（默认）
- **圆角**: 8px（小）/ 10px（默认）
- **内边距**: 0 8px 0 10px
- **背景色**: 同 TextBox
- **边框**: 1px solid separator

#### 下拉箭头
- **位置**: 右侧
- **尺寸**: 12x12px
- **颜色**: 次要文字颜色
- **旋转**: 180deg（展开状态）
- **过渡**: 0.2s ease

### 交互状态

#### Open（展开）
- **边框色**: Accent 颜色
- **背景色**: Focus 背景色
- **箭头**: 旋转 180deg

#### Hover
- **边框色**: 略微加深

### Dropdown（下拉面板）

#### 样式
- **背景色（浅色）**: `#FFFFFF`
- **背景色（深色）**: `#2C2C2E`
- **边框**: 1px solid separator
- **圆角**: 10px
- **阴影（浅色）**: `0 4px 20px rgba(0, 0, 0, 0.12), 0 0 0 0.5px rgba(0, 0, 0, 0.04)`
- **阴影（深色）**: `0 4px 24px rgba(0, 0, 0, 0.5), 0 0 0 0.5px rgba(255, 255, 255, 0.06)`
- **内边距**: 3px
- **最大高度**: 200px
- **滚动**: 自定义滚动条

#### 动画
```css
@keyframes dropdown-in {
  from {
    opacity: 0;
    transform: translateY(-4px) scale(0.97);
  }
  to {
    opacity: 1;
    transform: translateY(0) scale(1);
  }
}
```
- **时长**: 0.18s ease-out

#### Option（选项）
- **高度**: 自适应（至少 32px）
- **内边距**: 7px 10px
- **圆角**: 7px
- **字体大小**: 12-13px
- **悬停背景**: `rgba(0, 0, 0, 0.05)` / `rgba(255, 255, 255, 0.08)`
- **选中背景**: `rgba(0, 122, 255, 0.1)`
- **选中图标**: 勾选图标，Accent 颜色，右侧对齐

## 5. CheckBox（复选框）

### 样式规范

#### 尺寸
- **框体**: 18x18px（默认）/ 16x16px（小）
- **圆角**: 4px
- **勾选图标**: 10-12px
- **标签间距**: 8px

#### 视觉样式（未选中）
- **背景色**: 透明或 `rgba(0, 0, 0, 0.04)`
- **边框**: 2px solid `rgba(0, 0, 0, 0.2)`
- **边框色（深色）**: `rgba(255, 255, 255, 0.3)`

#### 视觉样式（选中）
- **背景色**: Accent 颜色（#007AFF）
- **边框色**: Accent 颜色
- **图标颜色**: 白色
- **图标**: ✓（对勾）

### 交互状态

#### Hover
- **边框色**: 加深
- **比例**: scale(1.05)
- **过渡**: 0.15s ease

#### Pressed
- **比例**: scale(0.95)

#### Checked
- **动画**: 勾选图标从 scale(0) 到 scale(1)，带弹性效果
- **时长**: 0.3s cubic-bezier(0.34, 1.56, 0.64, 1)

#### Indeterminate（不定状态）
- **图标**: －（横线）
- **背景色**: Accent 颜色

## 6. Radio Button（单选按钮）

### 样式规范

#### 尺寸
- **外圈**: 18x18px
- **内圈**: 8x8px（选中时）
- **圆角**: 50%（圆形）

#### 视觉样式（未选中）
- **外圈**: 2px solid `rgba(0, 0, 0, 0.2)`
- **内部**: 透明

#### 视觉样式（选中）
- **外圈**: 2px solid Accent 颜色
- **内圈**: Accent 颜色填充
- **动画**: 内圈从 scale(0) 到 scale(1)

### 交互状态
- **Hover**: 外圈颜色加深，scale(1.05)
- **Pressed**: scale(0.95)
- **过渡**: 0.2s ease

## 7. Toggle Switch（开关）

### 样式规范

#### 尺寸
- **轨道宽度**: 42px
- **轨道高度**: 24px
- **圆点直径**: 20px
- **圆角**: 12px（轨道）

#### 视觉样式（关闭）
- **轨道背景（浅色）**: `rgba(0, 0, 0, 0.1)`
- **轨道背景（深色）**: `rgba(255, 255, 255, 0.2)`
- **圆点位置**: 左侧（2px 偏移）
- **圆点颜色**: 白色

#### 视觉样式（开启）
- **轨道背景**: Accent 颜色
- **圆点位置**: 右侧（42px - 20px - 2px）
- **圆点颜色**: 白色

### 交互状态

#### Hover
- **轨道**: 略微变亮/变暗
- **圆点**: scale(1.05)

#### Pressed
- **圆点**: scale(0.95)

#### 过渡
- **圆点位置**: 0.25s cubic-bezier(0.4, 0, 0.2, 1)
- **背景色**: 0.2s ease

## 8. Slider（滑块）

### 样式规范

#### 轨道（Track）
- **高度**: 4px
- **圆角**: 2px
- **背景色（未填充）**: `rgba(0, 0, 0, 0.1)` / `rgba(255, 255, 255, 0.2)`
- **背景色（已填充）**: Accent 颜色

#### 滑块（Thumb）
- **直径**: 18px
- **圆角**: 50%
- **背景色**: 白色
- **阴影**: `0 2px 4px rgba(0, 0, 0, 0.15)`
- **边框**: 2px solid Accent 颜色（可选）

### 交互状态

#### Hover
- **Thumb**: scale(1.15)
- **阴影**: `0 4px 8px rgba(0, 0, 0, 0.2)`

#### Pressed
- **Thumb**: scale(1.25)
- **阴影**: `0 4px 12px rgba(0, 0, 0, 0.25)`

#### Disabled
- **透明度**: 0.4
- **Thumb**: 灰色

## WPF 实现要点

### TextBox 样式模板
```xml
<Style x:Key="ModernTextBoxStyle" TargetType="TextBox">
    <Setter Property="Background" Value="{StaticResource InputBackgroundBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource SeparatorBrush}"/>
    <Setter Property="BorderThickness" Value="1"/>
    <Setter Property="Padding" Value="12,0"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="Height" Value="36"/>
    
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="TextBox">
                <Border x:Name="border"
                        Background="{TemplateBinding Background}"
                        BorderBrush="{TemplateBinding BorderBrush}"
                        BorderThickness="{TemplateBinding BorderThickness}"
                        CornerRadius="10">
                    
                    <ScrollViewer x:Name="PART_ContentHost"
                                Focusable="false"
                                HorizontalScrollBarVisibility="Hidden"
                                VerticalScrollBarVisibility="Hidden"/>
                </Border>
                
                <ControlTemplate.Triggers>
                    <Trigger Property="IsKeyboardFocused" Value="True">
                        <Setter TargetName="border" Property="BorderBrush" Value="{StaticResource FocusBorderBrush}"/>
                        <Setter TargetName="border" Property="Background" Value="{StaticResource InputFocusBackgroundBrush}"/>
                    </Trigger>
                    
                    <Trigger Property="IsMouseOver" Value="True">
                        <Setter TargetName="border" Property="BorderBrush" Value="{StaticResource HoverBorderBrush}"/>
                    </Trigger>
                    
                    <Trigger Property="IsEnabled" Value="False">
                        <Setter Property="Opacity" Value="0.5"/>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

### ComboBox 样式模板
```xml
<Style x:Key="ModernComboBoxStyle" TargetType="ComboBox">
    <!-- Similar structure to TextBox -->
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="ComboBox">
                <Grid>
                    <!-- Toggle Button -->
                    <ToggleButton x:Name="toggleButton"
                                BorderThickness="1"
                                Background="{TemplateBinding Background}"
                                IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}"/>
                    
                    <!-- Content Presenter -->
                    <ContentPresenter x:Name="contentPresenter"
                                    Margin="10,0,30,0"
                                    Content="{TemplateBinding SelectionBoxItem}"/>
                    
                    <!-- Arrow Icon -->
                    <Path x:Name="arrow"
                        HorizontalAlignment="Right"
                        Margin="0,0,10,0"
                        Data="M 0 0 L 4 4 L 8 0"
                        Stroke="{StaticResource TextSecondaryBrush}"
                        StrokeThickness="1.5"/>
                    
                    <!-- Popup -->
                    <Popup x:Name="PART_Popup"
                        IsOpen="{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}}"
                        Placement="Bottom"
                        AllowsTransparency="True">
                        <Border Background="{StaticResource DropdownBackgroundBrush}"
                                BorderBrush="{StaticResource SeparatorBrush}"
                                BorderThickness="1"
                                CornerRadius="10">
                            <ScrollViewer MaxHeight="200">
                                <ItemsPresenter/>
                            </ScrollViewer>
                        </Border>
                    </Popup>
                </Grid>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

### CheckBox 样式模板
```xml
<Style x:Key="ModernCheckBoxStyle" TargetType="CheckBox">
    <Setter Property="Template">
        <Setter.Value>
            <ControlTemplate TargetType="CheckBox">
                <StackPanel Orientation="Horizontal">
                    <!-- Check Box -->
                    <Border x:Name="checkBorder"
                            Width="18" Height="18"
                            BorderThickness="2"
                            BorderBrush="{StaticResource CheckBoxBorderBrush}"
                            Background="Transparent"
                            CornerRadius="4">
                        
                        <!-- Check Mark -->
                        <Path x:Name="checkMark"
                            Data="M 2 8 L 6 12 L 14 4"
                            Stroke="White"
                            StrokeThickness="2"
                            Visibility="Collapsed"
                            RenderTransformOrigin="0.5,0.5">
                            <Path.RenderTransform>
                                <ScaleTransform x:Name="checkScale" ScaleX="0" ScaleY="0"/>
                            </Path.RenderTransform>
                        </Path>
                    </Border>
                    
                    <!-- Label -->
                    <ContentPresenter Margin="8,0,0,0"
                                    VerticalAlignment="Center"/>
                </StackPanel>
                
                <ControlTemplate.Triggers>
                    <Trigger Property="IsChecked" Value="True">
                        <Setter TargetName="checkBorder" Property="Background" Value="{StaticResource AccentBrush}"/>
                        <Setter TargetName="checkBorder" Property="BorderBrush" Value="{StaticResource AccentBrush}"/>
                        <Setter TargetName="checkMark" Property="Visibility" Value="Visible"/>
                        
                        <Trigger.EnterActions>
                            <BeginStoryboard>
                                <Storyboard>
                                    <DoubleAnimation Storyboard.TargetName="checkScale"
                                                   Storyboard.TargetProperty="ScaleX"
                                                   To="1"
                                                   Duration="0:0:0.3">
                                        <DoubleAnimation.EasingFunction>
                                            <BackEase EasingMode="EaseOut" Amplitude="0.3"/>
                                        </DoubleAnimation.EasingFunction>
                                    </DoubleAnimation>
                                    <DoubleAnimation Storyboard.TargetName="checkScale"
                                                   Storyboard.TargetProperty="ScaleY"
                                                   To="1"
                                                   Duration="0:0:0.3">
                                        <DoubleAnimation.EasingFunction>
                                            <BackEase EasingMode="EaseOut" Amplitude="0.3"/>
                                        </DoubleAnimation.EasingFunction>
                                    </DoubleAnimation>
                                </Storyboard>
                            </BeginStoryboard>
                        </Trigger.EnterActions>
                    </Trigger>
                </ControlTemplate.Triggers>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>
```

## 无障碍支持

### 键盘导航
- Tab: 在输入组件间导航
- Shift+Tab: 反向导航
- Enter: 提交（TextBox）/ 切换（CheckBox）
- Space: 切换（CheckBox、Radio、Toggle）
- Arrow Keys: 调整（Slider）/ 选择（ComboBox）

### 屏幕阅读器
- 提供清晰的标签（Label）
- 使用 `AutomationProperties.Name`
- 状态变化时发出通知
- 错误信息可访问

### 颜色对比度
- 确保文字与背景对比度 ≥ 4.5:1
- 占位符文字对比度 ≥ 3:1
- 错误状态使用图标 + 颜色双重指示

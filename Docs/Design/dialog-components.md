# 对话框与弹窗设计规范

## 概述

对话框和弹窗用于关键操作确认、信息编辑和反馈，采用居中显示、毛玻璃遮罩和弹性进入动画。

## Dialog（模态对话框）

### 遮罩层（Overlay）

#### 样式
- **位置**: fixed，覆盖全屏 (inset: 0)
- **背景色**: `rgba(0, 0, 0, 0.5)`
- **毛玻璃**: `backdrop-filter: blur(8px)`
- **层级**: z-index 1000
- **对齐**: 居中（水平 + 垂直）

#### 进入动画
```css
@keyframes fadeIn {
  from { opacity: 0; }
  to { opacity: 1; }
}
```
- **时长**: 0.2s

#### 交互
- 点击遮罩关闭对话框（可配置）
- ESC 键关闭

### 内容容器（Dialog Content）

#### 尺寸
- **默认宽度**: 300px
- **大尺寸**: 360px
- **最大宽度**: calc(100vw - 40px)
- **内边距**: 20px

#### 视觉样式（浅色主题）
- **背景色**: `rgba(255, 255, 255, 0.92)` + 毛玻璃 blur(24px)
- **圆角**: 16px
- **阴影**: `0 20px 60px rgba(0, 0, 0, 0.25), 0 0 0 0.5px rgba(255, 255, 255, 0.5) inset`

#### 视觉样式（深色主题）
- **背景色**: `rgba(30, 30, 30, 0.92)` + 毛玻璃 blur(24px)
- **阴影**: `0 20px 60px rgba(0, 0, 0, 0.45), 0 0 0 0.5px rgba(255, 255, 255, 0.08) inset`

#### 进入动画
```css
@keyframes windowScaleIn {
  from {
    opacity: 0;
    transform: scale(0.8) translateX(-20px);
  }
  to {
    opacity: 1;
    transform: scale(1) translateX(0);
  }
}
```
- **时长**: 0.35-0.4s
- **缓动**: `cubic-bezier(0.34, 1.56, 0.64, 1)`（弹性）

### 对话框元素

#### 标题（Dialog Title）
- **字体大小**: 17px
- **字重**: 600 (Semibold)
- **颜色**: 主要文字颜色
- **外边距**: `0 0 14px 0`
- **对齐**: 居中

#### 输入框（Dialog Input）
- 继承标准 TextBox 样式
- **高度**: 36px
- **圆角**: 10px
- **下边距**: 10px

#### 文本域（Dialog Textarea）
- **最小高度**: 100px
- **圆角**: 10px
- **内边距**: 10px 12px
- **行高**: 1.5
- **可调整**: 垂直

#### 错误提示
- **错误边框**: `#FF3B30`
- **错误阴影**: `0 0 0 3px rgba(255, 59, 48, 0.12)`
- **错误文字**:
  - 颜色: `#FF3B30`
  - 字体大小: 12px
  - 字重: 500
  - 外边距: `-6px 0 6px 2px`

### 操作按钮区（Dialog Actions）

#### 布局
- **方向**: 水平
- **间距**: 8px
- **对齐**: 右对齐（flex-end）

#### 按钮类型
- **Primary**: 主要操作（确认、保存）
- **Secondary**: 次要操作（取消）
- **Save**: 特殊保存按钮（深灰背景 #333）

详见 [按钮交互规范](./button-interactions.md)

## Window Panel（内联窗口面板）

### 窗口头部（Window Header）

#### 样式
- **内边距**: 12-16px 14-20px
- **底部边框**: 0.5px solid separator
- **背景**: 透明或半透明
- **可拖拽**: 是（drag region）

#### 标题
- **字体大小**: 15-17px
- **字重**: 600 (Semibold)
- **字间距**: -0.3px
- **颜色**: 主要文字颜色

#### 关闭按钮
- **尺寸**: 28x28px
- **圆角**: 50%（圆形）
- **默认背景**: `rgba(0, 0, 0, 0.05)` / `rgba(255, 255, 255, 0.06)`
- **图标尺寸**: 14x14px
- **悬停**:
  - 背景: `rgba(255, 59, 48, 0.12)` / `rgba(255, 59, 48, 0.15)`
  - 颜色: `#FF3B30` / `#FF453A`
  - 缩放: scale(1.1)
- **过渡**: 0.2s cubic-bezier(0.83, 0, 0.17, 1)

### 窗口主体（Window Body）

#### 样式
- **flex**: 1（填充剩余空间）
- **溢出**: 垂直滚动
- **内边距**: 14-16px

#### 滚动条
- **宽度**: 4-6px
- **轨道**: 透明
- **滑块**: `rgba(0, 0, 0, 0.15)` / `rgba(255, 255, 255, 0.2)`
- **圆角**: 2-3px

#### 进入动画
```css
@keyframes pageEnter {
  from { opacity: 0; transform: translateY(8px); }
  to { opacity: 1; transform: translateY(0); }
}
```
- **时长**: 0.28s
- **缓动**: `cubic-bezier(0.22, 1, 0.36, 1)`

## Toast（轻提示）

### 样式规范

#### 容器
- **位置**: 顶部居中或右上角
- **最小宽度**: 240px
- **最大宽度**: 400px
- **圆角**: 12px
- **内边距**: 12px 16px
- **背景**: 毛玻璃半透明
- **阴影**: `0 8px 30px rgba(0, 0, 0, 0.15)`

#### 类型
- **Info**: 蓝色边条
- **Success**: 绿色边条
- **Warning**: 橙色边条
- **Error**: 红色边条

#### 进入/退出动画
- **进入**: 从上滑入 + 淡入，0.3s
- **退出**: 向上滑出 + 淡出，0.25s
- **自动消失**: 3-5秒（可配置）

## WPF 实现要点

### Dialog 实现
```xml
<!-- 使用 Popup 或 自定义 Window -->
<Grid x:Name="DialogOverlay"
      Background="#80000000"
      Visibility="Collapsed">
    
    <!-- Backdrop Blur (使用 BlurEffect 在底层内容上) -->
    
    <!-- Dialog Content -->
    <Border x:Name="DialogContent"
            Width="300"
            Background="{StaticResource DialogBackgroundBrush}"
            CornerRadius="16"
            Padding="20"
            HorizontalAlignment="Center"
            VerticalAlignment="Center"
            RenderTransformOrigin="0.5,0.5">
        
        <Border.Effect>
            <DropShadowEffect ShadowDepth="20" BlurRadius="60" Opacity="0.25" Color="Black"/>
        </Border.Effect>
        
        <Border.RenderTransform>
            <ScaleTransform x:Name="dialogScale" ScaleX="0.8" ScaleY="0.8"/>
        </Border.RenderTransform>
        
        <StackPanel>
            <!-- Title -->
            <TextBlock Text="{Binding Title}"
                     FontSize="17"
                     FontWeight="SemiBold"
                     HorizontalAlignment="Center"
                     Margin="0,0,0,14"/>
            
            <!-- Content -->
            <TextBox Style="{StaticResource DialogInputStyle}"/>
            
            <!-- Actions -->
            <StackPanel Orientation="Horizontal"
                      HorizontalAlignment="Right"
                      Margin="0,10,0,0">
                <Button Content="取消" Style="{StaticResource SecondaryButtonStyle}"/>
                <Button Content="确认" Style="{StaticResource PrimaryButtonStyle}" Margin="8,0,0,0"/>
            </StackPanel>
        </StackPanel>
    </Border>
</Grid>
```

### 进入动画
```xml
<Storyboard x:Key="DialogEnterAnimation">
    <!-- Overlay Fade In -->
    <DoubleAnimation Storyboard.TargetName="DialogOverlay"
                   Storyboard.TargetProperty="Opacity"
                   From="0" To="1"
                   Duration="0:0:0.2"/>
    
    <!-- Dialog Scale + Translate -->
    <DoubleAnimation Storyboard.TargetName="dialogScale"
                   Storyboard.TargetProperty="ScaleX"
                   From="0.8" To="1"
                   Duration="0:0:0.4">
        <DoubleAnimation.EasingFunction>
            <BackEase EasingMode="EaseOut" Amplitude="0.5"/>
        </DoubleAnimation.EasingFunction>
    </DoubleAnimation>
    <DoubleAnimation Storyboard.TargetName="dialogScale"
                   Storyboard.TargetProperty="ScaleY"
                   From="0.8" To="1"
                   Duration="0:0:0.4">
        <DoubleAnimation.EasingFunction>
            <BackEase EasingMode="EaseOut" Amplitude="0.5"/>
        </DoubleAnimation.EasingFunction>
    </DoubleAnimation>
    
    <DoubleAnimation Storyboard.TargetName="DialogContent"
                   Storyboard.TargetProperty="Opacity"
                   From="0" To="1"
                   Duration="0:0:0.3"/>
</Storyboard>
```

### 毛玻璃遮罩
WPF 实现毛玻璃遮罩的方案：
1. **BlurEffect**: 在底层内容应用模糊（性能开销大）
2. **预渲染快照**: 捕获底层内容快照，模糊后作为背景
3. **半透明纯色**: 简化方案，仅用半透明遮罩

推荐方案 3 + 适度透明度，性能与视觉平衡。

## 无障碍支持

### 焦点管理
- 对话框打开时自动聚焦第一个可交互元素
- 焦点限制在对话框内（Focus Trap）
- 关闭后焦点返回触发元素

### 键盘操作
- ESC: 关闭对话框
- Enter: 确认（主要操作）
- Tab: 在元素间循环

### 屏幕阅读器
- 声明对话框角色（role="dialog")
- 提供 aria-label 或 aria-labelledby
- 模态状态声明（aria-modal="true")

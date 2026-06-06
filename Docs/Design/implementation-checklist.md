# UI 重构实施检查清单

## 📋 总体进度追踪

- [ ] Phase 1: 资源准备（预计 1-2 天）
- [ ] Phase 2: 基础组件（预计 3-5 天）
- [ ] Phase 3: 布局组件（预计 2-3 天）
- [ ] Phase 4: 动画优化（预计 1-2 天）
- [ ] Phase 5: 整合测试（预计 1-2 天）

**预计总工期**: 8-13 天

---

## Phase 1: 资源准备 ✅

### 1.1 创建资源文件结构
- [ ] 创建 `Resources/Themes/` 目录
- [ ] 创建 `Resources/Themes/Colors.xaml`
- [ ] 创建 `Resources/Themes/Brushes.xaml`
- [ ] 创建 `Resources/Themes/Typography.xaml`
- [ ] 创建 `Resources/Themes/Geometry.xaml`
- [ ] 创建 `Resources/Themes/Animations.xaml`

### 1.2 定义颜色系统
- [ ] 定义浅色主题颜色（Light.xaml）
  - [ ] 主要颜色（bg-primary, card, text）
  - [ ] 侧边栏颜色（sidebar-bg, border）
  - [ ] 面板颜色（panel-bg, header-bg）
  - [ ] 按钮颜色（tool-btn, close-btn）
  - [ ] 输入颜色（input-bg, focus-bg）
  - [ ] 卡片颜色（card-bg, border）
- [ ] 定义深色主题颜色（Dark.xaml）
  - [ ] 主要颜色
  - [ ] 侧边栏颜色
  - [ ] 面板颜色
  - [ ] 按钮颜色
  - [ ] 输入颜色
  - [ ] 卡片颜色

### 1.3 定义画刷资源
- [ ] 纯色画刷（SolidColorBrush）
- [ ] 半透明画刷（带 Opacity）
- [ ] 渐变画刷（LinearGradientBrush）
- [ ] 主题切换支持（DynamicResource）

### 1.4 定义排版系统
- [ ] 字体家族
  - [ ] DefaultFont: Segoe UI
  - [ ] MonoFont: Cascadia Code / Consolas
  - [ ] BrandFont: Segoe UI Black
- [ ] 字体大小
  - [ ] xs: 10.5, sm: 12, base: 14, md: 15, lg: 17, xl: 20, xxl: 24
- [ ] 字重
  - [ ] Light: 300, Normal: 400, Medium: 500, Semibold: 600, Bold: 700

### 1.5 定义几何资源
- [ ] 圆角半径
  - [ ] Small: 6-8, Default: 8-10, Medium: 10-12, Large: 12-16, XLarge: 16-20, Rounded: 24
- [ ] 间距
  - [ ] xs: 4, sm: 8, md: 12, lg: 16, xl: 20, xxl: 24, xxxl: 32
- [ ] 边框粗细
  - [ ] Thin: 0.5, Default: 1, Medium: 2

### 1.6 实现主题切换
- [ ] 创建主题管理器类（ThemeManager）
- [ ] 实现主题切换方法（SwitchTheme）
- [ ] 保存用户主题偏好
- [ ] 应用启动时加载主题

---

## Phase 2: 基础组件 🔧

### 2.1 按钮样式（Buttons.xaml）
- [ ] Primary Button
  - [ ] 基础样式
  - [ ] Hover 状态（translateY + shadow）
  - [ ] Pressed 状态（scale 0.96）
  - [ ] Disabled 状态（opacity 0.4）
- [ ] Secondary Button
  - [ ] 基础样式
  - [ ] Hover 状态（背景色变化）
  - [ ] Pressed 状态（scale 0.96）
  - [ ] Disabled 状态
- [ ] Icon Button
  - [ ] 圆形样式（28x28px）
  - [ ] Hover 状态（opacity + scale）
  - [ ] 图标尺寸（14-16px）
- [ ] Close Button（特殊图标按钮）
  - [ ] 默认样式
  - [ ] Hover 红色高亮
  - [ ] Scale 动画
- [ ] Tool Button
  - [ ] 工具栏样式（圆角 8px）
  - [ ] Hover/Active 状态
- [ ] Chip Button
  - [ ] 标签样式（圆角 7px）
  - [ ] Active 状态（深色背景）
  - [ ] Hover 状态

### 2.2 输入组件样式（Inputs.xaml）
- [ ] TextBox
  - [ ] 基础样式（高度 36px，圆角 10px）
  - [ ] Focus 边框高亮
  - [ ] Hover 状态
  - [ ] Disabled 状态
  - [ ] Error 状态（红色边框 + 阴影）
- [ ] TextArea
  - [ ] 多行文本样式
  - [ ] 可调整大小（垂直）
  - [ ] 滚动条样式
- [ ] Search Input
  - [ ] 左侧图标
  - [ ] 右侧清除按钮
  - [ ] 圆角 10px
- [ ] ComboBox
  - [ ] Trigger 样式
  - [ ] Dropdown 样式
  - [ ] Arrow 旋转动画
  - [ ] Option 样式
  - [ ] 选中勾选图标
- [ ] CheckBox
  - [ ] 框体样式（18x18px）
  - [ ] 勾选图标
  - [ ] 勾选动画（scale + BackEase）
  - [ ] Hover 状态
- [ ] RadioButton
  - [ ] 圆形样式（18x18px）
  - [ ] 内圈填充动画
  - [ ] Hover 状态
- [ ] ToggleSwitch
  - [ ] 轨道样式（42x24px）
  - [ ] 圆点样式（20x20px）
  - [ ] 开关动画（0.25s）
- [ ] Slider
  - [ ] 轨道样式（4px）
  - [ ] 滑块样式（18px）
  - [ ] Hover/Pressed 缩放

### 2.3 卡片组件样式（Cards.xaml）
- [ ] 基础卡片样式
  - [ ] 背景色 + 毛玻璃
  - [ ] 圆角 16px
  - [ ] 内/外阴影
  - [ ] 边框
- [ ] 通知卡片（Notification Card）
  - [ ] 色条（左侧 1.5px）
  - [ ] 标题区
  - [ ] 内容区
  - [ ] 操作按钮（悬停显示）
  - [ ] Hover 动画（色条 + 内容移动）
  - [ ] 进入动画（cardEnter）
- [ ] 设置卡片（Settings Card）
  - [ ] Grid 布局
  - [ ] Label/Value 样式
  - [ ] 背景色
- [ ] 列表卡片（List Card）
  - [ ] Item 样式
  - [ ] 分隔线
  - [ ] Hover 背景
- [ ] 空状态卡片（Empty State）
  - [ ] 图标容器
  - [ ] 提示文字
  - [ ] 居中布局
- [ ] 骨架屏卡片（Skeleton）
  - [ ] 灰色占位
  - [ ] 禁用交互
  - [ ] Shimmer 动画

---

## Phase 3: 布局组件 🏗️

### 3.1 侧边栏导航（Sidebar.xaml）
- [ ] 基础结构
  - [ ] 三段式布局（Header + Nav + Footer）
  - [ ] 毛玻璃背景
  - [ ] 右边框
- [ ] Header 区域
  - [ ] Logo（28x28px，圆角 8px）
  - [ ] 品牌文字
  - [ ] 收缩状态样式
- [ ] Navigation 区域
  - [ ] 导航项样式
  - [ ] 图标容器（28x28px）
  - [ ] 图标（16x16px）
  - [ ] 文字标签
  - [ ] Hover 状态
  - [ ] Active 状态（图标背景变化）
  - [ ] 收缩状态（仅图标）
- [ ] Footer 区域
  - [ ] Footer 项样式（26x26px 图标）
  - [ ] 顶部边框
  - [ ] Hover/Active 状态
- [ ] Resize Handle
  - [ ] 拖拽手柄（右侧 12px）
  - [ ] 指示器（2px，悬停显示）
  - [ ] 拖拽逻辑实现
- [ ] 宽度调整
  - [ ] 最小/最大宽度（60-200px）
  - [ ] 实时拖拽调整
  - [ ] 收缩阈值（80px）
  - [ ] 文字淡入淡出动画

### 3.2 窗口面板（WindowPanel.xaml）
- [ ] Panel Header
  - [ ] 标题样式
  - [ ] 关闭按钮
  - [ ] 底部边框
  - [ ] 拖拽区域（data-tauri-drag-region）
- [ ] Panel Body
  - [ ] 滚动容器
  - [ ] 自定义滚动条
  - [ ] 内边距
  - [ ] 进入动画（pageEnter）

### 3.3 对话框组件（Dialogs.xaml）
- [ ] Modal Dialog
  - [ ] 遮罩层（半透明黑 + 模糊）
  - [ ] 对话框容器
    - [ ] 毛玻璃背景
    - [ ] 圆角 16px
    - [ ] 阴影
  - [ ] 标题
  - [ ] 输入区域
  - [ ] 操作按钮区
  - [ ] 进入动画（windowScaleIn）
  - [ ] 退出动画
  - [ ] ESC 关闭
  - [ ] 点击遮罩关闭
- [ ] Toast
  - [ ] 容器样式
  - [ ] 类型样式（Info/Success/Warning/Error）
  - [ ] 进入/退出动画
  - [ ] 自动消失（3-5秒）

---

## Phase 4: 动画优化 🎬

### 4.1 进入动画
- [ ] cardEnter（卡片进入）
  - [ ] translateY + scale
  - [ ] 0.45s cubic-bezier
  - [ ] 堆叠延迟
- [ ] pageEnter（页面进入）
  - [ ] translateY + opacity
  - [ ] 0.28s cubic-bezier
- [ ] windowScaleIn（窗口进入）
  - [ ] scale + translateX
  - [ ] 0.4s BackEase
- [ ] fadeIn（淡入）
  - [ ] opacity
  - [ ] 0.2s ease

### 4.2 交互动画
- [ ] 按钮悬停
  - [ ] translateY(-1px)
  - [ ] 阴影增强
  - [ ] 0.2s cubic-bezier
- [ ] 按钮按下
  - [ ] scale(0.96)
  - [ ] 0.1s
- [ ] 卡片悬停
  - [ ] 色条移动 + 发光
  - [ ] 内容渐进移动
  - [ ] 操作按钮淡入
  - [ ] 0.3s ease
- [ ] 勾选动画
  - [ ] scale(0 → 1)
  - [ ] 0.3s BackEase

### 4.3 骨架屏动画
- [ ] Shimmer 动画
  - [ ] 渐变位置移动
  - [ ] 1.5s infinite
- [ ] Pulse 动画
  - [ ] 透明度闪烁
  - [ ] 1s infinite

### 4.4 性能优化
- [ ] 使用 RenderTransform 替代 LayoutTransform
- [ ] 限制 BlurEffect 使用
- [ ] 虚拟化长列表
- [ ] 冻结不变的资源
- [ ] 启用硬件加速

---

## Phase 5: 整合测试 🧪

### 5.1 应用新样式
- [ ] 主窗口（MainWindow.xaml）
  - [ ] 更新 Chrome 样式
  - [ ] 应用圆角
  - [ ] 应用背景色
- [ ] 设置窗口（SettingsWindow.xaml）
  - [ ] 应用侧边栏导航
  - [ ] 更新卡片样式
  - [ ] 更新输入组件样式
- [ ] Session 列表（SessionListView.xaml）
  - [ ] 应用通知卡片样式
  - [ ] 添加进入动画
- [ ] 其他视图
  - [ ] ApprovalCardView
  - [ ] QuestionCardView
  - [ ] CompletionCardView
  - [ ] CompactStripView

### 5.2 主题切换测试
- [ ] 浅色主题完整显示
- [ ] 深色主题完整显示
- [ ] 切换无闪烁
- [ ] 所有组件颜色正确
- [ ] 保存用户偏好

### 5.3 交互测试
- [ ] 所有按钮点击反馈
- [ ] 输入框聚焦高亮
- [ ] 卡片悬停动画
- [ ] 侧边栏拖拽调整
- [ ] 对话框打开/关闭
- [ ] 表单验证显示

### 5.4 动画测试
- [ ] 进入动画流畅
- [ ] 悬停动画无卡顿
- [ ] 按下反馈及时
- [ ] 主题切换过渡
- [ ] 60fps 帧率

### 5.5 响应式测试
- [ ] 窗口缩放适配
- [ ] 最小窗口尺寸
- [ ] 文字溢出处理
- [ ] 滚动容器正常

### 5.6 无障碍测试
- [ ] Tab 键导航顺序
- [ ] 焦点状态可见
- [ ] 颜色对比度 ≥4.5:1
- [ ] 屏幕阅读器友好
- [ ] 键盘快捷键

### 5.7 性能测试
- [ ] 启动时间 <2s
- [ ] 动画帧率 ≥60fps
- [ ] 内存占用合理
- [ ] CPU 占用正常
- [ ] 长列表流畅滚动

---

## 🎯 验收标准

### 视觉验收
- ✅ UI 整体风格与 copy-creator 参考一致
- ✅ 浅色/深色主题完整实现
- ✅ 圆角、间距、字体统一规范
- ✅ 毛玻璃效果到位（或优雅降级）
- ✅ 阴影层次清晰

### 交互验收
- ✅ 所有交互都有视觉反馈
- ✅ 动画流畅自然（60fps）
- ✅ 悬停、按下、激活状态清晰
- ✅ 按钮缩放反馈及时
- ✅ 侧边栏拖拽顺滑

### 功能验收
- ✅ 主题切换正常工作
- ✅ 表单输入验证正确
- ✅ 对话框打开/关闭正常
- ✅ 侧边栏收缩/展开正常
- ✅ 所有原有功能保持正常

### 性能验收
- ✅ 应用启动 <2 秒
- ✅ 动画无卡顿
- ✅ 内存占用无明显增长
- ✅ CPU 空闲时占用 <5%

### 无障碍验收
- ✅ 键盘导航完整
- ✅ 焦点状态清晰
- ✅ 颜色对比度达标
- ✅ 支持高对比度模式

---

## 📝 实施建议

### 开发顺序
1. **先资源后组件**：确保设计 token 完整定义
2. **从小到大**：按钮 → 输入 → 卡片 → 布局
3. **先静态后动态**：先实现样式，再添加动画
4. **逐步应用**：一个页面一个页面替换

### 代码组织
- 使用 `ResourceDictionary` 分离关注点
- 使用 `Style` 继承减少重复
- 使用 `ControlTemplate` 自定义外观
- 使用 `DataTrigger` 响应状态

### 调试技巧
- 使用 Snoop / Live Visual Tree 调试 UI
- 使用 WPF Performance Profiler 分析性能
- 对比参考项目截图验证视觉还原度

### 版本控制
- 每个 Phase 完成后提交一次
- 使用分支开发（ui-refactor）
- 保留原样式作为回退备份

---

**开始日期**: ___________
**预计完成**: ___________
**实际完成**: ___________
**负责人**: ___________

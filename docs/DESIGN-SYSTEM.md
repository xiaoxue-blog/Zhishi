# Zhishi 设计系统

> **项目**: Zhishi (知时) - 日历与任务管理应用  
> **平台**: 桌面应用 (Avalonia 12 / macOS, Windows, Linux)  
> **风格**: 现代极简 (Modern Minimal)  
> **更新**: 2026-07-10

---

## 设计原则

1. **清晰优先**: 信息层次分明，交互明确，减少认知负担
2. **一致性**: 统一的颜色、间距、字体系统
3. **响应式**: 支持不同屏幕尺寸和明暗主题
4. **可访问性**: WCAG AA 标准，键盘导航友好
5. **性能**: 流畅的过渡动画（150-300ms）

---

## 颜色系统

### 主色调（保持与 macOS 原生风格一致）

| 用途 | Light Mode | Dark Mode | 说明 |
|------|------------|-----------|------|
| **Primary (主要操作)** | `#007AFF` | `#0A84FF` | 系统蓝色，用于 CTA、选中状态 |
| **Secondary** | `#5856D6` | `#5E5CE6` | 紫色，次要操作 |
| **Success** | `#34C759` | `#32D74B` | 成功状态 |
| **Warning** | `#FF9500` | `#FF9F0A` | 警告状态 |
| **Danger** | `#FF3B30` | `#FF453A` | 危险操作、删除 |

### 中性色（文本与背景）

| 用途 | Light Mode | Dark Mode | 说明 |
|------|------------|-----------|------|
| **Background** | `#FFFFFF` | `#1C1C1E` | 主背景 |
| **Surface** | `#F2F2F7` | `#2C2C2E` | 卡片、面板背景 |
| **Border** | `#C6C6C8` | `#38383A` | 分割线、边框 |
| **Text Primary** | `#000000` | `#FFFFFF` | 主要文本 |
| **Text Secondary** | `#3C3C43` (60%) | `#EBEBF5` (60%) | 次要文本 |
| **Text Tertiary** | `#3C3C43` (30%) | `#EBEBF5` (30%) | 辅助文本 |

### 语义色（半透明层）

```
Glass Effect (浮动面板): rgba(120, 120, 128, 0.2) in light / rgba(255, 255, 255, 0.12) in dark
Hover State: rgba(0, 122, 255, 0.1)
Pressed State: rgba(0, 122, 255, 0.2)
Disabled: opacity 0.4
```

### 对比度要求

- **正文文本**: 至少 4.5:1 (WCAG AA)
- **大号文本** (18px+): 至少 3:1
- **图标**: 至少 3:1

---

## 排版系统

### 字体家族

**系统默认字体栈**:
```
-apple-system, BlinkMacSystemFont, "Segoe UI", "Microsoft YaHei", "PingFang SC", sans-serif
```

Avalonia 中使用 `FontFamily="Default"` 即可自动应用系统字体。

### 字号 Scale（基于 4px 增量）

| 名称 | 大小 | 用途 | 行高 |
|------|------|------|------|
| `Display` | 32px | 大标题（很少用） | 1.2 |
| `Title 1` | 26px | 页面标题 | 1.25 |
| `Title 2` | 22px | 区块标题 | 1.3 |
| `Headline` | 18px | 小标题 | 1.35 |
| `Body` | 14px | 正文 | 1.5 |
| `Callout` | 13px | 次要信息 | 1.4 |
| `Caption` | 12px | 辅助说明、时间戳 | 1.4 |
| `Footnote` | 11px | 极小文本（慎用） | 1.3 |

### 字重

| 名称 | 值 | 用途 |
|------|-----|------|
| `Regular` | 400 | 正文 |
| `Medium` | 500 | 强调、标签 |
| `SemiBold` | 600 | 小标题 |
| `Bold` | 700 | 大标题 |
| `Heavy` | 800 | 品牌名称（极少用） |

---

## 间距系统 (8px Grid)

| Token | 值 | 用途 |
|-------|-----|------|
| `Space-2xs` | 2px | 极小间距（图标内边距） |
| `Space-xs` | 4px | 紧凑布局间距 |
| `Space-sm` | 8px | 最小触摸目标间距 |
| `Space-md` | 12px | 标准组件内边距 |
| `Space-base` | 16px | 列表项间距 |
| `Space-lg` | 24px | 内容区域边距 |
| `Space-xl` | 32px | 大区块间距 |
| `Space-2xl` | 48px | 页面级间距 |

**推荐使用**: 8, 12, 16, 24, 32 为主，避免 6, 10, 14, 20 等不规则值。

---

## 圆角系统

| Token | 值 | 用途 |
|-------|-----|------|
| `Radius-sm` | 6px | 小元素（标签、徽章） |
| `Radius-base` | 8px | 按钮、输入框 |
| `Radius-md` | 10px | 列表项 |
| `Radius-lg` | 12px | 卡片 |
| `Radius-xl` | 14px | 窗口 |
| `Radius-pill` | 20px+ | 胶囊形状 |
| `Radius-full` | 9999px | 圆形（头像） |

---

## 阴影系统

| Level | 值 | 用途 |
|-------|-----|------|
| `Shadow-xs` | `0 1 3 #10000000` | 分割线增强 |
| `Shadow-sm` | `0 1 8 #12000000` | 卡片基础 |
| `Shadow-md` | `0 2 12 #15000000` | 悬浮按钮 |
| `Shadow-lg` | `0 2 20 #10000000` | 侧边栏、浮层 |
| `Shadow-xl` | `0 8 32 #18000000` | 模态框 |

**BoxShadow 语法**: `0 [offsetY] [blur] [color]`

---

## 组件规范

### 按钮

#### 主要按钮 (Primary)
```xml
<Button Background="#007AFF" 
        Foreground="White"
        Padding="14,8" 
        CornerRadius="8"
        FontSize="13"
        FontWeight="SemiBold"
        Cursor="Hand">
    + 新建
</Button>
```

**状态**:
- Hover: `opacity: 0.9` + `translateY(-1px)`
- Pressed: `opacity: 0.8`
- Disabled: `opacity: 0.4` + `IsEnabled="False"`

#### 次要按钮 (Secondary)
```xml
<Button Background="Transparent" 
        Foreground="#007AFF"
        BorderBrush="#007AFF"
        BorderThickness="1"
        Padding="14,8" 
        CornerRadius="8">
    取消
</Button>
```

#### 扁平按钮 (Flat)
```xml
<Button Background="Transparent" 
        BorderThickness="0"
        Padding="12,8">
    <TextBlock Text="‹" FontSize="18"/>
</Button>
```

**Hover**: `Background="#18007AFF"` (10% 透明度)

### 输入框

```xml
<TextBox Padding="10,8"
         CornerRadius="8"
         FontSize="14"
         Watermark="请输入..."
         BorderBrush="{DynamicResource TextControlBorderBrush}"/>
```

**焦点状态**: 边框颜色变为 `#007AFF`，添加 2px 外发光。

### 卡片

```xml
<Border CornerRadius="12" 
        Padding="16"
        Background="{DynamicResource CardBackground}"
        BoxShadow="0 1 8 #12000000">
    <!-- Content -->
</Border>
```

**Hover**: `BoxShadow="0 2 12 #15000000"` + `translateY(-2px)`

---

## 图标系统

### ❌ 禁止使用

- **Emoji 作为功能图标** (📅 ⚙️ ❌)：不同系统渲染不一致，无法控制颜色

### ✅ 推荐方案

1. **Avalonia 内置图标**（优先）
   - 使用 `<PathIcon>` 或 `<Path>` + SVG 路径
   - 支持主题色适配

2. **Material Design Icons**
   - NuGet: `Material.Avalonia`
   - 示例: `<materialIcons:MaterialIcon Kind="Calendar"/>`

3. **Lucide Icons**（SVG 路径）
   - 复制 SVG path 到 `<PathIcon Data="..."/>`

### 图标尺寸

| 场景 | 尺寸 |
|------|------|
| 小图标（inline） | 16px |
| 导航图标 | 20px |
| 按钮图标 | 18-20px |
| 大图标（展示） | 24-32px |

### 示例：日历图标

```xml
<PathIcon Width="20" Height="20"
          Data="M19 4h-1V2h-2v2H8V2H6v2H5c-1.11 0-1.99.9-1.99 2L3 20c0 1.1.89 2 2 2h14c1.1 0 2-.9 2-2V6c0-1.1-.9-2-2-2m0 16H5V10h14zM9 14H7v-2h2zm4 0h-2v-2h2zm4 0h-2v-2h2zm-8 4H7v-2h2zm4 0h-2v-2h2zm4 0h-2v-2h2z"
          Foreground="{DynamicResource SystemControlForegroundBaseHighBrush}"/>
```

---

## 交互规范

### 动画时长

| 类型 | 时长 | 缓动函数 |
|------|------|----------|
| 微交互（按钮 hover） | 150ms | `ease-out` |
| 状态切换 | 200ms | `ease` |
| 页面过渡 | 300ms | `cubic-bezier(0.4, 0, 0.2, 1)` |
| 复杂动画 | 400ms (max) | `ease-in-out` |

### Hover 状态

所有可点击元素必须有 hover 反馈：
- **按钮**: 背景色变化 / 透明度变化
- **列表项**: 背景添加 `#18007AFF` (10% 透明)
- **卡片**: 阴影加深 + 轻微上移

### 焦点状态

键盘导航必须显示焦点环：
```xml
<Style Selector="Button:focus-visible">
    <Setter Property="BorderBrush" Value="#007AFF"/>
    <Setter Property="BorderThickness" Value="2"/>
</Style>
```

### 触摸目标

- **最小尺寸**: 44×44 px (macOS HIG)
- **间距**: 相邻可点击元素间距至少 8px

---

## 明暗主题适配

### 使用 DynamicResource

```xml
<!-- ✅ 推荐 -->
<Border Background="{DynamicResource SystemControlBackgroundAltHighBrush}"/>
<TextBlock Foreground="{DynamicResource SystemControlForegroundBaseHighBrush}"/>

<!-- ❌ 避免 -->
<Border Background="#FFFFFF"/>
```

### 常用 Avalonia 主题资源

| 资源名 | 用途 |
|--------|------|
| `SystemRegionBrush` | 窗口背景 |
| `SystemControlBackgroundAltHighBrush` | 内容区背景 |
| `CardBackgroundFillColorDefaultBrush` | 卡片背景 |
| `SystemControlForegroundBaseHighBrush` | 主要文本 |
| `TextControlBorderBrush` | 输入框边框 |

### 半透明面板适配

```xml
<!-- Light Mode -->
<SolidColorBrush Color="#30787880"/>

<!-- Dark Mode -->
<SolidColorBrush Color="#30FFFFFF"/>
```

在 `App.axaml.cs` 中根据主题切换。

---

## 可访问性清单

### WCAG AA 标准

- [ ] 文本对比度 ≥ 4.5:1 (正文)
- [ ] 大文本对比度 ≥ 3:1 (18px+)
- [ ] 所有交互元素可通过键盘访问
- [ ] 焦点状态清晰可见
- [ ] 颜色不是唯一的信息传递方式（配合图标/文字）
- [ ] 动画可关闭（`prefers-reduced-motion`）

### 键盘快捷键

当前已实现：
- `Cmd+N`: 新建事件
- `Cmd+T`: 回到今天
- `Cmd+Left/Right`: 前/后一个周期
- `Cmd+1/2/3`: 切换月/周/日视图

---

## 改进建议摘要

### 🔴 严重问题

1. **移除 emoji 图标** (📅 ⚙️)
   - 位置: `MainWindow.axaml:97-98, 103-104`
   - 替换为 `<PathIcon>` 或 Material Icons

2. **颜色硬编码**
   - 当前: `#007AFF`, `#30787880` 等散落各处
   - 建议: 提取到 `App.axaml` Resources 作为全局变量

### 🟡 中等问题

3. **间距不一致**
   - 混用 2, 4, 6, 8, 10, 12, 14, 16, 20, 24, 28 等值
   - 建议: 统一使用 8, 12, 16, 24, 32

4. **缺少 hover 状态**
   - 部分按钮没有 hover 反馈
   - 添加 `:pointerover` 样式

5. **阴影值不统一**
   - 定义全局 shadow tokens

### 🟢 优化建议

6. **字体大小系统化**
   - 当前: 10, 11, 12, 13, 14, 16, 18, 22, 26
   - 可进一步规范为: 11, 12, 13, 14, 18, 22, 26

7. **过渡动画**
   - 添加 `<Transitions>` 到交互元素

---

## 示例：改进后的按钮

### Before
```xml
<Button Content="月" 
        Padding="12,8" 
        CornerRadius="18" 
        BorderThickness="0" 
        Background="Transparent"/>
```

### After
```xml
<Button Content="月" 
        Padding="12,8" 
        CornerRadius="18" 
        BorderThickness="0" 
        Background="Transparent"
        Cursor="Hand">
    <Button.Styles>
        <Style Selector="Button:pointerover">
            <Setter Property="Background" Value="#18007AFF"/>
        </Style>
        <Style Selector="Button:pressed">
            <Setter Property="Background" Value="#30007AFF"/>
        </Style>
    </Button.Styles>
    <Button.Transitions>
        <Transitions>
            <BrushTransition Property="Background" Duration="0:0:0.15"/>
        </Transitions>
    </Button.Transitions>
</Button>
```

---

## 参考资源

- [Apple Human Interface Guidelines](https://developer.apple.com/design/human-interface-guidelines/)
- [Avalonia UI Documentation](https://docs.avaloniaui.net/)
- [Material Design 3](https://m3.material.io/)
- [WCAG 2.1 Guidelines](https://www.w3.org/WAI/WCAG21/quickref/)
- [Lucide Icons](https://lucide.dev/)

---

**维护者**: Claude with UI UX Pro Max  
**最后更新**: 2026-07-10

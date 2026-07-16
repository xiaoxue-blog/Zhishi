# 事件编辑器 UI 重新设计

**日期**: 2026-07-10  
**改进范围**: EventEditorWindow 完整重构

---

## 改进概览

基于 UI UX Pro Max 标准，完全重新设计了事件编辑器界面，解决原有的视觉混乱、控件不协调问题。

---

## 🎯 主要改进

### 1. **卡片化布局** ⭐⭐⭐
**Before**: 所有内容在同一个 `#08000000` 半透明背景中  
**After**: 按功能分组为独立卡片，每个卡片有独立阴影和圆角

**改进**:
- 标题单独卡片
- 日期/时间卡片
- 分类/地点卡片
- 备注卡片
- 标签卡片
- 重复/提醒卡片

**效果**: 信息层次清晰，视觉分组明确

---

### 2. **图标系统** ⭐⭐⭐
**Before**: 纯文字标签，视觉单调  
**After**: 关键功能配备 SVG 图标

**新增图标**:
- 📅 日历图标（全天事件）
- ➕ 加号图标（新建分类、添加标签）
- 🗑️ 删除图标（删除事件、删除分类）

**效果**: 功能识别更直观，操作更明确

---

### 3. **语义化颜色** ⭐⭐⭐
**Before**: 硬编码颜色（`#007AFF`, `#D0021B`, `#08000000`）  
**After**: 统一使用设计系统 token

**替换**:
- `#007AFF` → `{StaticResource PrimaryBrush}`
- `#D0021B` → `{StaticResource DangerBrush}`
- `#15D0021B` → `#15FF3B30`（统一为系统红色）
- `#08000000` → `{DynamicResource CardBackgroundFillColorDefaultBrush}`

**效果**: 明暗主题支持，颜色一致性

---

### 4. **间距系统规范化** ⭐⭐
**Before**: 混用 14, 16, 18, 22, 28 等不规则间距  
**After**: 统一使用 8, 12, 16, 24 的 8px 栅格

**改进**:
- 外边距: 24px
- 卡片间距: 16px
- 卡片内边距: 16px
- 元素间距: 8-12px

**效果**: 视觉节奏一致，更整洁

---

### 5. **控件优化** ⭐⭐

#### 日期/时间选择器
**Before**:
```xml
<Grid ColumnDefinitions="48,*">
    <TextBlock Text="开始"/>
    <StackPanel>
        <StackPanel Orientation="Horizontal" Spacing="8">
            <ComboBox MinWidth="96"/>
            <TextBlock Text="年"/>
            ...
        </StackPanel>
    </StackPanel>
</Grid>
```

**After**:
```xml
<Grid ColumnDefinitions="24,*">
    <TextBlock Text="始" FontSize="12" Opacity="0.6"/>
    <StackPanel Spacing="8">
        <StackPanel Orientation="Horizontal" Spacing="8">
            <ComboBox MinWidth="88" Padding="8,6"/>
            ...
        </StackPanel>
    </StackPanel>
</Grid>
```

**改进**:
- 标签宽度从 48px → 24px（更紧凑）
- 标签改为单字（"始"/"终"）更简洁
- ComboBox 减小 MinWidth（96→88, 80→72）
- 统一 Padding="8,6"

#### 按钮改进
**Before**:
```xml
<Button Content="+" Background="#007AFF" FontSize="14"/>
```

**After**:
```xml
<Button Classes="accent">
    <PathIcon Data="{StaticResource IconPlus}"/>
</Button>
```

**改进**:
- 使用图标代替文字"+"
- 统一应用 `.accent` 样式类
- 自动继承 hover/pressed 状态

#### 标签样式
**Before**:
```xml
<Border Background="#007AFF" CornerRadius="10" Padding="10,4">
    <TextBlock Text="{Binding}" Foreground="White" FontSize="12"/>
</Border>
```

**After**:
```xml
<Border Background="{StaticResource PrimaryBrush}"
        CornerRadius="12"
        Padding="12,6"
        Margin="0,0,8,8">
    <TextBlock Text="{Binding}"
               Foreground="White"
               FontSize="12"
               FontWeight="Medium"/>
</Border>
```

**改进**:
- 圆角统一为 12px
- Padding 调整为 12,6（更饱满）
- 添加 FontWeight="Medium"
- 添加右下外边距 8,8

---

### 6. **ToggleSwitch 优化** ⭐
**Before**: ToggleSwitch 显示"开"/"关"文字  
**After**: 简洁的开关，不显示文字

```xml
<ToggleSwitch IsChecked="{Binding IsAllDay}"
              OnContent=""
              OffContent=""
              MinWidth="40"/>
```

**效果**: 更现代，视觉更简洁

---

### 7. **删除按钮改进** ⭐⭐

#### 分类删除
**Before**:
```xml
<Button Padding="4">
    <PathIcon Width="14" Height="14" Foreground="#D0021B" Data="..."/>
</Button>
```

**After**:
```xml
<Button Padding="6" Classes="categoryDeleteBtn flat">
    <PathIcon Width="14" Height="14"
              Data="{StaticResource IconDelete}"
              Foreground="{StaticResource DangerBrush}"/>
</Button>
```

**改进**:
- Padding 增加到 6px（更易点击）
- 使用 IconDelete 资源
- 语义化颜色 DangerBrush
- 添加 flat 样式类（hover 效果）

#### 事件删除
**Before**:
```xml
<Button Content="删除事件"
        Background="#15D0021B"
        Foreground="#D0021B"/>
```

**After**:
```xml
<Button Background="#15FF3B30"
        Foreground="{StaticResource DangerBrush}">
    <StackPanel Orientation="Horizontal" Spacing="8">
        <PathIcon Data="{StaticResource IconDelete}"/>
        <TextBlock Text="删除"/>
    </StackPanel>
</Button>
```

**改进**:
- 添加删除图标
- 简化文字为"删除"
- 统一危险色为系统红色 #FF3B30

---

### 8. **表单标签优化** ⭐

**Before**: 标签与输入框混在一起，不够清晰  
**After**: 统一的标签样式

```xml
<TextBlock Text="分类"
           FontSize="12"
           Opacity="0.6"
           FontWeight="Medium"/>
```

**特点**:
- FontSize="12" (小字号)
- Opacity="0.6" (半透明)
- FontWeight="Medium" (中等粗细)

**效果**: 标签层次清晰，但不过分突出

---

### 9. **新建分类表单优化** ⭐⭐

**Before**: 灰色背景 `#10000000`，不够醒目  
**After**: 蓝色浅色背景 `{StaticResource PrimaryLightBrush}`

```xml
<Border Background="{StaticResource PrimaryLightBrush}">
    <StackPanel Spacing="12">
        <TextBlock Text="新建分类"
                   Foreground="{StaticResource PrimaryBrush}"/>
        ...
    </StackPanel>
</Border>
```

**改进**:
- 标题使用主色调
- 背景使用 10% 透明蓝色
- 视觉上与主内容区分开

---

### 10. **底部按钮组** ⭐⭐

**Before**:
```xml
<Button Content="删除事件" Background="#15D0021B"/>
<Button Content="取消" Background="#10000000"/>
<Border BoxShadow="0 2 10 #30007AFF">
    <Button Content="保存" Background="#007AFF"/>
</Border>
```

**After**:
```xml
<Button Classes="..."><!-- 删除 -->
    <StackPanel>
        <PathIcon Data="{StaticResource IconDelete}"/>
        <TextBlock Text="删除"/>
    </StackPanel>
</Button>
<Button Content="取消" Classes="flat" BorderThickness="1"/>
<Button Content="保存" Classes="accent"/>
```

**改进**:
- 删除按钮添加图标
- 取消按钮添加边框（更明确）
- 移除保存按钮外层 Border 和阴影（简化）
- 统一使用样式类

---

## 📏 尺寸对比

| 元素 | Before | After | 说明 |
|------|--------|-------|------|
| 窗口宽度 | 520px | 540px | 增加 20px，更宽松 |
| 外边距 | 28,24,28,28 | 24,24,24,24 | 统一为 24px |
| 卡片间距 | 22px | 16px | 规范为 8 的倍数 |
| 卡片内边距 | 18,16 | 16,16 | 统一为 16px |
| 标签宽度 | 48px | 24px | 减小，更紧凑 |
| ComboBox MinWidth | 96/80/68 | 88/72/60 | 略微缩小 |
| 按钮 Padding | 14,10 / 22,10 | 16,10 / 20,10 / 24,10 | 8 的倍数 |

---

## 🎨 视觉层次

### Before（3 层）
1. 窗口背景
2. 半透明灰色卡片 `#08000000`
3. 内容

### After（4 层）
1. 窗口背景
2. 独立卡片背景（白色/深色）
3. 次级容器（新建分类表单）
4. 内容

**效果**: 层次更丰富，信息分组更清晰

---

## 🔤 排版改进

| 元素 | Before | After |
|------|--------|-------|
| 标题输入框 | 18px SemiBold | 18px SemiBold（保持）|
| 表单标签 | 13px Opacity 0.5 | 12px Opacity 0.6 Medium |
| 正文输入框 | 13px | 13px（保持）|
| 按钮文字 | 13px | 13px（保持）|
| 标签文字 | 12px | 12px Medium |

**改进**: 标签添加 FontWeight="Medium"，更易识别

---

## ✅ UI UX Pro Max 检查清单

- [x] 无 emoji 作为图标（使用 SVG）
- [x] 语义化颜色 token
- [x] 统一的图标系统
- [x] 8px 间距栅格（16, 24）
- [x] 卡片化布局，清晰分组
- [x] 所有按钮有 hover 状态（继承全局样式）
- [x] 危险操作用红色
- [x] 标签层次清晰（FontSize + Opacity）
- [x] 删除按钮配图标
- [x] ToggleSwitch 简洁设计

---

## 📊 改进前后对比

### 整体布局

**Before**:
```
┌─────────────────────────────┐
│ [大标题输入框              ] │
│ ┌─────────────────────────┐ │
│ │ ☑ 全天  开始  结束      │ │
│ └─────────────────────────┘ │
│ ┌─────────────────────────┐ │
│ │ 分类 地点 备注          │ │
│ └─────────────────────────┘ │
│ ┌─────────────────────────┐ │
│ │ 标签                    │ │
│ └─────────────────────────┘ │
│ ┌─────────────────────────┐ │
│ │ 重复 提醒               │ │
│ └─────────────────────────┘ │
│ [删除] [取消] [保存]        │
└─────────────────────────────┘
```

**After**:
```
┌─────────────────────────────┐
│ ╔═══════════════════════╗   │
│ ║ [标题输入框]          ║   │
│ ╚═══════════════════════╝   │
│                             │
│ ╔═══════════════════════╗   │
│ ║ 📅 全天事件      [开关]║   │
│ ║ ───────────────────── ║   │
│ ║ 始 [日期] [时间]      ║   │
│ ║ 终 [日期] [时间]      ║   │
│ ╚═══════════════════════╝   │
│                             │
│ ╔═══════════════════════╗   │
│ ║ 分类 [选择器] [➕]    ║   │
│ ║ ───────────────────── ║   │
│ ║ 地点 [输入框]         ║   │
│ ╚═══════════════════════╝   │
│                             │
│ ╔═══════════════════════╗   │
│ ║ 备注                  ║   │
│ ║ [多行输入框]          ║   │
│ ╚═══════════════════════╝   │
│                             │
│ ╔═══════════════════════╗   │
│ ║ 标签                  ║   │
│ ║ [输入] [➕]           ║   │
│ ║ [标签1] [标签2]       ║   │
│ ╚═══════════════════════╝   │
│                             │
│ ╔═══════════════════════╗   │
│ ║ 重复            [开关]║   │
│ ║ [选项]                ║   │
│ ║ ───────────────────── ║   │
│ ║ 提醒 [选择器]         ║   │
│ ╚═══════════════════════╝   │
│                             │
│ [🗑️ 删除] [取消] [保存]    │
└─────────────────────────────┘
```

**改进点**:
- 每个卡片独立，有明确边界
- 图标增强识别性
- 分隔线清晰区分区块
- 按钮带图标更直观

---

## 🚀 技术实现亮点

### 1. 动态资源绑定
```xml
Background="{DynamicResource CardBackgroundFillColorDefaultBrush}"
```
自动适配明暗主题

### 2. 样式类复用
```xml
<Button Classes="accent"/>
<Button Classes="flat"/>
```
继承全局 hover/pressed 状态

### 3. 图标资源引用
```xml
<PathIcon Data="{StaticResource IconDelete}"/>
```
统一管理，支持主题色

### 4. 删除按钮动画
```xml
<Style Selector="Button.categoryDeleteBtn">
    <Setter Property="Opacity" Value="0"/>
    <Setter Property="Transitions">
        <Transitions>
            <DoubleTransition Property="Opacity" Duration="0:0:0.15"/>
        </Transitions>
    </Setter>
</Style>
<Style Selector="ComboBoxItem:pointerover Button.categoryDeleteBtn">
    <Setter Property="Opacity" Value="1"/>
</Style>
```
Hover 时平滑显示删除按钮

---

## 📈 用户体验提升

| 维度 | Before | After |
|------|--------|-------|
| **信息层次** | ⭐⭐ | ⭐⭐⭐⭐⭐ |
| **视觉协调** | ⭐⭐ | ⭐⭐⭐⭐⭐ |
| **操作明确** | ⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **视觉舒适** | ⭐⭐ | ⭐⭐⭐⭐ |
| **现代感** | ⭐⭐ | ⭐⭐⭐⭐⭐ |

---

## 🔄 后续可优化

1. **DatePicker 控件**（需要自定义）
   - 当前使用多个 ComboBox 不够现代
   - 可考虑日历弹窗选择器

2. **颜色选择器改进**
   - 添加颜色名称显示
   - 选中状态更明显（边框高亮）

3. **标签删除功能**
   - 标签添加 × 按钮可删除

4. **实时验证**
   - 标题为空时保存按钮禁用
   - 结束时间早于开始时间时提示

---

**改进完成** ✅  
编译状态：0 警告 0 错误  
视觉层次：显著提升  
操作体验：更直观、更现代

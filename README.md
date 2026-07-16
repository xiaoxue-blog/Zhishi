<div align="center">
<a href="https://gitee.com/xiaoxueblog/zhishi"><img src="src/Zhishi/Assets/ZhishiLogo.png" width="120"/></a>
</div>

<h1 align="center">知时 Zhishi</h1>

<h4 align="center"><strong>简体中文</strong> | <a href="README.md">English</a></h4>

<div align="center">
[![License](https://img.shields.io/github/license/xiaoxueblog/zhishi)](LICENSE)
[![Release](https://img.shields.io/github/v/release/xiaoxueblog/zhishi)](https://gitee.com/xiaoxueblog/zhishi/releases)
[![Stars](https://img.shields.io/github/stars/xiaoxueblog/zhishi)](https://gitee.com/xiaoxueblog/zhishi/stargazers)
[![Forks](https://img.shields.io/github/forks/xiaoxueblog/zhishi)](https://gitee.com/xiaoxueblog/zhishi/forks)
**你的时间，值得被认真对待。**


## 功能特性

- 📅 **多视图日历** — 月视图、周视图、日视图自由切换，搭配时间轴精确掌控每一天
- 🌙 **农历显示** — 内置农历日历服务，在日历中直观展示农历日期与传统节气
- 🎉 **事件管理** — 创建、编辑、删除事件，支持分类、标签、颜色标记和详细描述
- 🔄 **重复事件** — 完整支持 RFC 5545 RRULE 规则，灵活设置日/周/月/年重复
- ⏰ **倒计时** — 为重要日子设置倒计时，实时显示距目标日期的天数
- 💝 **纪念日** — 记录相识、生日等纪念日，自动计算已经过了多少天/年
- 🗓️ **年度总览** — 以热力图形式一览全年事件分布，重要日期一目了然
- 📂 **分类与标签** — 预设分类（生日/相识/友谊/偶像/工作/其他），支持自定义标签
- 🔔 **提醒通知** — 后台定时扫描，通过 macOS 原生通知提醒即将到来的事件
- 🎨 **明暗主题** — 完整的浅色/深色主题支持，跟随系统或手动切换
- 🖥️ **macOS 深度集成** — 原生菜单栏本地化、⌘Q 退出确认、Cmd+H 隐藏、原生通知
- ⌨️ **快捷键** — ⌘N 新建事件、⌘T 跳转今天、⌘← → 切换周期、⌘1/2/3 切换视图
- 💾 **本地存储** — SQLite 数据库，数据完全保存在本地，无需联网，隐私安全
- 🏷️ **自定义假日** — 支持导入自定义假日数据，结合第三方 API 获取法定假日
- ⚙️ **个性化设置** — 事件显示风格、周起始日、农历开关、应用图标自定义

## 安装

### macOS

前往 [Releases](https://gitee.com/xiaoxueblog/zhishi/releases) 下载最新 `.dmg` 安装包。

> 如果安装后无法打开，提示 **不受信任** 或 **已损坏**，请执行以下命令后重新打开：
> ```bash
> sudo xattr -cr /Applications/知时.app
> ```

## 从源码构建

### 环境要求

- **.NET 8 SDK**（安装方式见下方）
- macOS 11.0+（构建 DMG 安装包需要 macOS）

### 安装 .NET SDK

**macOS（Homebrew）：**

```bash
brew install --cask dotnet-sdk
```

**macOS（手动安装）：**

前往 [.NET 8 下载页](https://dotnet.microsoft.com/download/dotnet/8.0)，选择 **macOS Arm64**（Apple Silicon）或 **macOS x64**（Intel）安装包下载并安装。

**Windows：**

```powershell
winget install Microsoft.DotNet.SDK.8
```

或前往 [下载页](https://dotnet.microsoft.com/download/dotnet/8.0) 手动下载安装。

**Linux（Ubuntu/Debian）：**

```bash
sudo apt-get update && sudo apt-get install -y dotnet-sdk-8.0
```

**Linux（Fedora/RHEL）：**

```bash
sudo dnf install dotnet-sdk-8.0
```

**验证安装：**

```bash
dotnet --version
```

输出 `8.x.x` 即表示安装成功。

### 克隆代码

```bash
git clone https://gitee.com/xiaoxueblog/zhishi.git
cd zhishi
```

### 开发运行

```bash
dotnet run --project src/Zhishi
```

或使用快捷脚本：

```bash
./run.sh
```

### 构建安装包

```bash
./build.sh
```

构建完成后，DMG 安装包将输出到 `publish/` 目录。

## 项目结构

```
Zhishi/
├── src/
│   ├── Zhishi/              # UI 层 — Avalonia 12 桌面应用入口
│   │   ├── ViewModels/      # MVVM ViewModels
│   │   ├── Views/           # AXAML 视图与自定义控件
│   │   ├── Services/        # 应用服务（设置、通知、提醒、假日等）
│   │   └── Converters/      # 值转换器
│   ├── Zhishi.Core/         # 业务逻辑层 — 模型、接口、纯服务
│   │   ├── Models/          # 数据模型（事件、分类、标签、提醒）
│   │   ├── Interfaces/      # 仓储与服务接口
│   │   └── Services/        # 日历、农历、假日、重复规则服务
│   └── Zhishi.Data/         # 数据访问层 — EF Core + SQLite
│       ├── ZhishiDbContext   # 数据库上下文
│       └── Repositories/    # 事件、分类、标签仓储
├── tests/
│   └── Zhishi.Tests/        # xUnit 单元测试
├── docs/                     # 设计文档
├── build.sh                  # macOS 打包脚本（.app + .dmg）
└── run.sh                    # 开发运行快捷脚本
```

## 技术栈

| 组件 | 技术 |
|------|------|
| 框架 | [.NET 8](https://dotnet.microsoft.com) |
| UI 框架 | [Avalonia 12](https://avaloniaui.net) |
| MVVM | [CommunityToolkit.Mvvm 8.4](https://github.com/CommunityToolkit/dotnet) |
| 数据库 | SQLite via [EF Core 8](https://learn.microsoft.com/ef/core/) |
| DI 容器 | Microsoft.Extensions.Hosting |
| 平台集成 | Objective-C interop (macOS) |

## 数据存储

所有数据保存在本地 `~/Library/Application Support/Zhishi/` 目录：

| 文件 | 说明 |
|------|------|
| `zhishi.db` | 事件、分类、标签、提醒（SQLite） |
| `countdowns.json` | 倒计时数据 |
| `anniversaries.json` | 纪念日数据 |
| `settings.json` | 应用设置 |
| `custom_holidays.json` | 自定义假日 |
| `holidays.json` | 法定假日缓存 |

## 贡献

欢迎提交 Issue 和 Pull Request！

### 开发指南

1. Fork 本仓库
2. 创建你的功能分支 (`git checkout -b feature/amazing-feature`)
3. 提交更改 (`git commit -m 'Add some amazing feature'`)
4. 推送到分支 (`git push origin feature/amazing-feature`)
5. 提交 Pull Request

## 许可证

本项目基于 [MIT License](LICENSE) 开源。

## 关于

**知时** 是一款用心打造的日历应用，希望帮你认真对待每一个值得铭记的日子。

如果这个项目对你有帮助，欢迎 ⭐ Star 支持一下！

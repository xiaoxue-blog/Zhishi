<div align="center">
<a href="https://gitee.com/xiaoxueblog/zhishi"><img src="src/Zhishi/Assets/ZhishiLogo.png" width="120"/></a>
</div>

<h1 align="center">Zhishi (知时)</h1>

<h4 align="center"><a href="README.md">简体中文</a> | <strong>English</strong></h4>

<div align="center">

[![License](https://img.shields.io/github/license/xiaoxueblog/zhishi)](LICENSE)
[![Release](https://img.shields.io/github/v/release/xiaoxueblog/zhishi)](https://gitee.com/xiaoxueblog/zhishi/releases)
[![Stars](https://img.shields.io/github/stars/xiaoxueblog/zhishi)](https://gitee.com/xiaoxueblog/zhishi/stargazers)
[![Forks](https://img.shields.io/github/forks/xiaoxueblog/zhishi)](https://gitee.com/xiaoxueblog/zhishi/forks)

**Your time deserves to be taken seriously.**

A modern calendar and event management desktop app built with .NET 8 + Avalonia 12, deeply optimized for macOS.

</div>

<picture>
 <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/dark.png">
 <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/light.png">
 <img alt="screenshot" src="docs/screenshots/dark.png">
</picture>

## Features

- 📅 **Multi-view Calendar** — Switch freely between month, week, and day views with timeline precision
- 🌙 **Lunar Calendar** — Built-in lunar calendar service showing lunar dates and traditional solar terms
- 🎉 **Event Management** — Create, edit, and delete events with categories, tags, colors, and descriptions
- 🔄 **Recurring Events** — Full RFC 5545 RRULE support for daily/weekly/monthly/yearly recurrence
- ⏰ **Countdown** — Set countdowns for important dates with real-time day tracking
- 💝 **Anniversaries** — Track milestones and auto-calculate elapsed days/years
- 🗓️ **Yearly Overview** — Bird's-eye view of all events across the year
- 📂 **Categories & Tags** — Preset categories (Birthday, Friendship, Work, etc.) with custom tag support
- 🔔 **Reminder Notifications** — Background scanning with macOS native notifications for upcoming events
- 🎨 **Light & Dark Themes** — Full light/dark theme support, follow system or manual toggle
- 🖥️ **Deep macOS Integration** — Native menu localization, ⌘Q quit confirmation, Cmd+H hide, native notifications
- ⌨️ **Keyboard Shortcuts** — ⌘N new event, ⌘T go to today, ⌘← → navigate periods, ⌘1/2/3 switch views
- 💾 **Local-first Storage** — SQLite database, all data stays on your machine, no cloud required
- 🏷️ **Custom Holidays** — Support for custom holiday data
- ⚙️ **Personalization** — Event display style, week start day, lunar calendar toggle, custom app icon

## Installation

### macOS

Download the latest `.dmg` installer from [Releases](https://gitee.com/xiaoxueblog/zhishi/releases).

> If the app won't open after installation (shows **"unidentified developer"** or **"damaged"**), run:
> ```bash
> sudo xattr -cr /Applications/Zhishi.app
> ```

## Build from Source

### Prerequisites

- **.NET 8 SDK** (see installation below)
- macOS 11.0+ (required for building DMG installer)

### Install .NET SDK

**macOS (Homebrew):**

```bash
brew install --cask dotnet-sdk
```

**macOS (Manual):**

Visit the [.NET 8 download page](https://dotnet.microsoft.com/download/dotnet/8.0) and download the **macOS Arm64** (Apple Silicon) or **macOS x64** (Intel) installer.

**Windows:**

```powershell
winget install Microsoft.DotNet.SDK.8
```

Or download from the [download page](https://dotnet.microsoft.com/download/dotnet/8.0).

**Linux (Ubuntu/Debian):**

```bash
sudo apt-get update && sudo apt-get install -y dotnet-sdk-8.0
```

**Linux (Fedora/RHEL):**

```bash
sudo dnf install dotnet-sdk-8.0
```

**Verify installation:**

```bash
dotnet --version
```

Output should show `8.x.x`.

### Clone the Repository

```bash
git clone https://gitee.com/xiaoxueblog/zhishi.git
cd zhishi
```

### Run in Development

```bash
dotnet run --project src/Zhishi
```

Or use the shortcut script:

```bash
./run.sh
```

### Build Installer

```bash
./build.sh
```

The DMG installer will be output to the `publish/` directory.

## Project Structure

```
Zhishi/
├── src/
│   ├── Zhishi/              # UI layer — Avalonia 12 desktop app entry point
│   │   ├── ViewModels/      # MVVM ViewModels
│   │   ├── Views/           # AXAML views and custom controls
│   │   ├── Services/        # App services (settings, notifications, reminders, holidays)
│   │   └── Converters/      # Value converters
│   ├── Zhishi.Core/         # Business logic layer — models, interfaces, pure services
│   │   ├── Models/          # Data models (events, categories, tags, reminders)
│   │   ├── Interfaces/      # Repository and service interfaces
│   │   └── Services/        # Calendar, lunar, holiday, recurrence services
│   └── Zhishi.Data/         # Data access layer — EF Core + SQLite
│       ├── ZhishiDbContext   # Database context
│       └── Repositories/    # Event, category, tag repositories
├── tests/
│   └── Zhishi.Tests/        # xUnit unit tests
├── docs/                     # Design documentation
├── build.sh                  # macOS packaging script (.app + .dmg)
└── run.sh                    # Dev run shortcut script
```

## Tech Stack

| Component | Technology |
|-----------|------------|
| Framework | [.NET 8](https://dotnet.microsoft.com) |
| UI Framework | [Avalonia 12](https://avaloniaui.net) |
| MVVM | [CommunityToolkit.Mvvm 8.4](https://github.com/CommunityToolkit/dotnet) |
| Database | SQLite via [EF Core 8](https://learn.microsoft.com/ef/core/) |
| DI Container | Microsoft.Extensions.Hosting |
| Platform Integration | Objective-C interop (macOS) |

## Data Storage

All data is stored locally in `~/Library/Application Support/Zhishi/`:

| File | Description |
|------|-------------|
| `zhishi.db` | Events, categories, tags, reminders (SQLite) |
| `countdowns.json` | Countdown items |
| `anniversaries.json` | Anniversary items |
| `settings.json` | App settings |
| `custom_holidays.json` | Custom holidays |
| `holidays.json` | Public holiday cache |

## Contributing

Issues and Pull Requests are welcome!

### Development Guide

1. Fork the repository
2. Create your feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add some amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## License

This project is licensed under the [MIT License](LICENSE).

## About

**Zhishi** is a thoughtfully crafted calendar app, helping you take every memorable day seriously.

If this project is helpful to you, please ⭐ Star to support!

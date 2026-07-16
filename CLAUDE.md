# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

.NET 8 SDK installed at `~/.dotnet` (not in system PATH). Always prefix commands:

```bash
export PATH="$HOME/.dotnet:$PATH" && export DOTNET_ROOT="$HOME/.dotnet"
```

Or use the project shortcut: `./run.sh`

```bash
dotnet build                          # Build solution
dotnet run --project src/Zhishi        # Run app
dotnet test                           # Run tests (xUnit, single test: --filter TestName)
./build.sh                            # Package as macOS .app + .dmg (Release, self-contained)
```

## Architecture

**Three-layer project structure:**

- `src/Zhishi` — UI layer (Avalonia 12, entry point). ViewModels, Views, Services, Converters.
- `src/Zhishi.Core` — Business logic. Models, Interfaces, static Services (CalendarService, LunarCalendarService, LocalHolidayService), RecurrenceService. No UI or data dependencies.
- `src/Zhishi.Data` — Data access. EF Core DbContext, Repositories. References Core only.
- `tests/Zhishi.Tests` — xUnit tests.

**MVVM pattern with CommunityToolkit.Mvvm 8.4.0:**
- Use `[ObservableProperty]` for bindable properties (generates `OnPropertyChanged`)
- Use `[RelayCommand]` for commands (generates `ICommand` properties)
- Use `partial void OnXxxChanged(value)` hooks for property change side-effects
- `ViewLocator` maps `*ViewModel` → `*View` by naming convention

**DI via Microsoft.Extensions.Hosting:**
- All services registered in `App.axaml.cs` → `Host.CreateDefaultBuilder().ConfigureServices()`
- Access services via `App.Services.GetRequiredService<T>()`
- `NavigationService` manages ViewModel-first navigation via `ContentControl` binding

**DI lifetimes:**
- **Singleton:** `NavigationService`, `RecurrenceService`, `ReminderService`, `MacNotificationService` (as `INotificationService`), `HolidayService` (as `IHolidayService`), `CountdownViewModel`, `AnniversaryViewModel`
- **Transient:** All repositories (`IEventRepository`, `ICategoryRepository`, `ITagRepository`), `MainWindowViewModel`, `CalendarViewModel`, `EventEditorViewModel`, `SettingsViewModel`, `YearlyOverviewViewModel`

**Database:** SQLite via EF Core 8.0.11, stored at `~/Library/Application Support/Zhishi/zhishi.db`. Auto-created via `EnsureCreated()`. Schema migration via `MigrateDatabase()` uses `PRAGMA table_info` to add columns incrementally. Seed data: 6 default EventCategories (生日/相识/友谊/偶像/工作/其他).

**File-based storage** (all in `~/Library/Application Support/Zhishi/`):

| File | What | Managed By |
|---|---|---|
| `zhishi.db` | Events, categories, tags, reminders (EF Core) | `ZhishiDbContext` |
| `countdowns.json` | Countdown items + linked CalendarEvent IDs | `CountdownViewModel` |
| `anniversaries.json` | Anniversary items + linked CalendarEvent IDs | `AnniversaryViewModel` |
| `settings.json` | Theme, display style, week start, lunar calendar | `AppSettings` |
| `custom_holidays.json` | User-defined holidays | `CustomHolidaySettings` |
| `holidays.json` | Cached API data from jiejiariapi.com | `HolidayService` |

Countdown and Anniversary items are stored as JSON but also sync to `CalendarEvent` rows in SQLite (linked via `CalendarEventId`).

## Avalonia 12 Gotchas

- `Panel.Render()` is **sealed** — extend `Canvas` or `Control` for custom drawing
- `SystemDecorations` → use `WindowDecorations`
- `TextBox.Watermark` → use `PlaceholderText`
- DatePicker `SelectedDate` is `DateTimeOffset?`, TimePicker `SelectedTime` is `TimeSpan?`
- No built-in `StringConverters.IsNotNullOrEmpty` or `ObjectConverters.GreaterThan` — use custom converters in `Converters/Converters.cs`
- Border without `Background` is **not hit-testable** — add `Background="Transparent"` for click/tap events
- Grid column syntax uses `*` not `1fr`
- Relative source binding in DataTemplates: `$parent[UserControl].((vm:XxxViewModel)DataContext).CommandName`
- `ThemeVariant.Light`/`Dark` are not compile-time constants — cannot use in `switch` expressions

## macOS Integration

- Native Objective-C interop in `App.axaml.cs` for menu localization (English → Chinese)
- `HideMacApp()` / `ForceQuitApp()` / `IsMacAppActive` via `objc_msgSend`
- Close button hides app (Cmd+H) instead of quitting; `ShutdownMode.OnExplicitShutdown`
- Notifications via `osascript` (`MacNotificationService`)
- `build.sh` packages as `.app` bundle with `.icns` icon and `.dmg` installer

## Key Patterns

- **Event colors:** `evt.Color ?? evt.Category?.Color ?? "#4A90D9"` — falls back through event override → category → default blue
- **Recurring events:** RFC 5545 RRULE strings in `CalendarEvent.RecurrenceRule`, expanded by `RecurrenceService`
- **Reminders:** `ReminderService` uses `PeriodicTimer` + `IServiceScopeFactory` to scan every minute, fires macOS notifications via `osascript`
- **Chinese locale:** Set in `Program.cs` via `CultureInfo("zh-CN")` before app starts
- **Converters:** ~25 custom converters registered in `App.axaml` resources, defined in `src/Zhishi/Converters/Converters.cs`
- **Logging:** `Host.CreateDefaultBuilder()` default providers (Console, Debug). Filter in `App.axaml.cs`: `AddFilter("Zhishi", LogLevel.Information)` — do NOT add `SetMinimumLevel(Warning)` or framework logs (Hosting, EF Core) disappear
- **Custom controls:** `OverlapTimelinePanel`, `TimelinePanel`, `TimelineHoursGrid`, `CalendarPicker`, `ScrollPicker`, `TimePickerPopup` in `Views/Controls/`

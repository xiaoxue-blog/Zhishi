using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Zhishi.Core.Interfaces;
using Zhishi.Core.Models;
using Zhishi.Core.Services;
using Zhishi.Data;
using Zhishi.Data.Repositories;
using Zhishi.Services;
using Zhishi.ViewModels;
using Zhishi.Views;

namespace Zhishi;

public partial class App : Application
{
    private IHost? _host;

    public static IServiceProvider Services { get; private set; } = null!;

    // macOS Objective-C runtime interop for standard app actions
    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr objc_getClass(string name);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr sel_registerName(string name);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr class_replaceMethod(IntPtr cls, IntPtr sel, IntPtr imp, string types);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr object_getClass(IntPtr obj);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern IntPtr objc_allocateClassPair(IntPtr superclass, string name, IntPtr extraBytes);

    [DllImport("/usr/lib/libobjc.A.dylib")]
    private static extern void objc_registerClassPair(IntPtr cls);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr msgSend(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr msgSend_p(IntPtr receiver, IntPtr selector, IntPtr arg);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr msgSend_s(IntPtr receiver, IntPtr selector, string arg);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern nint msgSend_nint(IntPtr receiver, IntPtr selector);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern IntPtr msgSend_idx(IntPtr receiver, IntPtr selector, nint index);

    [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    private static extern void msgSend_bool(IntPtr receiver, IntPtr selector, byte value);

    private static IntPtr NSApp => msgSend(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));

    // Public ObjC helpers for other classes
    internal static IntPtr GetNSApp() => NSApp;
    internal static IntPtr ObjCGetClass(string name) => objc_getClass(name);
    internal static IntPtr ObjCSelRegister(string name) => sel_registerName(name);
    internal static IntPtr ObjCMsgSend(IntPtr receiver, IntPtr selector) => msgSend(receiver, selector);
    internal static IntPtr ObjCMsgSendString(IntPtr receiver, IntPtr selector, string arg) => msgSend_s(receiver, selector, arg);
    internal static IntPtr ObjCMsgSendPtr(IntPtr receiver, IntPtr selector, IntPtr arg) => msgSend_p(receiver, selector, arg);

    /// <summary>Returns true when the macOS app is the active (frontmost) application.</summary>
    public static bool IsMacAppActive
    {
        get
        {
            try { return msgSend_nint(NSApp, sel_registerName("isActive")) != 0; }
            catch { return false; }
        }
    }

    /// <summary>Hides the entire macOS application (all windows), like Cmd+H.</summary>
    public static void HideMacApp()
    {
        try { msgSend_p(NSApp, sel_registerName("hide:"), IntPtr.Zero); }
        catch { }
    }

    /// <summary>Force-quits the application immediately, bypassing window Closing events.</summary>
    public static void ForceQuitApp()
    {
        Views.MainWindow.ForceQuit = true;
        Environment.Exit(0);
    }

    // Prevent GC of delegates passed to ObjC runtime
    private delegate void TerminateCallback(IntPtr self, IntPtr cmd, IntPtr sender);
    private static TerminateCallback? _terminateCallback;
    private static TerminateCallback? _forceQuitCallback;
    private delegate nint ShouldTerminateCallback(IntPtr self, IntPtr cmd, IntPtr app);
    private static ShouldTerminateCallback? _shouldTerminateCallback;
    private static IntPtr _quitHelper; // ObjC helper instance, kept alive

    /// <summary>
    /// Creates the ObjC quit helper and replaces terminate: on NSApplication.
    /// Menu item modification is done in LocalizeMacMenu (after native menu exists).
    /// </summary>
    private static void OverrideMacTerminate()
    {
        try
        {
            // Replace terminate: on NSApplication and its actual subclass
            _terminateCallback = (self, cmd, sender) =>
            {
                Console.WriteLine("[DEBUG] terminate: called → exiting");
                Environment.Exit(0);
            };
            var terminateImp = System.Runtime.InteropServices.Marshal.GetFunctionPointerForDelegate(_terminateCallback);
            var terminateSel = sel_registerName("terminate:");

            var nsAppClass = objc_getClass("NSApplication");
            class_replaceMethod(nsAppClass, terminateSel, terminateImp, "v@:@");

            var nsAppActualClass = object_getClass(NSApp);
            if (nsAppActualClass != nsAppClass && nsAppActualClass != IntPtr.Zero)
                class_replaceMethod(nsAppActualClass, terminateSel, terminateImp, "v@:@");

            // Create a helper ObjC class (inheriting NSObject) for the Quit menu item target
            var nsObjectClass = objc_getClass("NSObject");
            var helperClass = objc_allocateClassPair(nsObjectClass, "ZhishiQuitHelper", IntPtr.Zero);
            objc_registerClassPair(helperClass);

            _forceQuitCallback = (self, cmd, sender) =>
            {
                Console.WriteLine("[DEBUG] zhishiForceQuit: called → exiting");
                Environment.Exit(0);
            };
            var quitImp = System.Runtime.InteropServices.Marshal.GetFunctionPointerForDelegate(_forceQuitCallback);
            var quitSel = sel_registerName("zhishiForceQuit:");
            class_replaceMethod(helperClass, quitSel, quitImp, "v@:@");

            // Create and retain helper instance
            _quitHelper = msgSend(msgSend(helperClass, sel_registerName("alloc")), sel_registerName("init"));

            // Replace applicationShouldTerminate: on the NSApp delegate (handles Dock Quit)
            var nsDelegate = msgSend(NSApp, sel_registerName("delegate"));
            Console.WriteLine($"[DEBUG] NSApp delegate={nsDelegate}");
            if (nsDelegate != IntPtr.Zero)
            {
                var delegateClass = object_getClass(nsDelegate);
                Console.WriteLine($"[DEBUG] delegate class={delegateClass}");
                _shouldTerminateCallback = (self, cmd, app) =>
                {
                    Console.WriteLine("[DEBUG] applicationShouldTerminate: called → exiting");
                    Environment.Exit(0);
                    return 0; // unreachable
                };
                var shouldTermSel = sel_registerName("applicationShouldTerminate:");
                var shouldTermImp = System.Runtime.InteropServices.Marshal.GetFunctionPointerForDelegate(_shouldTerminateCallback);
                class_replaceMethod(delegateClass, shouldTermSel, shouldTermImp, "q@:@");
                Console.WriteLine("[DEBUG] applicationShouldTerminate: replaced on delegate");
            }

            Console.WriteLine($"[DEBUG] OverrideMacTerminate done: helper={_quitHelper}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEBUG] OverrideMacTerminate error: {ex.Message}");
        }
    }

    private static void SendMacSelector(string selector)
        => msgSend_p(NSApp, sel_registerName(selector), IntPtr.Zero);

    private static IntPtr MakeNSString(string s)
    {
        var nsStr = msgSend(objc_getClass("NSString"), sel_registerName("alloc"));
        return msgSend_s(nsStr, sel_registerName("initWithUTF8String:"), s);
    }

    /// <summary>
    /// Rename Avalonia's auto-generated English macOS menu items to Chinese.
    /// Returns true if items were found and renamed.
    /// </summary>
    private bool LocalizeMacMenu()
    {
        try
        {
            var mainMenu = msgSend(NSApp, sel_registerName("mainMenu"));
            if (mainMenu == IntPtr.Zero) return false;

            var appMenuItem = msgSend_idx(mainMenu, sel_registerName("itemAtIndex:"), 0);
            if (appMenuItem == IntPtr.Zero) return false;

            var submenu = msgSend(appMenuItem, sel_registerName("submenu"));
            if (submenu == IntPtr.Zero) return false;

            msgSend_p(appMenuItem, sel_registerName("setTitle:"), MakeNSString("知时"));

            var count = msgSend_nint(submenu, sel_registerName("numberOfItems"));
            if (count == 0) return false;

            var renamed = false;
            var map = new (string en, string zh)[]
            {
                ("Preferences", "偏好设置…"),
                ("Services",    "服务"),
                ("Hide Others", "隐藏其他"),
                ("Show All",    "全部显示"),
                ("Hide",        "隐藏知时"),
            };

            for (nint i = 0; i < count; i++)
            {
                var item = msgSend_idx(submenu, sel_registerName("itemAtIndex:"), i);
                var nsTitle = msgSend(item, sel_registerName("title"));
                if (nsTitle == IntPtr.Zero) continue;
                var title = Marshal.PtrToStringUTF8(msgSend(nsTitle, sel_registerName("UTF8String"))) ?? "";

                // Hide Avalonia's default About item entirely
                if (title.StartsWith("About"))
                {
                    msgSend_bool(item, sel_registerName("setHidden:"), 1);
                    renamed = true;
                    continue;
                }

                // For Quit item: enable it and redirect action to our force-quit helper
                if (title.StartsWith("Quit"))
                {
                    msgSend_p(item, sel_registerName("setTitle:"), MakeNSString("退出知时"));
                    // Clear ⌘Q key equivalent so Cmd+Q goes through Avalonia KeyBinding (shows confirm dialog)
                    msgSend_p(item, sel_registerName("setKeyEquivalent:"), MakeNSString(""));
                    if (_quitHelper != IntPtr.Zero)
                    {
                        var quitSel = sel_registerName("zhishiForceQuit:");
                        msgSend_p(item, sel_registerName("setTarget:"), _quitHelper);
                        msgSend_p(item, sel_registerName("setAction:"), quitSel);
                        msgSend_bool(item, sel_registerName("setEnabled:"), 1);
                        Console.WriteLine("[DEBUG] Quit menu item → zhishiForceQuit: (enabled, no shortcut)");
                    }
                    renamed = true;
                    continue;
                }

                foreach (var (en, zh) in map)
                {
                    if (title.StartsWith(en))
                    {
                        msgSend_p(item, sel_registerName("setTitle:"), MakeNSString(zh));
                        renamed = true;
                        break;
                    }
                }
            }
            return renamed;
        }
        catch { return false; }
    }

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging =>
            {
                // Keep all framework logs (Hosting, EF Core SQL) + app logs at Information
                logging.AddFilter("Zhishi", LogLevel.Information);
            })
            .ConfigureServices((context, services) =>
            {
                // Database
                var dbPath = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Zhishi", "zhishi.db");
                var dir = System.IO.Path.GetDirectoryName(dbPath)!;
                if (!System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);

                services.AddDbContext<ZhishiDbContext>(options =>
                    options.UseSqlite($"Data Source={dbPath}"));

                // Repositories
                services.AddTransient<IEventRepository, EventRepository>();
                services.AddTransient<ICategoryRepository, CategoryRepository>();
                services.AddTransient<ITagRepository, TagRepository>();

                // Services
                services.AddSingleton<NavigationService>();
                services.AddSingleton<RecurrenceService>();
                services.AddSingleton<IRecurrenceService>(sp => sp.GetRequiredService<RecurrenceService>());
                services.AddSingleton<INotificationService, MacNotificationService>();
                services.AddSingleton<ReminderService>();
                services.AddSingleton<IHolidayService, HolidayService>();

                // ViewModels
                services.AddTransient<MainWindowViewModel>();
                services.AddTransient<CalendarViewModel>();
                services.AddTransient<EventEditorViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<YearlyOverviewViewModel>();
                services.AddSingleton<CountdownViewModel>();
                services.AddSingleton<AnniversaryViewModel>();
            })
            .Build();

        _host.Start();
        Services = _host.Services;

        // Load saved theme overrides

        // Ensure database is created
        using (var scope = Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ZhishiDbContext>();
            db.Database.EnsureCreated();

            // Schema migration: add missing columns/tables only when needed (avoids fail-level log noise)
            MigrateDatabase(db);

            // Seed default event categories if table is empty
            var count = db.EventCategories.Count();
            if (count == 0)
            {
                var defaults = new[]
                {
                    new Zhishi.Core.Models.EventCategory { Name = "生日", Color = "#FF2D55", IsDefault = true, SortOrder = 0 },
                    new Zhishi.Core.Models.EventCategory { Name = "相识", Color = "#FF9500", IsDefault = true, SortOrder = 1 },
                    new Zhishi.Core.Models.EventCategory { Name = "友谊", Color = "#34C759", IsDefault = true, SortOrder = 2 },
                    new Zhishi.Core.Models.EventCategory { Name = "偶像", Color = "#AF52DE", IsDefault = true, SortOrder = 3 },
                    new Zhishi.Core.Models.EventCategory { Name = "工作", Color = "#007AFF", IsDefault = true, SortOrder = 4 },
                    new Zhishi.Core.Models.EventCategory { Name = "其他", Color = "#8E8E93", IsDefault = true, SortOrder = 5 },
                };
                db.EventCategories.AddRange(defaults);
                db.SaveChanges();
            }
        }

        // Initialize CategorySettings from database
        CategorySettings.Instance.Initialize(Services);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Prevent app from quitting when window is hidden; quit only via explicit call
            desktop.ShutdownMode = Avalonia.Controls.ShutdownMode.OnExplicitShutdown;

            // Apply saved app icon to Dock (deferred to ensure NSApp is ready)
            var savedIconIndex = Zhishi.Services.AppSettings.Instance.AppIconIndex;
            if (savedIconIndex > 0)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    try { ViewModels.SettingsViewModel.ApplyDockIcon(savedIconIndex); }
                    catch { }
                });
            }

            var mainWindowVm = Services.GetRequiredService<MainWindowViewModel>();
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainWindowVm,
            };

            // Make menu-bar and Dock "Quit" actually exit (not just hide)
            OverrideMacTerminate();

            // Start reminder service
            var reminderService = Services.GetRequiredService<ReminderService>();
            var notificationService = Services.GetRequiredService<INotificationService>();
            reminderService.SetNotificationService(notificationService);
            reminderService.Start();

            // Request notification permission
            _ = notificationService.RequestPermissionAsync();
        }

        // Rename Avalonia's auto-generated English items to Chinese (after NSMenu is created)
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop2)
        {
            if (desktop2.MainWindow != null)
            {
                // Avalonia creates NSMenu items lazily (first menu-open). Keep renaming until done.
                var localized = false;
                var timer = new Avalonia.Threading.DispatcherTimer
                    { Interval = TimeSpan.FromMilliseconds(100) };
                timer.Tick += (s, _) =>
                {
                    if (!localized && LocalizeMacMenu())
                        localized = true;
                };
                desktop2.MainWindow.Opened += (_, _) => timer.Start();
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Adds missing columns/tables without triggering fail-level log noise.
    /// Checks column existence via PRAGMA before running ALTER TABLE.
    /// </summary>
    private static void MigrateDatabase(ZhishiDbContext db)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            conn.Open();

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(Events)";
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                existing.Add(reader.GetString(1)); // column name
        }

        if (!existing.Contains("IsCountdown"))
            db.Database.ExecuteSqlRaw(
                "ALTER TABLE Events ADD COLUMN IsCountdown INTEGER NOT NULL DEFAULT 0");

        if (!existing.Contains("IsAnniversary"))
            db.Database.ExecuteSqlRaw(
                "ALTER TABLE Events ADD COLUMN IsAnniversary INTEGER NOT NULL DEFAULT 0");

        if (!existing.Contains("EventCategoryName"))
            db.Database.ExecuteSqlRaw(
                "ALTER TABLE Events ADD COLUMN EventCategoryName TEXT");

        // EventCategories table — CREATE TABLE IF NOT EXISTS is silent when table exists
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS EventCategories (
                Id INTEGER NOT NULL CONSTRAINT PK_EventCategories PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Color TEXT NOT NULL,
                IsDefault INTEGER NOT NULL DEFAULT 0,
                SortOrder INTEGER NOT NULL DEFAULT 0
            )");
        db.Database.ExecuteSqlRaw(
            "CREATE UNIQUE INDEX IF NOT EXISTS IX_EventCategories_Name ON EventCategories(Name)");
    }
}

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zhishi.Core.Interfaces;
using Zhishi.Data;

namespace Zhishi.Services;

public class ReminderService
{
    private CancellationTokenSource? _cts;
    private readonly IServiceScopeFactory _scopeFactory;
    private INotificationService? _notificationService;

    public event Func<string, string, Task>? OnReminderTriggered;

    public ReminderService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public void SetNotificationService(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _ = ScanLoopAsync(_cts.Token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts = null;
    }

    private async Task ScanLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        await ScanRemindersAsync();

        while (!ct.IsCancellationRequested)
        {
            try { await timer.WaitForNextTickAsync(ct); }
            catch (OperationCanceledException) { break; }
            await ScanRemindersAsync();
        }
    }

    private async Task ScanRemindersAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ZhishiDbContext>();
            var now = DateTime.Now;

            var pendingReminders = await db.Reminders
                .Include(r => r.Event)
                .Where(r => !r.IsTriggered)
                .ToListAsync();

            foreach (var reminder in pendingReminders)
            {
                if (reminder.Event == null) continue;

                var triggerTime = reminder.Event.StartTime.AddMinutes(-reminder.MinutesBefore);
                if (now >= triggerTime)
                {
                    reminder.IsTriggered = true;
                    await db.SaveChangesAsync();

                    var title = $"📅 {reminder.Event.Title}";
                    var body = reminder.MinutesBefore == 0
                        ? "现在开始"
                        : $"{reminder.MinutesBefore} 分钟后开始";

                    if (_notificationService != null)
                        await _notificationService.ShowNotificationAsync(title, body);

                    if (OnReminderTriggered != null)
                        await OnReminderTriggered.Invoke(title, body);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Reminder scan error: {ex.Message}");
        }
    }
}

using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Zhishi.Core.Interfaces;

namespace Zhishi.Services;

public class MacNotificationService : INotificationService
{
    public async Task RequestPermissionAsync()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return;

        // On macOS, notification permissions are handled via the OS dialog
        // when the first notification is sent. For Avalonia apps, we use
        // osascript as a fallback since native UNUserNotificationCenter
        // requires Objective-C interop.
        await Task.CompletedTask;
    }

    public async Task ShowNotificationAsync(string title, string body)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return;

        try
        {
            var escapedTitle = title.Replace("\"", "\\\"");
            var escapedBody = body.Replace("\"", "\\\"");

            var script = $"display notification \"{escapedBody}\" with title \"{escapedTitle}\" subtitle \"知时\"";

            var process = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "/usr/bin/osascript",
                    Arguments = $"-e '{script}'",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                }
            };
            process.Start();
            await process.WaitForExitAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Notification failed: {ex.Message}");
        }
    }

    public async Task ScheduleNotificationAsync(string title, string body, DateTime triggerTime)
    {
        // For scheduled notifications, we store them and check via the ReminderService timer
        // macOS `at` command or launchd could be used for system-level scheduling
        // For now, we rely on the in-app ReminderService
        await Task.CompletedTask;
    }

    public async Task CancelAllNotificationsAsync()
    {
        await Task.CompletedTask;
    }
}

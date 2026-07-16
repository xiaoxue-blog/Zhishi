namespace Zhishi.Core.Interfaces;

public interface INotificationService
{
    Task RequestPermissionAsync();
    Task ShowNotificationAsync(string title, string body);
    Task ScheduleNotificationAsync(string title, string body, DateTime triggerTime);
    Task CancelAllNotificationsAsync();
}

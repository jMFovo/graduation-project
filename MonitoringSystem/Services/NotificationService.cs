using System.Threading;
#if ANDROID
using Android;
using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using Microsoft.Maui.ApplicationModel;
#endif

namespace MonitoringSystem.Services;

public class NotificationService : INotificationService
{
#if ANDROID
    private const string ChannelId = "warehouse_alarm_channel";
    private const string ChannelName = "仓库报警通知";
    private static int _notificationId = 1000;
    private static bool _channelCreated;
#endif

    public Task NotifyAsync(string title, string message)
    {
#if ANDROID
        var activity = Platform.CurrentActivity;
        if (activity is null)
        {
            return Task.CompletedTask;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            var hasPermission = ContextCompat.CheckSelfPermission(activity, Manifest.Permission.PostNotifications) == Permission.Granted;
            if (!hasPermission)
            {
                return Task.CompletedTask;
            }
        }

        var manager = activity.GetSystemService(Android.Content.Context.NotificationService) as NotificationManager;
        if (manager is null)
        {
            return Task.CompletedTask;
        }

        if (!_channelCreated && OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            var importance = OperatingSystem.IsAndroidVersionAtLeast(24) ? NotificationImportance.High : NotificationImportance.Default;
            var channel = new NotificationChannel(ChannelId, ChannelName, importance)
            {
                Description = "温湿度报警与预警通知"
            };
            manager.CreateNotificationChannel(channel);
            _channelCreated = true;
        }

        var packageName = activity.PackageName;
        if (string.IsNullOrWhiteSpace(packageName))
        {
            return Task.CompletedTask;
        }

        var launchIntent = activity.PackageManager?.GetLaunchIntentForPackage(packageName);
        var flags = PendingIntentFlags.UpdateCurrent;
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            flags |= PendingIntentFlags.Immutable;
        }

        var pendingIntent = PendingIntent.GetActivity(activity, 0, launchIntent, flags);

        var builder = new NotificationCompat.Builder(activity, ChannelId)
            .SetContentTitle(title)
            .SetContentText(message)
            .SetSmallIcon(activity.ApplicationInfo?.Icon ?? Android.Resource.Drawable.IcDialogInfo)
            .SetPriority((int)NotificationPriority.High)
            .SetAutoCancel(true)
            .SetContentIntent(pendingIntent);

        manager.Notify(Interlocked.Increment(ref _notificationId), builder.Build());
        return Task.CompletedTask;
#else
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (Application.Current?.Windows.FirstOrDefault()?.Page is Page page)
            {
                await page.DisplayAlert(title, message, "确定");
            }
        });

        return Task.CompletedTask;
#endif
    }
}

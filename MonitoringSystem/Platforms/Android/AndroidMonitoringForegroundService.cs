#if ANDROID
using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using Microsoft.Maui.ApplicationModel;
using MonitoringSystem.Services;

namespace MonitoringSystem;

// Android 下通过前台服务挂出常驻通知，尽量避免应用切到后台后被系统暂停。
// 注意：真正的轮询逻辑仍然在 DashboardViewModel 中运行；这里主要提供系统级“后台运行提示”和保活能力。
public sealed class AndroidMonitoringForegroundService : IMonitoringForegroundService
{
    public Task StartAsync(string title, string message)
    {
        try
        {
            var activity = Platform.CurrentActivity;
            if (activity is null)
            {
                return Task.CompletedTask;
            }

            var intent = new Intent(activity, typeof(MonitoringKeepAliveService));
            intent.SetAction(MonitoringKeepAliveService.ActionStart);
            intent.PutExtra(MonitoringKeepAliveService.ExtraTitle, title);
            intent.PutExtra(MonitoringKeepAliveService.ExtraMessage, message);

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                // Android 8.0 以后启动后台保活服务必须使用 StartForegroundService，
                // 并且服务内部需要尽快调用 StartForeground 显示常驻通知。
                activity.StartForegroundService(intent);
            }
            else
            {
                activity.StartService(intent);
            }
        }
        catch
        {
            // 某些机型或权限策略下前台服务可能启动失败，此时退化为普通前台监控，
            // 避免因为保活能力不可用而直接导致页面闪退。
        }

        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        try
        {
            var activity = Platform.CurrentActivity;
            if (activity is null)
            {
                return Task.CompletedTask;
            }

            var intent = new Intent(activity, typeof(MonitoringKeepAliveService));
            intent.SetAction(MonitoringKeepAliveService.ActionStop);
            activity.StartService(intent);
        }
        catch
        {
        }

        return Task.CompletedTask;
    }
}

[Service(Exported = false, ForegroundServiceType = Android.Content.PM.ForegroundService.TypeDataSync)]
public sealed class MonitoringKeepAliveService : Service
{
    public const string ChannelId = "warehouse_monitor_keepalive_channel";
    public const string ChannelName = "温湿度后台监控";
    public const string ActionStart = "monitoring.start";
    public const string ActionStop = "monitoring.stop";
    public const string ExtraTitle = "title";
    public const string ExtraMessage = "message";
    private const int NotificationId = 3001;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        // 接收到停止动作时移除前台通知并结束服务。
        var action = intent?.Action;
        if (action == ActionStop)
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(24))
            {
                StopForeground(StopForegroundFlags.Remove);
            }
            else
            {
#pragma warning disable CA1416
                StopForeground(true);
#pragma warning restore CA1416
            }

            StopSelf();
            return StartCommandResult.NotSticky;
        }

        var title = intent?.GetStringExtra(ExtraTitle) ?? "温湿度监控运行中";
        var message = intent?.GetStringExtra(ExtraMessage) ?? "后台监控已启用";

        var manager = GetSystemService(NotificationService) as NotificationManager;
        if (manager is null)
        {
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            // Android 8.0 以后所有通知都必须属于某个 NotificationChannel。
            var channel = new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Low)
            {
                Description = "保持温湿度监控在后台持续运行"
            };
            manager.CreateNotificationChannel(channel);
        }

        var launchIntent = PackageManager?.GetLaunchIntentForPackage(PackageName!);
        var pendingIntentFlags = PendingIntentFlags.UpdateCurrent;
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            pendingIntentFlags |= PendingIntentFlags.Immutable;
        }

        var pendingIntent = PendingIntent.GetActivity(this, 0, launchIntent, pendingIntentFlags);

        var notification = new NotificationCompat.Builder(this, ChannelId)
            .SetContentTitle(title)
            .SetContentText(message)
            .SetSmallIcon(ApplicationInfo?.Icon ?? Android.Resource.Drawable.IcDialogInfo)
            .SetOngoing(true)
            .SetOnlyAlertOnce(true)
            .SetContentIntent(pendingIntent)
            .Build();

        // 进入前台服务状态后，系统会把该服务视为正在执行用户可感知的任务，
        // 从而降低应用退到后台后被立即暂停或杀掉的概率。
        StartForeground(NotificationId, notification);
        return StartCommandResult.Sticky;
    }
}
#endif

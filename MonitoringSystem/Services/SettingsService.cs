using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

// 负责读写本地偏好设置，保存通信参数和轮询策略。
public class SettingsService : ISettingsService
{
    private const string IpKey = "modbus_ip";
    private const string PortKey = "modbus_port";
    private const string StationKey = "modbus_station";
    private const string PollKey = "polling_seconds";
    private const string AlarmIntervalKey = "alarm_interval_seconds";
    private const string SelectedPointKey = "selected_point_id";

    public AppSettings Load()
    {
        return new AppSettings
        {
            ModbusIp = Preferences.Get(IpKey, "127.0.0.1"),
            ModbusPort = Preferences.Get(PortKey, 502),
            Station = (byte)Preferences.Get(StationKey, 1),
            PollingSeconds = Preferences.Get(PollKey, 2),
            AlarmIntervalSeconds = Preferences.Get(AlarmIntervalKey, 60),
            SelectedPointId = Preferences.Get(SelectedPointKey, 0)
        };
    }

    public void Save(AppSettings settings)
    {
        Preferences.Set(IpKey, settings.ModbusIp);
        Preferences.Set(PortKey, settings.ModbusPort);
        Preferences.Set(StationKey, settings.Station);
        Preferences.Set(PollKey, settings.PollingSeconds);
        Preferences.Set(AlarmIntervalKey, settings.AlarmIntervalSeconds);
        Preferences.Set(SelectedPointKey, settings.SelectedPointId);
    }
}

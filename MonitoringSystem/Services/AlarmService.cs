using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

// 集中处理阈值判级与执行器联动规则，避免页面层重复判断。
public class AlarmService : IAlarmService
{
    public AlarmLevel Evaluate(double temperature, double humidity, ThresholdSetting threshold)
    {
        // 先判断报警区间，确保严重异常优先级最高。
        var isTempAlarm = temperature <= threshold.TempAlarmLow || temperature >= threshold.TempAlarmHigh;
        var isHumAlarm = humidity <= threshold.HumAlarmLow || humidity >= threshold.HumAlarmHigh;
        if (isTempAlarm || isHumAlarm)
        {
            return AlarmLevel.Alarm;
        }

        var isTempWarn = temperature <= threshold.TempWarningLow || temperature >= threshold.TempWarningHigh;
        var isHumWarn = humidity <= threshold.HumWarningLow || humidity >= threshold.HumWarningHigh;
        if (isTempWarn || isHumWarn)
        {
            return AlarmLevel.Warning;
        }

        return AlarmLevel.Normal;
    }

    public void ApplyActuatorPolicy(TelemetrySnapshot snapshot, ThresholdSetting threshold)
    {
        // 当前版本使用预警阈值作为联动边界，提前对环境做预防性调整。
        snapshot.CoolingOn = snapshot.Temperature >= threshold.TempWarningHigh;
        snapshot.HeatingOn = snapshot.Temperature <= threshold.TempWarningLow;
        snapshot.DehumidifierOn = snapshot.Humidity >= threshold.HumWarningHigh;
        snapshot.HumidifierOn = snapshot.Humidity <= threshold.HumWarningLow;
    }
}

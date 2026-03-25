using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

public class AlarmService : IAlarmService
{
    public AlarmLevel Evaluate(double temperature, double humidity, ThresholdSetting threshold)
    {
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
        snapshot.CoolingOn = snapshot.Temperature >= threshold.TempWarningHigh;
        snapshot.HeatingOn = snapshot.Temperature <= threshold.TempWarningLow;
        snapshot.DehumidifierOn = snapshot.Humidity >= threshold.HumWarningHigh;
        snapshot.HumidifierOn = snapshot.Humidity <= threshold.HumWarningLow;
    }
}

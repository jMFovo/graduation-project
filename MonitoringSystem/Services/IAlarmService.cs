using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

public interface IAlarmService
{
    AlarmLevel Evaluate(double temperature, double humidity, ThresholdSetting threshold);
    void ApplyActuatorPolicy(TelemetrySnapshot snapshot, ThresholdSetting threshold);
}

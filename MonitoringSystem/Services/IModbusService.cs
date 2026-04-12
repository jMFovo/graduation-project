using MonitoringSystem.Models;

namespace MonitoringSystem.Services;

public interface IModbusService
{
    bool IsConnected { get; }
    string? LastError { get; }
    Task<bool> ConnectAsync(AppSettings settings, CancellationToken cancellationToken = default);
    Task<bool> ReconnectAsync(CancellationToken cancellationToken = default);
    Task<TelemetrySnapshot> ReadSnapshotAsync(MonitoringPoint point, ThresholdSetting threshold, CancellationToken cancellationToken = default);
    Task WriteActuatorsAsync(TelemetrySnapshot snapshot, CancellationToken cancellationToken = default);
    void Disconnect();
}

using HslCommunication.ModBus;
using MonitoringSystem.Models;

using HslCommunication.Core;
using HslCommunication;

namespace MonitoringSystem.Services;

// 封装 Modbus TCP 连接、读数与线圈写入，屏蔽底层通信细节。
// 在业务层看来，只需要调用 ConnectAsync、ReadSnapshotAsync 和 WriteActuatorsAsync；
// 具体的寄存器读取、浮点数解析、线圈写入、连接中断识别都集中在这里处理。
public class ModbusService : IModbusService
{
    private readonly IAlarmService _alarmService;
    private ModbusTcpNet? _client;
    private bool _isConnected;
    private AppSettings? _lastSettings;

    public ModbusService(IAlarmService alarmService)
    {
        _alarmService = alarmService;
    }

    public bool IsConnected => _isConnected;
    public string? LastError { get; private set; }

    public Task<bool> ConnectAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        // 每次重连前先关闭旧连接，避免连接状态残留。
        _client?.ConnectClose();
        _isConnected = false;
        LastError = null;
        _lastSettings = settings;

        _client = new ModbusTcpNet(settings.ModbusIp, settings.ModbusPort, settings.Station)
        {
            // 与 Modbus Slave 当前使用的 32 位浮点排列保持一致。
            // Modbus Slave 中一个 32 Bit Float 占两个保持寄存器，例如温度地址 0、湿度地址 2。
            DataFormat = DataFormat.ABCD
        };
        var result = _client.ConnectServer();
        _isConnected = result.IsSuccess;
        if (!result.IsSuccess)
        {
            LastError = $"无法连接到 Modbus TCP 服务器 {settings.ModbusIp}:{settings.ModbusPort}。{FormatMessage(result.Message)}";
        }

        return Task.FromResult(result.IsSuccess);
    }

    public Task<bool> ReconnectAsync(CancellationToken cancellationToken = default)
    {
        if (_lastSettings is null)
        {
            LastError = "当前没有可用的连接参数，无法自动重连。";
            return Task.FromResult(false);
        }

        return ConnectAsync(_lastSettings, cancellationToken);
    }

    public Task<TelemetrySnapshot> ReadSnapshotAsync(MonitoringPoint point, ThresholdSetting threshold, CancellationToken cancellationToken = default)
    {
        if (_client is null || !_isConnected)
        {
            LastError = "尚未建立有效的 Modbus TCP 连接。";
            throw new InvalidOperationException(LastError);
        }

        // 温湿度均按 float 读取，每个值占用两个保持寄存器。
        // 点位表中保存的 TemperatureAddress 和 HumidityAddress 决定读取哪个寄存器位置。
        OperateResult<float> tempResult;
        try
        {
            tempResult = _client.ReadFloat(point.TemperatureAddress.ToString());
        }
        catch (Exception ex)
        {
            MarkDisconnected($"读取点位“{point.Name}”温度失败，地址 {point.TemperatureAddress}。错误信息：{ex.Message}");
            throw new InvalidOperationException(LastError);
        }

        if (!tempResult.IsSuccess)
        {
            var message = $"读取点位“{point.Name}”温度失败，地址 {point.TemperatureAddress}。{FormatMessage(tempResult.Message)}";
            HandleOperationFailure(tempResult.Message, message);
            throw new InvalidOperationException(LastError);
        }

        OperateResult<float> humResult;
        try
        {
            humResult = _client.ReadFloat(point.HumidityAddress.ToString());
        }
        catch (Exception ex)
        {
            MarkDisconnected($"读取点位“{point.Name}”湿度失败，地址 {point.HumidityAddress}。错误信息：{ex.Message}");
            throw new InvalidOperationException(LastError);
        }

        if (!humResult.IsSuccess)
        {
            var message = $"读取点位“{point.Name}”湿度失败，地址 {point.HumidityAddress}。{FormatMessage(humResult.Message)}";
            HandleOperationFailure(humResult.Message, message);
            throw new InvalidOperationException(LastError);
        }

        var temp = tempResult.Content;
        var hum = humResult.Content;

        var alarm = _alarmService.Evaluate(temp, hum, threshold);
        // TelemetrySnapshot 是实时监控页使用的“当前状态对象”，既包含读数，也包含状态和执行器开关。
        var snapshot = new TelemetrySnapshot
        {
            PointId = point.Id,
            PointName = point.Name,
            Timestamp = DateTime.Now,
            Temperature = Math.Round(temp, 2),
            Humidity = Math.Round(hum, 2),
            AlarmLevel = alarm
        };

        // 读数判级后继续计算执行器联动结果，后续由 WriteActuatorsAsync 写入线圈。
        _alarmService.ApplyActuatorPolicy(snapshot, threshold);
        LastError = null;
        return Task.FromResult(snapshot);
    }

    public Task WriteActuatorsAsync(TelemetrySnapshot snapshot, CancellationToken cancellationToken = default)
    {
        if (_client is null || !_isConnected)
        {
            LastError = "当前未连接 Modbus TCP 服务器，无法写入执行器状态。";
            throw new InvalidOperationException(LastError);
        }

        // 线圈地址 0~3 分别对应制冷、制热、加湿、除湿。
        OperateResult coolingResult;
        try
        {
            coolingResult = _client.Write("0", snapshot.CoolingOn);
        }
        catch (Exception ex)
        {
            MarkDisconnected($"写入制冷线圈失败。错误信息：{ex.Message}");
            throw new InvalidOperationException(LastError);
        }

        if (!coolingResult.IsSuccess)
        {
            HandleOperationFailure(coolingResult.Message, $"写入制冷线圈失败。{FormatMessage(coolingResult.Message)}");
            throw new InvalidOperationException(LastError);
        }

        OperateResult heatingResult;
        try
        {
            heatingResult = _client.Write("1", snapshot.HeatingOn);
        }
        catch (Exception ex)
        {
            MarkDisconnected($"写入制热线圈失败。错误信息：{ex.Message}");
            throw new InvalidOperationException(LastError);
        }

        if (!heatingResult.IsSuccess)
        {
            HandleOperationFailure(heatingResult.Message, $"写入制热线圈失败。{FormatMessage(heatingResult.Message)}");
            throw new InvalidOperationException(LastError);
        }

        OperateResult humidifierResult;
        try
        {
            humidifierResult = _client.Write("2", snapshot.HumidifierOn);
        }
        catch (Exception ex)
        {
            MarkDisconnected($"写入加湿线圈失败。错误信息：{ex.Message}");
            throw new InvalidOperationException(LastError);
        }

        if (!humidifierResult.IsSuccess)
        {
            HandleOperationFailure(humidifierResult.Message, $"写入加湿线圈失败。{FormatMessage(humidifierResult.Message)}");
            throw new InvalidOperationException(LastError);
        }

        OperateResult dehumidifierResult;
        try
        {
            dehumidifierResult = _client.Write("3", snapshot.DehumidifierOn);
        }
        catch (Exception ex)
        {
            MarkDisconnected($"写入除湿线圈失败。错误信息：{ex.Message}");
            throw new InvalidOperationException(LastError);
        }

        if (!dehumidifierResult.IsSuccess)
        {
            HandleOperationFailure(dehumidifierResult.Message, $"写入除湿线圈失败。{FormatMessage(dehumidifierResult.Message)}");
            throw new InvalidOperationException(LastError);
        }

        LastError = null;
        return Task.CompletedTask;
    }

    public void Disconnect()
    {
        _client?.ConnectClose();
        _isConnected = false;
        LastError = null;
    }

    private static string FormatMessage(string? message)
    {
        return string.IsNullOrWhiteSpace(message) ? string.Empty : $"错误信息：{message}";
    }

    private void HandleOperationFailure(string? sourceMessage, string userMessage)
    {
        // 部分 HslCommunication 操作失败并不会直接抛异常，而是返回 IsSuccess=false。
        // 这里统一判断是否属于连接类错误，便于 DashboardViewModel 自动重连。
        if (IsConnectionFailure(sourceMessage))
        {
            MarkDisconnected(userMessage);
            return;
        }

        LastError = userMessage;
    }

    private void MarkDisconnected(string message)
    {
        LastError = message;
        _isConnected = false;
        _client?.ConnectClose();
    }

    private static bool IsConnectionFailure(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        var value = message.ToLowerInvariant();
        return value.Contains("connection abort")
               || value.Contains("connection reset")
               || value.Contains("forcibly closed")
               || value.Contains("socket")
               || value.Contains("timed out")
               || value.Contains("broken pipe")
               || value.Contains("network");
    }
}



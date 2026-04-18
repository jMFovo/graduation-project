using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using System.Collections.ObjectModel;
using System.Text;

namespace MonitoringSystem.ViewModels;

// 历史页 ViewModel，负责条件查询、统计汇总和 CSV 导出。
// 该页面不直接生成图表，主要保证历史记录列表、统计信息和数据导出稳定可用。
public partial class HistoryViewModel : BaseViewModel
{
    private readonly ILocalDatabaseService _databaseService;
    private bool _isLoading;
    private bool _hasQueried;

    [ObservableProperty]
    private DateTime startDate = DateTime.Now.AddHours(-1);

    [ObservableProperty]
    private DateTime endDate = DateTime.Now;

    [ObservableProperty]
    private string summary = string.Empty;

    [ObservableProperty]
    private MonitoringPoint? selectedPoint;

    [ObservableProperty]
    private RangeOption? selectedRange;

    [ObservableProperty]
    private bool hasHistoryData;

    [ObservableProperty]
    private string temperatureStats = "温度统计：-";

    [ObservableProperty]
    private string humidityStats = "湿度统计：-";

    [ObservableProperty]
    private string alarmStats = "报警统计：-";

    public ObservableCollection<MonitoringPoint> Points { get; } = [];
    public ObservableCollection<HistoryReadingViewItem> Items { get; } = [];
    public ObservableCollection<string> ComparisonLines { get; } = [];
    public ObservableCollection<RangeOption> RangeOptions { get; } =
    [
        new RangeOption("近10分钟", TimeSpan.FromMinutes(10)),
        new RangeOption("近1小时", TimeSpan.FromHours(1)),
        new RangeOption("近1天", TimeSpan.FromDays(1)),
        new RangeOption("近半个月", TimeSpan.FromDays(15))
    ];

    public bool HasQueried
    {
        get => _hasQueried;
        set => SetProperty(ref _hasQueried, value);
    }

    public HistoryViewModel(ILocalDatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "历史数据";
    }

    partial void OnSelectedPointChanged(MonitoringPoint? value)
    {
        if (value is not null && !_isLoading)
        {
            _ = RefreshAsync(includeComparison: false);
        }
    }

    partial void OnSelectedRangeChanged(RangeOption? value)
    {
        if (value is null || _isLoading)
        {
            return;
        }

        ApplyRange(value.Range);
        _ = RefreshAsync(includeComparison: HasQueried);
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        // 先加载点位与默认时间范围，再决定是否自动刷新列表。
        _isLoading = true;

        var points = await _databaseService.GetPointsAsync();
        Points.Clear();
        foreach (var point in points)
        {
            Points.Add(point);
        }

        SelectedRange ??= RangeOptions.FirstOrDefault();
        if (SelectedRange is not null)
        {
            ApplyRange(SelectedRange.Range);
        }

        SelectedPoint = Points.FirstOrDefault(x => x.Id == SelectedPoint?.Id) ?? Points.FirstOrDefault();
        HasQueried = false;
        _isLoading = false;

        await RefreshAsync(includeComparison: false);
    }

    [RelayCommand]
    private async Task QueryAsync()
    {
        HasQueried = true;
        await RefreshAsync(includeComparison: true);
    }

    [RelayCommand]
    private async Task UpdateAsync()
    {
        await RefreshAsync(includeComparison: HasQueried);
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        if (SelectedPoint is null)
        {
            Summary = "请先选择点位后再导出。";
            return;
        }

        var rows = await _databaseService.QueryReadingsAsync(StartDate, EndDate, SelectedPoint.Id);
        if (rows.Count == 0)
        {
            Summary = "当前查询范围内没有可导出的历史数据。";
            return;
        }

        var safePointName = string.Concat(SelectedPoint.Name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(safePointName))
        {
            safePointName = $"point_{SelectedPoint.Id}";
        }

        // 导出文件写入缓存目录，再交给系统分享面板处理。
        // 这样用户可以直接分享到微信、QQ、文件管理器等位置，比写到系统根目录更容易找到。
        var file = Path.Combine(FileSystem.CacheDirectory, $"history_{safePointName}_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        var sb = new StringBuilder();
        sb.AppendLine("Id,PointName,Timestamp,Temperature,Humidity,AlarmLevel,AlarmStatus,HandledBy,HandledAt,ClearedBy,ClearedAt,RecoveredAt,Synced");
        foreach (var row in rows.OrderBy(x => x.Timestamp))
        {
            sb.AppendLine($"{row.Id},{row.PointName},{row.Timestamp:yyyy-MM-dd HH:mm:ss},{row.Temperature:F1},{row.Humidity:F1},{row.AlarmLevel},{row.AlarmRecordStatus},{row.HandledBy},{FormatNullableDate(row.HandledAt)},{row.ClearedBy},{FormatNullableDate(row.ClearedAt)},{FormatNullableDate(row.RecoveredAt)},{row.Synced}");
        }

        await File.WriteAllTextAsync(file, sb.ToString(), Encoding.UTF8);
        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = $"分享 {SelectedPoint.Name} 历史数据",
            File = new ShareFile(file)
        });

        Summary = $"已生成 {SelectedPoint.Name} 在 {GetRangeLabel()} 内的历史数据 CSV，并打开系统分享。";
    }

    private async Task RefreshAsync(bool includeComparison)
    {
        if (SelectedPoint is null)
        {
            ClearAll("请先在管理界面添加点位。");
            return;
        }

        // 历史页以单点位查询为主，多点位信息仅作为摘要对比展示。
        // 查询结果来自 SQLite 中的 sensor_readings 表，时间精确到秒。
        var rows = await _databaseService.QueryReadingsAsync(StartDate, EndDate, SelectedPoint.Id);
        var threshold = await _databaseService.GetThresholdAsync(SelectedPoint.Id);

        FillHistoryItems(rows, threshold);
        HasHistoryData = rows.Count > 0;

        TemperatureStats = rows.Count == 0
            ? "温度统计：-"
            : $"温度统计：最大 {rows.Max(x => x.Temperature):F1} ℃ | 最小 {rows.Min(x => x.Temperature):F1} ℃ | 平均 {rows.Average(x => x.Temperature):F1} ℃";
        HumidityStats = rows.Count == 0
            ? "湿度统计：-"
            : $"湿度统计：最大 {rows.Max(x => x.Humidity):F1} % | 最小 {rows.Min(x => x.Humidity):F1} % | 平均 {rows.Average(x => x.Humidity):F1} %";
        AlarmStats = rows.Count == 0
            ? "报警统计：-"
            : $"报警统计：当前列表中报警级记录 {rows.Count(x => x.AlarmLevel == AlarmLevel.Alarm)} 条，预警级记录 {rows.Count(x => x.AlarmLevel == AlarmLevel.Warning)} 条";

        if (includeComparison)
        {
            var allRows = await _databaseService.QueryReadingsAsync(StartDate, EndDate);
            BuildComparisonLines(allRows);
        }
        else
        {
            ComparisonLines.Clear();
        }

        Summary = rows.Count == 0
            ? $"{SelectedPoint.Name} 在 {GetRangeLabel()} 内暂无历史数据。"
            : $"{SelectedPoint.Name} | {GetRangeLabel()} | 共 {rows.Count} 条记录";
    }

    private void ClearAll(string message)
    {
        Summary = message;
        HasHistoryData = false;
        HasQueried = false;
        Items.Clear();
        ComparisonLines.Clear();
        TemperatureStats = "温度统计：-";
        HumidityStats = "湿度统计：-";
        AlarmStats = "报警统计：-";
    }

    private void FillHistoryItems(List<SensorReading> rows, ThresholdSetting threshold)
    {
        // 对旧数据补算等级，保证未预先标记的记录也能正确着色。
        Items.Clear();
        foreach (var row in rows.OrderByDescending(x => x.Timestamp))
        {
            Items.Add(new HistoryReadingViewItem
            {
                Id = row.Id,
                PointId = row.PointId,
                PointName = row.PointName,
                Timestamp = row.Timestamp,
                Temperature = row.Temperature,
                Humidity = row.Humidity,
                AlarmLevel = row.AlarmLevel == AlarmLevel.Normal
                    ? EvaluateLevel(row.Temperature, row.Humidity, threshold)
                    : row.AlarmLevel,
                AlarmRecordId = row.AlarmRecordId,
                AlarmRecordStatus = row.AlarmRecordStatus,
                HandledBy = row.HandledBy,
                HandledAt = row.HandledAt,
                ClearedBy = row.ClearedBy,
                ClearedAt = row.ClearedAt,
                RecoveredAt = row.RecoveredAt
            });
        }
    }

    private void BuildComparisonLines(List<SensorReading> allRows)
    {
        // 多点位摘要只保留数量和均值，避免历史页信息过载。
        ComparisonLines.Clear();

        foreach (var group in allRows.GroupBy(x => new { x.PointId, x.PointName }).OrderBy(x => x.Key.PointName))
        {
            ComparisonLines.Add(
                $"{group.Key.PointName} | 记录 {group.Count()} | 报警 {group.Count(x => x.AlarmLevel == AlarmLevel.Alarm)} | 温度均值 {group.Average(x => x.Temperature):F1} ℃ | 湿度均值 {group.Average(x => x.Humidity):F1} %");
        }
    }

    private void ApplyRange(TimeSpan range)
    {
        EndDate = DateTime.Now;
        StartDate = EndDate - range;
    }

    private string GetRangeLabel()
    {
        return SelectedRange?.Label ?? "近1小时";
    }

    private static string FormatNullableDate(DateTime? dateTime)
    {
        return dateTime?.ToString("yyyy-MM-dd HH:mm:ss") ?? string.Empty;
    }

    private static AlarmLevel EvaluateLevel(double temperature, double humidity, ThresholdSetting threshold)
    {
        var alarm = temperature <= threshold.TempAlarmLow
            || temperature >= threshold.TempAlarmHigh
            || humidity <= threshold.HumAlarmLow
            || humidity >= threshold.HumAlarmHigh;

        if (alarm)
        {
            return AlarmLevel.Alarm;
        }

        var warning = temperature <= threshold.TempWarningLow
            || temperature >= threshold.TempWarningHigh
            || humidity <= threshold.HumWarningLow
            || humidity >= threshold.HumWarningHigh;

        return warning ? AlarmLevel.Warning : AlarmLevel.Normal;
    }

    public sealed record RangeOption(string Label, TimeSpan Range);
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using System.Collections.ObjectModel;

namespace MonitoringSystem.ViewModels;

// 趋势分析页 ViewModel，负责把历史记录转换成图表点数据。
// 图表采用自绘控件而不是第三方图表库，主要是为了避免不同安卓模拟器或真机字体/渲染兼容问题。
public partial class TrendAnalysisViewModel : BaseViewModel
{
    private readonly ILocalDatabaseService _databaseService;
    private bool _isLoading;

    [ObservableProperty]
    private MonitoringPoint? selectedPoint;

    [ObservableProperty]
    private RangeOption? selectedRange;

    [ObservableProperty]
    private string summary = "请选择点位并点击“生成趋势图”。";

    [ObservableProperty]
    private string temperatureStats = "温度统计：--";

    [ObservableProperty]
    private string humidityStats = "湿度统计：--";

    [ObservableProperty]
    private bool hasChartData;

    public ObservableCollection<MonitoringPoint> Points { get; } = [];
    public ObservableCollection<SimpleHistoryChartPoint> ChartPoints { get; } = [];
    public ObservableCollection<RangeOption> RangeOptions { get; } =
    [
        new RangeOption("近10分钟", TimeSpan.FromMinutes(10)),
        new RangeOption("近1小时", TimeSpan.FromHours(1)),
        new RangeOption("近1天", TimeSpan.FromDays(1)),
        new RangeOption("近半个月", TimeSpan.FromDays(15))
    ];

    public TrendAnalysisViewModel(ILocalDatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "趋势分析";
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;

        var points = await _databaseService.GetPointsAsync();
        Points.Clear();
        foreach (var point in points)
        {
            Points.Add(point);
        }

        SelectedRange ??= RangeOptions.FirstOrDefault();
        SelectedPoint ??= Points.FirstOrDefault();

        _isLoading = false;
    }

    [RelayCommand]
    private async Task BuildChartAsync()
    {
        if (SelectedPoint is null || SelectedRange is null)
        {
            Summary = "请先选择点位和时间范围。";
            return;
        }

        // 趋势页按当前点位和时间范围重新生成一组自绘图数据。
        // ChartPoints 只保存绘图需要的时间、温度、湿度和高亮等级，真正绘制由 SimpleHistoryChartView 完成。
        var end = DateTime.Now;
        var start = end - SelectedRange.Range;
        var rows = await _databaseService.QueryReadingsAsync(start, end, SelectedPoint.Id);
        var threshold = await _databaseService.GetThresholdAsync(SelectedPoint.Id);

        ChartPoints.Clear();
        foreach (var row in rows.OrderBy(x => x.Timestamp))
        {
            ChartPoints.Add(new SimpleHistoryChartPoint
            {
                Timestamp = row.Timestamp,
                Temperature = row.Temperature,
                Humidity = row.Humidity,
                TemperatureLevel = EvaluateTemperatureLevel(row.Temperature, threshold),
                HumidityLevel = EvaluateHumidityLevel(row.Humidity, threshold)
            });
        }

        HasChartData = ChartPoints.Count > 0;

        if (!HasChartData)
        {
            Summary = $"{SelectedPoint.Name} 在 {SelectedRange.Label} 内暂无趋势数据。";
            TemperatureStats = "温度统计：--";
            HumidityStats = "湿度统计：--";
            return;
        }

        TemperatureStats = $"温度统计：最大 {rows.Max(x => x.Temperature):F1} ℃ | 最小 {rows.Min(x => x.Temperature):F1} ℃ | 平均 {rows.Average(x => x.Temperature):F1} ℃";
        HumidityStats = $"湿度统计：最大 {rows.Max(x => x.Humidity):F1} % | 最小 {rows.Min(x => x.Humidity):F1} % | 平均 {rows.Average(x => x.Humidity):F1} %";
        Summary = $"{SelectedPoint.Name} | {SelectedRange.Label} | 共 {rows.Count} 条趋势数据";
    }

    private static AlarmLevel EvaluateTemperatureLevel(double value, ThresholdSetting threshold)
    {
        // 图上高亮只区分正常、预警、报警三种等级。
        // 正常点使用温度/湿度曲线颜色，预警点显示黄色，报警点显示红色。
        if (value <= threshold.TempAlarmLow || value >= threshold.TempAlarmHigh)
        {
            return AlarmLevel.Alarm;
        }

        if (value <= threshold.TempWarningLow || value >= threshold.TempWarningHigh)
        {
            return AlarmLevel.Warning;
        }

        return AlarmLevel.Normal;
    }

    private static AlarmLevel EvaluateHumidityLevel(double value, ThresholdSetting threshold)
    {
        if (value <= threshold.HumAlarmLow || value >= threshold.HumAlarmHigh)
        {
            return AlarmLevel.Alarm;
        }

        if (value <= threshold.HumWarningLow || value >= threshold.HumWarningHigh)
        {
            return AlarmLevel.Warning;
        }

        return AlarmLevel.Normal;
    }

    public sealed record RangeOption(string Label, TimeSpan Range);
}

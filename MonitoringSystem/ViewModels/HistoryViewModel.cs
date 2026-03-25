using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.Kernel;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MonitoringSystem.Models;
using MonitoringSystem.Services;
using SkiaSharp;
using System.Collections.ObjectModel;
using System.Text;

namespace MonitoringSystem.ViewModels;

public partial class HistoryViewModel : BaseViewModel
{
    private readonly ILocalDatabaseService _databaseService;

    [ObservableProperty]
    private DateTime startDate = DateTime.Now.AddHours(-1);

    [ObservableProperty]
    private DateTime endDate = DateTime.Now;

    [ObservableProperty]
    private string summary = string.Empty;

    [ObservableProperty]
    private MonitoringPoint? selectedPoint;

    [ObservableProperty]
    private string selectedRangeKey = "1h";

    [ObservableProperty]
    private RangeOption? selectedRange;

    [ObservableProperty]
    private ISeries[] combinedSeries = [];

    [ObservableProperty]
    private Axis[] xAxes = [];

    [ObservableProperty]
    private Axis[] yAxes = [];

    [ObservableProperty]
    private bool hasHistoryData;

    public ObservableCollection<MonitoringPoint> Points { get; } = [];
    public ObservableCollection<HistoryReadingViewItem> Items { get; } = [];
    public ObservableCollection<RangeOption> RangeOptions { get; } =
    [
        new RangeOption("近10分钟", "10m"),
        new RangeOption("近1小时", "1h"),
        new RangeOption("近1天", "1d"),
        new RangeOption("近半个月", "15d")
    ];

    public HistoryViewModel(ILocalDatabaseService databaseService)
    {
        _databaseService = databaseService;
        Title = "历史查询";
        ResetAxes();
    }

    partial void OnSelectedPointChanged(MonitoringPoint? value)
    {
        if (value is not null)
        {
            _ = RefreshAsync();
        }
    }

    partial void OnSelectedRangeChanged(RangeOption? value)
    {
        if (value is null)
        {
            return;
        }

        SelectedRangeKey = value.Key;
        ApplyRange(value.Key);
        _ = RefreshAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        var points = await _databaseService.GetPointsAsync();

        Points.Clear();
        foreach (var point in points)
        {
            Points.Add(point);
        }

        SelectedPoint = Points.FirstOrDefault();
        SelectedRange = RangeOptions.FirstOrDefault(x => x.Key == SelectedRangeKey) ?? RangeOptions.First();

        if (SelectedPoint is null)
        {
            Summary = "请先在管理界面添加点位。";
            HasHistoryData = false;
            Items.Clear();
            CombinedSeries = [];
            return;
        }

        ApplyRange(SelectedRangeKey);
        await RefreshAsync();
    }

    [RelayCommand]
    private Task QueryAsync()
    {
        return RefreshAsync();
    }

    [RelayCommand]
    private Task UpdateAsync()
    {
        return RefreshAsync();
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
        var file = Path.Combine(FileSystem.AppDataDirectory, $"history_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        var sb = new StringBuilder();
        sb.AppendLine("Id,PointName,Timestamp,Temperature,Humidity,AlarmLevel,Synced");
        foreach (var row in rows)
        {
            sb.AppendLine($"{row.Id},{row.PointName},{row.Timestamp:yyyy-MM-dd HH:mm:ss},{row.Temperature},{row.Humidity},{row.AlarmLevel},{row.Synced}");
        }

        await File.WriteAllTextAsync(file, sb.ToString(), Encoding.UTF8);
        Summary = $"已导出 {SelectedPoint.Name} 的历史数据：{file}";
    }

    private void ApplyRange(string? rangeKey)
    {
        var end = DateTime.Now;
        var start = rangeKey switch
        {
            "10m" => end.AddMinutes(-10),
            "1h" => end.AddHours(-1),
            "1d" => end.AddDays(-1),
            "15d" => end.AddDays(-15),
            _ => end.AddHours(-1)
        };

        StartDate = start;
        EndDate = end;
    }

    private string GetRangeLabel()
    {
        return SelectedRange?.Label ?? "近1小时";
    }

    private async Task RefreshAsync()
    {
        if (SelectedPoint is null)
        {
            Summary = "请先选择一个点位。";
            HasHistoryData = false;
            Items.Clear();
            CombinedSeries = [];
            ResetAxes();
            return;
        }

        var rows = await _databaseService.QueryReadingsAsync(StartDate, EndDate, SelectedPoint.Id);
        var threshold = await _databaseService.GetThresholdAsync(SelectedPoint.Id);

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
                AlarmLevel = EvaluateLevel(row.Temperature, row.Humidity, threshold),
                HandledBy = row.HandledBy,
                HandledAt = row.HandledAt
            });
        }

        BuildCombinedChart(rows.OrderBy(x => x.Timestamp).ToList(), threshold);
        HasHistoryData = rows.Count > 0;

        var normal = Items.Count(x => x.AlarmLevel == AlarmLevel.Normal);
        var warning = Items.Count(x => x.AlarmLevel == AlarmLevel.Warning);
        var alarm = Items.Count(x => x.AlarmLevel == AlarmLevel.Alarm);
        Summary = rows.Count == 0
            ? $"{SelectedPoint.Name} 在 {GetRangeLabel()} 内暂无历史数据。"
            : $"{SelectedPoint.Name} | {GetRangeLabel()} | 共 {rows.Count} 条 | 正常 {normal} | 预警 {warning} | 报警 {alarm}";
    }

    private void BuildCombinedChart(List<SensorReading> rows, ThresholdSetting threshold)
    {
        if (rows.Count == 0)
        {
            CombinedSeries = [];
            ResetAxes();
            return;
        }

        var tempLine = new List<DateTimePoint>(rows.Count);
        var humLine = new List<DateTimePoint>(rows.Count);

        var tempNormalMarks = new List<DateTimePoint>();
        var tempWarningMarks = new List<DateTimePoint>();
        var tempAlarmMarks = new List<DateTimePoint>();
        var humNormalMarks = new List<DateTimePoint>();
        var humWarningMarks = new List<DateTimePoint>();
        var humAlarmMarks = new List<DateTimePoint>();

        var tempRangeCandidates = new List<double>(rows.Count * 5);
        var humRangeCandidates = new List<double>(rows.Count * 5);

        foreach (var row in rows)
        {
            tempLine.Add(new DateTimePoint(row.Timestamp, row.Temperature));
            humLine.Add(new DateTimePoint(row.Timestamp, row.Humidity));

            switch (EvaluateTemperatureLevel(row.Temperature, threshold))
            {
                case AlarmLevel.Alarm:
                    tempAlarmMarks.Add(new DateTimePoint(row.Timestamp, row.Temperature));
                    break;
                case AlarmLevel.Warning:
                    tempWarningMarks.Add(new DateTimePoint(row.Timestamp, row.Temperature));
                    break;
                default:
                    tempNormalMarks.Add(new DateTimePoint(row.Timestamp, row.Temperature));
                    break;
            }

            switch (EvaluateHumidityLevel(row.Humidity, threshold))
            {
                case AlarmLevel.Alarm:
                    humAlarmMarks.Add(new DateTimePoint(row.Timestamp, row.Humidity));
                    break;
                case AlarmLevel.Warning:
                    humWarningMarks.Add(new DateTimePoint(row.Timestamp, row.Humidity));
                    break;
                default:
                    humNormalMarks.Add(new DateTimePoint(row.Timestamp, row.Humidity));
                    break;
            }

            tempRangeCandidates.AddRange([row.Temperature, threshold.TempWarningLow, threshold.TempWarningHigh, threshold.TempAlarmLow, threshold.TempAlarmHigh]);
            humRangeCandidates.AddRange([row.Humidity, threshold.HumWarningLow, threshold.HumWarningHigh, threshold.HumAlarmLow, threshold.HumAlarmHigh]);
        }

        var axisStepTicks = BuildTimeStepTicks(rows);
        var (tempMin, tempMax) = BuildAxisRange(tempRangeCandidates);
        var (humMin, humMax) = BuildAxisRange(humRangeCandidates);

        XAxes =
        [
            new Axis
            {
                Labeler = FormatAxisTime,
                LabelsRotation = 35,
                TextSize = 10,
                MinStep = axisStepTicks,
                UnitWidth = axisStepTicks * 1.6,
                MinLimit = rows.First().Timestamp.Ticks,
                MaxLimit = rows.Last().Timestamp.Ticks
            }
        ];

        YAxes =
        [
            new Axis
            {
                Name = "温度(℃)",
                Position = AxisPosition.Start,
                MinLimit = tempMin,
                MaxLimit = tempMax,
                MinStep = 5,
                TextSize = 10
            },
            new Axis
            {
                Name = "湿度(%RH)",
                Position = AxisPosition.End,
                MinLimit = humMin,
                MaxLimit = humMax,
                MinStep = 5,
                TextSize = 10
            }
        ];

        CombinedSeries =
        [
            CreateBaseLineSeries("温度", tempLine, SKColors.DodgerBlue, 0),
            CreateBaseLineSeries("湿度", humLine, SKColors.MediumSeaGreen, 1),
            CreateMarkerSeries("温度-正常", tempNormalMarks, SKColors.DodgerBlue, 0, 7),
            CreateMarkerSeries("温度-预警", tempWarningMarks, SKColors.Goldenrod, 0, 10),
            CreateMarkerSeries("温度-报警", tempAlarmMarks, SKColors.IndianRed, 0, 10),
            CreateMarkerSeries("湿度-正常", humNormalMarks, SKColors.MediumSeaGreen, 1, 7),
            CreateMarkerSeries("湿度-预警", humWarningMarks, SKColors.Goldenrod, 1, 10),
            CreateMarkerSeries("湿度-报警", humAlarmMarks, SKColors.IndianRed, 1, 10)
        ];
    }

    private void ResetAxes()
    {
        XAxes =
        [
            new Axis
            {
                Labels = [],
                LabelsRotation = 35,
                TextSize = 10,
                MinStep = TimeSpan.FromSeconds(1).Ticks,
                UnitWidth = TimeSpan.FromSeconds(1).Ticks,
                Labeler = FormatAxisTime
            }
        ];

        YAxes =
        [
            new Axis
            {
                Name = "温度(℃)",
                Position = AxisPosition.Start,
                MinStep = 5,
                TextSize = 10
            },
            new Axis
            {
                Name = "湿度(%RH)",
                Position = AxisPosition.End,
                MinStep = 5,
                TextSize = 10
            }
        ];
    }

    private static long BuildTimeStepTicks(List<SensorReading> rows)
    {
        if (rows.Count < 2)
        {
            return TimeSpan.FromMinutes(1).Ticks;
        }

        var rangeTicks = Math.Max((rows.Last().Timestamp - rows.First().Timestamp).Ticks, TimeSpan.FromMinutes(1).Ticks);
        var targetStep = rangeTicks / 4d;

        long[] candidates =
        [
            TimeSpan.FromSeconds(10).Ticks,
            TimeSpan.FromSeconds(30).Ticks,
            TimeSpan.FromMinutes(1).Ticks,
            TimeSpan.FromMinutes(2).Ticks,
            TimeSpan.FromMinutes(5).Ticks,
            TimeSpan.FromMinutes(10).Ticks,
            TimeSpan.FromMinutes(30).Ticks,
            TimeSpan.FromHours(1).Ticks,
            TimeSpan.FromHours(3).Ticks,
            TimeSpan.FromHours(6).Ticks,
            TimeSpan.FromDays(1).Ticks
        ];

        foreach (var candidate in candidates)
        {
            if (candidate >= targetStep)
            {
                return candidate;
            }
        }

        return TimeSpan.FromDays(1).Ticks;
    }

    private static string FormatAxisTime(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return string.Empty;
        }

        var ticks = (long)Math.Round(value);
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
        {
            return string.Empty;
        }

        return new DateTime(ticks).ToString("MM-dd HH:mm:ss");
    }

    private static (double Min, double Max) BuildAxisRange(List<double> values)
    {
        if (values.Count == 0)
        {
            return (0, 10);
        }

        var min = values.Min();
        var max = values.Max();
        var minLimit = Math.Floor(min / 5d) * 5d;
        var maxLimit = Math.Ceiling(max / 5d) * 5d;

        if (Math.Abs(maxLimit - minLimit) < 0.001)
        {
            minLimit -= 5;
            maxLimit += 5;
        }

        return (minLimit, maxLimit);
    }

    private static ISeries CreateBaseLineSeries(string name, List<DateTimePoint> values, SKColor color, int yAxisIndex)
    {
        return new LineSeries<DateTimePoint>
        {
            Name = name,
            Values = values,
            GeometrySize = 0,
            LineSmoothness = 0,
            Fill = null,
            Stroke = new SolidColorPaint(color, 1),
            ScalesYAt = yAxisIndex,
            IsHoverable = false,
            IsVisibleAtLegend = true,
            XToolTipLabelFormatter = FormatTooltipTime,
            YToolTipLabelFormatter = point => BuildTooltipValue(point, name)
        };
    }

    private static ISeries CreateMarkerSeries(string name, List<DateTimePoint> values, SKColor color, int yAxisIndex, float geometrySize)
    {
        return new ScatterSeries<DateTimePoint>
        {
            Name = name,
            Values = values,
            GeometrySize = geometrySize,
            Stroke = new SolidColorPaint(color, 1.5f),
            Fill = new SolidColorPaint(color),
            ScalesYAt = yAxisIndex,
            IsVisibleAtLegend = false,
            XToolTipLabelFormatter = FormatTooltipTime,
            YToolTipLabelFormatter = point => BuildTooltipValue(point, name)
        };
    }

    private static string FormatTooltipTime(ChartPoint point)
    {
        if (point.Context.DataSource is DateTimePoint dateTimePoint)
        {
            return $"时间: {dateTimePoint.DateTime:yyyy-MM-dd HH:mm:ss}";
        }

        var ticks = (long)Math.Round(point.Coordinate.SecondaryValue);
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
        {
            return "时间: -";
        }

        return $"时间: {new DateTime(ticks):yyyy-MM-dd HH:mm:ss}";
    }

    private static string BuildTooltipValue(ChartPoint point, string seriesName)
    {
        var parts = seriesName.Split('-');
        var metric = parts[0];
        var status = parts.Length > 1 ? parts[1] : "正常";
        var unit = metric == "温度" ? "℃" : "%";
        return $"{metric}: {point.Coordinate.PrimaryValue:F1} {unit} | 状态: {status}";
    }

    private static AlarmLevel EvaluateTemperatureLevel(double temperature, ThresholdSetting threshold)
    {
        if (temperature <= threshold.TempAlarmLow || temperature >= threshold.TempAlarmHigh)
        {
            return AlarmLevel.Alarm;
        }

        if (temperature <= threshold.TempWarningLow || temperature >= threshold.TempWarningHigh)
        {
            return AlarmLevel.Warning;
        }

        return AlarmLevel.Normal;
    }

    private static AlarmLevel EvaluateHumidityLevel(double humidity, ThresholdSetting threshold)
    {
        if (humidity <= threshold.HumAlarmLow || humidity >= threshold.HumAlarmHigh)
        {
            return AlarmLevel.Alarm;
        }

        if (humidity <= threshold.HumWarningLow || humidity >= threshold.HumWarningHigh)
        {
            return AlarmLevel.Warning;
        }

        return AlarmLevel.Normal;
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

    public sealed record RangeOption(string Label, string Key);
}

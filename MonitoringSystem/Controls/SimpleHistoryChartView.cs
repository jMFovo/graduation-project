using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using MonitoringSystem.Models;
using System.Collections;
using System.Collections.Specialized;

namespace MonitoringSystem.Controls;

// 轻量自绘趋势图控件，用于稳定显示温湿度走势和预警/报警高亮点。
public sealed class SimpleHistoryChartView : GraphicsView, IDrawable
{
    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(SimpleHistoryChartView),
        null,
        propertyChanged: OnItemsSourceChanged);

    public static readonly BindableProperty EmptyTextProperty = BindableProperty.Create(
        nameof(EmptyText),
        typeof(string),
        typeof(SimpleHistoryChartView),
        "暂无图表数据",
        propertyChanged: OnChartPropertyChanged);

    private INotifyCollectionChanged? _observableItemsSource;

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    public SimpleHistoryChartView()
    {
        Drawable = this;
        HeightRequest = 380;
        BackgroundColor = Colors.White;
    }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        var points = ItemsSource?.Cast<SimpleHistoryChartPoint>().OrderBy(x => x.Timestamp).ToList() ?? [];
        if (points.Count == 0)
        {
            canvas.FontColor = Color.FromArgb("#6B7280");
            canvas.FontSize = 14;
            canvas.DrawString(EmptyText, dirtyRect, HorizontalAlignment.Center, VerticalAlignment.Center);
            canvas.RestoreState();
            return;
        }

        const float left = 52f;
        const float right = 52f;
        const float top = 22f;
        const float bottom = 42f;
        var plot = new RectF(left, top, Math.Max(10, dirtyRect.Width - left - right), Math.Max(10, dirtyRect.Height - top - bottom));

        var tempValues = points.Select(x => x.Temperature).ToList();
        var humValues = points.Select(x => x.Humidity).ToList();
        var (tempMin, tempMax) = BuildAxisRange(tempValues);
        var (humMin, humMax) = BuildAxisRange(humValues);

        DrawGrid(canvas, plot);
        DrawAxes(canvas, plot);
        DrawSeries(canvas, plot, points, tempMin, tempMax, Colors.DodgerBlue, isTemperature: true);
        DrawSeries(canvas, plot, points, humMin, humMax, Colors.MediumSeaGreen, isTemperature: false);
        DrawHighlights(canvas, plot, points, tempMin, tempMax, humMin, humMax);
        DrawBottomLabels(canvas, plot, points);
        DrawAxisLabels(canvas, plot, tempMin, tempMax, humMin, humMax);
        DrawLegend(canvas, plot);

        canvas.RestoreState();
    }

    private static void OnItemsSourceChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is not SimpleHistoryChartView view)
        {
            return;
        }

        view.DetachCollectionChanged(oldValue);
        view.AttachCollectionChanged(newValue);
        view.Invalidate();
    }

    private static void OnChartPropertyChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        if (bindable is SimpleHistoryChartView view)
        {
            view.Invalidate();
        }
    }

    private void AttachCollectionChanged(object? source)
    {
        _observableItemsSource = source as INotifyCollectionChanged;
        if (_observableItemsSource is not null)
        {
            _observableItemsSource.CollectionChanged += OnItemsCollectionChanged;
        }
    }

    private void DetachCollectionChanged(object? source)
    {
        var observable = source as INotifyCollectionChanged ?? _observableItemsSource;
        if (observable is not null)
        {
            observable.CollectionChanged -= OnItemsCollectionChanged;
        }

        _observableItemsSource = null;
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(Invalidate);
    }

    private static void DrawLegend(ICanvas canvas, RectF plot)
    {
        canvas.FontSize = 13;
        canvas.FontColor = Color.FromArgb("#1F2937");
        canvas.DrawString("温度", new RectF(plot.Left, 2, 50, 18), HorizontalAlignment.Left, VerticalAlignment.Top);
        canvas.FillColor = Colors.DodgerBlue;
        canvas.FillCircle(plot.Left + 36, 11, 4);

        canvas.FontColor = Color.FromArgb("#1F2937");
        canvas.DrawString("湿度", new RectF(plot.Left + 52, 2, 50, 18), HorizontalAlignment.Left, VerticalAlignment.Top);
        canvas.FillColor = Colors.MediumSeaGreen;
        canvas.FillCircle(plot.Left + 88, 11, 4);

        canvas.FontColor = Color.FromArgb("#1F2937");
        canvas.DrawString("预警点", new RectF(plot.Left + 106, 2, 60, 18), HorizontalAlignment.Left, VerticalAlignment.Top);
        canvas.FillColor = Colors.Goldenrod;
        canvas.FillCircle(plot.Left + 148, 11, 4);

        canvas.FontColor = Color.FromArgb("#1F2937");
        canvas.DrawString("报警点", new RectF(plot.Left + 166, 2, 60, 18), HorizontalAlignment.Left, VerticalAlignment.Top);
        canvas.FillColor = Colors.IndianRed;
        canvas.FillCircle(plot.Left + 208, 11, 4);
    }

    private static void DrawAxes(ICanvas canvas, RectF plot)
    {
        canvas.StrokeColor = Color.FromArgb("#9CA3AF");
        canvas.StrokeSize = 1;
        canvas.DrawLine(plot.Left, plot.Top, plot.Left, plot.Bottom);
        canvas.DrawLine(plot.Right, plot.Top, plot.Right, plot.Bottom);
        canvas.DrawLine(plot.Left, plot.Bottom, plot.Right, plot.Bottom);
    }

    private static void DrawGrid(ICanvas canvas, RectF plot)
    {
        canvas.StrokeColor = Color.FromArgb("#E5E7EB");
        canvas.StrokeSize = 1;

        for (var i = 0; i <= 4; i++)
        {
            var y = plot.Bottom - plot.Height * i / 4f;
            canvas.DrawLine(plot.Left, y, plot.Right, y);
        }
    }

    private static void DrawSeries(ICanvas canvas, RectF plot, IReadOnlyList<SimpleHistoryChartPoint> points, double min, double max, Color color, bool isTemperature)
    {
        canvas.StrokeColor = color;
        canvas.StrokeSize = 2;
        canvas.FillColor = color;

        PointF? previous = null;
        for (var i = 0; i < points.Count; i++)
        {
            var x = points.Count == 1
                ? plot.Left + plot.Width / 2f
                : plot.Left + plot.Width * i / (points.Count - 1f);

            var value = isTemperature ? points[i].Temperature : points[i].Humidity;
            var ratio = max - min < 0.001 ? 0.5f : (float)((value - min) / (max - min));
            var y = plot.Bottom - plot.Height * ratio;
            var current = new PointF((float)x, (float)y);

            if (previous is not null)
            {
                canvas.DrawLine(previous.Value, current);
            }

            canvas.FillCircle(current, 3.5f);
            previous = current;
        }
    }

    private static void DrawHighlights(ICanvas canvas, RectF plot, IReadOnlyList<SimpleHistoryChartPoint> points, double tempMin, double tempMax, double humMin, double humMax)
    {
        for (var i = 0; i < points.Count; i++)
        {
            var x = points.Count == 1
                ? plot.Left + plot.Width / 2f
                : plot.Left + plot.Width * i / (points.Count - 1f);

            DrawHighlightPoint(canvas, x, plot, points[i].Temperature, tempMin, tempMax, points[i].TemperatureLevel);
            DrawHighlightPoint(canvas, x, plot, points[i].Humidity, humMin, humMax, points[i].HumidityLevel);
        }
    }

    private static void DrawHighlightPoint(ICanvas canvas, float x, RectF plot, double value, double min, double max, AlarmLevel level)
    {
        if (level == AlarmLevel.Normal)
        {
            return;
        }

        var ratio = max - min < 0.001 ? 0.5f : (float)((value - min) / (max - min));
        var y = plot.Bottom - plot.Height * ratio;

        canvas.FillColor = level == AlarmLevel.Alarm ? Colors.IndianRed : Colors.Goldenrod;
        canvas.FillCircle(x, y, 5.5f);
    }

    private static void DrawBottomLabels(ICanvas canvas, RectF plot, IReadOnlyList<SimpleHistoryChartPoint> points)
    {
        canvas.FontColor = Color.FromArgb("#6B7280");
        canvas.FontSize = 10;

        foreach (var index in BuildTickIndexes(points.Count))
        {
            var x = points.Count == 1
                ? plot.Left + plot.Width / 2f
                : plot.Left + plot.Width * index / (points.Count - 1f);
            var label = points[index].Timestamp.ToString("MM-dd HH:mm");
            canvas.DrawString(label, (float)x - 28, plot.Bottom + 6, 56, 28, HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }

    private static void DrawAxisLabels(ICanvas canvas, RectF plot, double tempMin, double tempMax, double humMin, double humMax)
    {
        canvas.FontSize = 10;

        for (var i = 0; i <= 4; i++)
        {
            var y = plot.Bottom - plot.Height * i / 4f;

            var tempValue = tempMin + (tempMax - tempMin) * i / 4d;
            canvas.FontColor = Colors.DodgerBlue;
            canvas.DrawString($"{tempValue:F0}", 0, y - 8, plot.Left - 8, 16, HorizontalAlignment.Right, VerticalAlignment.Center);

            var humValue = humMin + (humMax - humMin) * i / 4d;
            canvas.FontColor = Colors.MediumSeaGreen;
            canvas.DrawString($"{humValue:F0}", plot.Right + 8, y - 8, 40, 16, HorizontalAlignment.Left, VerticalAlignment.Center);
        }
    }

    private static List<int> BuildTickIndexes(int count)
    {
        if (count <= 1)
        {
            return [0];
        }

        var result = new HashSet<int> { 0, count - 1 };
        var desired = Math.Min(4, count - 1);
        for (var i = 1; i < desired; i++)
        {
            result.Add((count - 1) * i / desired);
        }

        return result.OrderBy(x => x).ToList();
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
}

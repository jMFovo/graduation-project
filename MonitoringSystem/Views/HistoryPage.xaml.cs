using MonitoringSystem.Models;
using MonitoringSystem.ViewModels;
using System.Text;

namespace MonitoringSystem.Views;

public partial class HistoryPage : ContentPage
{
    private readonly HistoryViewModel _viewModel;

    public HistoryPage(HistoryViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadCommand.ExecuteAsync(null);
    }

    private async void OnOpenTrendAnalysisClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(TrendAnalysisPage));
    }

    private async void OnHandledByClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: HistoryReadingViewItem item })
        {
            return;
        }

        var builder = new StringBuilder();
        builder.AppendLine($"报警状态：{item.AlarmRecordStatusText}");
        builder.AppendLine($"处理人：{item.HandledBy}");
        builder.AppendLine($"处理时间：{item.HandledAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "未记录"}");

        if (!string.IsNullOrWhiteSpace(item.ClearedBy))
        {
            builder.AppendLine($"解除人：{item.ClearedBy}");
            builder.AppendLine($"解除时间：{item.ClearedAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "未记录"}");
        }

        if (item.RecoveredAt.HasValue)
        {
            builder.AppendLine($"恢复时间：{item.RecoveredAt.Value:yyyy-MM-dd HH:mm:ss}");
        }

        await DisplayAlert("报警处理信息", builder.ToString(), "确定");
    }
}

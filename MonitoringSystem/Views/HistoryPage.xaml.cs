using MonitoringSystem.Models;
using MonitoringSystem.ViewModels;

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

    private async void OnHandledByClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: HistoryReadingViewItem item })
        {
            return;
        }

        var handledAtText = item.HandledAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "未知时间";
        await DisplayAlert("报警处理信息", $"处理人：{item.HandledBy}\n处理时间：{handledAtText}", "确定");
    }
}

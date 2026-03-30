using MonitoringSystem.ViewModels;

namespace MonitoringSystem.Views;

public partial class AdminPage : ContentPage
{
    private readonly AdminViewModel _viewModel;
    private readonly IDispatcherTimer _dutyRefreshTimer;

    public AdminPage(AdminViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;

        _dutyRefreshTimer = Dispatcher.CreateTimer();
        _dutyRefreshTimer.Interval = TimeSpan.FromSeconds(5);
        _dutyRefreshTimer.Tick += async (_, _) =>
        {
            try
            {
                await _viewModel.RefreshDutyPanelCommand.ExecuteAsync(null);
            }
            catch
            {
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await _viewModel.LoadCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            await MainThread.InvokeOnMainThreadAsync(() => DisplayAlert("管理页加载失败", ex.Message, "确定"));
        }

        _dutyRefreshTimer.Start();
    }

    protected override void OnDisappearing()
    {
        _dutyRefreshTimer.Stop();
        base.OnDisappearing();
    }
}

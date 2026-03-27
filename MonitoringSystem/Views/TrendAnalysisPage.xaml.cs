using MonitoringSystem.ViewModels;

namespace MonitoringSystem.Views;

public partial class TrendAnalysisPage : ContentPage
{
    private readonly TrendAnalysisViewModel _viewModel;

    public TrendAnalysisPage(TrendAnalysisViewModel viewModel)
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
}

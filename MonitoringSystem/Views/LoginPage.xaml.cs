using MonitoringSystem.ViewModels;

namespace MonitoringSystem.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        viewModel.LoginSucceeded = async () =>
        {
            if (Application.Current is App app)
            {
                await app.ShowShellAsync();
            }
        };
    }
}

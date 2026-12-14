using Microsoft.Maui.Controls;
using Zenova.Core.Pages;

namespace Zenova.Android;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new NavigationPage(new AuthPage())
        {
            BarBackgroundColor = Color.FromArgb("#0F0C29"),
            BarTextColor = Color.FromArgb("#F4F4F8")
        });
    }
}

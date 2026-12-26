using Microsoft.Maui.Controls;

namespace Zenova.Android;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(
        IActivationState? activationState)
    {
        return new Window(
            new NavigationPage(new StartupPage())
            {
                BarBackgroundColor =
                    Color.FromArgb("#0F0C29"),

                BarTextColor = Colors.White
            });
    }
}

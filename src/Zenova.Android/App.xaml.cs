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
        var title = new Label
        {
            Text = "ZENOVA",
            FontSize = 36,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#FFFFFF"),
            HorizontalOptions = LayoutOptions.Center
        };

        var status = new Label
        {
            Text = "DIAGNOSTIC TEST",
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#A29BFE"),
            HorizontalOptions = LayoutOptions.Center
        };

        var message = new Label
        {
            Text = "If you can see this screen, " +
                   "the Android application is rendering UI successfully.",
            FontSize = 16,
            TextColor = Colors.White,
            HorizontalTextAlignment = TextAlignment.Center,
            HorizontalOptions = LayoutOptions.Center
        };

        var page = new ContentPage
        {
            BackgroundColor = Color.FromArgb("#0F0C29"),
            Content = new VerticalStackLayout
            {
                Padding = 30,
                Spacing = 24,
                VerticalOptions = LayoutOptions.Center,
                Children =
                {
                    title,
                    status,
                    message
                }
            }
        };

        return new Window(page);
    }
}

using Microsoft.Maui.Controls;

namespace Zenova.Core.Pages;

public sealed class PostImageViewerPage : ContentPage
{
    public PostImageViewerPage(ImageSource imageSource)
    {
        BackgroundColor = Colors.Black;
        NavigationPage.SetHasNavigationBar(this, false);

        var image = new Image
        {
            Source = imageSource,
            Aspect = Aspect.AspectFit,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };

        var closeButton = new Button
        {
            Text = "✕",
            FontSize = 24,
            TextColor = Colors.White,
            BackgroundColor = Color.FromArgb("#99000000"),
            CornerRadius = 24,
            WidthRequest = 48,
            HeightRequest = 48,
            Padding = 0,
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 18, 18, 0)
        };
        closeButton.Clicked += async (_, _) => await Navigation.PopModalAsync();

        Content = new Grid
        {
            Children =
            {
                image,
                closeButton
            }
        };
    }
}

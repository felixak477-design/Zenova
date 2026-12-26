namespace Zenova.Core.Pages;

public sealed class NotificationsPage : ContentPage
{
    public NotificationsPage()
    {
        Title = "Notifications";
        BackgroundColor = Color.FromArgb("#0B0920");

        var back = new Button
        {
            Text = "‹",
            FontSize = 30,
            TextColor = Colors.White,
            BackgroundColor = Colors.Transparent,
            HorizontalOptions = LayoutOptions.Start,
            Padding = new Thickness(8, 0)
        };
        back.Clicked += async (_, _) => await Navigation.PopAsync();

        var heading = new Label
        {
            Text = "Notifications",
            FontSize = 25,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.White,
            VerticalOptions = LayoutOptions.Center
        };

        var empty = new VerticalStackLayout
        {
            Spacing = 12,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = "♧",
                    FontSize = 54,
                    TextColor = Color.FromArgb("#A66BFF"),
                    HorizontalTextAlignment = TextAlignment.Center
                },
                new Label
                {
                    Text = "You're all caught up",
                    FontSize = 19,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    HorizontalTextAlignment = TextAlignment.Center
                },
                new Label
                {
                    Text = "New activity and updates will appear here.",
                    FontSize = 13,
                    TextColor = Color.FromArgb("#B8B5D1"),
                    HorizontalTextAlignment = TextAlignment.Center
                }
            }
        };

        Grid.SetColumn(back, 0);
        Grid.SetColumn(heading, 1);

        Content = new Grid
        {
            RowDefinitions = new RowDefinitionCollection
            {
                new(GridLength.Auto),
                new(GridLength.Star)
            },
            Children =
            {
                new Grid
                {
                    Padding = new Thickness(12, 10),
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new(GridLength.Auto),
                        new(GridLength.Star)
                    },
                    Children = { back, heading }
                },
                empty
            }
        };
        Grid.SetRow(empty, 1);
    }
}

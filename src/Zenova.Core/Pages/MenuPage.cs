using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public sealed class MenuPage : ContentPage
{
    private readonly AppwriteClientService _appwrite = new();

    public MenuPage()
    {
        Title = "Menu";
        BackgroundColor = Color.FromArgb("#0B0920");

        var root = new VerticalStackLayout { Spacing = 0, Padding = new Thickness(16, 12) };
        var header = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Auto) }, Margin = new Thickness(2, 4, 2, 16) };
        header.Add(new Label { Text = "Menu", FontSize = 30, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center });
        var settings = new Button { Text = "⚙", FontSize = 23, BackgroundColor = Colors.Transparent, TextColor = Colors.White };
        settings.Clicked += async (_, _) => await Navigation.PushAsync(new SettingsPage());
        header.Add(settings, 1);
        root.Children.Add(header);

        var profileCard = new Border
        {
            BackgroundColor = Color.FromArgb("#211A3A"),
            Stroke = Color.FromArgb("#514078"),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
            Padding = new Thickness(14),
            Content = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) },
                Children =
                {
                    new Border
                    {
                        WidthRequest = 54, HeightRequest = 54, StrokeThickness = 0,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 27 },
                        BackgroundColor = Color.FromArgb("#7047B5"),
                        Content = new Label { Text = "Z", FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
                    },
                    new VerticalStackLayout
                    {
                        Spacing = 3, VerticalOptions = LayoutOptions.Center, Margin = new Thickness(12,0),
                        Children =
                        {
                            new Label { Text = "Your profile", FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = Colors.White },
                            new Label { Text = "View your profile", FontSize = 13, TextColor = Color.FromArgb("#B8B5D1") }
                        }
                    },
                    new Label { Text = "›", FontSize = 30, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center }
                }
            }
        };
        var profileTap = new TapGestureRecognizer();
        profileTap.Tapped += async (_, _) => await Navigation.PushAsync(new ProfilePage());
        profileCard.GestureRecognizers.Add(profileTap);
        root.Children.Add(profileCard);

        var switchButton = MakeRow("⇄", "Switch account", "Add or switch Zenova account");
        switchButton.Clicked += async (_, _) => await DisplayAlert("Switch account", "Sign out before signing in with another Zenova account. Multiple-account switching is not yet available.", "OK");
        root.Children.Add(switchButton);

        var invite = MakeRow("💜", "Invite friends", "Invite people to join Zenova");
        invite.Clicked += async (_, _) =>
        {
            try { await Share.Default.RequestAsync(new ShareTextRequest { Title = "Join me on Zenova", Text = "Join me on Zenova — Connect. Create. Belong." }); }
            catch (Exception ex) { await DisplayAlert("Invite", ex.Message, "OK"); }
        };
        root.Children.Add(invite);

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Star) }, RowSpacing = 10, ColumnSpacing = 10, Margin = new Thickness(0, 16, 0, 12) };
        var items = new (string Icon, string Name, Func<Task> Action)[]
        {
            ("▥","Creator Dashboard", async () => await Navigation.PushAsync(new CreatorDashboardPage())),
            ("✉","Messages", async () => await Navigation.PushAsync(new MessagesPage(null, null))),
            ("◉","Groups", () => Coming("Groups")),
            ("♧","Friends", () => Coming("Friends")),
            ("▶","Reels", () => Coming("Reels")),
            ("▣","Marketplace", () => Coming("Marketplace")),
            ("✦","Meta AI", () => Coming("Zenova AI")),
            ("⚑","Pages", () => Coming("Pages")),
            ("▮","Saved", () => Coming("Saved")),
            ("◷","Memories", () => Coming("Memories")),
            ("🎁","Birthdays", () => Coming("Birthdays")),
            ("▤","Events", () => Coming("Events")),
            ("▥","Data settings", () => Navigation.PushAsync(new SettingsPage())),
            ("☷","Feeds", async () => await Navigation.PopToRootAsync())
        };

        int row = 0;
        foreach (var item in items)
        {
            int col = row % 2;
            int r = row / 2;
            if (grid.RowDefinitions.Count <= r) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var card = new Border
            {
                BackgroundColor = Color.FromArgb("#211A3A"),
                Stroke = Color.FromArgb("#42365F"),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
                Padding = new Thickness(14, 15),
                Content = new VerticalStackLayout
                {
                    Spacing = 9,
                    Children =
                    {
                        new Label { Text = item.Icon, FontSize = 25, TextColor = Color.FromArgb("#BDA9FF") },
                        new Label { Text = item.Name, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Colors.White }
                    }
                }
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await item.Action();
            card.GestureRecognizers.Add(tap);
            grid.Add(card, col, r);
            row++;
        }
        root.Children.Add(grid);
        var signOut = new Button { Text = "Sign out", BackgroundColor = Colors.Transparent, TextColor = Color.FromArgb("#FF8C9A"), FontSize = 14 };
        signOut.Clicked += async (_, _) =>
        {
            if (!await DisplayAlert("Sign out", "Are you sure you want to sign out?", "Sign out", "Cancel")) return;
            try { await _appwrite.SignOutAsync(); } catch { }
            await Navigation.PopToRootAsync();
        };
        root.Children.Add(signOut);

        Content = new ScrollView { Content = root };
    }

    private static Button MakeRow(string icon, string title, string subtitle)
    {
        var button = new Button
        {
            Text = $"{icon}   {title}\n      {subtitle}",
            FontSize = 15, HorizontalTextAlignment = TextAlignment.Start,
            BackgroundColor = Color.FromArgb("#211A3A"), TextColor = Colors.White,
            CornerRadius = 14, Padding = new Thickness(14, 12), Margin = new Thickness(0, 10, 0, 0)
        };
        return button;
    }

    private Task Coming(string feature) =>
        DisplayAlert(feature, $"{feature} is listed in the Zenova menu. Its full feature workflow still needs to be built.", "OK");
}

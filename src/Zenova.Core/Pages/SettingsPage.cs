using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public sealed class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        Title = "Settings";
        BackgroundColor = Color.FromArgb("#0F0C29");

        var content = new VerticalStackLayout { Padding = new Thickness(20, 18), Spacing = 12 };
        content.Children.Add(new Label { Text = "Settings", FontSize = 26, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        content.Children.Add(new Label { Text = "Manage your Zenova experience", FontSize = 13, TextColor = Color.FromArgb("#B8B5D1") });

        AddSection(content, "ACCOUNT", new[]
        {
            ("Personal information", "Edit your name and contact details"),
            ("Security", "Password, verification and active sessions")
        });
        AddSection(content, "PREFERENCES", new[]
        {
            ("Notifications", "Choose what Zenova can notify you about"),
            ("Privacy", "Profile visibility, messages and blocked users"),
            ("Appearance", "Theme, text size and app display"),
            ("Language", "Choose your preferred language")
        });
        AddSection(content, "SUPPORT", new[]
        {
            ("Help centre", "Guides and frequently asked questions"),
            ("Report a problem", "Tell us about an issue"),
            ("About Zenova", "App version, terms and privacy policy")
        });

        var back = new Button { Text = "Back to profile", TextColor = Colors.White, BackgroundColor = Color.FromArgb("#6C5CE7"), CornerRadius = 13, HeightRequest = 48 };
        back.Clicked += async (_, _) => await Navigation.PopAsync();
        content.Children.Add(back);

        Content = new ScrollView { Content = content };
    }

    private static void AddSection(VerticalStackLayout parent, string heading, (string Title, string Description)[] items)
    {
        parent.Children.Add(new Label { Text = heading, FontSize = 11, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#A98BFF"), Margin = new Thickness(2, 12, 0, 0) });
        foreach (var item in items)
        {
            var button = new Button
            {
                Text = $"{item.Title}\n{item.Description}",
                FontSize = 14,
                HorizontalTextAlignment = TextAlignment.Start,
                TextColor = Colors.White,
                BackgroundColor = Color.FromArgb("#211A3A"),
                CornerRadius = 12,
                Padding = new Thickness(16, 12),
                HeightRequest = 64
            };
            button.Clicked += async (_, _) =>
            {
                var page = Application.Current?.Windows.FirstOrDefault()?.Page;
                if (page != null)
                    await page.DisplayAlert(item.Title,
                        "This setting is planned for a future Zenova update.", "OK");
            };
            parent.Children.Add(button);
        }
    }
}

using Microsoft.Maui.Storage;

namespace Zenova.Core.Pages;

public sealed class SettingsPage : ContentPage
{
    private readonly VerticalStackLayout _content = new() { Padding = new Thickness(20, 16), Spacing = 12 };

    public SettingsPage()
    {
        Title = "Settings & privacy";
        BackgroundColor = Color.FromArgb("#0B0920");

        _content.Children.Add(new Label { Text = "Settings & privacy", FontSize = 27, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        _content.Children.Add(new Label { Text = "Manage your account, audience and Zenova experience.", FontSize = 13, TextColor = Color.FromArgb("#B8B5D1") });

        AddSection("Your activity", "Review your activity and content.");
        AddAction("▤", "Activity log", "Review your posts and activity", async () => await Navigation.PushAsync(new MyContentPage()));
        AddAction("⌖", "Location", "Location access is controlled by Android app permissions", async () => await DisplayAlert("Location", "Zenova will request Android location permission only when a location feature needs it. You can manage app permissions in Android Settings.", "OK"));
        AddAction("◇", "Apps and websites", "Connected services", async () => await DisplayAlert("Apps and websites", "No third-party apps are connected to your Zenova account yet.", "OK"));
        AddAction("▣", "Business integrations", "Business tools and integrations", async () => await DisplayAlert("Business integrations", "Business integrations are not available yet.", "OK"));
        AddAction("ⓘ", "Learn how to manage your information", "How Zenova stores and uses account information", async () => await DisplayAlert("Your information", "Your profile and content are stored in Zenova's Appwrite project. Use account settings to update your details.", "OK"));

        AddSection("Audience and visibility", "Choose how you want to appear on Zenova.");
        AddToggle("Profile locking", "Keep your profile private (preference only)", "privacy_profile_locked");
        AddAction("◉", "Profile details", "Edit your profile information and photos", async () => await Navigation.PushAsync(new ProfilePage()));
        AddToggle("Professional mode", "Show creator tools in your menu", "creator_mode_enabled");
        AddAction("⌕", "How people can find and contact you", "Contact and discovery preferences", async () => await DisplayAlert("Find and contact", "Contact discovery controls will be connected to Zenova's account directory in a later update.", "OK"));
        AddToggle("Posts", "Allow your posts to appear on your profile", "show_posts_on_profile");
        AddToggle("Stories", "Show story controls in your account", "show_stories");
        AddToggle("Pages", "Enable page-related menu visibility", "show_pages");
        AddToggle("Followers and public content", "Show follower-related options", "show_public_content");
        AddToggle("Profile and tagging", "Allow profile tagging options", "allow_profile_tagging");
        AddAction("⊘", "Blocking", "Manage blocked accounts", async () => await DisplayAlert("Blocking", "Account blocking and enforcement will be added with the follow and user-directory system.", "OK"));
        AddToggle("Active Status", "Show that you are active (device preference)", "active_status_enabled");

        AddSection("Payments");
        AddAction("▱", "Ads payments", "Payment and creator payout information", async () => await DisplayAlert("Payments", "Zenova payments and creator payouts are not available yet.", "OK"));

        AddSection("Community standards and legal policies");
        AddAction("▣", "Terms of Service", "Zenova terms", async () => await ShowLegal("Terms of Service"));
        AddAction("♙", "Privacy Policy", "How information is handled", async () => await ShowLegal("Privacy Policy"));
        AddAction("⇅", "Cookies Policy", "Cookie and session information", async () => await ShowLegal("Cookies Policy"));
        AddAction("♡", "Community Standards", "Rules for using Zenova", async () => await ShowLegal("Community Standards"));
        AddAction("ⓘ", "About Zenova", "App information", async () => await DisplayAlert("About Zenova", "Zenova — Connect. Create. Belong.", "OK"));

        var back = new Button { Text = "Back", TextColor = Colors.White, BackgroundColor = Color.FromArgb("#6C5CE7"), CornerRadius = 14, HeightRequest = 48, Margin = new Thickness(0, 12, 0, 20) };
        back.Clicked += async (_, _) => await Navigation.PopAsync();
        _content.Children.Add(back);
        Content = new ScrollView { Content = _content };
    }

    private void AddSection(string title, string? subtitle = null)
    {
        _content.Children.Add(new Label { Text = title, FontSize = 19, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, Margin = new Thickness(0, 18, 0, 0) });
        if (!string.IsNullOrWhiteSpace(subtitle))
            _content.Children.Add(new Label { Text = subtitle, FontSize = 13, TextColor = Color.FromArgb("#B8B5D1") });
    }

    private void AddAction(string icon, string title, string subtitle, Func<Task> action)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }, Padding = new Thickness(8, 12), ColumnSpacing = 14 };
        row.Add(new Label { Text = icon, FontSize = 23, TextColor = Color.FromArgb("#BDA9FF"), VerticalOptions = LayoutOptions.Center });
        var labels = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        labels.Children.Add(new Label { Text = title, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        labels.Children.Add(new Label { Text = subtitle, FontSize = 12, TextColor = Color.FromArgb("#B8B5D1") });
        row.Add(labels, 1);
        row.Add(new Label { Text = "›", FontSize = 25, TextColor = Color.FromArgb("#B8B5D1"), VerticalOptions = LayoutOptions.Center }, 2);
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await action();
        row.GestureRecognizers.Add(tap);
        _content.Children.Add(row);
        _content.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#30284D") });
    }

    private void AddToggle(string title, string subtitle, string key)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Auto) }, Padding = new Thickness(8, 10), ColumnSpacing = 10 };
        var labels = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
        labels.Children.Add(new Label { Text = title, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        labels.Children.Add(new Label { Text = subtitle, FontSize = 12, TextColor = Color.FromArgb("#B8B5D1") });
        row.Add(labels);
        var toggle = new Switch { IsToggled = Preferences.Default.Get(key, key == "show_posts_on_profile" || key == "show_stories" || key == "show_pages" || key == "show_public_content" || key == "allow_profile_tagging" || key == "active_status_enabled"), OnColor = Color.FromArgb("#8B6CF6"), VerticalOptions = LayoutOptions.Center };
        toggle.Toggled += (_, e) => Preferences.Default.Set(key, e.Value);
        row.Add(toggle, 1);
        _content.Children.Add(row);
        _content.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#30284D") });
    }

    private Task ShowLegal(string title) =>
        DisplayAlert(title, $"{title} content will be published here before Zenova's public launch.", "OK");
}

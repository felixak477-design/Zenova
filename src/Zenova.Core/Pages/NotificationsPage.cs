using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public sealed class NotificationsPage : ContentPage
{
    private readonly AppwriteClientService? _appwrite;
    private readonly VerticalStackLayout _items = new() { Spacing = 0, Padding = new Thickness(16, 8) };
    private bool _settingsPrompted;

    public NotificationsPage()
    {
        Title = "Notifications";
        BackgroundColor = Color.FromArgb("#0B0920");
        _appwrite = Application.Current?.Handler?.MauiContext?.Services.GetService<AppwriteClientService>();

        var back = new Button { Text = "‹", FontSize = 30, TextColor = Colors.White, BackgroundColor = Colors.Transparent, Padding = new Thickness(8, 0) };
        back.Clicked += async (_, _) => await Navigation.PopAsync();
        var title = new Label { Text = "Notifications", FontSize = 25, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center };
        var settings = new Button { Text = "⚙", FontSize = 21, TextColor = Colors.White, BackgroundColor = Colors.Transparent };
        settings.Clicked += async (_, _) => await Navigation.PushModalAsync(new NotificationPreferencesPage(LoadNotificationsAsync));
        var header = new Grid { Padding = new Thickness(12, 10), ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, Children = { back, title, settings } };
        Grid.SetColumn(title, 1);
        Grid.SetColumn(settings, 2);

        var scroll = new ScrollView { Content = _items };
        Content = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) }, Children = { header, scroll } };
        Grid.SetRow(scroll, 1);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_settingsPrompted && !Preferences.Default.Get("zenova_notification_preferences_saved", false))
        {
            _settingsPrompted = true;
            await Navigation.PushModalAsync(new NotificationPreferencesPage(LoadNotificationsAsync));
            return;
        }
        await LoadNotificationsAsync();
    }

    private async Task LoadNotificationsAsync()
    {
        _items.Clear();
        if (_appwrite == null) return;
        try
        {
            var notifications = await _appwrite.GetNotificationsAsync();
            if (notifications.Count == 0)
            {
                _items.Add(new Label { Text = "♧\n\nYou're all caught up\n\nNew messages, comments and likes will appear here.", TextColor = Color.FromArgb("#B8B5D1"), FontSize = 16, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center, Margin = new Thickness(12, 100) });
                return;
            }

            foreach (var item in notifications)
            {
                var icon = item.Type switch { "message" => "✉", "comment" => "☷", "like" => "♥", _ => "•" };
                var title = new Label { Text = item.Title, TextColor = Colors.White, FontSize = 15, FontAttributes = FontAttributes.Bold };
                var body = new Label { Text = item.Body, TextColor = Color.FromArgb("#C2B4E5"), FontSize = 13, LineBreakMode = LineBreakMode.WordWrap };
                var time = new Label { Text = item.CreatedAtUtc.ToLocalTime().ToString("dd MMM • HH:mm"), TextColor = Color.FromArgb("#8F86A8"), FontSize = 11 };
                var textStack = new VerticalStackLayout { Spacing = 4, Children = { title, body, time } };
                var row = new Grid { Padding = new Thickness(10, 14), ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 12, BackgroundColor = item.IsRead ? Colors.Transparent : Color.FromArgb("#241B3B") };
                var iconLabel = new Label { Text = icon, FontSize = 23, TextColor = Color.FromArgb("#B58AFF"), VerticalOptions = LayoutOptions.Center };
                Grid.SetColumn(iconLabel, 0);
                row.Children.Add(iconLabel);
                Grid.SetColumn(textStack, 1);
                row.Children.Add(textStack);
                if (!item.IsRead)
                {
                    var unreadDot = new Label { Text = "●", TextColor = Color.FromArgb("#A66BFF"), FontSize = 10, VerticalOptions = LayoutOptions.Center };
                    Grid.SetColumn(unreadDot, 2);
                    row.Children.Add(unreadDot);
                }
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (_, _) =>
                {
                    if (!item.IsRead) { try { await _appwrite.MarkNotificationReadAsync(item.NotificationId); } catch { } }
                    if (!string.IsNullOrWhiteSpace(item.ActorId)) await Navigation.PushAsync(new PublicProfilePage(item.ActorId));
                };
                row.GestureRecognizers.Add(tap);
                _items.Add(row);
                _items.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#302747") });
            }
        }
        catch (Exception ex)
        {
            _items.Add(new Label { Text = "Could not load notifications: " + ex.Message, TextColor = Color.FromArgb("#FF9B9B"), Margin = 16 });
        }
    }
}

public sealed class NotificationPreferencesPage : ContentPage
{
    private readonly Switch _messages = new() { IsToggled = true, OnColor = Color.FromArgb("#9B6BFF") };
    private readonly Switch _comments = new() { IsToggled = true, OnColor = Color.FromArgb("#9B6BFF") };
    private readonly Switch _likes = new() { IsToggled = true, OnColor = Color.FromArgb("#9B6BFF") };
    private readonly Func<Task> _saved;

    public NotificationPreferencesPage(Func<Task> saved)
    {
        _saved = saved;
        _messages.IsToggled = Preferences.Default.Get("zenova_notify_messages", true);
        _comments.IsToggled = Preferences.Default.Get("zenova_notify_comments", true);
        _likes.IsToggled = Preferences.Default.Get("zenova_notify_likes", true);
        Title = "Notification preferences";
        BackgroundColor = Color.FromArgb("#0B0920");
        var heading = new Label { Text = "Choose your notifications", FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = Colors.White };
        var subtitle = new Label { Text = "Select the activity you want Zenova to notify you about. You can change this later.", FontSize = 14, TextColor = Color.FromArgb("#B8B5D1") };
        var list = new VerticalStackLayout { Spacing = 18, Children = { MakeOption("Messages", "When someone sends you a message", _messages), MakeOption("Comments", "When someone comments on your post", _comments), MakeOption("Likes", "When someone likes your post", _likes) } };
        var save = new Button { Text = "Continue", BackgroundColor = Color.FromArgb("#7544D5"), TextColor = Colors.White, FontAttributes = FontAttributes.Bold, CornerRadius = 14, HeightRequest = 52 };
        save.Clicked += async (_, _) => await SaveAsync(save);
        Content = new ScrollView { Content = new VerticalStackLayout { Padding = 24, Spacing = 22, Children = { heading, subtitle, list, save } } };
    }

    private static Grid MakeOption(string title, string description, Switch toggle)
    {
        var labels = new VerticalStackLayout { Spacing = 3, Children = { new Label { Text = title, TextColor = Colors.White, FontSize = 16, FontAttributes = FontAttributes.Bold }, new Label { Text = description, TextColor = Color.FromArgb("#B8B5D1"), FontSize = 12 } } };
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, Children = { labels, toggle } };
        Grid.SetColumn(toggle, 1);
        return grid;
    }

    private async Task SaveAsync(Button button)
    {
        button.IsEnabled = false;
        Preferences.Default.Set("zenova_notify_messages", _messages.IsToggled);
        Preferences.Default.Set("zenova_notify_comments", _comments.IsToggled);
        Preferences.Default.Set("zenova_notify_likes", _likes.IsToggled);
        Preferences.Default.Set("zenova_notification_preferences_saved", true);

        if (_messages.IsToggled || _comments.IsToggled || _likes.IsToggled)
        {
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                if (status != PermissionStatus.Granted)
                    await Permissions.RequestAsync<Permissions.PostNotifications>();
            }
            catch
            {
                // The in-app notification feed remains available if system permission is unavailable.
            }
        }

        await Navigation.PopModalAsync();
        await _saved();
    }
}

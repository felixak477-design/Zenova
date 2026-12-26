using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public sealed class CreatorDashboardPage : ContentPage
{
    private readonly AppwriteClientService _appwrite = new();
    private readonly Label _postsValue = new() { Text = "—", FontSize = 28, FontAttributes = FontAttributes.Bold, TextColor = Colors.White };
    private readonly Label _status = new() { Text = "Loading your creator overview…", FontSize = 13, TextColor = Color.FromArgb("#B8B5D1") };

    public CreatorDashboardPage()
    {
        Title = "Creator Dashboard";
        BackgroundColor = Color.FromArgb("#0B0920");
        var content = new VerticalStackLayout { Padding = 20, Spacing = 16 };
        content.Children.Add(new Label { Text = "Creator Dashboard", FontSize = 27, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
        content.Children.Add(new Label { Text = "Your content at a glance", FontSize = 14, TextColor = Color.FromArgb("#B8B5D1") });
        content.Children.Add(new Border
        {
            BackgroundColor = Color.FromArgb("#211A3A"), Stroke = Color.FromArgb("#514078"),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 }, Padding = 18,
            Content = new VerticalStackLayout
            {
                Spacing = 5,
                Children = { new Label { Text = "Published posts", FontSize = 13, TextColor = Color.FromArgb("#B8B5D1") }, _postsValue }
            }
        });
        content.Children.Add(_status);
        content.Children.Add(new Label { Text = "Creator tools", FontSize = 19, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, Margin = new Thickness(0, 12, 0, 0) });
        AddTool(content, "＋  Create a post", "Share a new update", async () => await Navigation.PushAsync(new PhotoGalleryPage(async file => await Navigation.PushAsync(new PostComposerPage(file)))));
        AddTool(content, "▤  View your profile", "See your public-facing content", async () => await Navigation.PushAsync(new ProfilePage()));
        AddTool(content, "⚙  Creator settings", "Manage your account and preferences", async () => await Navigation.PushAsync(new SettingsPage()));
        Content = new ScrollView { Content = content };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var user = await _appwrite.GetCurrentUserAsync();
            if (user == null) { _status.Text = "Sign in to view creator tools."; return; }
            var posts = await _appwrite.GetPostsAsync();
            var ownPosts = posts.Count(p => p.AuthorId == user.Value.UserId);
            _postsValue.Text = ownPosts.ToString();
            _status.Text = "Post totals are live. Reach, likes and audience analytics will appear when those metrics are recorded by Zenova.";
        }
        catch (Exception ex) { _status.Text = "Could not load creator overview: " + ex.Message; }
    }

    private static void AddTool(VerticalStackLayout parent, string title, string subtitle, Func<Task> action)
    {
        var button = new Button
        {
            Text = title + "\n" + subtitle, FontSize = 15, HorizontalTextAlignment = TextAlignment.Start,
            BackgroundColor = Color.FromArgb("#211A3A"), TextColor = Colors.White,
            CornerRadius = 14, Padding = new Thickness(16, 12), HeightRequest = 68
        };
        button.Clicked += async (_, _) => await action();
        parent.Children.Add(button);
    }
}

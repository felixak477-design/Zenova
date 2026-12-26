using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public sealed class MyContentPage : ContentPage
{
    private readonly AppwriteClientService _appwrite = new();
    private readonly VerticalStackLayout _items = new() { Spacing = 12, Padding = new Thickness(16) };
    private readonly Label _empty = new() { Text = "Loading your posts…", TextColor = Color.FromArgb("#B8B5D1"), HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 30) };
    private bool _showTagged;

    public MyContentPage()
    {
        Title = "Your posts";
        BackgroundColor = Color.FromArgb("#0B0920");
        var tabs = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Star) }, Padding = new Thickness(14, 12) };
        var posts = new Button { Text = "Posts", BackgroundColor = Color.FromArgb("#6C5CE7"), TextColor = Colors.White, CornerRadius = 12 };
        var tagged = new Button { Text = "Tagged", BackgroundColor = Color.FromArgb("#211A3A"), TextColor = Colors.White, CornerRadius = 12 };
        posts.Clicked += async (_, _) => { _showTagged = false; posts.BackgroundColor = Color.FromArgb("#6C5CE7"); tagged.BackgroundColor = Color.FromArgb("#211A3A"); await LoadAsync(); };
        tagged.Clicked += async (_, _) => { _showTagged = true; tagged.BackgroundColor = Color.FromArgb("#6C5CE7"); posts.BackgroundColor = Color.FromArgb("#211A3A"); await LoadAsync(); };
        tabs.Add(posts); tabs.Add(tagged, 1);
        _items.Children.Add(tabs);
        _items.Children.Add(_empty);
        Content = new ScrollView { Content = _items };
    }

    protected override async void OnAppearing() { base.OnAppearing(); await LoadAsync(); }

    private async Task LoadAsync()
    {
        foreach (var child in _items.Children.Skip(1).ToList()) _items.Children.Remove(child);
        try
        {
            var user = await _appwrite.GetCurrentUserAsync();
            if (user == null) { _items.Children.Add(_empty); _empty.Text = "Please sign in again."; return; }
            if (_showTagged)
            {
                _items.Children.Add(new Label { Text = "No tagged posts yet. When Zenova's tagging feature is available, posts you are tagged in will appear here.", TextColor = Color.FromArgb("#B8B5D1"), HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 28) });
                return;
            }
            var posts = (await _appwrite.GetPostsAsync()).Where(p => p.AuthorId == user.Value.UserId).OrderByDescending(p => p.CreatedAtUtc).ToList();
            if (posts.Count == 0) { _items.Children.Add(new Label { Text = "You haven't published any posts yet.", TextColor = Color.FromArgb("#B8B5D1"), HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 28) }); return; }
            foreach (var post in posts)
            {
                _items.Children.Add(new Border
                {
                    BackgroundColor = Color.FromArgb("#211A3A"), Stroke = Color.FromArgb("#42365F"),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 }, Padding = 14,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 6,
                        Children =
                        {
                            new Label { Text = post.CreatedAtUtc.ToLocalTime().ToString("dd MMM yyyy • HH:mm"), FontSize = 11, TextColor = Color.FromArgb("#B8B5D1") },
                            new Label { Text = post.Caption, FontSize = 15, TextColor = Colors.White },
                            new Label { Text = "#" + post.TopicTag, FontSize = 12, TextColor = Color.FromArgb("#BDA9FF") }
                        }
                    }
                });
            }
        }
        catch (Exception ex) { _items.Children.Add(new Label { Text = ex.Message, TextColor = Color.FromArgb("#FF8C9A") }); }
    }
}

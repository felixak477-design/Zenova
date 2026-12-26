using System.Collections.ObjectModel;
using System.IO;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public sealed class SearchPage : ContentPage
{
    private readonly AppwriteClientService _appwrite = new();
    private readonly Entry _search = new() { Placeholder = "Search people or posts", PlaceholderColor = Color.FromArgb("#B8B5D1"), TextColor = Colors.White, BackgroundColor = Color.FromArgb("#211A3A"), ClearButtonVisibility = ClearButtonVisibility.WhileEditing };
    private readonly VerticalStackLayout _results = new() { Spacing = 12, Padding = new Thickness(16, 8) };
    private CancellationTokenSource? _searchDelay;

    public SearchPage()
    {
        Title = "Search";
        BackgroundColor = Color.FromArgb("#0B0920");
        var header = new Grid { Padding = new Thickness(16, 12), ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Auto), new(GridLength.Star) }, ColumnSpacing = 12 };
        var back = new Button { Text = "‹", FontSize = 30, TextColor = Colors.White, BackgroundColor = Colors.Transparent, Padding = 0 };
        back.Clicked += async (_, _) => await Navigation.PopAsync();
        header.Add(back);
        header.Add(new Label { Text = "Search", FontSize = 24, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center }, 1);
        _search.Margin = new Thickness(16, 0, 16, 8);
        _search.TextChanged += OnSearchChanged;
        _results.Children.Add(new Label { Text = "Search for people and posts", TextColor = Color.FromArgb("#B8B5D1"), HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 28) });
        Content = new VerticalStackLayout { Spacing = 8, Children = { header, _search, new ScrollView { Content = _results } } };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _search.Focus();
    }

    private async void OnSearchChanged(object? sender, TextChangedEventArgs e)
    {
        _searchDelay?.Cancel();
        _searchDelay?.Dispose();
        _searchDelay = new CancellationTokenSource();
        var token = _searchDelay.Token;
        try
        {
            await Task.Delay(180, token);
            if (!token.IsCancellationRequested) await RunSearchAsync(e.NewTextValue?.Trim() ?? "");
        }
        catch (OperationCanceledException) { }
    }

    private async Task RunSearchAsync(string keyword)
    {
        _results.Children.Clear();
        if (keyword.Length == 0)
        {
            _results.Children.Add(new Label { Text = "Type at least one letter to find accounts and posts.", TextColor = Color.FromArgb("#B8B5D1"), HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 25) });
            return;
        }

        _results.Children.Add(new Label { Text = "PEOPLE", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#BDA9FF") });
        try
        {
            var members = await _appwrite.SearchMembersAsync(keyword);
            if (members.Count == 0)
                _results.Children.Add(new Label { Text = "No matching accounts.", TextColor = Color.FromArgb("#B8B5D1") });
            foreach (var member in members)
            {
                var row = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) }, Padding = new Thickness(8, 10), ColumnSpacing = 12 };
                var avatar = new Border { WidthRequest = 48, HeightRequest = 48, StrokeThickness = 0, BackgroundColor = Color.FromArgb("#7047B5"), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 24 }, Content = new Label { Text = Initials(member.DisplayName), TextColor = Colors.White, FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center } };
                if (!string.IsNullOrWhiteSpace(member.AvatarFileId))
                {
                    try { var bytes = await _appwrite.GetProfileImageBytesAsync(member.AvatarFileId); avatar.Content = new Image { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), Aspect = Aspect.AspectFill }; }
                    catch { }
                }
                row.Add(avatar);
                row.Add(new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center, Children = { new Label { Text = member.DisplayName, TextColor = Colors.White, FontAttributes = FontAttributes.Bold }, new Label { Text = member.InstitutionLevel, TextColor = Color.FromArgb("#B8B5D1"), FontSize = 12 } } }, 1);
                row.Add(new Label { Text = "›", TextColor = Color.FromArgb("#BDA9FF"), FontSize = 25, VerticalOptions = LayoutOptions.Center }, 2);
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (_, _) => await Navigation.PushAsync(new PublicProfilePage(member.UserId));
                row.GestureRecognizers.Add(tap);
                _results.Children.Add(row);
            }

            _results.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#42365F"), Margin = new Thickness(0, 8) });
            _results.Children.Add(new Label { Text = "POSTS", FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#BDA9FF") });
            var posts = (await _appwrite.GetPostsAsync())
                .Where(p => (p.Caption ?? "").Contains(keyword, StringComparison.OrdinalIgnoreCase) || (p.AuthorName ?? "").Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .Take(30).ToList();
            if (posts.Count == 0) _results.Children.Add(new Label { Text = "No matching posts.", TextColor = Color.FromArgb("#B8B5D1") });
            foreach (var post in posts)
            {
                var card = new VerticalStackLayout { Spacing = 7, Padding = 12 };
                var author = new Label { Text = post.AuthorName, TextColor = Colors.White, FontAttributes = FontAttributes.Bold };
                var open = new TapGestureRecognizer();
                open.Tapped += async (_, _) => await Navigation.PushAsync(new PublicProfilePage(post.AuthorId));
                author.GestureRecognizers.Add(open);
                card.Children.Add(author);
                if (!string.IsNullOrWhiteSpace(post.MediaFileId))
                {
                    try
                    {
                        var bytes = await _appwrite.GetPostImageBytesAsync(post.MediaFileId);
                        card.Children.Add(new Image { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), HeightRequest = 220, Aspect = Aspect.AspectFill });
                    }
                    catch { }
                }
                card.Children.Add(new Label { Text = post.Caption, TextColor = Colors.White, FontSize = 15 });
                card.Children.Add(new Label { Text = "#" + post.TopicTag, TextColor = Color.FromArgb("#BDA9FF"), FontSize = 12 });
                var border = new Border { BackgroundColor = Color.FromArgb("#211A3A"), StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 }, Content = card };
                _results.Children.Add(border);
            }
        }
        catch (Exception ex)
        {
            _results.Children.Add(new Label { Text = ex.Message, TextColor = Color.FromArgb("#FF8C9A") });
        }
    }

    private static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? "Z" : string.Concat(words.Take(2).Select(w => char.ToUpperInvariant(w[0])));
    }
}

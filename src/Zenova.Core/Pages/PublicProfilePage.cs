using System.IO;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public sealed class PublicProfilePage : ContentPage
{
    private readonly AppwriteClientService _appwrite = new();
    private readonly string _userId;
    private readonly VerticalStackLayout _content = new() { Spacing = 12, Padding = new Thickness(16) };
    private readonly Button _follow = new() { Text = "Follow", BackgroundColor = Color.FromArgb("#6C5CE7"), TextColor = Colors.White, CornerRadius = 22, FontAttributes = FontAttributes.Bold, HeightRequest = 46 };
    private AppwriteClientService.FollowStatus? _status;

    public PublicProfilePage(string userId)
    {
        _userId = userId;
        Title = "Profile";
        BackgroundColor = Color.FromArgb("#0B0920");
        Content = new ScrollView { Content = _content };
        _follow.Clicked += OnFollowClicked;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadProfileAsync();
    }

    private async Task LoadProfileAsync()
    {
        _content.Children.Clear();
        try
        {
            var member = await _appwrite.GetPublicMemberAsync(_userId);
            if (member == null) { _content.Children.Add(new Label { Text = "Profile not found.", TextColor = Colors.White }); return; }
            var header = new Grid { HeightRequest = 180, BackgroundColor = Color.FromArgb("#211A3A") };
            if (!string.IsNullOrWhiteSpace(member.CoverFileId))
            {
                try { var cover = await _appwrite.GetProfileImageBytesAsync(member.CoverFileId); header.Children.Add(new Image { Source = ImageSource.FromStream(() => new MemoryStream(cover)), Aspect = Aspect.AspectFill }); } catch { }
            }
            _content.Children.Add(header);
            var avatar = new Border { WidthRequest = 112, HeightRequest = 112, Margin = new Thickness(8, -62, 0, 0), Stroke = Color.FromArgb("#A98AFF"), StrokeThickness = 3, BackgroundColor = Color.FromArgb("#7047B5"), StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 56 }, Content = new Label { Text = Initials(member.DisplayName), FontSize = 30, TextColor = Colors.White, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center } };
            if (!string.IsNullOrWhiteSpace(member.AvatarFileId))
            {
                try { var bytes = await _appwrite.GetProfileImageBytesAsync(member.AvatarFileId); avatar.Content = new Image { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), Aspect = Aspect.AspectFill }; } catch { }
            }
            _content.Children.Add(avatar);
            _content.Children.Add(new Label { Text = member.DisplayName, FontSize = 25, FontAttributes = FontAttributes.Bold, TextColor = Colors.White });
            if (!string.IsNullOrWhiteSpace(member.InstitutionLevel))
                _content.Children.Add(new Label { Text = member.InstitutionLevel, TextColor = Color.FromArgb("#B8B5D1") });

            _status = await _appwrite.GetFollowStatusAsync(_userId);
            UpdateFollowButton();
            _content.Children.Add(_follow);
            _content.Children.Add(new Label { Text = "POSTS", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#BDA9FF"), Margin = new Thickness(0, 16, 0, 0) });

            var posts = (await _appwrite.GetPostsAsync()).Where(p => p.AuthorId == _userId).OrderByDescending(p => p.CreatedAtUtc).ToList();
            if (posts.Count == 0) _content.Children.Add(new Label { Text = "No posts yet.", TextColor = Color.FromArgb("#B8B5D1") });
            foreach (var post in posts)
            {
                var body = new VerticalStackLayout { Spacing = 8, Padding = 12 };
                body.Children.Add(new Label { Text = post.CreatedAtUtc == DateTime.MinValue ? "" : post.CreatedAtUtc.ToLocalTime().ToString("dd MMM yyyy • HH:mm"), FontSize = 11, TextColor = Color.FromArgb("#B8B5D1") });
                if (!string.IsNullOrWhiteSpace(post.MediaFileId))
                {
                    try { var bytes = await _appwrite.GetPostImageBytesAsync(post.MediaFileId); body.Children.Add(new Image { Source = ImageSource.FromStream(() => new MemoryStream(bytes)), HeightRequest = 270, Aspect = Aspect.AspectFill }); } catch { }
                }
                body.Children.Add(new Label { Text = post.Caption, TextColor = Colors.White, FontSize = 16 });
                if (!string.IsNullOrWhiteSpace(post.TopicTag)) body.Children.Add(new Label { Text = "#" + post.TopicTag, TextColor = Color.FromArgb("#BDA9FF"), FontSize = 12 });
                _content.Children.Add(new Border { BackgroundColor = Color.FromArgb("#211A3A"), StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 }, Content = body });
            }
            _content.Children.Add(new Label { Text = "TAGGED", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#BDA9FF"), Margin = new Thickness(0, 14, 0, 0) });
            _content.Children.Add(new Label { Text = "No tagged posts yet.", TextColor = Color.FromArgb("#B8B5D1") });
        }
        catch (Exception ex) { _content.Children.Add(new Label { Text = ex.Message, TextColor = Color.FromArgb("#FF8C9A") }); }
    }

    private async void OnFollowClicked(object? sender, EventArgs e)
    {
        try { _status = await _appwrite.ToggleFollowAsync(_userId); UpdateFollowButton(); }
        catch (Exception ex) { await DisplayAlert("Follow", ex.Message, "OK"); }
    }

    private void UpdateFollowButton()
    {
        if (_status == null) return;
        _follow.Text = _status.Label;
        _follow.BackgroundColor = _status.Label == "Follow" || _status.Label == "Follow back" ? Color.FromArgb("#6C5CE7") : Color.FromArgb("#211A3A");
    }

    private static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length == 0 ? "Z" : string.Concat(words.Take(2).Select(w => char.ToUpperInvariant(w[0])));
    }
}

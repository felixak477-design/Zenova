
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public partial class HomePage : ContentPage
{
    private readonly AppwriteClientService? _appwrite;
    private FeedPostItem? _currentVisiblePost;

    public ObservableCollection<FeedPostItem> FilteredPosts { get; } = new();

    public ObservableCollection<StoryItem> Stories { get; } = new()
    {
        new("You", "YO"),
        new("maya_k", "MK"),
        new("leo.design", "LD"),
        new("sarah_p", "SP"),
        new("sam_travels", "ST"),
        new("chef_dan", "CD")
    };

    public HomePage()
    {
        InitializeComponent();
        BindingContext = this;

        _appwrite = Application.Current?
            .Handler?.MauiContext?.Services
            .GetService<AppwriteClientService>();

        Loaded += async (_, _) => await LoadPostsAsync();
    }

    private async Task LoadPostsAsync()
    {
        if (_appwrite == null)
        {
            await DisplayAlert(
                "Connection",
                "Appwrite service is not available.",
                "OK");
            return;
        }

        try
        {
            var posts = await _appwrite.GetPostsAsync();

            MainThread.BeginInvokeOnMainThread(() =>
            {
                FilteredPosts.Clear();

                foreach (var item in posts)
                {
                    FilteredPosts.Add(new FeedPostItem
                    {
                        PostId = item.PostId,
                        AuthorId = item.AuthorId,
                        AuthorHandle = "@" +
                            item.AuthorName.Replace(" ", ""),
                        AuthorInitials = GetInitials(item.AuthorName),
                        MetaText = item.CreatedAtUtc.ToLocalTime()
                            .ToString("dd MMM • HH:mm"),
                        BodyText = item.Caption,
                        QuoteText = item.QuoteText ?? "",
                        IsQuote = !string.IsNullOrWhiteSpace(
                            item.QuoteText),
                        ImageUrl = item.MediaUrl,
                        TopicTag = item.TopicTag
                    });
                }

                _currentVisiblePost =
                    FilteredPosts.FirstOrDefault();
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Feed error",
                ex.Message,
                "OK");
        }
    }

    private static string GetInitials(string name)
    {
        var parts = name.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
            return "Z";

        return string.Concat(
            parts.Take(2).Select(
                p => char.ToUpperInvariant(p[0])));
    }

    private async void OnPlusClicked(
        object? sender, EventArgs e)
    {
        string? content = await DisplayPromptAsync(
            "Create a post",
            "What would you like to share?",
            "Publish",
            "Cancel",
            "Write something...",
            maxLength: 3000);

        if (string.IsNullOrWhiteSpace(content))
            return;

        if (_appwrite == null)
        {
            await DisplayAlert(
                "Error",
                "Appwrite is unavailable.",
                "OK");
            return;
        }

        try
        {
            await _appwrite.CreatePostAsync(content, "All");

            await LoadPostsAsync();

            await DisplayAlert(
                "Published",
                "Your post has been saved to Zenova.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Could not publish",
                ex.Message,
                "OK");
        }
    }

    private async void OnForYouClicked(
        object? sender, EventArgs e)
    {
        ForYouButton.BackgroundColor =
            Color.FromArgb("#6C5CE7");

        FollowingButton.BackgroundColor =
            Color.FromArgb("#292449");

        await LoadPostsAsync();
    }

    private async void OnFollowingClicked(
        object? sender, EventArgs e)
    {
        FollowingButton.BackgroundColor =
            Color.FromArgb("#6C5CE7");

        ForYouButton.BackgroundColor =
            Color.FromArgb("#292449");

        await DisplayAlert(
            "Following",
            "The Following feed will be connected when the follow system is implemented.",
            "OK");
    }

    private void OnFeedScrolled(
        object? sender, ItemsViewScrolledEventArgs e)
    {
        if (e.FirstVisibleItemIndex >= 0 &&
            e.FirstVisibleItemIndex < FilteredPosts.Count)
        {
            _currentVisiblePost =
                FilteredPosts[e.FirstVisibleItemIndex];
        }
    }

    private void OnLikeClicked(
        object? sender, EventArgs e)
    {
        if (sender is Button button &&
            button.CommandParameter is FeedPostItem post)
        {
            post.IsLiked = !post.IsLiked;
            post.Likes += post.IsLiked ? 1 : -1;
        }
    }

    private async void OnAlertClicked(
        object? sender, EventArgs e)
    {
        await DisplayAlert(
            "Alerts",
            "Notifications will appear here.",
            "OK");
    }

    private async void OnMessagesClicked(
        object? sender, EventArgs e)
    {
        await Navigation.PushAsync(
            new MessagesPage(
                _currentVisiblePost?.ImageUrl,
                _currentVisiblePost?.BodyText));
    }

    private async void OnSearchClicked(
        object? sender, EventArgs e)
    {
        await DisplayAlert(
            "Search",
            "Search will be connected next.",
            "OK");
    }

    private async void OnReelsClicked(
        object? sender, EventArgs e)
    {
        await DisplayAlert(
            "Reels",
            "Reels will be connected next.",
            "OK");
    }

    private async void OnProfileClicked(
        object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new ProfilePage());
    }
}

public record StoryItem(string Name, string Initials);

public class FeedPostItem : INotifyPropertyChanged
{
    private bool _isLiked;
    private int _likes;

    public string PostId { get; set; } = "";
    public string AuthorId { get; set; } = "";
    public string AuthorHandle { get; set; } = "";
    public string AuthorInitials { get; set; } = "";
    public string MetaText { get; set; } = "";
    public string BodyText { get; set; } = "";
    public string QuoteText { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string TopicTag { get; set; } = "All";

    public bool IsQuote { get; set; }
    public bool HasBody =>
        !string.IsNullOrWhiteSpace(BodyText);
    public bool HasImage =>
        !string.IsNullOrWhiteSpace(ImageUrl);

    public bool IsLiked
    {
        get => _isLiked;
        set
        {
            if (_isLiked == value)
                return;

            _isLiked = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LikeButtonText));
        }
    }

    public int Likes
    {
        get => _likes;
        set
        {
            if (_likes == value)
                return;

            _likes = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LikeButtonText));
        }
    }

    public string LikeButtonText =>
        IsLiked ? $"♥ {Likes}" : $"♡ {Likes}";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}

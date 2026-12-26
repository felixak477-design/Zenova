using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Storage;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public partial class HomePage : ContentPage
{
    private readonly AppwriteClientService? _appwrite;
    private FeedPostItem? _currentVisiblePost;
    private FileResult? _selectedPostImage;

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

    // LOAD POSTS AND THEIR IMAGES
    private async Task LoadPostsAsync()
    {
        if (_appwrite == null)
        {
            await DisplayAlert("Connection", "Appwrite service is not available.", "OK");
            return;
        }

        LoadingOverlay.IsVisible = true;
        var loadingStarted = DateTime.UtcNow;

        try
        {
            var posts = await _appwrite.GetPostsAsync();

            var loadedPosts = await Task.WhenAll(posts.Select(async item =>
            {
                ImageSource? postImage = null;

                if (!string.IsNullOrWhiteSpace(item.MediaFileId))
                {
                    try
                    {
                        byte[] imageBytes = await _appwrite.GetPostImageBytesAsync(item.MediaFileId);
                        postImage = ImageSource.FromStream(() => new MemoryStream(imageBytes));
                    }
                    catch
                    {
                        // Keep the post visible if its image fails.
                    }
                }

                return new FeedPostItem
                {
                    PostId = item.PostId,
                    AuthorId = item.AuthorId,
                    AuthorHandle = "@" + item.AuthorName.Replace(" ", ""),
                    AuthorInitials = GetInitials(item.AuthorName),
                    MetaText = item.CreatedAtUtc.ToLocalTime().ToString("dd MMM • HH:mm"),
                    BodyText = item.Caption,
                    QuoteText = item.QuoteText ?? "",
                    IsQuote = !string.IsNullOrWhiteSpace(item.QuoteText),
                    ImageUrl = item.MediaUrl,
                    MediaFileId = item.MediaFileId,
                    PostImage = postImage,
                    TopicTag = item.TopicTag
                };
            }));

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                FilteredPosts.Clear();
                foreach (var post in loadedPosts)
                    FilteredPosts.Add(post);

                _currentVisiblePost = FilteredPosts.FirstOrDefault();
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Feed error", ex.Message, "OK");
        }
        finally
        {
            var elapsed = DateTime.UtcNow - loadingStarted;
            var remaining = TimeSpan.FromMilliseconds(1500) - elapsed;
            if (remaining > TimeSpan.Zero)
                await Task.Delay(remaining);

            LoadingOverlay.IsVisible = false;
        }
    }

    // HOME TAB: refresh the feed and replay its loading animation
    private async void OnHomeClicked(object? sender, EventArgs e)
    {
        await LoadPostsAsync();
    }

    // REFRESH AFTER PUBLISHING
    public async Task RefreshPostsAsync()
    {
        await LoadPostsAsync();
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

    // OPEN CREATE MENU
    private async void OnPlusClicked(
        object? sender,
        EventArgs e)
    {
        CreateMenuOverlay.Opacity = 0;
        CreateMenuOverlay.IsVisible = true;

        await CreateMenuOverlay.FadeTo(
            1,
            180,
            Easing.CubicOut);
    }

    // CLOSE CREATE MENU
    private async Task CloseCreateMenuAsync()
    {
        if (!CreateMenuOverlay.IsVisible)
            return;

        await CreateMenuOverlay.FadeTo(
            0,
            120,
            Easing.CubicIn);

        CreateMenuOverlay.IsVisible = false;
    }

    private async void OnCreateMenuBackdropTapped(
        object? sender,
        EventArgs e)
    {
        await CloseCreateMenuAsync();
    }

    // OPEN PHOTO GALLERY
    private async void OnCreatePostClicked(
        object? sender,
        EventArgs e)
    {
        await CloseCreateMenuAsync();

        try
        {
            await Navigation.PushAsync(
                new PhotoGalleryPage(async file =>
                {
                    _selectedPostImage = file;

                    await Navigation.PushAsync(
                        new PostComposerPage(_selectedPostImage));
                }));
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Gallery error",
                ex.Message,
                "OK");
        }
    }

    // CREATE TEXT POST
    private async Task CreateTextPostAsync()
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

    // STORY OPTION
    private async void OnCreateStoryClicked(
        object? sender,
        EventArgs e)
    {
        await CloseCreateMenuAsync();

        await DisplayAlert(
            "Zenova Story",
            "Story creation will be added next.",
            "OK");
    }

    // REEL OPTION
    private async void OnCreateReelClicked(
        object? sender,
        EventArgs e)
    {
        await CloseCreateMenuAsync();

        await DisplayAlert(
            "Zenova Reels",
            "Video creation will be added next.",
            "OK");
    }

    // NOTE OPTION
    private async void OnCreateNoteClicked(
        object? sender,
        EventArgs e)
    {
        await CloseCreateMenuAsync();

        await DisplayAlert(
            "Zenova Note",
            "Quick notes will be added next.",
            "OK");
    }

    // FOR YOU
    private async void OnForYouClicked(
        object? sender,
        EventArgs e)
    {
        ForYouIndicator.IsVisible = true;
        FollowingIndicator.IsVisible = false;

        ForYouButton.TextColor = Colors.White;
        FollowingButton.TextColor =
            Color.FromArgb("#C8BEDF");

        await LoadPostsAsync();
    }

    // FOLLOWING
    private async void OnFollowingClicked(
        object? sender,
        EventArgs e)
    {
        FollowingIndicator.IsVisible = true;
        ForYouIndicator.IsVisible = false;

        FollowingButton.TextColor = Colors.White;
        ForYouButton.TextColor =
            Color.FromArgb("#C8BEDF");

        await DisplayAlert(
            "Following",
            "The Following feed will be connected when the follow system is implemented.",
            "OK");
    }

    // FEED SCROLL
    private void OnFeedScrolled(
        object? sender,
        ItemsViewScrolledEventArgs e)
    {
        if (e.FirstVisibleItemIndex >= 0 &&
            e.FirstVisibleItemIndex < FilteredPosts.Count)
        {
            _currentVisiblePost =
                FilteredPosts[e.FirstVisibleItemIndex];
        }
    }

    // OPEN POST IMAGE IN A FULL-SCREEN VIEWER
    private async void OnPostImageTapped(object? sender, TappedEventArgs e)
    {
        if (sender is Image image &&
            image.BindingContext is FeedPostItem post &&
            post.PostImage != null)
        {
            await Navigation.PushModalAsync(
                new PostImageViewerPage(post.PostImage));
        }
    }

    // LIKE POST
    private void OnLikeClicked(
        object? sender,
        EventArgs e)
    {
        if (sender is Button button &&
            button.CommandParameter is FeedPostItem post)
        {
            post.IsLiked = !post.IsLiked;
            post.Likes += post.IsLiked ? 1 : -1;
        }
    }

    // NOTIFICATIONS
    private async void OnAlertClicked(
        object? sender,
        EventArgs e)
    {
        await DisplayAlert(
            "Alerts",
            "Notifications will appear here.",
            "OK");
    }

    // MESSAGES
    private async void OnMessagesClicked(
        object? sender,
        EventArgs e)
    {
        await Navigation.PushAsync(
            new MessagesPage(
                _currentVisiblePost?.ImageUrl,
                _currentVisiblePost?.BodyText));
    }

    // SEARCH
    private async void OnSearchClicked(
        object? sender,
        EventArgs e)
    {
        await DisplayAlert(
            "Search",
            "Search will be connected next.",
            "OK");
    }

    // BOTTOM REELS
    private async void OnReelsClicked(
        object? sender,
        EventArgs e)
    {
        await DisplayAlert(
            "Reels",
            "Reels will be connected next.",
            "OK");
    }

    // PROFILE
    private async void OnProfileClicked(
        object? sender,
        EventArgs e)
    {
        await Navigation.PushAsync(new ProfilePage());
    }
}

// STORY MODEL
public record StoryItem(string Name, string Initials);

// FEED POST MODEL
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
    public string? MediaFileId { get; set; }
    public ImageSource? PostImage { get; set; }

    public string TopicTag { get; set; } = "All";

    public bool IsQuote { get; set; }

    public bool HasBody =>
        !string.IsNullOrWhiteSpace(BodyText);

    public bool HasImage =>
        PostImage != null;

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

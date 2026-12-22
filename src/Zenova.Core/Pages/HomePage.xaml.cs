using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Maui.Controls;

namespace Zenova.Core.Pages;

public partial class HomePage : ContentPage
{
    private readonly ObservableCollection<FeedPostItem> _posts = new();

    private FeedPostItem? _currentVisiblePost;
    private string _selectedTopic = "All";

    public ObservableCollection<FeedPostItem> FilteredPosts { get; } = new();

    public ObservableCollection<string> Topics { get; } = new()
    {
        "All", "Design", "Cooking", "Outdoors", "Books", "Music"
    };

    public ObservableCollection<LiveRoomItem> LiveRooms { get; } = new()
    {
        new LiveRoomItem("Study Together", true, "12 people listening"),
        new LiveRoomItem("Creative Space", false, "Live discussion"),
        new LiveRoomItem("Book Club", true, "8 people listening")
    };

    public HomePage()
    {
        InitializeComponent();
        BindingContext = this;

        AddSamplePosts();
        ApplyFilter("All");
    }

    private void AddSamplePosts()
    {
        _posts.Add(new FeedPostItem
        {
            AuthorHandle = "@amina",
            MetaText = "University • 20 min ago",
            BodyText = "Welcome to Zenova! Looking for study partners for exam preparation.",
            TopicTag = "Books",
            Comments = 4
        });

        _posts.Add(new FeedPostItem
        {
            AuthorHandle = "@brian",
            MetaText = "Secondary • 1 hour ago",
            BodyText = "Anyone sharing revision notes for physics and mathematics this term?",
            TopicTag = "Design",
            Comments = 2
        });

        _posts.Add(new FeedPostItem
        {
            AuthorHandle = "@inspiration",
            MetaText = "Zenova community • Today",
            QuoteText = "Your journey matters. Keep learning, keep growing.",
            IsQuote = true,
            TopicTag = "Books",
            Comments = 6
        });
    }

    private void ApplyFilter(string topic)
    {
        _selectedTopic = topic;
        FilteredPosts.Clear();

        foreach (var post in _posts)
        {
            if (topic == "All" ||
                string.Equals(post.TopicTag, topic,
                    StringComparison.OrdinalIgnoreCase))
            {
                FilteredPosts.Add(post);
            }
        }

        _currentVisiblePost = FilteredPosts.FirstOrDefault();
    }

    private void OnFeedScrolled(object? sender, ItemsViewScrolledEventArgs e)
    {
        if (e.FirstVisibleItemIndex >= 0 &&
            e.FirstVisibleItemIndex < FilteredPosts.Count)
        {
            _currentVisiblePost =
                FilteredPosts[e.FirstVisibleItemIndex];
        }
    }

    private void OnTopicClicked(object? sender, EventArgs e)
    {
        if (sender is Button button &&
            button.CommandParameter is string topic)
        {
            ApplyFilter(topic);
        }
    }

    private void OnLikeClicked(object? sender, EventArgs e)
    {
        if (sender is Button button &&
            button.CommandParameter is FeedPostItem post)
        {
            post.IsLiked = !post.IsLiked;
            post.Likes += post.IsLiked ? 1 : -1;
        }
    }

    private void OnPostClicked(object? sender, EventArgs e)
    {
        string? content = PostEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(content))
            return;

        var post = new FeedPostItem
        {
            AuthorHandle = "@you",
            MetaText = "Just now",
            BodyText = content,
            TopicTag = _selectedTopic == "All"
                ? "Books"
                : _selectedTopic,
            Comments = 0
        };

        _posts.Insert(0, post);
        PostEntry.Text = string.Empty;

        ApplyFilter(_selectedTopic);
    }

    // MESSAGES
    private async void OnMessagesClicked(object? sender, EventArgs e)
    {
        string? imageUrl = _currentVisiblePost?.ImageUrl;
        string? postText = _currentVisiblePost?.BodyText;

        await Navigation.PushAsync(
            new MessagesPage(imageUrl, postText));
    }

    // ALERT
    private async void OnAlertClicked(object? sender, EventArgs e)
    {
        await DisplayAlert(
            "Alerts",
            "Your notifications will appear here.",
            "OK");
    }

    // MENU: PROFILE AND SETTINGS
    private async void OnMenuClicked(object? sender, EventArgs e)
    {
        string? choice = await DisplayActionSheet(
            "Zenova Menu",
            "Cancel",
            null,
            "Profile",
            "Settings");

        if (choice == "Profile")
        {
            await Navigation.PushAsync(new ProfilePage());
        }
        else if (choice == "Settings")
        {
            await DisplayAlert(
                "Settings",
                "The Settings page will be connected next.",
                "OK");
        }
    }
}

public record LiveRoomItem(
    string Title,
    bool IsAudio,
    string StatusText
);

public class FeedPostItem : INotifyPropertyChanged
{
    private bool _isLiked;
    private int _likes;

    public string AuthorHandle { get; set; } = string.Empty;
    public string MetaText { get; set; } = string.Empty;
    public string BodyText { get; set; } = string.Empty;
    public string QuoteText { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string ImageCaption { get; set; } = string.Empty;
    public string TopicTag { get; set; } = "All";
    public int Comments { get; set; }

    public bool IsQuote { get; set; }

    public bool HasBody =>
        !string.IsNullOrWhiteSpace(BodyText);

    public bool HasImage =>
        !string.IsNullOrWhiteSpace(ImageUrl);

    public bool HasCaption =>
        !string.IsNullOrWhiteSpace(ImageCaption);

    public bool IsLiked
    {
        get => _isLiked;
        set
        {
            if (_isLiked == value) return;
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
            if (_likes == value) return;
            _likes = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(LikeButtonText));
        }
    }

    public string LikeButtonText =>
        IsLiked ? $"♥ {Likes} Liked" : $"♡ {Likes} Like";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}

using System.Collections.ObjectModel;

namespace Zenova.Core.Pages;

public partial class MessagesPage : ContentPage
{
    private readonly ObservableCollection<ConversationItem> _allConversations = new();

    public ObservableCollection<ConversationItem> Conversations { get; } = new();

    private readonly string? _backgroundImageUrl;

    public MessagesPage(string? backgroundImageUrl = null)
    {
        InitializeComponent();

        _backgroundImageUrl = backgroundImageUrl;

        BindingContext = this;

        if (!string.IsNullOrWhiteSpace(_backgroundImageUrl))
        {
            BackgroundPostImage.Source = ImageSource.FromUri(
                new Uri(_backgroundImageUrl));

            BackgroundPostImage.IsVisible = true;
        }

        LoadConversations();
    }

    private void LoadConversations()
    {
        _allConversations.Clear();

        _allConversations.Add(new ConversationItem
        {
            Name = "Amina",
            Initials = "AM",
            LastMessage = "Are you joining the study group?",
            Time = "2:35 PM",
            UnreadCount = 2
        });

        _allConversations.Add(new ConversationItem
        {
            Name = "Brian",
            Initials = "BR",
            LastMessage = "I have shared the notes.",
            Time = "1:20 PM",
            UnreadCount = 0
        });

        _allConversations.Add(new ConversationItem
        {
            Name = "Creative Space",
            Initials = "CS",
            LastMessage = "Welcome to the group!",
            Time = "Yesterday",
            UnreadCount = 4
        });

        _allConversations.Add(new ConversationItem
        {
            Name = "Kevin",
            Initials = "KE",
            LastMessage = "Thanks for your help.",
            Time = "Yesterday",
            UnreadCount = 0
        });

        ApplySearch(string.Empty);
    }

    private void ApplySearch(string search)
    {
        Conversations.Clear();

        foreach (var conversation in _allConversations)
        {
            if (string.IsNullOrWhiteSpace(search) ||
                conversation.Name.Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
            {
                Conversations.Add(conversation);
            }
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        ApplySearch(e.NewTextValue ?? string.Empty);
    }

    private async void OnConversationTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not ConversationItem conversation)
            return;

        await DisplayAlert(
            conversation.Name,
            "The individual chat screen will be connected next.",
            "OK");
    }

    private async void OnNewMessageClicked(object sender, EventArgs e)
    {
        await DisplayAlert(
            "New message",
            "User search and starting a new conversation will be added next.",
            "OK");
    }

    private async void OnHomeClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}

public class ConversationItem
{
    public string Name { get; set; } = string.Empty;

    public string Initials { get; set; } = string.Empty;

    public string LastMessage { get; set; } = string.Empty;

    public string Time { get; set; } = string.Empty;

    public int UnreadCount { get; set; }

    public bool HasUnread => UnreadCount > 0;
}

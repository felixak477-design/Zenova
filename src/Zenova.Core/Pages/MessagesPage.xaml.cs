using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;

namespace Zenova.Core.Pages;

public partial class MessagesPage : ContentPage
{
    private readonly ObservableCollection<ConversationItem> _allConversations = new();

    private ConversationItem? _activeConversation;

    public ObservableCollection<ConversationItem> Conversations { get; } = new();

    public ObservableCollection<ChatMessageItem> ChatMessages { get; } = new();

    public MessagesPage(
        string? backgroundImageUrl = null,
        string? backgroundPostText = null)
    {
        InitializeComponent();

        BindingContext = this;

        if (!string.IsNullOrWhiteSpace(backgroundImageUrl) &&
            Uri.TryCreate(backgroundImageUrl, UriKind.Absolute, out var imageUri))
        {
            BackgroundPostImage.Source = ImageSource.FromUri(imageUri);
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
            Time = "1:20 PM"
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
            Time = "Yesterday"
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

    private void OnSearchTextChanged(
        object sender,
        TextChangedEventArgs e)
    {
        ApplySearch(e.NewTextValue ?? string.Empty);
    }

    private void OnConversationTapped(
        object sender,
        TappedEventArgs e)
    {
        if (e.Parameter is ConversationItem conversation)
        {
            OpenConversation(conversation);
        }
    }

    private void OpenConversation(ConversationItem conversation)
    {
        _activeConversation = conversation;

        ChatContactName.Text = conversation.Name;

        conversation.UnreadCount = 0;

        ChatMessages.Clear();

        if (conversation.Messages.Count == 0 &&
            !string.IsNullOrWhiteSpace(conversation.LastMessage))
        {
            conversation.Messages.Add(new ChatMessageItem
            {
                Text = conversation.LastMessage,
                Time = conversation.Time,
                IsMine = false
            });
        }

        foreach (var message in conversation.Messages)
        {
            ChatMessages.Add(message);
        }

        ConversationScreen.IsVisible = false;
        ChatView.IsVisible = true;

        if (ChatMessages.Count > 0)
        {
            ChatMessagesList.ScrollTo(
                ChatMessages.Count - 1,
                position: ScrollToPosition.End,
                animate: false);
        }
    }

    private void OnBackToConversationsClicked(
        object sender,
        EventArgs e)
    {
        ChatView.IsVisible = false;
        ConversationScreen.IsVisible = true;
        _activeConversation = null;
    }

    private void OnSendMessageClicked(
        object sender,
        EventArgs e)
    {
        if (_activeConversation is null)
            return;

        string? text = MessageEntry.Text?.Trim();

        if (string.IsNullOrWhiteSpace(text))
            return;

        var message = new ChatMessageItem
        {
            Text = text,
            Time = DateTime.Now.ToString("h:mm tt"),
            IsMine = true
        };

        _activeConversation.Messages.Add(message);
        _activeConversation.LastMessage = text;
        _activeConversation.Time = message.Time;

        ChatMessages.Add(message);

        MessageEntry.Text = string.Empty;

        ChatMessagesList.ScrollTo(
            ChatMessages.Count - 1,
            position: ScrollToPosition.End,
            animate: true);
    }

    private async void OnNewMessageClicked(
        object sender,
        EventArgs e)
    {
        string[] names = _allConversations
            .Select(c => c.Name)
            .ToArray();

        string choice = await DisplayActionSheet(
            "Start a conversation",
            "Cancel",
            null,
            names);

        if (string.IsNullOrWhiteSpace(choice) ||
            choice == "Cancel")
            return;

        var conversation = _allConversations
            .FirstOrDefault(c => c.Name == choice);

        if (conversation is not null)
        {
            OpenConversation(conversation);
        }
    }

    private async void OnHomeClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnAlertClicked(
        object sender,
        EventArgs e)
    {
        await DisplayAlert(
            "Alerts",
            "Your notifications will appear here.",
            "OK");
    }

    private async void OnMenuClicked(
        object sender,
        EventArgs e)
    {
        string choice = await DisplayActionSheet(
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

public class ConversationItem
{
    public string Name { get; set; } = string.Empty;

    public string Initials { get; set; } = string.Empty;

    public string LastMessage { get; set; } = string.Empty;

    public string Time { get; set; } = string.Empty;

    public int UnreadCount { get; set; }

    public bool HasUnread => UnreadCount > 0;

    public ObservableCollection<ChatMessageItem> Messages { get; } = new();
}

public class ChatMessageItem
{
    public string Text { get; set; } = string.Empty;

    public string Time { get; set; } = string.Empty;

    public bool IsMine { get; set; }

    public string BubbleColor =>
        IsMine ? "#6C5CE7" : "#292449";

    public LayoutOptions Alignment =>
        IsMine ? LayoutOptions.End : LayoutOptions.Start;
}

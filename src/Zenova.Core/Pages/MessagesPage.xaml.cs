using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public partial class MessagesPage : ContentPage
{
    private readonly AppwriteClientService _appwrite = new();
    private readonly ObservableCollection<ConversationItem> _allConversations = new();
    private ConversationItem? _activeConversation;
    private string _currentUserId = string.Empty;
    private bool _isLoading;
    private bool _isSending;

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
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadConversationsAsync();
    }

    private async Task LoadConversationsAsync()
    {
        if (_isLoading)
            return;

        _isLoading = true;
        try
        {
            var user = await _appwrite.GetCurrentUserAsync();
            if (user == null)
            {
                await DisplayAlert("Sign in required", "Please sign in again to use messages.", "OK");
                return;
            }

            _currentUserId = user.Value.UserId;
            var messages = await _appwrite.GetRecentMessagesAsync(100);

            var grouped = messages
                .Where(m => m.SenderId == _currentUserId || m.RecipientId == _currentUserId)
                .GroupBy(m => m.SenderId == _currentUserId ? m.RecipientId : m.SenderId)
                .Where(g => !string.IsNullOrWhiteSpace(g.Key))
                .Select(g =>
                {
                    var latest = g.OrderByDescending(m => m.CreatedAtUtc).First();
                    var peerId = g.Key;
                    return new ConversationItem
                    {
                        UserId = peerId,
                        Name = $"User {peerId.Substring(0, Math.Min(8, peerId.Length))}",
                        Initials = "Z",
                        LastMessage = latest.MessageText,
                        Time = FormatTime(latest.CreatedAtUtc)
                    };
                })
                .OrderByDescending(c => messages
                    .Where(m => m.SenderId == c.UserId || m.RecipientId == c.UserId)
                    .Max(m => m.CreatedAtUtc))
                .ToList();

            _allConversations.Clear();
            foreach (var item in grouped)
                _allConversations.Add(item);

            ApplySearch(SearchEntry?.Text ?? string.Empty);

            if (_activeConversation != null)
                await LoadChatMessagesAsync(_activeConversation);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Messages", ex.Message, "OK");
        }
        finally
        {
            _isLoading = false;
        }
    }

    private static string FormatTime(DateTime utc)
    {
        if (utc == DateTime.MinValue)
            return string.Empty;

        var local = utc.ToLocalTime();
        return local.Date == DateTime.Now.Date
            ? local.ToString("h:mm tt")
            : local.ToString("dd MMM");
    }

    private void ApplySearch(string search)
    {
        Conversations.Clear();
        foreach (var conversation in _allConversations)
        {
            if (string.IsNullOrWhiteSpace(search) ||
                conversation.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                conversation.UserId.Contains(search, StringComparison.OrdinalIgnoreCase))
            {
                Conversations.Add(conversation);
            }
        }
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        => ApplySearch(e.NewTextValue ?? string.Empty);

    private async void OnConversationTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is ConversationItem conversation)
            await OpenConversationAsync(conversation);
    }

    private async Task OpenConversationAsync(ConversationItem conversation)
    {
        _activeConversation = conversation;
        ChatContactName.Text = conversation.Name;
        ConversationScreen.IsVisible = false;
        ChatView.IsVisible = true;
        await LoadChatMessagesAsync(conversation);
    }

    private async Task LoadChatMessagesAsync(ConversationItem conversation)
    {
        try
        {
            var records = await _appwrite.GetMessagesAsync(conversation.UserId, 100);
            ChatMessages.Clear();

            foreach (var record in records)
            {
                ChatMessages.Add(new ChatMessageItem
                {
                    Text = record.MessageText,
                    Time = FormatTime(record.CreatedAtUtc),
                    IsMine = record.SenderId == _currentUserId
                });
            }

            conversation.LastMessage = records.LastOrDefault()?.MessageText ?? "Start a conversation";
            conversation.Time = records.Count > 0
                ? FormatTime(records[^1].CreatedAtUtc)
                : string.Empty;

            if (ChatMessages.Count > 0)
            {
                ChatMessagesList.ScrollTo(
                    ChatMessages.Count - 1,
                    position: ScrollToPosition.End,
                    animate: false);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Could not load chat", ex.Message, "OK");
        }
    }

    private void OnBackToConversationsClicked(object sender, EventArgs e)
    {
        ChatView.IsVisible = false;
        ConversationScreen.IsVisible = true;
        _activeConversation = null;
    }

    private async void OnSendMessageClicked(object sender, EventArgs e)
    {
        if (_activeConversation == null || _isSending)
            return;

        var messageText = MessageEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(messageText))
            return;

        _isSending = true;
        try
        {
            await _appwrite.SendMessageAsync(_activeConversation.UserId, messageText);

            ChatMessages.Add(new ChatMessageItem
            {
                Text = messageText,
                Time = DateTime.Now.ToString("h:mm tt"),
                IsMine = true
            });

            _activeConversation.LastMessage = messageText;
            _activeConversation.Time = DateTime.Now.ToString("h:mm tt");
            MessageEntry.Text = string.Empty;

            ChatMessagesList.ScrollTo(
                ChatMessages.Count - 1,
                position: ScrollToPosition.End,
                animate: true);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Message not sent", ex.Message, "OK");
        }
        finally
        {
            _isSending = false;
        }
    }

    private async void OnNewMessageClicked(object sender, EventArgs e)
    {
        var recipientId = await DisplayPromptAsync(
            "New message",
            "Enter the recipient's Zenova user ID:",
            "Continue",
            "Cancel",
            "User ID");

        if (string.IsNullOrWhiteSpace(recipientId))
            return;

        recipientId = recipientId.Trim();
        if (recipientId == _currentUserId)
        {
            await DisplayAlert("Invalid recipient", "You cannot message your own account.", "OK");
            return;
        }

        var conversation = _allConversations.FirstOrDefault(c => c.UserId == recipientId);
        if (conversation == null)
        {
            conversation = new ConversationItem
            {
                UserId = recipientId,
                Name = $"User {recipientId.Substring(0, Math.Min(8, recipientId.Length))}",
                Initials = "Z",
                LastMessage = "Start a conversation"
            };

            _allConversations.Insert(0, conversation);
            ApplySearch(SearchEntry?.Text ?? string.Empty);
        }

        await OpenConversationAsync(conversation);
    }

    private async void OnHomeClicked(object sender, EventArgs e)
        => await Navigation.PopAsync();

    private async void OnAlertClicked(object sender, EventArgs e)
        => await DisplayAlert("Alerts", "Your notifications will appear here.", "OK");

    private async void OnMenuClicked(object sender, EventArgs e)
    {
        string choice = await DisplayActionSheet(
            "Zenova Menu", "Cancel", null, "Profile", "Settings");

        if (choice == "Profile")
            await Navigation.PushAsync(new ProfilePage());
        else if (choice == "Settings")
            await DisplayAlert("Settings", "The Settings page will be connected next.", "OK");
    }
}

public class ConversationItem
{
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public string LastMessage { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public int UnreadCount { get; set; }
    public bool HasUnread => UnreadCount > 0;
}

public class ChatMessageItem
{
    public string Text { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public bool IsMine { get; set; }
    public string BubbleColor => IsMine ? "#6C5CE7" : "#292449";
    public LayoutOptions Alignment => IsMine ? LayoutOptions.End : LayoutOptions.Start;
}

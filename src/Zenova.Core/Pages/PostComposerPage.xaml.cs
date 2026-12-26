using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Storage;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public partial class PostComposerPage : ContentPage
{
    private readonly FileResult _selectedImage;
    private readonly AppwriteClientService? _appwrite;
    private bool _publishing;

    public PostComposerPage(FileResult selectedImage)
    {
        InitializeComponent();

        _selectedImage = selectedImage;

        _appwrite = Application.Current?
            .Handler?.MauiContext?.Services
            .GetService<AppwriteClientService>();

        PhotoPreview.Source =
            ImageSource.FromFile(selectedImage.FullPath);
    }

    private async void OnCancelClicked(
        object? sender,
        EventArgs e)
    {
        if (_publishing)
            return;

        bool confirm = await DisplayAlert(
            "Discard post?",
            "Your selected photo and caption will be discarded.",
            "Discard",
            "Keep editing");

        if (confirm)
            await Navigation.PopAsync();
    }

    private async void OnPublishClicked(
        object? sender,
        EventArgs e)
    {
        if (_publishing)
            return;

        string caption =
            CaptionEditor.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(caption))
        {
            await DisplayAlert(
                "Caption required",
                "Please write something before publishing.",
                "OK");
            return;
        }

        if (_appwrite == null)
        {
            await DisplayAlert(
                "Connection error",
                "Zenova could not connect to its publishing service.",
                "OK");
            return;
        }

        try
        {
            _publishing = true;
            LoadingOverlay.IsVisible = true;
            LoadingOverlay.IsVisible = true;

            PublishButton.IsEnabled = false;
            PublishButton.Text = "Publishing...";

            await _appwrite.CreatePostWithImageAsync(
                caption,
                _selectedImage);

            await DisplayAlert(
                "Published!",
                "Your photo and caption have been published successfully.",
                "OK");

            // Return to HomePage, not the login page.
            var homePage = Navigation.NavigationStack
                .OfType<HomePage>()
                .LastOrDefault();

            await Navigation.PopAsync();

            // Refresh the feed after returning home.
            if (homePage != null)
                await homePage.RefreshPostsAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Publishing failed",
                ex.Message,
                "OK");
        }
        finally
        {
            _publishing = false;
            LoadingOverlay.IsVisible = false;
            LoadingOverlay.IsVisible = false;

            PublishButton.IsEnabled = true;
            PublishButton.Text = "Publish Post";
        }
    }
}

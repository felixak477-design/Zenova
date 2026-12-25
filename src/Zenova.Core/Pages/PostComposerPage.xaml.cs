using Microsoft.Maui.Storage;

namespace Zenova.Core.Pages;

public partial class PostComposerPage : ContentPage
{
    private readonly FileResult _selectedImage;
    private bool _publishing;

    public PostComposerPage(FileResult selectedImage)
    {
        InitializeComponent();

        _selectedImage = selectedImage;

        PhotoPreview.Source = ImageSource.FromFile(
            selectedImage.FullPath);
    }

    private async void OnCancelClicked(
        object? sender,
        EventArgs e)
    {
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

        string caption = CaptionEditor.Text?.Trim() ?? "";

        if (string.IsNullOrWhiteSpace(caption))
        {
            await DisplayAlert(
                "Caption required",
                "Please write something before publishing.",
                "OK");
            return;
        }

        await DisplayAlert(
            "Almost ready",
            "Your photo and caption are ready. The Appwrite upload connection is the next step.",
            "OK");
    }
}

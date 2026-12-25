using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public partial class PhotoGalleryPage : ContentPage
{
    private readonly IPhotoGalleryService? _galleryService;
    private readonly Func<FileResult, Task>? _onPhotoSelected;

    private bool _loading;

    public PhotoGalleryPage(
        Func<FileResult, Task>? onPhotoSelected = null)
    {
        InitializeComponent();

        _onPhotoSelected = onPhotoSelected;

        _galleryService = Application.Current?
            .Handler?.MauiContext?.Services
            .GetService<IPhotoGalleryService>();

        Loaded += async (_, _) => await LoadPhotosAsync();
    }

    private async Task LoadPhotosAsync()
    {
        if (_loading)
            return;

        _loading = true;

        try
        {
            var permission =
                await Permissions.RequestAsync<Permissions.Photos>();

            if (permission != PermissionStatus.Granted)
            {
                await DisplayAlert(
                    "Permission required",
                    "Allow Zenova to access photos so you can select an image.",
                    "OK");

                return;
            }

            if (_galleryService == null)
            {
                await DisplayAlert(
                    "Gallery unavailable",
                    "The photo gallery service has not been connected.",
                    "OK");

                return;
            }

            var photos = await _galleryService.GetPhotosAsync();

            PhotosCollection.ItemsSource = photos;

            PhotoCountLabel.Text =
                $"{photos.Count} photos";
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Gallery error",
                ex.Message,
                "OK");
        }
        finally
        {
            _loading = false;
        }
    }

    private async void OnPhotoSelected(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault()
            is not GalleryPhoto photo)
            return;

        PhotosCollection.SelectedItem = null;

        try
        {
            if (_galleryService == null)
                return;

            // Convert the selected gallery image into a FileResult.
            var file = await _galleryService.GetFileResultAsync(photo);

            if (file == null)
                return;

            if (_onPhotoSelected != null)
            {
                await _onPhotoSelected(file);
            }

            await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Photo error",
                ex.Message,
                "OK");
        }
    }

    private async void OnBackClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
    }
}

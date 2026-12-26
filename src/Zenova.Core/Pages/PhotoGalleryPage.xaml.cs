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
    private bool _selecting;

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
            var continueToPermission = await DisplayAlert(
                "Allow photo access",
                "Zenova needs access to your photos so you can browse, preview and share images. Android will let you choose the level of access.",
                "Continue",
                "Not now");

            if (!continueToPermission)
                return;

            var permission =
                await Permissions.RequestAsync<Permissions.Photos>();

            if (permission != PermissionStatus.Granted &&
                permission != PermissionStatus.Limited)
            {
                var openSettings = await DisplayAlert(
                    "Photo access is needed",
                    "To show photos in Zenova, allow photo access in your phone's app settings.",
                    "Open Settings",
                    "Cancel");

                if (openSettings)
                    AppInfo.ShowSettingsUI();

                return;
            }

            if (_galleryService == null)
                throw new InvalidOperationException(
                    "Photo gallery service is unavailable.");

            LoadingOverlay.IsVisible = true;
            var photos = await _galleryService.GetPhotosAsync();

            PhotosCollection.ItemsSource = photos;
            PhotoCountLabel.Text = $"{photos.Count} photos";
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
            LoadingOverlay.IsVisible = false;
            _loading = false;
        }
    }

    private async void OnPhotoSelected(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (_selecting)
            return;

        if (e.CurrentSelection.FirstOrDefault()
            is not GalleryPhoto photo)
            return;

        _selecting = true;
        PhotosCollection.SelectedItem = null;

        try
        {
            if (_galleryService == null)
                throw new InvalidOperationException(
                    "Gallery service is unavailable.");

            LoadingOverlay.IsVisible = true;
            LoadingOverlay.IsVisible = true;
            var file =
                await _galleryService.GetFileResultAsync(photo);

            if (file == null)
                return;

            var callback = _onPhotoSelected;

            await Navigation.PopAsync();

            if (callback != null)
                await callback(file);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Photo error",
                ex.Message,
                "OK");
        }
        finally
        {
            LoadingOverlay.IsVisible = false;
            _selecting = false;
        }
    }

    private async void OnBackClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
    }
}

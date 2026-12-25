using Microsoft.Maui.Hosting;
using Zenova.Core.Services;
using Zenova.Android;

namespace Zenova.Android;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder.UseMauiApp<App>();

        builder.Services.AddSingleton<AuthAndProfileService>();
        builder.Services.AddSingleton<FeedAndThoughtService>();
        builder.Services.AddSingleton<MessagingAndSocialService>();

        builder.Services.AddSingleton<AppwriteClientService>();

        // ZENOVA PHOTO GALLERY
        builder.Services.AddSingleton<
            IPhotoGalleryService,
            PhotoGalleryService>();

        return builder.Build();
    }
}

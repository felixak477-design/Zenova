using Microsoft.Maui.Hosting;
using Zenova.Core.Services;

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

        builder.Services.AddSingleton(_ =>
        {
            var apiKey = Environment.GetEnvironmentVariable("ZENOVA_FIREBASE_API_KEY");
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                apiKey = FirebaseConfig.ApiKey;
            }

            return new FirebaseAuthService(apiKey);
        });

        return builder.Build();
    }
}

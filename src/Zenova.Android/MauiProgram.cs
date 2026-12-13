using Microsoft.Maui.Hosting;
using Zenova.Core.Services;

namespace Zenova.Android
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.UseMauiApp<App>();

            builder.Services.AddSingleton<AuthAndProfileService>();
            builder.Services.AddSingleton<FeedAndThoughtService>();
            builder.Services.AddSingleton<MessagingAndSocialService>();
            builder.Services.AddTransient<MainPage>();

            return builder.Build();
        }
    }
}

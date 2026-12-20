
using Android.App;
using Android.Content.PM;
using Microsoft.Maui;

namespace Zenova.Android;

[Activity(
    Name = "com.zenova.app.MainActivity",
    Label = "Zenova",
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    Exported = true,
    ConfigurationChanges =
        ConfigChanges.ScreenSize |
        ConfigChanges.Orientation |
        ConfigChanges.UiMode |
        ConfigChanges.ScreenLayout |
        ConfigChanges.SmallestScreenSize |
        ConfigChanges.Density
)]
public class MainActivity : MauiAppCompatActivity
{
}

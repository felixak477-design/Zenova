
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Widget;
using Android.Views;
using Android.Graphics;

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
[IntentFilter(
    new[] { Intent.ActionMain },
    Categories = new[] { Intent.CategoryLauncher }
)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var screen = new TextView(this)
        {
            Text = "ZENOVA\n\nNATIVE ANDROID TEST\n\nIf you can read this, Android is rendering.",
            TextSize = 22,
            Gravity = GravityFlags.Center
        };

        screen.SetTextColor(Color.White);
        screen.SetBackgroundColor(Color.Rgb(15, 12, 41));

        SetContentView(screen);
    }
}

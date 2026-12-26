using Microsoft.Maui.Controls;

namespace Zenova.Android;

public partial class App : Application
{
    private NavigationPage? _navigationPage;

    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Unspecified;
        RequestedThemeChanged += OnRequestedThemeChanged;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var startup = new StartupPage();
        _navigationPage = new NavigationPage(startup);

        // Apply only page-level colors after the native page has loaded.
        // Avoid walking the visual tree during application startup.
        _navigationPage.Loaded += (_, _) => ApplyNavigationTheme();

        _navigationPage.Pushed += (_, e) =>
        {
            e.Page.Loaded += (_, _) => ApplyPageTheme(e.Page);
        };
        _navigationPage.Popped += (_, e) =>
        {
            e.Page.Loaded += (_, _) => ApplyPageTheme(e.Page);
        };

        return new Window(_navigationPage);
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(ApplyNavigationTheme);
    }

    private void ApplyNavigationTheme()
    {
        if (_navigationPage is null) return;
        bool light = RequestedTheme == AppTheme.Light;
        _navigationPage.BarBackgroundColor = light ? Colors.White : Color.FromArgb("#0F0C29");
        _navigationPage.BarTextColor = light ? Color.FromArgb("#A78BFA") : Colors.White;
        if (_navigationPage.CurrentPage is not null)
            ApplyPageTheme(_navigationPage.CurrentPage);
    }

    private void ApplyPageTheme(Page page)
    {
        bool light = RequestedTheme == AppTheme.Light;
        page.BackgroundColor = light ? Colors.White : Color.FromArgb("#0F0C29");
    }
}

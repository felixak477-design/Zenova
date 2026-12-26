using Microsoft.Maui.Controls;

namespace Zenova.Android;

public partial class App : Application
{
    private NavigationPage? _navigationPage;

    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Unspecified; // Always follow the phone's system appearance.
        RequestedThemeChanged += OnRequestedThemeChanged;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        _navigationPage = new NavigationPage(new StartupPage());
        _navigationPage.Pushed += (_, e) =>
        {
            e.Page.Loaded += (_, _) => ApplyThemeToPage(e.Page);
            ApplyThemeToPage(e.Page);
        };
        _navigationPage.Popped += (_, e) =>
        {
            e.Page.Loaded += (_, _) => ApplyThemeToPage(e.Page);
            ApplyThemeToPage(e.Page);
        };

        _navigationPage.Loaded += (_, _) =>
        {
            ApplyThemeToPage(_navigationPage);
            if (_navigationPage.CurrentPage is not null)
                ApplyThemeToPage(_navigationPage.CurrentPage);
        };

        ApplyThemeToPage(_navigationPage);
        return new Window(_navigationPage);
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_navigationPage is null) return;
            ApplyThemeToPage(_navigationPage);
            if (_navigationPage.CurrentPage is not null)
                ApplyThemeToPage(_navigationPage.CurrentPage);
        });
    }

    private void ApplyThemeToPage(Page page)
    {
        ZenovaTheme.Apply(page, RequestedTheme);
    }
}

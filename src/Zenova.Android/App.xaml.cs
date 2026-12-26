using Microsoft.Maui.Controls;

namespace Zenova.Android;

public partial class App : Application
{
    private NavigationPage? _navigationPage;

    public App()
    {
        InitializeComponent();
        RequestedThemeChanged += OnRequestedThemeChanged;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        _navigationPage = new NavigationPage(new StartupPage());
        _navigationPage.Pushed += (_, e) => ApplyThemeToPage(e.Page);
        _navigationPage.Popped += (_, e) => ApplyThemeToPage(e.Page);
        ApplyThemeToPage(_navigationPage);

        return new Window(_navigationPage);
    }

    private void OnRequestedThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (_navigationPage is not null)
                ApplyThemeToPage(_navigationPage);
        });
    }

    private void ApplyThemeToPage(Page page)
    {
        ZenovaTheme.Apply(page, RequestedTheme);
        if (page is NavigationPage navigation && navigation.CurrentPage is not null)
            ZenovaTheme.Apply(navigation.CurrentPage, RequestedTheme);
    }
}

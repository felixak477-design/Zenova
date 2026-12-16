using Microsoft.Maui.Controls;

namespace Zenova.Core.Pages;

public partial class ProfilePage : ContentPage
{
    public ProfilePage()
    {
        InitializeComponent();
        LanguagePicker.SelectedIndex = 0;
    }

    private async void OnSignOutClicked(object? sender, EventArgs e)
    {
        // TODO: Sign out of Firebase Auth
        await Navigation.PopToRootAsync();
    }
}


using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Zenova.Core.Pages;
using Zenova.Core.Services;

namespace Zenova.Android;

public partial class AuthPage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private bool _isBusy;

    public AuthPage() : this(ResolveAuthService())
    {
    }

    public AuthPage(FirebaseAuthService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    private static FirebaseAuthService ResolveAuthService()
    {
        var services = Application.Current?.Handler?.MauiContext?.Services;

        return services?.GetService<FirebaseAuthService>()
            ?? new FirebaseAuthService(FirebaseConfig.ApiKey);
    }

    private async void OnSignInClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        string email = EmailEntry.Text?.Trim() ?? string.Empty;
        string password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert(
                "Missing fields",
                "Enter both your email and password.",
                "OK");
            return;
        }

        await SetBusyAsync(true, sender);

        try
        {
            var result = await _authService.SignInAsync(email, password);

            if (!result.Success)
            {
                await DisplayAlert("Sign in failed", result.Message, "OK");
                return;
            }

            string idToken = result.Token ?? string.Empty;

            if (string.IsNullOrWhiteSpace(idToken))
            {
                await DisplayAlert(
                    "Sign in failed",
                    "Firebase did not return a valid login token.",
                    "OK");
                return;
            }

            await SaveSessionAsync(email, idToken);

            bool verified =
                await _authService.IsEmailVerifiedAsync(idToken);

            if (!verified)
            {
                await Navigation.PushAsync(
                    new VerifyEmailPage(_authService, email, idToken));
                return;
            }

            await Navigation.PushAsync(new HomePage());
        }
        catch (Exception ex)
        {
            await DisplayAlert("Authentication error", ex.Message, "OK");
        }
        finally
        {
            await SetBusyAsync(false, sender);
        }
    }

    private async Task SaveSessionAsync(string email, string idToken)
    {
        await SecureStorage.Default.SetAsync("zenova_email", email);
        await SecureStorage.Default.SetAsync("zenova_id_token", idToken);
    }

    private async Task SetBusyAsync(bool busy, object? sender = null)
    {
        _isBusy = busy;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (sender is Button button)
                button.IsEnabled = !busy;
        });
    }
}

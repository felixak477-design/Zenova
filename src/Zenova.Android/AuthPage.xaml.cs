using Microsoft.Maui.Controls;
using Zenova.Core.Services;

namespace Zenova.Android;

public partial class AuthPage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private bool _isBusy;

    public AuthPage()
        : this(ResolveAuthService())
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

        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Missing fields", "Enter both your email and password.", "OK");
            return;
        }

        await SetBusyAsync(true);
        try
        {
            var result = await _authService.SignInAsync(email, password);
            if (!result.Success)
            {
                await DisplayAlert("Sign in failed", result.Error, "OK");
                return;
            }

            await PersistSessionAsync(result);

            if (!result.IsEmailVerified)
            {
                await Navigation.PushAsync(new VerifyEmailPage(_authService, result.Email, result.IdToken));
                return;
            }

            await Navigation.PushAsync(new HomePage());
        }
        finally
        {
            await SetBusyAsync(false);
        }
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        var fullName = NameEntry?.Text?.Trim() ?? string.Empty;
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;
        var institution = InstitutionPicker?.SelectedItem?.ToString() ?? string.Empty;
        var dob = DobPicker?.Date;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            await DisplayAlert("Missing fields", "Enter your email and password to register.", "OK");
            return;
        }

        await SetBusyAsync(true);
        try
        {
            var result = await _authService.RegisterAsync(email, password);
            if (!result.Success)
            {
                await DisplayAlert("Registration failed", result.Error, "OK");
                return;
            }

            await PersistSessionAsync(result);

            // TODO: Persist student profile (fullName, dob, institution) in SQLite keyed by result.Uid.
            _ = fullName;
            _ = institution;
            _ = dob;

            await DisplayAlert(
                "Verify your email",
                "We sent a verification link to your inbox. Verify it, then continue.",
                "OK");

            await Navigation.PushAsync(new VerifyEmailPage(_authService, result.Email, result.IdToken));
        }
        finally
        {
            await SetBusyAsync(false);
        }
    }

    private static async Task PersistSessionAsync(AuthResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.IdToken))
            await SecureStorage.Default.SetAsync("zenova_id_token", result.IdToken);

        if (!string.IsNullOrWhiteSpace(result.RefreshToken))
            await SecureStorage.Default.SetAsync("zenova_refresh_token", result.RefreshToken);

        if (!string.IsNullOrWhiteSpace(result.Uid))
            await SecureStorage.Default.SetAsync("zenova_uid", result.Uid);

        if (!string.IsNullOrWhiteSpace(result.Email))
            await SecureStorage.Default.SetAsync("zenova_email", result.Email);
    }

    private async Task SetBusyAsync(bool busy)
    {
        _isBusy = busy;
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            SignInButton.IsEnabled = !busy;
            RegisterButton.IsEnabled = !busy;
            BusyIndicator.IsRunning = busy;
            BusyIndicator.IsVisible = busy;
        });
    }
}

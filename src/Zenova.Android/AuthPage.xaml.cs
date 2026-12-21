using Zenova.Core.Pages;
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

            await PersistSessionAsync(email);

            if (!result.IsEmailVerified)
            {
                var idToken = await SecureStorage.Default.GetAsync("zenova_id_token") ?? string.Empty;
                await Navigation.PushAsync(new VerifyEmailPage(_authService, email, idToken));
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

        var fullName = this.FindByName<Entry>("NameEntry")?.Text?.Trim() ?? string.Empty;
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;
        var institution = this.FindByName<Picker>("InstitutionPicker")?.SelectedItem?.ToString() ?? string.Empty;
        var dob = this.FindByName<DatePicker>("DobPicker")?.Date;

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

            await PersistSessionAsync(email);

            // TODO: Persist student profile (fullName, dob, institution) in SQLite keyed by your user ID.
            _ = fullName;
            _ = institution;
            _ = dob;

            await DisplayAlert(
                "Verify your email",
                "We sent a verification link to your inbox. Verify it, then continue.",
                "OK");

            var idToken = await SecureStorage.Default.GetAsync("zenova_id_token") ?? string.Empty;
            await Navigation.PushAsync(new VerifyEmailPage(_authService, email, idToken));
        }
        finally
        {
            await SetBusyAsync(false);
        }
    }

    private static async Task PersistSessionAsync(string email)
    {
        if (!string.IsNullOrWhiteSpace(email))
            await SecureStorage.Default.SetAsync("zenova_email", email);
    }

    private async Task SetBusyAsync(bool busy)
    {
        _isBusy = busy;
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (this.FindByName<VisualElement>("SignInButton") is { } signInBtn)
                signInBtn.IsEnabled = !busy;

            if (this.FindByName<VisualElement>("RegisterButton") is { } registerBtn)
                registerBtn.IsEnabled = !busy;

            if (this.FindByName<ActivityIndicator>("BusyIndicator") is { } indicator)
            {
                indicator.IsRunning = busy;
                indicator.IsVisible = busy;
            }
        });
    }
}

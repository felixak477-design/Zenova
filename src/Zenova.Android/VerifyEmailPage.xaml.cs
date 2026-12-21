using Zenova.Core.Pages;
using Microsoft.Maui.Controls;
using Zenova.Core.Services;

namespace Zenova.Android;

public partial class VerifyEmailPage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private readonly string _email;
    private string _idToken;
    private bool _isBusy;

    public VerifyEmailPage()
        : this(ResolveAuthService(), string.Empty, string.Empty)
    {
    }

    public VerifyEmailPage(string email, string idToken)
        : this(ResolveAuthService(), email, idToken)
    {
    }

    public VerifyEmailPage(FirebaseAuthService authService, string email, string idToken)
    {
        InitializeComponent();
        _authService = authService;
        _email = email;
        _idToken = idToken;

        if (this.FindByName<Label>("EmailLabel") is { } emailLabel)
        {
            emailLabel.Text = string.IsNullOrWhiteSpace(_email)
                ? "Check your email inbox for a verification link."
                : $"Verification sent to {_email}.";
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            _idToken = await SecureStorage.Default.GetAsync("zenova_id_token") ?? string.Empty;
        }
    }

    private static FirebaseAuthService ResolveAuthService()
    {
        var services = Application.Current?.Handler?.MauiContext?.Services;
        return services?.GetService<FirebaseAuthService>()
            ?? new FirebaseAuthService(FirebaseConfig.ApiKey);
    }

    private async void OnCheckVerifiedClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        if (string.IsNullOrWhiteSpace(_idToken))
            _idToken = await SecureStorage.Default.GetAsync("zenova_id_token") ?? string.Empty;

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            await DisplayAlert("Session expired", "Sign in again to check verification status.", "OK");
            await Navigation.PopToRootAsync();
            return;
        }

        await SetBusyAsync(true);
        try
        {
            var verified = await _authService.IsEmailVerifiedAsync(_idToken);
            if (!verified)
            {
                await DisplayAlert(
                    "Not verified yet",
                    "Your email isn't marked as verified yet. Open the link in your inbox or spam folder, then try again.",
                    "OK");
                return;
            }

            await Navigation.PushAsync(new HomePage());
        }
        finally
        {
            await SetBusyAsync(false);
        }
    }

    private async void OnResendClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        if (string.IsNullOrWhiteSpace(_idToken))
            _idToken = await SecureStorage.Default.GetAsync("zenova_id_token") ?? string.Empty;

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            await DisplayAlert("Session expired", "Sign in again to resend a verification email.", "OK");
            await Navigation.PopToRootAsync();
            return;
        }

        await SetBusyAsync(true);
        try
        {
            var sent = await _authService.SendVerificationEmailAsync(_idToken);
            await DisplayAlert(
                sent ? "Link sent" : "Could not resend",
                sent
                    ? "A fresh verification email has been sent."
                    : "Firebase rejected the resend request. Wait a moment and try again.",
                "OK");
        }
        finally
        {
            await SetBusyAsync(false);
        }
    }

    private async void OnBackToSignInClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async Task SetBusyAsync(bool busy)
    {
        _isBusy = busy;
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (this.FindByName<VisualElement>("CheckVerifiedButton") is { } checkBtn)
                checkBtn.IsEnabled = !busy;

            if (this.FindByName<VisualElement>("ResendButton") is { } resendBtn)
                resendBtn.IsEnabled = !busy;

            if (this.FindByName<ActivityIndicator>("BusyIndicator") is { } indicator)
            {
                indicator.IsRunning = busy;
                indicator.IsVisible = busy;
            }
        });
    }
}

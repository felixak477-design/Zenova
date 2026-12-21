
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Zenova.Core.Pages;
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

    public VerifyEmailPage(
        FirebaseAuthService authService,
        string email,
        string idToken)
    {
        InitializeComponent();

        _authService = authService;
        _email = email;
        _idToken = idToken;
    }

    private static FirebaseAuthService ResolveAuthService()
    {
        var services = Application.Current?.Handler?.MauiContext?.Services;

        return services?.GetService<FirebaseAuthService>()
            ?? new FirebaseAuthService(FirebaseConfig.ApiKey);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            _idToken =
                await SecureStorage.Default.GetAsync("zenova_id_token")
                ?? string.Empty;
        }
    }

    private async void OnCheckVerificationClicked(
        object sender,
        EventArgs e)
    {
        if (_isBusy)
            return;

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            _idToken =
                await SecureStorage.Default.GetAsync("zenova_id_token")
                ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            await DisplayAlert(
                "Session expired",
                "Please sign in again.",
                "OK");

            await Navigation.PopToRootAsync();
            return;
        }

        await SetBusyAsync(true, sender);

        try
        {
            bool verified =
                await _authService.IsEmailVerifiedAsync(_idToken);

            if (!verified)
            {
                await DisplayAlert(
                    "Not verified yet",
                    "Open the verification link in your inbox, then try again.",
                    "OK");

                return;
            }

            await Navigation.PushAsync(new HomePage());
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Verification error",
                ex.Message,
                "OK");
        }
        finally
        {
            await SetBusyAsync(false, sender);
        }
    }

    private async void OnResendClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            _idToken =
                await SecureStorage.Default.GetAsync("zenova_id_token")
                ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(_idToken))
        {
            await DisplayAlert(
                "Session expired",
                "Please sign in again.",
                "OK");

            await Navigation.PopToRootAsync();
            return;
        }

        await SetBusyAsync(true, sender);

        try
        {
            bool sent =
                await _authService.SendVerificationEmailAsync(_idToken);

            await DisplayAlert(
                sent ? "Link sent" : "Could not resend",
                sent
                    ? $"A verification email has been sent to {_email}."
                    : "Firebase could not resend the email. Try again.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
        finally
        {
            await SetBusyAsync(false, sender);
        }
    }

    private async void OnBackToAuthClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PopAsync();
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

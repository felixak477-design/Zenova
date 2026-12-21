
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Zenova.Core.Pages;
using Zenova.Core.Services;

namespace Zenova.Android;

public partial class AuthPage : ContentPage
{
    private readonly FirebaseAuthService _authService;
    private bool _isBusy;
    private bool _isRegisterMode;

    public AuthPage() : this(ResolveAuthService())
    {
    }

    public AuthPage(FirebaseAuthService authService)
    {
        InitializeComponent();
        _authService = authService;

        ShowSignInMode();
    }

    private static FirebaseAuthService ResolveAuthService()
    {
        var services = Application.Current?
            .Handler?.MauiContext?.Services;

        return services?.GetService<FirebaseAuthService>()
            ?? new FirebaseAuthService(FirebaseConfig.ApiKey);
    }

    // SIGN IN TAB
    private void OnSignInTabClicked(object sender, EventArgs e)
    {
        ShowSignInMode();
    }

    // REGISTER TAB
    private void OnRegisterTabClicked(object sender, EventArgs e)
    {
        ShowRegisterMode();
    }

    private void ShowSignInMode()
    {
        _isRegisterMode = false;

        RegisterFieldsLayout.IsVisible = false;

        SignInTabButton.BackgroundColor =
            Color.FromArgb("#6C5CE7");

        SignInTabButton.TextColor =
            Color.FromArgb("#F4F4F8");

        RegisterTabButton.BackgroundColor =
            Color.FromArgb("#1C1938");

        RegisterTabButton.TextColor =
            Color.FromArgb("#C7C5DC");

        SubmitButton.Text = "Sign In";
        ErrorLabel.IsVisible = false;
    }

    private void ShowRegisterMode()
    {
        _isRegisterMode = true;

        RegisterFieldsLayout.IsVisible = true;

        RegisterTabButton.BackgroundColor =
            Color.FromArgb("#6C5CE7");

        RegisterTabButton.TextColor =
            Color.FromArgb("#F4F4F8");

        SignInTabButton.BackgroundColor =
            Color.FromArgb("#1C1938");

        SignInTabButton.TextColor =
            Color.FromArgb("#C7C5DC");

        SubmitButton.Text = "Create Account";
        ErrorLabel.IsVisible = false;
    }

    // MAIN SUBMIT BUTTON
    private async void OnSubmitClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        string email = EmailEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            ShowError("Enter your email and password.");
            return;
        }

        if (password.Length < 6)
        {
            ShowError("Password must contain at least 6 characters.");
            return;
        }

        if (_isRegisterMode)
        {
            await RegisterAccountAsync(email, password, sender);
        }
        else
        {
            await SignInAsync(email, password, sender);
        }
    }

    // CREATE ACCOUNT
    private async Task RegisterAccountAsync(
        string email,
        string password,
        object sender)
    {
        await SetBusyAsync(true, sender);

        try
        {
            var result = await _authService.RegisterAsync(
                email,
                password);

            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            string idToken = result.Token ?? "";

            if (string.IsNullOrWhiteSpace(idToken))
            {
                ShowError("Account created, but no login token was returned.");
                return;
            }

            await SaveSessionAsync(email, idToken);

            await DisplayAlert(
                "Account created",
                result.Message,
                "Continue");

            await Navigation.PushAsync(
                new VerifyEmailPage(_authService, email, idToken));
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            await SetBusyAsync(false, sender);
        }
    }

    // SIGN IN
    private async Task SignInAsync(
        string email,
        string password,
        object sender)
    {
        await SetBusyAsync(true, sender);

        try
        {
            var result = await _authService.SignInAsync(
                email,
                password);

            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            string idToken = result.Token ?? "";

            if (string.IsNullOrWhiteSpace(idToken))
            {
                ShowError("Firebase did not return a valid login token.");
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
            ShowError(ex.Message);
        }
        finally
        {
            await SetBusyAsync(false, sender);
        }
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private async Task SaveSessionAsync(
        string email,
        string idToken)
    {
        await SecureStorage.Default.SetAsync(
            "zenova_email", email);

        await SecureStorage.Default.SetAsync(
            "zenova_id_token", idToken);
    }

    private async Task SetBusyAsync(
        bool busy,
        object? sender = null)
    {
        _isBusy = busy;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            SubmitButton.IsEnabled = !busy;
            SignInTabButton.IsEnabled = !busy;
            RegisterTabButton.IsEnabled = !busy;

            if (sender is Button button)
                button.IsEnabled = !busy;
        });
    }
}

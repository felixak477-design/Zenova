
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
    private bool _passwordVisible;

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
        var services = Application.Current?.Handler?.MauiContext?.Services;

        return services?.GetService<FirebaseAuthService>()
            ?? new FirebaseAuthService(FirebaseConfig.ApiKey);
    }

    private void OnBackClicked(object sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            Navigation.PopAsync();
    }

    private void OnTogglePasswordClicked(object sender, EventArgs e)
    {
        _passwordVisible = !_passwordVisible;

        PasswordEntry.IsPassword = !_passwordVisible;
        TogglePasswordButton.Text =
            _passwordVisible ? "Hide" : "Show";
    }

    private void OnSignInTabClicked(object sender, EventArgs e)
    {
        ShowSignInMode();
    }

    private void OnRegisterTabClicked(object sender, EventArgs e)
    {
        ShowRegisterMode();
    }

    private void ShowSignInMode()
    {
        _isRegisterMode = false;
        RegisterFieldsLayout.IsVisible = false;

        HeadingLabel.Text = "Welcome back";
        SubtitleLabel.Text =
            "Sign in to reconnect with your people.";

        SignInTabButton.BackgroundColor =
            Color.FromArgb("#1E1B18");
        SignInTabButton.TextColor = Colors.White;

        RegisterTabButton.BackgroundColor =
            Color.FromArgb("#E8E0D5");
        RegisterTabButton.TextColor =
            Color.FromArgb("#1E1B18");

        SubmitButton.Text = "Sign In";
        ErrorLabel.IsVisible = false;
    }

    private void ShowRegisterMode()
    {
        _isRegisterMode = true;
        RegisterFieldsLayout.IsVisible = true;

        HeadingLabel.Text = "Join Zenova";
        SubtitleLabel.Text =
            "Create your account and find your community.";

        RegisterTabButton.BackgroundColor =
            Color.FromArgb("#1E1B18");
        RegisterTabButton.TextColor = Colors.White;

        SignInTabButton.BackgroundColor =
            Color.FromArgb("#E8E0D5");
        SignInTabButton.TextColor =
            Color.FromArgb("#1E1B18");

        SubmitButton.Text = "Create Account";
        ErrorLabel.IsVisible = false;
    }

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
            await RegisterAccountAsync(email, password);
        else
            await SignInAsync(email, password);
    }

    private async Task RegisterAccountAsync(
        string email,
        string password)
    {
        await SetBusyAsync(true);

        try
        {
            var result = await _authService.RegisterAsync(
                email, password);

            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            string idToken = result.Token ?? "";

            if (string.IsNullOrWhiteSpace(idToken))
            {
                ShowError(
                    "Account created, but no login token was returned.");
                return;
            }

            await SaveSessionAsync(email, idToken);

            await DisplayAlert(
                "Account created",
                result.Message,
                "Continue");

            await Navigation.PushAsync(
                new VerifyEmailPage(
                    _authService, email, idToken));
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            await SetBusyAsync(false);
        }
    }

    private async Task SignInAsync(
        string email,
        string password)
    {
        await SetBusyAsync(true);

        try
        {
            var result = await _authService.SignInAsync(
                email, password);

            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            string idToken = result.Token ?? "";

            if (string.IsNullOrWhiteSpace(idToken))
            {
                ShowError(
                    "Firebase did not return a valid login token.");
                return;
            }

            await SaveSessionAsync(email, idToken);

            bool verified =
                await _authService.IsEmailVerifiedAsync(idToken);

            if (!verified)
            {
                await Navigation.PushAsync(
                    new VerifyEmailPage(
                        _authService, email, idToken));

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
            await SetBusyAsync(false);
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

    private Task SetBusyAsync(bool busy)
    {
        _isBusy = busy;

        return MainThread.InvokeOnMainThreadAsync(() =>
        {
            SubmitButton.IsEnabled = !busy;
            SignInTabButton.IsEnabled = !busy;
            RegisterTabButton.IsEnabled = !busy;
        });
    }
}

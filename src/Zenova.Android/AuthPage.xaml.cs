
using Microsoft.Maui.Controls;
using Zenova.Core.Pages;
using Zenova.Core.Services;

namespace Zenova.Android;

public partial class AuthPage : ContentPage
{
    private readonly AppwriteClientService _authService;

    private bool _isBusy;
    private bool _isRegisterMode;
    private bool _passwordVisible;

    public AuthPage() : this(ResolveAuthService())
    {
    }

    public AuthPage(AppwriteClientService authService)
    {
        InitializeComponent();
        _authService = authService;
        ShowSignInMode();
    }

    private static AppwriteClientService ResolveAuthService()
    {
        var services =
            Application.Current?.Handler?.MauiContext?.Services;

        return services?.GetService<AppwriteClientService>()
            ?? new AppwriteClientService();
    }

    private void OnBackClicked(object sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            Navigation.PopAsync();
    }

    private void OnTogglePasswordClicked(
        object sender, EventArgs e)
    {
        _passwordVisible = !_passwordVisible;
        PasswordEntry.IsPassword = !_passwordVisible;

        TogglePasswordButton.Text =
            _passwordVisible ? "Hide" : "Show";
    }

    private void OnSignInTabClicked(
        object sender, EventArgs e)
    {
        ShowSignInMode();
    }

    private void OnRegisterTabClicked(
        object sender, EventArgs e)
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

    private async void OnSubmitClicked(
        object sender, EventArgs e)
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

        if (password.Length < 8)
        {
            ShowError(
                "Password must contain at least 8 characters.");
            return;
        }

        if (_isRegisterMode)
        {
            string fullName = NameEntry.Text?.Trim() ?? "";
            string phone = PhoneEntry.Text?.Trim() ?? "";

            string institution =
                InstitutionPicker.SelectedItem?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ShowError("Enter your full name.");
                return;
            }

            if (string.IsNullOrWhiteSpace(phone) ||
                !phone.StartsWith("+"))
            {
                ShowError(
                    "Enter your mobile number with country code, for example +254712345678.");
                return;
            }

            if (string.IsNullOrWhiteSpace(institution))
            {
                ShowError("Select your institution level.");
                return;
            }

            DateTime dateOfBirth = DobPicker.Date;

            await RegisterAccountAsync(
                email,
                password,
                fullName,
                institution,
                dateOfBirth,
                phone);
        }
        else
        {
            await SignInAsync(email, password);
        }
    }

    // ---------------- REGISTRATION ----------------

    private async Task RegisterAccountAsync(
        string email,
        string password,
        string fullName,
        string institution,
        DateTime dateOfBirth,
        string phone)
    {
        await SetBusyAsync(true);

        try
        {
            var result = await _authService.RegisterAsync(
                email,
                password,
                fullName,
                institution,
                dateOfBirth);

            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            await CompletePhoneVerificationAsync(
                phone,
                password);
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

    // ---------------- SIGN IN ----------------

    private async Task SignInAsync(
        string email,
        string password)
    {
        await SetBusyAsync(true);

        try
        {
            var result = await _authService.SignInAsync(
                email,
                password);

            if (result.Success)
            {
                await Navigation.PushAsync(new HomePage());
                return;
            }

            // An unverified account must complete SMS verification.
            if (result.RequiresPhoneVerification)
            {
                string phone = result.PhoneNumber;

                if (string.IsNullOrWhiteSpace(phone))
                {
                    phone = await DisplayPromptAsync(
                        "Phone number required",
                        "Enter your mobile number with country code.",
                        "Continue",
                        "Cancel",
                        "+254712345678",
                        16,
                        Keyboard.Telephone) ?? "";

                    phone = phone.Trim();

                    if (string.IsNullOrWhiteSpace(phone))
                    {
                        ShowError(
                            "Phone verification is required before entering Zenova.");
                        return;
                    }
                }

                await CompletePhoneVerificationAsync(
                    phone,
                    password);

                return;
            }

            ShowError(result.Message);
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

    // ---------------- PHONE VERIFICATION ----------------

    private async Task CompletePhoneVerificationAsync(
        string phone,
        string password)
    {
        var smsResult =
            await _authService.SendPhoneVerificationAsync(
                phone,
                password);

        if (!smsResult.Success)
        {
            ShowError(
                "We could not send the verification code: " +
                smsResult.Message);
            return;
        }

        await DisplayAlert(
            "Verify your phone",
            "A six-digit verification code has been sent to " +
            phone + ".",
            "Continue");

        string? code = await DisplayPromptAsync(
            "Phone verification",
            "Enter the six-digit code sent to your phone.",
            "Verify",
            "Cancel",
            "Six-digit code",
            6,
            Keyboard.Numeric);

        if (string.IsNullOrWhiteSpace(code))
        {
            ShowError(
                "Phone verification is required before entering Zenova.");
            return;
        }

        code = code.Trim();

        var verifyResult =
            await _authService.VerifyPhoneAsync(code);

        if (!verifyResult.Success)
        {
            ShowError(verifyResult.Message);
            return;
        }

        await DisplayAlert(
            "Verified",
            "Your phone number has been verified successfully.",
            "Continue");

        await Navigation.PushAsync(new HomePage());
    }

    // ---------------- ERROR HANDLING ----------------

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    // ---------------- BUSY STATE ----------------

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

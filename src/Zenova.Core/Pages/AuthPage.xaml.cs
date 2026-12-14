using Microsoft.Maui.Controls;

namespace Zenova.Core.Pages;

public partial class AuthPage : ContentPage
{
    private bool _isRegisterMode;

    public AuthPage()
    {
        InitializeComponent();
        DobPicker.MaximumDate = DateTime.Today.AddYears(-5);
        DobPicker.Date = new DateTime(2006, 1, 1);
    }

    private void OnLoginTabClicked(object? sender, EventArgs e)
    {
        SetMode(isRegister: false);
    }

    private void OnRegisterTabClicked(object? sender, EventArgs e)
    {
        SetMode(isRegister: true);
    }

    private void SetMode(bool isRegister)
    {
        _isRegisterMode = isRegister;

        NameFieldGroup.IsVisible = isRegister;
        DobFieldGroup.IsVisible = isRegister;
        InstitutionFieldGroup.IsVisible = isRegister;
        StatusLabel.IsVisible = false;
        ResendVerificationButton.IsVisible = false;

        LoginTabButton.BackgroundColor = isRegister ? Colors.Transparent : Color.FromArgb("#6C5CE7");
        LoginTabButton.TextColor = isRegister ? Color.FromArgb("#B8B5D1") : Color.FromArgb("#F4F4F8");

        RegisterTabButton.BackgroundColor = isRegister ? Color.FromArgb("#6C5CE7") : Colors.Transparent;
        RegisterTabButton.TextColor = isRegister ? Color.FromArgb("#F4F4F8") : Color.FromArgb("#B8B5D1");

        SubmitButton.Text = isRegister ? "Create Account" : "Sign In";
    }

    private void OnSubmitClicked(object? sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim() ?? string.Empty;
        var password = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            ShowStatus("Please enter a valid email address.", isError: true);
            return;
        }

        if (password.Length < 6)
        {
            ShowStatus("Password must be at least 6 characters.", isError: true);
            return;
        }

        if (_isRegisterMode)
        {
            var fullName = FullNameEntry.Text?.Trim() ?? string.Empty;
            var institution = InstitutionPicker.SelectedItem?.ToString();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                ShowStatus("Please enter your full name.", isError: true);
                return;
            }

            if (string.IsNullOrWhiteSpace(institution))
            {
                ShowStatus("Please select Primary, Secondary, or University.", isError: true);
                return;
            }

            // TODO: Connect Firebase Auth registration + send verification email
            ShowStatus($"Account created for {fullName} ({institution}). Check {email} to verify your email.", isError: false);
            ResendVerificationButton.IsVisible = true;
            return;
        }

        // TODO: Connect Firebase Auth sign-in and verify emailVerified == true
        ShowStatus("Signing in... (Connect your authentication service next)", isError: false);
        ResendVerificationButton.IsVisible = true;
    }

    private void OnResendVerificationClicked(object? sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            ShowStatus("Enter your email address first so we can resend the link.", isError: true);
            return;
        }

        // TODO: Trigger Firebase SendEmailVerificationAsync()
        ShowStatus($"A new verification link has been sent to {email}.", isError: false);
    }

    private void ShowStatus(string message, bool isError)
    {
        StatusLabel.Text = message;
        StatusLabel.TextColor = isError ? Color.FromArgb("#FF7675") : Color.FromArgb("#55EFC4");
        StatusLabel.IsVisible = true;
    }
}

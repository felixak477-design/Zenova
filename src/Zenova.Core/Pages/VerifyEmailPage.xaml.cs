using Microsoft.Maui.Controls;

namespace Zenova.Core.Pages;

public partial class VerifyEmailPage : ContentPage
{
    private readonly string _email;

    public VerifyEmailPage(string email = "")
    {
        InitializeComponent();
        _email = email;

        if (!string.IsNullOrWhiteSpace(email))
        {
            EmailInstructionLabel.Text = $"We sent a verification link to {email}. Verify your inbox, then tap below.";
        }
    }

    private async void OnCheckVerifiedClicked(object? sender, EventArgs e)
    {
        // TODO: Reload Firebase user and check IsEmailVerified
        VerifyStatusLabel.Text = "Checking verification status...";
        VerifyStatusLabel.IsVisible = true;
        await Navigation.PushAsync(new HomePage());
    }

    private void OnResendClicked(object? sender, EventArgs e)
    {
        // TODO: Call Firebase SendEmailVerificationAsync()
        VerifyStatusLabel.Text = string.IsNullOrWhiteSpace(_email)
            ? "A new verification link has been sent."
            : $"A new verification link has been sent to {_email}.";
        VerifyStatusLabel.IsVisible = true;
    }

    private async void OnBackToLoginClicked(object? sender, EventArgs e)
    {
        await Navigation.PopToRootAsync();
    }
}

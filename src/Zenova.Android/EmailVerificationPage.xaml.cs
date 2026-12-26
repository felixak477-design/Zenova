using Zenova.Core.Pages;
using Zenova.Core.Services;

namespace Zenova.Android;

public partial class EmailVerificationPage : ContentPage
{
    private readonly AppwriteClientService _authService;
    private bool _isBusy;

    public EmailVerificationPage(
        AppwriteClientService authService)
    {
        InitializeComponent();
        _authService = authService;
    }

    private async void OnVerifyClicked(
        object sender,
        EventArgs e)
    {
        if (_isBusy)
            return;

        string code = CodeEntry.Text?.Trim() ?? "";

        if (code.Length != 6 ||
            !code.All(char.IsDigit))
        {
            ShowError("Enter the valid six-digit verification code.");
            return;
        }

        try
        {
            SetBusy(true);
            ErrorLabel.IsVisible = false;

            var result =
                await _authService.VerifyEmailAsync(code);

            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            await DisplayAlert(
                "Email verified",
                "Your email address has been verified successfully. Welcome to Zenova!",
                "Continue");

            await Navigation.PopToRootAsync();
            await Navigation.PushAsync(new HomePage());
        }
        catch (Exception ex)
        {
            ShowError("Verification failed: " + ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void OnResendClicked(
        object sender,
        EventArgs e)
    {
        if (_isBusy)
            return;

        try
        {
            SetBusy(true);
            ErrorLabel.IsVisible = false;

            var result =
                await _authService.SendEmailVerificationAsync();

            if (result.Success)
            {
                await DisplayAlert(
                    "Code requested",
                    "A new email verification code has been requested.",
                    "OK");
            }
            else
            {
                ShowError(result.Message);
            }
        }
        catch (Exception ex)
        {
            ShowError(
                "Could not resend the verification code: " +
                ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;

        LoadingOverlay.IsVisible = busy;
        VerifyButton.IsEnabled = !busy;
        ResendButton.IsEnabled = !busy;

        VerifyButton.Text = busy
            ? "Please wait..."
            : "Verify and Continue";
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}

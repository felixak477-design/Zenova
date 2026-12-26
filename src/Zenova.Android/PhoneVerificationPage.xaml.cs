using Zenova.Core.Pages;
using Zenova.Core.Services;

namespace Zenova.Android;

public partial class PhoneVerificationPage : ContentPage
{
    private readonly AppwriteClientService _authService;
    private readonly string _phone;
    private readonly string _password;
    private bool _isBusy;

    public PhoneVerificationPage(
        AppwriteClientService authService,
        string phone,
        string password)
    {
        InitializeComponent();

        _authService = authService;
        _phone = phone;
        _password = password;

        PhoneLabel.Text = MaskPhone(phone);
    }

    private async void OnVerifyClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        string code = CodeEntry.Text?.Trim() ?? "";

        if (code.Length != 6 || !code.All(char.IsDigit))
        {
            ShowError("Enter the valid 6-digit verification code.");
            return;
        }

        try
        {
            SetBusy(true);
            ErrorLabel.Text = "";

            var result = await _authService.VerifyPhoneAsync(code);

            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            await DisplayAlert(
                "Verified",
                "Your phone number has been verified successfully.",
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

    private async void OnResendClicked(object sender, EventArgs e)
    {
        if (_isBusy)
            return;

        try
        {
            SetBusy(true);
            ErrorLabel.Text = "";

            var result = await _authService.SendPhoneVerificationAsync(
                _phone,
                _password);

            if (result.Success)
            {
                await DisplayAlert(
                    "Code sent",
                    "A new verification code has been requested.",
                    "OK");
            }
            else
            {
                ShowError(result.Message);
            }
        }
        catch (Exception ex)
        {
            ShowError("Could not resend the code: " + ex.Message);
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
        VerifyButton.Text = busy ? "Please wait..." : "Verify and Continue";
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }

    private static string MaskPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return "your phone number";

        if (phone.Length <= 7)
            return phone;

        return phone[..4] + "••••" + phone[^3..];
    }
}

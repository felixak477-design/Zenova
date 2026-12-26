using System.IO;
using Microsoft.Maui.Storage;
using Zenova.Core.Services;

namespace Zenova.Core.Pages;

public partial class ProfilePage : ContentPage
{
    private readonly AppwriteClientService _appwrite = new();
    private AppwriteClientService.MemberProfile? _profile;
    private bool _loading;

    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadProfileAsync();
    }

    private async Task LoadProfileAsync()
    {
        if (_loading) return;
        _loading = true;
        try
        {
            var user = await _appwrite.GetCurrentUserAsync();
            if (user == null)
            {
                await DisplayAlert("Session expired", "Please sign in again.", "OK");
                return;
            }

            _profile = await _appwrite.GetMyProfileAsync();
            NameLabel.Text = string.IsNullOrWhiteSpace(_profile?.DisplayName)
                ? user.Value.Name : _profile.DisplayName;
            EmailLabel.Text = user.Value.Email;
            PhoneLabel.Text = string.IsNullOrWhiteSpace(user.Value.PhoneNumber)
                ? "Mobile number not added"
                : $"{user.Value.PhoneNumber}  {(user.Value.PhoneVerification ? "✓ Verified" : "• Not verified")}";
            LevelLabel.Text = string.IsNullOrWhiteSpace(_profile?.InstitutionLevel)
                ? "Institution level not set" : _profile.InstitutionLevel;
            DobLabel.Text = string.IsNullOrWhiteSpace(_profile?.DateOfBirth)
                ? "Date of birth not set"
                : $"Date of birth: {(DateTime.TryParse(_profile.DateOfBirth, out var dob) ? dob.ToString("dd MMM yyyy") : _profile.DateOfBirth)}";

            if (!string.IsNullOrWhiteSpace(_profile?.AvatarFileId))
            {
                var bytes = await _appwrite.GetProfileImageBytesAsync(_profile.AvatarFileId);
                AvatarImage.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            }
            if (!string.IsNullOrWhiteSpace(_profile?.CoverFileId))
            {
                var bytes = await _appwrite.GetProfileImageBytesAsync(_profile.CoverFileId);
                CoverImage.Source = ImageSource.FromStream(() => new MemoryStream(bytes));
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Profile", ex.Message, "OK");
        }
        finally { _loading = false; }
    }

    private async Task PickAndSaveImageAsync(bool cover)
    {
        try
        {
            var image = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = cover ? "Choose a cover photo" : "Choose a profile picture",
                FileTypes = FilePickerFileType.Images
            });
            if (image == null) return;

            var fileId = await _appwrite.UploadProfileImageAsync(image);
            var name = string.IsNullOrWhiteSpace(NameLabel.Text) ? "Zenova member" : NameLabel.Text;
            await _appwrite.SaveProfileAsync(name,
                cover ? null : fileId,
                cover ? fileId : null);

            var bytes = await _appwrite.GetProfileImageBytesAsync(fileId);
            var source = ImageSource.FromStream(() => new MemoryStream(bytes));
            if (cover) CoverImage.Source = source;
            else AvatarImage.Source = source;

            await DisplayAlert("Updated", cover ? "Cover photo updated." : "Profile picture updated.", "OK");
            _profile = await _appwrite.GetMyProfileAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Photo update failed", ex.Message, "OK");
        }
    }

    private async void OnCoverPhotoClicked(object? sender, EventArgs e)
        => await PickAndSaveImageAsync(true);

    private async void OnAvatarClicked(object? sender, EventArgs e)
        => await PickAndSaveImageAsync(false);

    private async void OnEditProfileClicked(object? sender, EventArgs e)
    {
        var current = NameLabel.Text ?? "";
        var name = await DisplayPromptAsync("Edit profile", "Your display name",
            "Save", "Cancel", "Full name", 128, Keyboard.Text, current);
        if (string.IsNullOrWhiteSpace(name)) return;

        try
        {
            await _appwrite.SaveProfileAsync(name.Trim());
            NameLabel.Text = name.Trim();
            await DisplayAlert("Saved", "Your profile name has been updated.", "OK");
        }
        catch (Exception ex) { await DisplayAlert("Update failed", ex.Message, "OK"); }
    }

    private async void OnChangePhoneClicked(object? sender, EventArgs e)
    {
        var number = await DisplayPromptAsync("Change mobile number",
            "Enter the new number with country code (example: +2547XXXXXXXX).",
            "Continue", "Cancel", "New mobile number", 18, Keyboard.Telephone);
        if (string.IsNullOrWhiteSpace(number)) return;

        var password = await DisplayPromptAsync("Confirm it's you",
            "Enter your current account password. We need this to protect your account.",
            "Send OTP", "Cancel", "Current password", 128, Keyboard.Default);
        if (string.IsNullOrWhiteSpace(password)) return;

        try
        {
            var userId = await _appwrite.StartPhoneChangeVerificationAsync(number.Trim(), password);
            var otp = await DisplayPromptAsync("Verify new number",
                "Enter the verification code sent to your new mobile number.",
                "Verify", "Cancel", "6-digit code", 6, Keyboard.Numeric);
            if (string.IsNullOrWhiteSpace(otp)) return;

            await _appwrite.ConfirmPhoneChangeVerificationAsync(userId, otp.Trim());
            await DisplayAlert("Verified", "Your new mobile number has been verified.", "OK");
            await LoadProfileAsync();
        }
        catch (Exception ex) { await DisplayAlert("Phone verification failed", ex.Message, "OK"); }
    }

    private async void OnMyContentClicked(object? sender, EventArgs e)
        => await Navigation.PushAsync(new MyContentPage());

    private async void OnSettingsClicked(object? sender, EventArgs e)
        => await Navigation.PushAsync(new SettingsPage());

    private async void OnSignOutClicked(object? sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Sign out", "Are you sure you want to sign out?", "Sign out", "Cancel");
        if (!confirm) return;
        try { await _appwrite.SignOutAsync(); }
        catch { }
        await Navigation.PopToRootAsync();
    }
}

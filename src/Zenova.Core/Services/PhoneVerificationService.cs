using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Maui.Storage;

namespace Zenova.Core.Services;

public sealed partial class AppwriteClientService
{
    private const string EmailVerificationUserIdKey =
        "zenova_email_verification_user_id";

    // ================= EMAIL VERIFICATION =================

    public async Task<AuthResult> SendEmailVerificationAsync()
    {
        try
        {
            // Appwrite sends a six-digit code to the signed-in
            // user's email address.
            using var response = await SendAsync(
                HttpMethod.Post,
                "/account/verifications/email/otp",
                null,
                true);

            if (!response.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = await ReadErrorAsync(response)
                };
            }

            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            string userId = document.RootElement
                .TryGetProperty("userId", out var userIdElement)
                    ? userIdElement.GetString() ?? ""
                    : "";

            if (string.IsNullOrWhiteSpace(userId))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Appwrite did not return the verification user ID."
                };
            }

            // Required later when confirming the email code.
            await SecureStorage.Default.SetAsync(
                EmailVerificationUserIdKey,
                userId);

            return new AuthResult
            {
                Success = true,
                Message = "A six-digit verification code has been sent to your email.",
                UserId = userId
            };
        }
        catch (Exception ex)
        {
            return new AuthResult
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    public async Task<AuthResult> VerifyEmailAsync(string code)
    {
        try
        {
            code = code?.Trim() ?? "";

            if (code.Length != 6 || !IsSixDigitCode(code))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Enter the six-digit code sent to your email."
                };
            }

            string? userId =
                await SecureStorage.Default.GetAsync(
                    EmailVerificationUserIdKey);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Your email verification session was not found. Request a new code."
                };
            }

            using var response = await SendAsync(
                HttpMethod.Put,
                "/account/verifications/email/otp",
                new
                {
                    userId,
                    secret = code
                },
                true);

            if (!response.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = await ReadErrorAsync(response)
                };
            }

            SecureStorage.Default.Remove(
                EmailVerificationUserIdKey);

            var user = await GetCurrentUserAsync();

            return new AuthResult
            {
                Success = true,
                Message = "Your email address has been verified.",
                UserId = user?.UserId ?? userId,
                Email = user?.Email ?? "",
                Name = user?.Name ?? ""
            };
        }
        catch (Exception ex)
        {
            return new AuthResult
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    // ================= PHONE / SMS VERIFICATION =================

    public async Task<AuthResult> SendPhoneVerificationAsync(
        string phone,
        string password)
    {
        try
        {
            phone = phone?.Trim() ?? "";

            if (!IsValidInternationalPhone(phone))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Enter a valid international phone number, for example +254712345678."
                };
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Your password is required to update your phone number."
                };
            }

            // Save the phone number to the signed-in account.
            using var updatePhone = await SendAsync(
                HttpMethod.Patch,
                "/account/phone",
                new
                {
                    phone,
                    password
                },
                true);

            if (!updatePhone.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = await ReadErrorAsync(updatePhone)
                };
            }

            // Ask Appwrite to send the SMS verification code.
            using var sendCode = await SendAsync(
                HttpMethod.Post,
                "/account/verifications/phone",
                null,
                true);

            if (!sendCode.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = await ReadErrorAsync(sendCode)
                };
            }

            var user = await GetCurrentUserAsync();

            if (user == null)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "The SMS was requested, but your account session could not be confirmed."
                };
            }

            return new AuthResult
            {
                Success = true,
                Message = "A six-digit verification code has been sent by SMS.",
                UserId = user.Value.UserId,
                Email = user.Value.Email,
                Name = user.Value.Name,
                PhoneNumber = phone
            };
        }
        catch (Exception ex)
        {
            return new AuthResult
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    public async Task<AuthResult> VerifyPhoneAsync(string code)
    {
        try
        {
            code = code?.Trim() ?? "";

            if (code.Length != 6 || !IsSixDigitCode(code))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Enter the six-digit code sent to your phone."
                };
            }

            var user = await GetCurrentUserAsync();

            if (user == null)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Your session has expired. Please sign in again."
                };
            }

            using var response = await SendAsync(
                HttpMethod.Put,
                "/account/verifications/phone",
                new
                {
                    userId = user.Value.UserId,
                    secret = code
                },
                true);

            if (!response.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = await ReadErrorAsync(response)
                };
            }

            return new AuthResult
            {
                Success = true,
                Message = "Your phone number has been verified.",
                UserId = user.Value.UserId,
                Email = user.Value.Email,
                Name = user.Value.Name,
                PhoneNumber = user.Value.PhoneNumber
            };
        }
        catch (Exception ex)
        {
            return new AuthResult
            {
                Success = false,
                Message = ex.Message
            };
        }
    }

    // ================= VALIDATION HELPERS =================

    private static bool IsSixDigitCode(string code)
    {
        foreach (char character in code)
        {
            if (!char.IsDigit(character))
                return false;
        }

        return true;
    }

    private static bool IsValidInternationalPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone) ||
            !phone.StartsWith("+"))
        {
            return false;
        }

        int digitCount = 0;

        foreach (char character in phone)
        {
            if (char.IsDigit(character))
            {
                digitCount++;
            }
            else if (character != '+')
            {
                return false;
            }
        }

        return digitCount >= 8 && digitCount <= 15;
    }
}

using System;
using System.Threading.Tasks;

namespace Zenova.Core.Services;

public sealed partial class AppwriteClientService
{
    public async Task<AuthResult> SendPhoneVerificationAsync(
        string phone,
        string password)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(phone) ||
                !phone.StartsWith("+"))
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Enter your phone number with its country code, for example +254712345678."
                };
            }

            int digitCount = 0;

            foreach (char character in phone)
            {
                if (char.IsDigit(character))
                    digitCount++;
            }

            if (digitCount < 8 || digitCount > 15)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Enter a valid international phone number."
                };
            }

            // Save the phone number to the signed-in account.
            using var updatePhone = await SendAsync(
        HttpMethod.Patch,
        "/account/phone",
                
                
           new
                {
                    phone = phone.Trim(),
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

            // Request the SMS verification code.
            using var sendCode = await SendAsync(
                HttpMethod.Post,
                "/account/verification/phone",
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
                    Message = "Phone verification was requested, but your account session could not be confirmed."
                };
            }

            return new AuthResult
            {
                Success = true,
                Message = "A verification code has been sent to your phone.",
                UserId = user.Value.UserId,
                Email = user.Value.Email,
                Name = user.Value.Name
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
            if (string.IsNullOrWhiteSpace(code) ||
                code.Length != 6)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Enter the six-digit code sent to your phone."
                };
            }

            foreach (char character in code)
            {
                if (!char.IsDigit(character))
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "The verification code must contain six digits."
                    };
                }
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

            using var verify = await SendAsync(
                HttpMethod.Put,
                "/account/verification/phone",
                new
                {
                    userId = user.Value.UserId,
                    secret = code
                },
                true);

            if (!verify.IsSuccessStatusCode)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = await ReadErrorAsync(verify)
                };
            }

            return new AuthResult
            {
                Success = true,
                Message = "Your phone number has been verified.",
                UserId = user.Value.UserId,
                Email = user.Value.Email,
                Name = user.Value.Name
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
}


using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Zenova.Core.Models;

namespace Zenova.Core.Services;

public sealed class FirebaseAuthService
{
    private const string SignUpUrl =
        "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=";

    private const string SignInUrl =
        "https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key=";

    private const string SendOobUrl =
        "https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key=";

    private const string LookupUrl =
        "https://identitytoolkit.googleapis.com/v1/accounts:lookup?key=";

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public FirebaseAuthService(
        string apiKey,
        HttpClient? httpClient = null)
    {
        _apiKey = apiKey;
        _httpClient = httpClient ?? new HttpClient();
    }

    public async Task<AuthResult> RegisterAsync(
        string email,
        string password,
        CancellationToken ct = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                SignUpUrl + _apiKey,
                new
                {
                    email,
                    password,
                    returnSecureToken = true
                },
                ct);

            string body = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
                return Fail(ExtractError(body));

            var data = JsonSerializer.Deserialize<TokenResponse>(body);

            if (data == null ||
                string.IsNullOrWhiteSpace(data.IdToken))
            {
                return Fail("Invalid sign-up response from Firebase.");
            }

            bool verificationSent =
                await SendVerificationEmailAsync(data.IdToken, ct);

            var result = Ok(
                data.LocalId ?? string.Empty,
                data.Email ?? email,
                data.IdToken,
                data.RefreshToken ?? string.Empty);

            return new AuthResult
            {
                Success = true,
                Message = verificationSent
                    ? "Account created. Verification email sent."
                    : "Account created, but the verification email could not be sent.",
                User = result.User,
                Token = result.Token
            };
        }
        catch (Exception ex)
        {
            return Fail(ex.Message);
        }
    }

    public async Task<AuthResult> SignInAsync(
        string email,
        string password,
        CancellationToken ct = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                SignInUrl + _apiKey,
                new
                {
                    email,
                    password,
                    returnSecureToken = true
                },
                ct);

            string body = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
                return Fail(ExtractError(body));

            var data = JsonSerializer.Deserialize<TokenResponse>(body);

            if (data == null ||
                string.IsNullOrWhiteSpace(data.IdToken))
            {
                return Fail("Invalid sign-in response from Firebase.");
            }

            return Ok(
                data.LocalId ?? string.Empty,
                data.Email ?? email,
                data.IdToken,
                data.RefreshToken ?? string.Empty);
        }
        catch (Exception ex)
        {
            return Fail(ex.Message);
        }
    }

    public async Task<bool> SendVerificationEmailAsync(
        string idToken,
        CancellationToken ct = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                SendOobUrl + _apiKey,
                new
                {
                    requestType = "VERIFY_EMAIL",
                    idToken
                },
                ct);

            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> IsEmailVerifiedAsync(
        string idToken,
        CancellationToken ct = default)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                LookupUrl + _apiKey,
                new { idToken },
                ct);

            if (!response.IsSuccessStatusCode)
                return false;

            string body = await response.Content.ReadAsStringAsync(ct);

            var lookup =
                JsonSerializer.Deserialize<LookupResponse>(body);

            return lookup?.Users?.FirstOrDefault()?.EmailVerified
                ?? false;
        }
        catch
        {
            return false;
        }
    }

    private static AuthResult Ok(
        string uid,
        string email,
        string idToken,
        string refreshToken)
    {
        var user = new UserProfile(DateTime.MinValue)
        {
            UserId = uid,
            Email = email
        };

        return new AuthResult
        {
            Success = true,
            Message = "Authentication successful.",
            User = user,
            Token = idToken
        };
    }

    private static AuthResult Fail(string error)
    {
        return new AuthResult
        {
            Success = false,
            Message = error,
            User = null,
            Token = null
        };
    }

    private static string ExtractError(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty(
                    "error",
                    out var error) &&
                error.TryGetProperty(
                    "message",
                    out var message))
            {
                return message.GetString()
                    ?? "Authentication failed.";
            }
        }
        catch
        {
            // Return the fallback message below.
        }

        return "Authentication failed.";
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("idToken")]
        string? IdToken,

        [property: JsonPropertyName("email")]
        string? Email,

        [property: JsonPropertyName("refreshToken")]
        string? RefreshToken,

        [property: JsonPropertyName("localId")]
        string? LocalId);

    private sealed record LookupResponse(
        [property: JsonPropertyName("users")]
        List<LookupUser>? Users);

    private sealed record LookupUser(
        [property: JsonPropertyName("emailVerified")]
        bool EmailVerified);
}

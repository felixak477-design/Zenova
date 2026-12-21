using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Zenova.Core.Services;

public sealed class FirebaseAuthService
{
    private const string SignUpUrl = "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=";
    private const string SignInUrl = "https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key=";
    private const string SendOobUrl = "https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key=";
    private const string LookupUrl = "https://identitytoolkit.googleapis.com/v1/accounts:lookup?key=";

    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public FirebaseAuthService(string apiKey, HttpClient? httpClient = null)
    {
        _apiKey = apiKey;
        _httpClient = httpClient ?? new HttpClient();
    }

    public async Task<AuthResult> RegisterAsync(string email, string password, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            SignUpUrl + _apiKey,
            new { email, password, returnSecureToken = true },
            ct);

        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            return Fail(ExtractError(body));

        var data = JsonSerializer.Deserialize<TokenResponse>(body);
        if (data is null || string.IsNullOrWhiteSpace(data.IdToken))
            return Fail("Invalid sign-up response from Firebase.");

        await SendVerificationEmailAsync(data.IdToken, ct);
        return Ok(
            data.LocalId ?? "",
            data.Email ?? email,
            data.IdToken,
            data.RefreshToken ?? "",
            isEmailVerified: false);
    }

    public async Task<AuthResult> SignInAsync(string email, string password, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            SignInUrl + _apiKey,
            new { email, password, returnSecureToken = true },
            ct);

        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            return Fail(ExtractError(body));

        var data = JsonSerializer.Deserialize<TokenResponse>(body);
        if (data is null || string.IsNullOrWhiteSpace(data.IdToken))
            return Fail("Invalid sign-in response from Firebase.");

        var verified = await IsEmailVerifiedAsync(data.IdToken, ct);
        return Ok(
            data.LocalId ?? "",
            data.Email ?? email,
            data.IdToken,
            data.RefreshToken ?? "",
            verified);
    }

    public async Task<bool> SendVerificationEmailAsync(string idToken, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            SendOobUrl + _apiKey,
            new { requestType = "VERIFY_EMAIL", idToken },
            ct);

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> IsEmailVerifiedAsync(string idToken, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            LookupUrl + _apiKey,
            new { idToken },
            ct);

        if (!response.IsSuccessStatusCode)
            return false;

        var body = await response.Content.ReadAsStringAsync(ct);
        var lookup = JsonSerializer.Deserialize<LookupResponse>(body);
        return lookup?.Users?.FirstOrDefault()?.EmailVerified ?? false;
    }

    private static AuthResult Ok(
        string uid,
        string email,
        string idToken,
        string refreshToken,
        bool isEmailVerified) =>
        new AuthResult
        {
            // Match these property names to your existing AuthResult type if needed.
        };

    private static AuthResult Fail(string error) =>
        new AuthResult
        {
            // Match these property names to your existing AuthResult type if needed.
        };

    private static string ExtractError(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
            {
                return msg.GetString() ?? "Authentication failed.";
            }
        }
        catch
        {
            // Ignore malformed JSON
        }

        return "Authentication failed.";
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("idToken")] string? IdToken,
        [property: JsonPropertyName("email")] string? Email,
        [property: JsonPropertyName("refreshToken")] string? RefreshToken,
        [property: JsonPropertyName("localId")] string? LocalId);

    private sealed record LookupResponse(
        [property: JsonPropertyName("users")] List<LookupUser>? Users);

    private sealed record LookupUser(
        [property: JsonPropertyName("emailVerified")] bool EmailVerified);
}

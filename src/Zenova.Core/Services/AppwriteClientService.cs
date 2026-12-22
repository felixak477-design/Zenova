using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Zenova.Core.Services;

public sealed class AppwriteClientService
{
    private const string Endpoint = "https://fra.cloud.appwrite.io/v1";
    private const string ProjectId = "6b2abf020017e4f7cc08";
    private const string DatabaseId = "zenova-main";
    private const string SessionKey = "zenova_appwrite_session";

    private readonly HttpClient _http = new();

    public sealed class AuthResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = "";
        public string UserId { get; init; } = "";
        public string Email { get; init; } = "";
        public string Name { get; init; } = "";
    }

    public async Task<AuthResult> RegisterAsync(
        string email,
        string password,
        string fullName,
        string institutionLevel,
        DateTime dateOfBirth)
    {
        try
        {
            using var create = await SendAsync(
                HttpMethod.Post,
                "/account",
                new
                {
                    userId = Guid.NewGuid().ToString("N"),
                    email,
                    password,
                    name = fullName
                },
                false);

            if (!create.IsSuccessStatusCode)
                return Failure(await ReadErrorAsync(create));

            using var accountDoc = JsonDocument.Parse(
                await create.Content.ReadAsStringAsync());

            string userId = accountDoc.RootElement
                .GetProperty("$id").GetString() ?? "";

            var sessionResult =
                await CreateEmailSessionAsync(email, password);

            if (!sessionResult.Success)
                return sessionResult;

            try
            {
                using var profile = await SendAsync(
                    HttpMethod.Post,
                    $"/tablesdb/{DatabaseId}/tables/profiles/rows",
                    new
                    {
                        rowId = userId,
                        data = new
                        {
                            displayName = fullName,
                            institutionLevel,
                            dateOfBirth = dateOfBirth.Date
                                .ToString("yyyy-MM-ddT00:00:00.000Z"),
                            createdAt = DateTime.UtcNow.ToString("O")
                        },
                        permissions = new[]
                        {
                            $"read(\"user:{userId}\")",
                            $"update(\"user:{userId}\")",
                            $"delete(\"user:{userId}\")"
                        }
                    },
                    true);

                if (!profile.IsSuccessStatusCode)
                {
                    // Profile creation can be retried later.
                }
            }
            catch
            {
                // Keep the successfully created account.
            }

            return new AuthResult
            {
                Success = true,
                Message = "Your Zenova account has been created.",
                UserId = userId,
                Email = email,
                Name = fullName
            };
        }
        catch (Exception ex)
        {
            return Failure(ex.Message);
        }
    }

    public Task<AuthResult> SignInAsync(
        string email, string password)
    {
        return CreateEmailSessionAsync(email, password);
    }

    private async Task<AuthResult> CreateEmailSessionAsync(
        string email, string password)
    {
        try
        {
            using var response = await SendAsync(
                HttpMethod.Post,
                "/account/sessions/email",
                new { email, password },
                false);

            if (!response.IsSuccessStatusCode)
                return Failure(await ReadErrorAsync(response));

            using var sessionDoc = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            string secret = sessionDoc.RootElement.TryGetProperty(
                "secret", out var secretElement)
                    ? secretElement.GetString() ?? ""
                    : "";

            if (string.IsNullOrWhiteSpace(secret))
                return Failure("Appwrite did not return a login session.");

            await SecureStorage.Default.SetAsync(
                SessionKey, secret);

            await SecureStorage.Default.SetAsync(
                "zenova_email", email);

            var user = await GetCurrentUserAsync();

            if (user == null)
                return Failure(
                    "The session was created, but the account could not be loaded.");

            return new AuthResult
            {
                Success = true,
                Message = "Signed in successfully.",
                UserId = user.Value.UserId,
                Email = user.Value.Email,
                Name = user.Value.Name
            };
        }
        catch (Exception ex)
        {
            return Failure(ex.Message);
        }
    }

    public async Task<(string UserId, string Email, string Name)?>
        GetCurrentUserAsync()
    {
        try
        {
            using var response = await SendAsync(
                HttpMethod.Get,
                "/account",
                null,
                true);

            if (!response.IsSuccessStatusCode)
                return null;

            using var doc = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            var root = doc.RootElement;

            return (
                root.GetProperty("$id").GetString() ?? "",
                root.TryGetProperty("email", out var email)
                    ? email.GetString() ?? "" : "",
                root.TryGetProperty("name", out var name)
                    ? name.GetString() ?? "" : ""
            );
        }
        catch
        {
            return null;
        }
    }

    public async Task SignOutAsync()
    {
        try
        {
            using var response = await SendAsync(
                HttpMethod.Delete,
                "/account/sessions/current",
                null,
                true);
        }
        finally
        {
            SecureStorage.Default.Remove(SessionKey);
            SecureStorage.Default.Remove("zenova_email");
        }
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        bool includeSession)
    {
        using var request = new HttpRequestMessage(
            method, Endpoint + path);

        request.Headers.Add(
            "X-Appwrite-Project", ProjectId);

        request.Headers.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));

        if (includeSession)
        {
            string? session =
                await SecureStorage.Default.GetAsync(SessionKey);

            if (!string.IsNullOrWhiteSpace(session))
            {
                request.Headers.Add(
                    "X-Appwrite-Session", session);
            }
        }

        if (body != null)
        {
            string json = JsonSerializer.Serialize(body);

            request.Content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");
        }

        return await _http.SendAsync(request);
    }

    private static async Task<string> ReadErrorAsync(
        HttpResponseMessage response)
    {
        string body = await response.Content.ReadAsStringAsync();

        try
        {
            using var doc = JsonDocument.Parse(body);

            if (doc.RootElement.TryGetProperty(
                "message", out var message))
            {
                return message.GetString()
                    ?? "Appwrite request failed.";
            }
        }
        catch
        {
        }

        return $"Appwrite request failed ({(int)response.StatusCode}).";
    }

    private static AuthResult Failure(string message)
    {
        return new AuthResult
        {
            Success = false,
            Message = message
        };
    }
}

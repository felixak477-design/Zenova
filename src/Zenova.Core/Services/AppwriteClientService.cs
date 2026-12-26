using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Storage;

namespace Zenova.Core.Services;

public sealed partial class AppwriteClientService
{
    private const string Endpoint = "https://fra.cloud.appwrite.io/v1";
    private const string ProjectId = "6b2abf020017e4f7cc08";
    private const string DatabaseId = "zenova-main";
    private const string StorageBucketId = "6b2abfdd0010d63ad624";
    private const string SessionKey = "zenova_appwrite_session";

    private readonly HttpClient _http = new();

    public sealed class AuthResult
    {
        public bool Success { get; init; }
        public string Message { get; init; } = "";
        public string UserId { get; init; } = "";
        public string Email { get; init; } = "";
        public string Name { get; init; } = "";
        public bool RequiresPhoneVerification { get; init; }
        public bool RequiresEmailVerification { get; init; }
        public string PhoneNumber { get; init; } = "";
    }

    public sealed class PostRecord
    {
        public string PostId { get; init; } = "";
        public string AuthorId { get; init; } = "";
        public string AuthorName { get; init; } = "";
        public string Caption { get; init; } = "";
        public string? QuoteText { get; init; }
        public string? MediaFileId { get; init; }
        public string? MediaUrl { get; init; }
        public bool IsVideo { get; init; }
        public string TopicTag { get; init; } = "All";
        public DateTime CreatedAtUtc { get; init; }
    }

    public sealed class NotificationRecord
    {
        public string NotificationId { get; init; } = "";
        public string ActorId { get; init; } = "";
        public string ActorName { get; init; } = "";
        public string Type { get; init; } = "";
        public string Title { get; init; } = "";
        public string Body { get; init; } = "";
        public string RelatedId { get; init; } = "";
        public DateTime CreatedAtUtc { get; init; }
        public bool IsRead { get; init; }
    }

    public sealed class MessageRecord
    {
        public string MessageId { get; init; } = "";
        public string SenderId { get; init; } = "";
        public string RecipientId { get; init; } = "";
        public string MessageText { get; init; } = "";
        public DateTime CreatedAtUtc { get; init; }
    }

    // ---------------- REGISTRATION ----------------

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
                await CreateEmailSessionAsync(
                    email,
                    password,
                    requireVerifiedPhone: false);

            if (!sessionResult.Success)
                return sessionResult;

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
                        $"read(\"users\")",
                        $"update(\"user:{userId}\")",
                        $"delete(\"user:{userId}\")"
                    }
                },
                true);

            if (!profile.IsSuccessStatusCode)
                return Failure(await ReadErrorAsync(profile));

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

    // ---------------- SIGN IN ----------------

    public Task<AuthResult> SignInAsync(
        string email,
        string password)
        => CreateEmailSessionAsync(email, password);

    private async Task<AuthResult> CreateEmailSessionAsync(
        string email,
        string password,
        bool requireVerifiedPhone = true)
    {
        try
        {
            string? existingSession =
                await SecureStorage.Default.GetAsync(SessionKey);

            if (!string.IsNullOrWhiteSpace(existingSession))
            {
                using var closeSession = await SendAsync(
                    HttpMethod.Delete,
                    "/account/sessions/current",
                    null,
                    true);

                if (!closeSession.IsSuccessStatusCode &&
                    closeSession.StatusCode !=
                        System.Net.HttpStatusCode.Unauthorized)
                {
                    return Failure(
                        "Could not close the previous session. " +
                        await ReadErrorAsync(closeSession));
                }
            }

            SecureStorage.Default.Remove(SessionKey);
            SecureStorage.Default.Remove(SessionKey + "_legacy");
            SecureStorage.Default.Remove("zenova_email");

            SecureStorage.Default.Remove(
                "zenova_email_verification_user_id");

            SecureStorage.Default.Remove(
                "zenova_phone_verification_user_id");

            using var response = await SendAsync(
                HttpMethod.Post,
                "/account/sessions/email",
                new { email, password },
                false);

            if (!response.IsSuccessStatusCode)
                return Failure(await ReadErrorAsync(response));

            if (!response.Headers.TryGetValues(
                "Set-Cookie", out var cookies))
            {
                return Failure(
                    "Appwrite did not return session cookies.");
            }

            string? sessionCookie = null;
            string? legacyCookie = null;

            foreach (var cookie in cookies)
            {
                string value = cookie.Split(';')[0].Trim();

                string sessionName = $"a_session_{ProjectId}=";
                string legacyName =
                    $"a_session_{ProjectId}_legacy=";

                if (value.StartsWith(
                    sessionName, StringComparison.Ordinal))
                {
                    sessionCookie = value.Substring(
                        sessionName.Length);
                }
                else if (value.StartsWith(
                    legacyName, StringComparison.Ordinal))
                {
                    legacyCookie = value.Substring(
                        legacyName.Length);
                }
            }

            if (string.IsNullOrWhiteSpace(sessionCookie))
                return Failure(
                    "Appwrite session cookie was missing.");

            await SecureStorage.Default.SetAsync(
                SessionKey, sessionCookie);

            if (!string.IsNullOrWhiteSpace(legacyCookie))
            {
                await SecureStorage.Default.SetAsync(
                    SessionKey + "_legacy", legacyCookie);
            }

            await SecureStorage.Default.SetAsync(
                "zenova_email", email);

            var user = await GetCurrentUserAsync();

            if (user == null)
            {
                SecureStorage.Default.Remove(SessionKey);
                SecureStorage.Default.Remove(SessionKey + "_legacy");

                return Failure(
                    "Session received, but Appwrite could not authenticate it.");
            }

            if (requireVerifiedPhone &&
                !user.Value.PhoneVerification &&
                !user.Value.EmailVerification)
            {
                bool hasPhone = !string.IsNullOrWhiteSpace(
                    user.Value.PhoneNumber);

                return new AuthResult
                {
                    Success = false,
                    RequiresPhoneVerification = hasPhone,
                    RequiresEmailVerification = !hasPhone,
                    PhoneNumber = user.Value.PhoneNumber,
                    Message = hasPhone
                        ? "Your phone number needs verification."
                        : "Your email address needs verification.",
                    UserId = user.Value.UserId,
                    Email = user.Value.Email,
                    Name = user.Value.Name
                };
            }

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

    // ---------------- CURRENT USER ----------------

    public async Task<(
        string UserId,
        string Email,
        string Name,
        string PhoneNumber,
        bool PhoneVerification,
        bool EmailVerification)?> GetCurrentUserAsync()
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
                    ? name.GetString() ?? "" : "",

                root.TryGetProperty("phone", out var phone)
                    ? phone.GetString() ?? "" : "",

                root.TryGetProperty(
                    "phoneVerification", out var phoneVerified) &&
                phoneVerified.ValueKind == JsonValueKind.True,

                root.TryGetProperty(
                    "emailVerification", out var emailVerified) &&
                emailVerified.ValueKind == JsonValueKind.True
            );
        }
        catch
        {
            return null;
        }
    }

    // ---------------- POSTS ----------------

    public async Task CreatePostAsync(
        string caption,
        string topicTag = "All")
    {
        if (string.IsNullOrWhiteSpace(caption))
            throw new ArgumentException(
                "Write something before publishing.");

        var user = await GetCurrentUserAsync();

        if (user == null)
            throw new InvalidOperationException(
                "Your session has expired. Please sign in again.");

        string authorName = string.IsNullOrWhiteSpace(user.Value.Name)
            ? user.Value.Email
            : user.Value.Name;

        var data = new Dictionary<string, object?>
        {
            ["authorId"] = user.Value.UserId,
            ["authorName"] = authorName,
            ["caption"] = caption.Trim(),
            ["isVideo"] = false,
            ["topicTag"] = string.IsNullOrWhiteSpace(topicTag)
                ? "All" : topicTag,
            ["createdAt"] = DateTime.UtcNow.ToString("O")
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/tablesdb/{DatabaseId}/tables/posts/rows",
            new
            {
                rowId = Guid.NewGuid().ToString("N"),
                data,
                permissions = new[]
                {
                    "read(\"users\")",
                    $"update(\"user:{user.Value.UserId}\")",
                    $"delete(\"user:{user.Value.UserId}\")"
                }
            },
            true);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));
    }

    // ---------------- CREATE PHOTO POST ----------------

    public async Task CreatePostWithImageAsync(
        string caption,
        FileResult image,
        string topicTag = "All")
    {
        if (string.IsNullOrWhiteSpace(caption))
            throw new ArgumentException(
                "Please write a caption before publishing.");

        if (image == null)
            throw new ArgumentException(
                "Please select a photo.");

        var user = await GetCurrentUserAsync();

        if (user == null)
            throw new InvalidOperationException(
                "Please sign in again.");

        string fileId = await UploadPostImageAsync(image);

        string authorName =
            string.IsNullOrWhiteSpace(user.Value.Name)
                ? user.Value.Email
                : user.Value.Name;

        string mediaUrl =
            $"{Endpoint}/storage/buckets/{StorageBucketId}/files/{Uri.EscapeDataString(fileId)}/view?project={ProjectId}";

        var data = new Dictionary<string, object?>
        {
            ["authorId"] = user.Value.UserId,
            ["authorName"] = authorName,
            ["caption"] = caption.Trim(),
            ["mediaFileId"] = fileId,
            ["mediaUrl"] = mediaUrl,
            ["isVideo"] = false,
            ["topicTag"] = string.IsNullOrWhiteSpace(topicTag)
                ? "All"
                : topicTag,
            ["createdAt"] = DateTime.UtcNow.ToString("O")
        };

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/tablesdb/{DatabaseId}/tables/posts/rows",
            new
            {
                rowId = Guid.NewGuid().ToString("N"),
                data,
                permissions = new[]
                {
                    "read(\"users\")",
                    $"update(\"user:{user.Value.UserId}\")",
                    $"delete(\"user:{user.Value.UserId}\")"
                }
            },
            true);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                "Photo uploaded, but post saving failed: " +
                await ReadErrorAsync(response));
    }

    // ---------------- GET POSTS ----------------

    public async Task<List<PostRecord>> GetPostsAsync(
        int limit = 100)
    {
        var user = await GetCurrentUserAsync();

        if (user == null)
            throw new InvalidOperationException(
                "Please sign in to view the Zenova feed.");

        int safeLimit = Math.Clamp(limit, 1, 100);

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/tablesdb/{DatabaseId}/tables/posts/rows?limit={safeLimit}",
            null,
            true);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));

        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var result = new List<PostRecord>();

        if (!doc.RootElement.TryGetProperty(
                "rows", out var rows) ||
            rows.ValueKind != JsonValueKind.Array)
            return result;

        foreach (var row in rows.EnumerateArray())
        {
            var data = row.TryGetProperty("data", out var rowData)
                ? rowData : row;

            string createdText = ReadString(data, "createdAt");

            DateTime createdAt = DateTime.TryParse(
                createdText,
                null,
                System.Globalization.DateTimeStyles.AdjustToUniversal |
                System.Globalization.DateTimeStyles.AssumeUniversal,
                out var parsed)
                    ? parsed.ToUniversalTime()
                    : DateTime.MinValue;

            result.Add(new PostRecord
            {
                PostId = ReadString(row, "$id"),
                AuthorId = ReadString(data, "authorId"),
                AuthorName = ReadString(data, "authorName"),
                Caption = ReadString(data, "caption"),
                QuoteText = ReadNullableString(data, "quoteText"),
                MediaFileId = ReadNullableString(data, "mediaFileId"),
                MediaUrl = ReadNullableString(data, "mediaUrl"),
                IsVideo = ReadBool(data, "isVideo"),
                TopicTag = string.IsNullOrWhiteSpace(
                    ReadString(data, "topicTag"))
                        ? "All" : ReadString(data, "topicTag"),
                CreatedAtUtc = createdAt
            });
        }

        return result
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToList();
    }

    // ---------------- UPLOAD POST IMAGE ----------------

    public async Task<string> UploadPostImageAsync(FileResult image)
    {
        if (image == null)
            throw new ArgumentException("Please select an image.");

        var user = await GetCurrentUserAsync();

        if (user == null)
            throw new InvalidOperationException(
                "Please sign in before uploading.");

        await using var fileStream = await image.OpenReadAsync();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{Endpoint}/storage/buckets/{StorageBucketId}/files");

        request.Headers.Add("X-Appwrite-Project", ProjectId);
        await AddSessionCookieAsync(request);

        using var multipart = new MultipartFormDataContent();

        multipart.Add(
            new StringContent("unique()"),
            "fileId");

        multipart.Add(
            new StringContent("read(\"users\")"),
            "permissions[]");

        multipart.Add(
            new StringContent($"update(\"user:{user.Value.UserId}\")"),
            "permissions[]");

        multipart.Add(
            new StringContent($"delete(\"user:{user.Value.UserId}\")"),
            "permissions[]");

        var fileContent = new StreamContent(fileStream);

        fileContent.Headers.ContentType =
            new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(image.ContentType)
                    ? "application/octet-stream"
                    : image.ContentType);

        multipart.Add(
            fileContent,
            "file",
            image.FileName);

        request.Content = multipart;

        using var response = await _http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return ReadString(document.RootElement, "$id");
    }

    // ---------------- GET POST IMAGE ----------------

    public async Task<byte[]> GetPostImageBytesAsync(string fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId))
            throw new ArgumentException("Image file ID is missing.");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{Endpoint}/storage/buckets/{StorageBucketId}/files/{Uri.EscapeDataString(fileId)}/view");

        request.Headers.Add("X-Appwrite-Project", ProjectId);
        await AddSessionCookieAsync(request);

        using var response = await _http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));

        return await response.Content.ReadAsByteArrayAsync();
    }


    // ---------------- MEMBER PROFILE ----------------

    public sealed class MemberProfile
    {
        public string UserId { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string InstitutionLevel { get; init; } = "";
        public string AvatarFileId { get; init; } = "";
        public string CoverFileId { get; init; } = "";
        public string DateOfBirth { get; init; } = "";
    }

    public async Task<MemberProfile?> GetMyProfileAsync()
    {
        var user = await GetCurrentUserAsync();
        if (user == null) return null;

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/tablesdb/{DatabaseId}/tables/profiles/rows/{Uri.EscapeDataString(user.Value.UserId)}",
            null,
            true);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response));

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        var data = root.TryGetProperty("data", out var rowData) ? rowData : root;

        return new MemberProfile
        {
            UserId = user.Value.UserId,
            DisplayName = ReadString(data, "displayName"),
            InstitutionLevel = ReadString(data, "institutionLevel"),
            AvatarFileId = ReadString(data, "avatarFileId"),
            CoverFileId = ReadString(data, "coverFileId"),
            DateOfBirth = ReadString(data, "dateOfBirth")
        };
    }

    public async Task<byte[]> GetProfileImageBytesAsync(string fileId)
    {
        if (string.IsNullOrWhiteSpace(fileId))
            throw new ArgumentException("Image file ID is missing.");

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{Endpoint}/storage/buckets/{StorageBucketId}/files/{Uri.EscapeDataString(fileId)}/view");

        request.Headers.Add("X-Appwrite-Project", ProjectId);
        await AddSessionCookieAsync(request);

        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response));

        return await response.Content.ReadAsByteArrayAsync();
    }

    public async Task<string> UploadProfileImageAsync(FileResult image)
    {
        if (image == null) throw new ArgumentException("Choose an image first.");
        var user = await GetCurrentUserAsync();
        if (user == null) throw new InvalidOperationException("Please sign in again.");

        await using var stream = await image.OpenReadAsync();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{Endpoint}/storage/buckets/{StorageBucketId}/files");

        request.Headers.Add("X-Appwrite-Project", ProjectId);
        await AddSessionCookieAsync(request);

        using var multipart = new MultipartFormDataContent();
        multipart.Add(new StringContent("unique()"), "fileId");
        multipart.Add(new StringContent("read(\"users\")"), "permissions[]");
        multipart.Add(new StringContent($"update(\"user:{user.Value.UserId}\")"), "permissions[]");
        multipart.Add(new StringContent($"delete(\"user:{user.Value.UserId}\")"), "permissions[]");

        var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(image.ContentType) ? "application/octet-stream" : image.ContentType);
        multipart.Add(fileContent, "file", image.FileName);
        request.Content = multipart;

        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response));

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return ReadString(doc.RootElement, "$id");
    }

    public async Task SaveProfileAsync(
        string displayName,
        string? avatarFileId = null,
        string? coverFileId = null)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) throw new InvalidOperationException("Please sign in again.");
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("Your name cannot be empty.");

        using var accountResponse = await SendAsync(
            HttpMethod.Patch,
            "/account/name",
            new { name = displayName.Trim() },
            true);

        if (!accountResponse.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(accountResponse));

        var data = new Dictionary<string, object?>
        {
            ["displayName"] = displayName.Trim()
        };
        if (!string.IsNullOrWhiteSpace(avatarFileId))
        {
            data["avatarFileId"] = avatarFileId;
            data["avatarUrl"] = $"{Endpoint}/storage/buckets/{StorageBucketId}/files/{Uri.EscapeDataString(avatarFileId)}/view?project={ProjectId}";
        }
        if (!string.IsNullOrWhiteSpace(coverFileId))
        {
            data["coverFileId"] = coverFileId;
            data["coverUrl"] = $"{Endpoint}/storage/buckets/{StorageBucketId}/files/{Uri.EscapeDataString(coverFileId)}/view?project={ProjectId}";
        }

        using var profileResponse = await SendAsync(
            HttpMethod.Patch,
            $"/tablesdb/{DatabaseId}/tables/profiles/rows/{Uri.EscapeDataString(user.Value.UserId)}",
            new { data },
            true);

        if (profileResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            // Some accounts were created before profile rows were provisioned.
            // Create the missing row using the authenticated user's ID.
            using var createProfileResponse = await SendAsync(
                HttpMethod.Post,
                $"/tablesdb/{DatabaseId}/tables/profiles/rows",
                new
                {
                    rowId = user.Value.UserId,
                    data = new Dictionary<string, object?>(data)
                    {
                        ["createdAt"] = DateTime.UtcNow.ToString("O")
                    },
                    permissions = new[]
                    {
                        $"read(\"users\")",
                        $"update(\"user:{user.Value.UserId}\")",
                        $"delete(\"user:{user.Value.UserId}\")"
                    }
                },
                true);

            if (!createProfileResponse.IsSuccessStatusCode)
                throw new InvalidOperationException(await ReadErrorAsync(createProfileResponse));
        }
        else if (!profileResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await ReadErrorAsync(profileResponse));
        }

        // Keep the minimal public directory name in sync. It contains no phone or email.
        try
        {
            using var directoryResponse = await SendAsync(
                HttpMethod.Patch,
                $"/tablesdb/{DatabaseId}/tables/user_directory/rows/{Uri.EscapeDataString(user.Value.UserId)}",
                new { data = new { displayName = displayName.Trim() } },
                true);
        }
        catch { }
    }

    public async Task<string> StartPhoneChangeVerificationAsync(string newPhone, string currentPassword)
    {
        if (string.IsNullOrWhiteSpace(newPhone) || !newPhone.StartsWith("+"))
            throw new ArgumentException("Enter the new number in international format, for example +2547XXXXXXXX.");
        if (string.IsNullOrWhiteSpace(currentPassword))
            throw new ArgumentException("Enter your current password to confirm this change.");

        using var update = await SendAsync(
            HttpMethod.Patch,
            "/account/phone",
            new { phone = newPhone.Trim(), password = currentPassword },
            true);

        if (!update.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(update));

        using var token = await SendAsync(
            HttpMethod.Post,
            "/account/verification/phone",
            new { },
            true);

        if (!token.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(token));

        using var doc = JsonDocument.Parse(await token.Content.ReadAsStringAsync());
        return ReadString(doc.RootElement, "userId");
    }

    public async Task ConfirmPhoneChangeVerificationAsync(string userId, string otp)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(otp))
            throw new ArgumentException("Enter the verification code sent to your new number.");

        using var response = await SendAsync(
            HttpMethod.Put,
            "/account/verification/phone",
            new { userId, secret = otp.Trim() },
            true);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(await ReadErrorAsync(response));
    }

    // ---------------- SESSION COOKIE ----------------

    private async Task AddSessionCookieAsync(
        HttpRequestMessage request)
    {
        string? session =
            await SecureStorage.Default.GetAsync(SessionKey);

        if (string.IsNullOrWhiteSpace(session))
            throw new InvalidOperationException(
                "Your session has expired. Please sign in again.");

        string cookie =
            $"a_session_{ProjectId}={session}";

        string? legacy =
            await SecureStorage.Default.GetAsync(
                SessionKey + "_legacy");

        if (!string.IsNullOrWhiteSpace(legacy))
        {
            cookie +=
                $"; a_session_{ProjectId}_legacy={legacy}";
        }

        request.Headers.TryAddWithoutValidation(
            "Cookie",
            cookie);
    }

    // ---------------- MEMBER DISCOVERY AND FOLLOWS ----------------

    public sealed class PublicMember
    {
        public string UserId { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string InstitutionLevel { get; init; } = "";
        public string AvatarFileId { get; init; } = "";
        public string CoverFileId { get; init; } = "";
    }

    public sealed class FollowStatus
    {
        public bool YouFollow { get; init; }
        public bool TheyFollow { get; init; }
        public string Label => YouFollow && TheyFollow ? "Friends"
            : YouFollow ? "Following"
            : TheyFollow ? "Follow back" : "Follow";
    }

    public async Task<List<PublicMember>> SearchMembersAsync(string keyword, int limit = 100)
    {
        var user = await GetCurrentUserAsync();
        if (user == null) throw new InvalidOperationException("Please sign in again.");
        int safeLimit = Math.Clamp(limit, 1, 100);
        string query = Uri.EscapeDataString(JsonSerializer.Serialize(new { method = "limit", values = new[] { safeLimit } }));
        using var response = await SendAsync(HttpMethod.Get,
            $"/tablesdb/{DatabaseId}/tables/profiles/rows?queries[]={query}", null, true);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(response));
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var result = new List<PublicMember>();
        if (!doc.RootElement.TryGetProperty("rows", out var rows) || rows.ValueKind != JsonValueKind.Array) return result;
        foreach (var row in rows.EnumerateArray())
        {
            var data = row.TryGetProperty("data", out var d) ? d : row;
            string id = ReadString(row, "$id");
            string name = ReadString(data, "displayName");
            if (string.IsNullOrWhiteSpace(id) || id == user.Value.UserId) continue;
            if (!string.IsNullOrWhiteSpace(keyword) && !name.Contains(keyword.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            result.Add(new PublicMember { UserId = id, DisplayName = name, InstitutionLevel = ReadString(data, "institutionLevel"), AvatarFileId = ReadString(data, "avatarFileId"), CoverFileId = ReadString(data, "coverFileId") });
        }
        return result.OrderBy(m => m.DisplayName).ToList();
    }

    public async Task<PublicMember?> GetPublicMemberAsync(string userId)
    {
        using var response = await SendAsync(HttpMethod.Get,
            $"/tablesdb/{DatabaseId}/tables/profiles/rows/{Uri.EscapeDataString(userId)}", null, true);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(response));
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        var data = root.TryGetProperty("data", out var d) ? d : root;
        return new PublicMember { UserId = ReadString(root, "$id"), DisplayName = ReadString(data, "displayName"), InstitutionLevel = ReadString(data, "institutionLevel"), AvatarFileId = ReadString(data, "avatarFileId"), CoverFileId = ReadString(data, "coverFileId") };
    }

    public async Task<FollowStatus> GetFollowStatusAsync(string otherUserId)
    {
        var me = await GetCurrentUserAsync();
        if (me == null) throw new InvalidOperationException("Please sign in again.");
        var rows = await GetFollowRowsAsync();
        return new FollowStatus
        {
            YouFollow = rows.Any(r => ReadString(r, "followerId") == me.Value.UserId && ReadString(r, "followingId") == otherUserId),
            TheyFollow = rows.Any(r => ReadString(r, "followerId") == otherUserId && ReadString(r, "followingId") == me.Value.UserId)
        };
    }

    public async Task<HashSet<string>> GetFollowingUserIdsAsync()
    {
        var me = await GetCurrentUserAsync();
        if (me == null) throw new InvalidOperationException("Please sign in again.");
        var rows = await GetFollowRowsAsync();
        return rows.Where(r => ReadString(r, "followerId") == me.Value.UserId)
            .Select(r => ReadString(r, "followingId"))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet(StringComparer.Ordinal);
    }

    public async Task<FollowStatus> ToggleFollowAsync(string otherUserId)
    {
        var me = await GetCurrentUserAsync();
        if (me == null) throw new InvalidOperationException("Please sign in again.");
        if (me.Value.UserId == otherUserId) throw new InvalidOperationException("You cannot follow yourself.");
        var rows = await GetFollowRowsAsync();
        var existing = rows.FirstOrDefault(r => ReadString(r, "followerId") == me.Value.UserId && ReadString(r, "followingId") == otherUserId);
        if (existing.ValueKind != JsonValueKind.Undefined)
        {
            string id = ReadString(existing, "$id");
            using var delete = await SendAsync(HttpMethod.Delete,
                $"/tablesdb/{DatabaseId}/tables/follows/rows/{Uri.EscapeDataString(id)}", null, true);
            if (!delete.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(delete));
        }
        else
        {
            using var create = await SendAsync(HttpMethod.Post,
                $"/tablesdb/{DatabaseId}/tables/follows/rows",
                new
                {
                    rowId = Guid.NewGuid().ToString("N"),
                    data = new { followerId = me.Value.UserId, followingId = otherUserId, createdAt = DateTime.UtcNow.ToString("O") },
                    permissions = new[] { "read(\"users\")", $"update(\"user:{me.Value.UserId}\")", $"delete(\"user:{me.Value.UserId}\")" }
                }, true);
            if (!create.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(create));
        }
        return await GetFollowStatusAsync(otherUserId);
    }

    private async Task<List<JsonElement>> GetFollowRowsAsync()
    {
        using var response = await SendAsync(HttpMethod.Get,
            $"/tablesdb/{DatabaseId}/tables/follows/rows?limit=100", null, true);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(response));
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var result = new List<JsonElement>();
        if (doc.RootElement.TryGetProperty("rows", out var rows) && rows.ValueKind == JsonValueKind.Array)
            foreach (var row in rows.EnumerateArray()) result.Add(row.Clone());
        return result;
    }

    // ---------------- NOTIFICATIONS AND COMMENTS ----------------

    public async Task CreateNotificationAsync(string recipientId, string type, string title, string body, string relatedId = "")
    {
        if (string.IsNullOrWhiteSpace(recipientId)) return;
        var actor = await GetCurrentUserAsync();
        if (actor == null || actor.Value.UserId == recipientId) return;
        string preferenceKey = type switch
        {
            "message" => "zenova_notify_messages",
            "comment" => "zenova_notify_comments",
            "like" => "zenova_notify_likes",
            _ => ""
        };
        if (preferenceKey.Length == 0 || !Preferences.Default.Get(preferenceKey, true)) return;
        string actorName = string.IsNullOrWhiteSpace(actor.Value.Name) ? actor.Value.Email : actor.Value.Name;
        using var response = await SendAsync(HttpMethod.Post,
            $"/tablesdb/{DatabaseId}/tables/notifications/rows",
            new
            {
                rowId = Guid.NewGuid().ToString("N"),
                data = new { recipientId, actorId = actor.Value.UserId, actorName, type, title, body, relatedId, createdAt = DateTime.UtcNow.ToString("O"), isRead = false },
                permissions = new[] { $"read(\"user:{recipientId}\")", $"update(\"user:{recipientId}\")", $"delete(\"user:{recipientId}\")" }
            }, true);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(response));
    }

    public async Task<List<NotificationRecord>> GetNotificationsAsync(int limit = 100)
    {
        var me = await GetCurrentUserAsync();
        if (me == null) throw new InvalidOperationException("Please sign in again.");
        string query = Uri.EscapeDataString(JsonSerializer.Serialize(new { method = "equal", attribute = "recipientId", values = new[] { me.Value.UserId } }));
        using var response = await SendAsync(HttpMethod.Get, $"/tablesdb/{DatabaseId}/tables/notifications/rows?limit={Math.Clamp(limit, 1, 100)}&queries[]={query}", null, true);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(response));
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var result = new List<NotificationRecord>();
        if (doc.RootElement.TryGetProperty("rows", out var rows) && rows.ValueKind == JsonValueKind.Array)
        {
            foreach (var row in rows.EnumerateArray())
            {
                var data = row.TryGetProperty("data", out var d) ? d : row;
                DateTime.TryParse(ReadString(data, "createdAt"), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var created);
                result.Add(new NotificationRecord { NotificationId = ReadString(row, "$id"), ActorId = ReadString(data, "actorId"), ActorName = ReadString(data, "actorName"), Type = ReadString(data, "type"), Title = ReadString(data, "title"), Body = ReadString(data, "body"), RelatedId = ReadString(data, "relatedId"), CreatedAtUtc = created.ToUniversalTime(), IsRead = ReadBool(data, "isRead") });
            }
        }
        return result.OrderByDescending(n => n.CreatedAtUtc).ToList();
    }

    public async Task MarkNotificationReadAsync(string notificationId)
    {
        using var response = await SendAsync(HttpMethod.Patch, $"/tablesdb/{DatabaseId}/tables/notifications/rows/{Uri.EscapeDataString(notificationId)}", new { data = new { isRead = true } }, true);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(response));
    }

    public async Task AddCommentAsync(string postId, string postAuthorId, string commentText)
    {
        if (string.IsNullOrWhiteSpace(commentText)) return;
        var me = await GetCurrentUserAsync();
        if (me == null) throw new InvalidOperationException("Please sign in again.");
        string authorName = string.IsNullOrWhiteSpace(me.Value.Name) ? me.Value.Email : me.Value.Name;
        using var response = await SendAsync(HttpMethod.Post, $"/tablesdb/{DatabaseId}/tables/comments/rows",
            new { rowId = Guid.NewGuid().ToString("N"), data = new { postId, postAuthorId, authorId = me.Value.UserId, authorName, commentText = commentText.Trim(), createdAt = DateTime.UtcNow.ToString("O") }, permissions = new[] { "read(\"users\")", $"update(\"user:{me.Value.UserId}\")", $"delete(\"user:{me.Value.UserId}\")" } }, true);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException(await ReadErrorAsync(response));
        try { await CreateNotificationAsync(postAuthorId, "comment", $"{authorName} commented on your post", commentText.Trim(), postId); }
        catch { /* A saved comment must not be reported as failed if notification delivery fails. */ }
    }

    // ---------------- MESSAGES ----------------

    public async Task SendMessageAsync(
        string recipientId,
        string messageText)
    {
        if (string.IsNullOrWhiteSpace(recipientId))
            throw new ArgumentException(
                "Recipient ID is required.");

        if (string.IsNullOrWhiteSpace(messageText))
            throw new ArgumentException(
                "Write a message before sending.");

        var user = await GetCurrentUserAsync();

        if (user == null)
            throw new InvalidOperationException(
                "Please sign in before sending messages.");

        if (recipientId == user.Value.UserId)
            throw new InvalidOperationException(
                "You cannot send a message to yourself.");

        string senderId = user.Value.UserId;

        using var response = await SendAsync(
            HttpMethod.Post,
            $"/tablesdb/{DatabaseId}/tables/messages/rows",
            new
            {
                rowId = Guid.NewGuid().ToString("N"),
                data = new
                {
                    senderId,
                    recipientId,
                    messageText = messageText.Trim(),
                    createdAt = DateTime.UtcNow.ToString("O")
                },
                permissions = new[]
                {
                    $"read(\"user:{senderId}\")",
                    $"read(\"user:{recipientId}\")",
                    $"update(\"user:{senderId}\")",
                    $"delete(\"user:{senderId}\")"
                }
            },
            true);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));

        string senderName = string.IsNullOrWhiteSpace(user.Value.Name) ? user.Value.Email : user.Value.Name;
        try { await CreateNotificationAsync(recipientId, "message", $"New message from {senderName}", messageText.Trim()); }
        catch { /* Do not fail message sending because a notification could not be saved. */ }
    }

    public async Task<List<MessageRecord>> GetRecentMessagesAsync(
        int limit = 100)
    {
        var user = await GetCurrentUserAsync();

        if (user == null)
            throw new InvalidOperationException(
                "Please sign in to view messages.");

        int safeLimit = Math.Clamp(limit, 1, 100);

        using var response = await SendAsync(
            HttpMethod.Get,
            $"/tablesdb/{DatabaseId}/tables/messages/rows?limit={safeLimit}",
            null,
            true);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                await ReadErrorAsync(response));

        using var doc = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var result = new List<MessageRecord>();

        if (!doc.RootElement.TryGetProperty(
                "rows", out var rows) ||
            rows.ValueKind != JsonValueKind.Array)
            return result;

        foreach (var row in rows.EnumerateArray())
        {
            var data = row.TryGetProperty("data", out var rowData)
                ? rowData : row;

            result.Add(ParseMessage(row, data));
        }

        return result
            .OrderBy(m => m.CreatedAtUtc)
            .ToList();
    }

    public async Task<List<MessageRecord>> GetMessagesAsync(
        string otherUserId,
        int limit = 100)
    {
        if (string.IsNullOrWhiteSpace(otherUserId))
            throw new ArgumentException(
                "The other user's ID is required.");

        var user = await GetCurrentUserAsync();

        if (user == null)
            throw new InvalidOperationException(
                "Please sign in to view messages.");

        var allMessages = await GetRecentMessagesAsync(limit);

        return allMessages
            .Where(m =>
                (m.SenderId == user.Value.UserId &&
                 m.RecipientId == otherUserId) ||
                (m.SenderId == otherUserId &&
                 m.RecipientId == user.Value.UserId))
            .OrderBy(m => m.CreatedAtUtc)
            .ToList();
    }

    private static MessageRecord ParseMessage(
        JsonElement row,
        JsonElement data)
    {
        string createdText = ReadString(data, "createdAt");

        DateTime createdAt = DateTime.TryParse(
            createdText,
            null,
            System.Globalization.DateTimeStyles.AdjustToUniversal |
            System.Globalization.DateTimeStyles.AssumeUniversal,
            out var parsed)
                ? parsed.ToUniversalTime()
                : DateTime.MinValue;

        return new MessageRecord
        {
            MessageId = ReadString(row, "$id"),
            SenderId = ReadString(data, "senderId"),
            RecipientId = ReadString(data, "recipientId"),
            MessageText = ReadString(data, "messageText"),
            CreatedAtUtc = createdAt
        };
    }

    // ---------------- SIGN OUT ----------------

    public async Task SignOutAsync()
    {
        try
        {
            string? session =
                await SecureStorage.Default.GetAsync(SessionKey);

            if (!string.IsNullOrWhiteSpace(session))
            {
                using var response = await SendAsync(
                    HttpMethod.Delete,
                    "/account/sessions/current",
                    null,
                    true);
            }
        }
        finally
        {
            SecureStorage.Default.Remove(SessionKey);
            SecureStorage.Default.Remove(SessionKey + "_legacy");
            SecureStorage.Default.Remove("zenova_email");

            SecureStorage.Default.Remove(
                "zenova_email_verification_user_id");

            SecureStorage.Default.Remove(
                "zenova_phone_verification_user_id");
        }
    }

    // ---------------- HTTP ----------------

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? body,
        bool includeSession)
    {
        using var request = new HttpRequestMessage(
            method,
            Endpoint + path);

        request.Headers.Add(
            "X-Appwrite-Project",
            ProjectId);

        request.Headers.Accept.Add(
            new MediaTypeWithQualityHeaderValue(
                "application/json"));

        if (includeSession)
        {
            string? session =
                await SecureStorage.Default.GetAsync(SessionKey);

            if (string.IsNullOrWhiteSpace(session))
                throw new InvalidOperationException(
                    "You are not signed in. Please sign in again.");

            string? legacySession =
                await SecureStorage.Default.GetAsync(
                    SessionKey + "_legacy");

            string cookieHeader =
                $"a_session_{ProjectId}={session}";

            if (!string.IsNullOrWhiteSpace(legacySession))
            {
                cookieHeader +=
                    $"; a_session_{ProjectId}_legacy={legacySession}";
            }

            request.Headers.TryAddWithoutValidation(
                "Cookie",
                cookieHeader);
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

    // ---------------- JSON HELPERS ----------------

    private static string ReadString(
        JsonElement element,
        string name)
    {
        return element.TryGetProperty(name, out var value) &&
               value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? ""
            : "";
    }

    private static string? ReadNullableString(
        JsonElement element,
        string name)
    {
        string value = ReadString(element, name);

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static bool ReadBool(
        JsonElement element,
        string name)
    {
        return element.TryGetProperty(name, out var value) &&
               value.ValueKind == JsonValueKind.True;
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

        return $"Appwrite request failed ({(int)response.StatusCode}): {body}";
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

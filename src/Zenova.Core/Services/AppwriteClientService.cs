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
            string legacyName = $"a_session_{ProjectId}_legacy=";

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

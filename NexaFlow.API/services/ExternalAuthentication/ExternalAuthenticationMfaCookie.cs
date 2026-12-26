using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationMfaCookie
{
    public const string Name = "__Host-NexaFlow.ExternalMfa";

    public static CookieOptions CreateOptions(DateTime expiresAt)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
            Expires = new DateTimeOffset(
                DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc))
        };
    }

    public static CookieOptions DeleteOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
            Expires = DateTimeOffset.UnixEpoch,
            MaxAge = TimeSpan.Zero
        };
    }
}

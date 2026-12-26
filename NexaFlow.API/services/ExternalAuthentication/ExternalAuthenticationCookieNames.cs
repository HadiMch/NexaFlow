using Microsoft.AspNetCore.Http;

namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationCookieNames
{
    public const string StartTicketProperty =
        ".NexaFlow.External.StartTicket";

    public static string BrowserBinding(Guid operationId)
    {
        if (operationId == Guid.Empty)
            throw new ArgumentException(
                "Operation ID cannot be empty.",
                nameof(operationId));

        return $"__Host-NexaFlow.External.Binding.{operationId:N}";
    }

    public static string LaunchTicket(Guid operationId)
    {
        if (operationId == Guid.Empty)
            throw new ArgumentException(
                "Operation ID cannot be empty.",
                nameof(operationId));

        return $"__Host-NexaFlow.External.Launch.{operationId:N}";
    }

    public static CookieOptions LaunchTicketOptions(
        DateTimeOffset expiresAt)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true,
            Expires = expiresAt
        };
    }

    public static CookieOptions LaunchTicketDeletionOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        };
    }
    public static CookieOptions BindingOptions(
        DateTimeOffset expiresAt)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/",
            IsEssential = true,
            Expires = expiresAt
        };
    }

    public static CookieOptions DeletionOptions()
    {
        return new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/"
        };
    }
}

namespace NexaFlow.API.Services.ExternalAuthentication;

public static class ExternalAuthenticationReturnPath
{
    public static bool IsAllowed(string? path)
    {
        return path is
            "/" or
            "/login" or
            "/register" or
            "/dashboard" or
            "/account" or
            "/security" or
            "/workspaces";
    }
}

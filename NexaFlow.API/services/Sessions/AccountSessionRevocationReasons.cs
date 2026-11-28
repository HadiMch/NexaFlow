namespace NexaFlow.API.Services.Sessions;

public static class AccountSessionRevocationReasons
{
    public const string Logout = "logout";
    public const string UserRequested = "user_requested";
    public const string RevokeOthers = "revoke_others";
    public const string SecurityChange = "security_change";
}

namespace NexaFlow.API.Services.Passkeys;

public enum AccountPasskeyRevokeResult
{
    Success,
    NotFound,
    LastAuthenticationMethod,
    AccountUnavailable
}
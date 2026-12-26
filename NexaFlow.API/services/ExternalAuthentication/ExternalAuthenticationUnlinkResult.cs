namespace NexaFlow.API.Services.ExternalAuthentication;

public enum ExternalAuthenticationUnlinkResult
{
    Success,
    NotFound,
    LastAuthenticationMethod,
    AccountUnavailable,
    Failed
}
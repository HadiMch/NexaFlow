namespace NexaFlow.API.DTOs.Auth;

public sealed record ExternalAuthenticationLinkedAccountResponse(
    string Provider,
    string DisplayName);
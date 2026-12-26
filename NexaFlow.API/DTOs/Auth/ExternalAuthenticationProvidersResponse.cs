namespace NexaFlow.API.DTOs.Auth;

public sealed record ExternalAuthenticationProvidersResponse(
    bool Google,
    bool Microsoft);

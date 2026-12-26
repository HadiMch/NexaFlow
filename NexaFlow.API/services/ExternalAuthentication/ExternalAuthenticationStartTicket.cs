using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed record ExternalAuthenticationStartTicket(
    Guid OperationId,
    string Provider,
    string State,
    ExternalAuthenticationPurpose Purpose,
    bool RememberMe,
    string ReturnPath);

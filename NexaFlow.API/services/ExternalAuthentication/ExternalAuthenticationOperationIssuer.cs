using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed record ExternalAuthenticationIssuedOperation(
    Guid OperationId,
    string State,
    string BrowserBinding,
    DateTimeOffset ExpiresAt);

public sealed class ExternalAuthenticationOperationIssuer(
    AppDbContext db,
    ExternalAuthenticationTokenService tokens,
    ExternalAuthenticationOperationCleanup cleanup,
    TimeProvider timeProvider)
{
    public async Task<ExternalAuthenticationIssuedOperation> IssueAsync(
        string provider,
        ExternalAuthenticationPurpose purpose,
        bool rememberMe,
        string returnPath,
        CancellationToken ct,
        string? userId = null,
        Guid? sessionId = null,
        string? securityStamp = null)
    {
        if (!ExternalAuthenticationProviders.IsSupported(provider))
            throw new ArgumentException(
                "Unsupported authentication provider.", nameof(provider));

        if (!Enum.IsDefined(purpose))
            throw new ArgumentOutOfRangeException(nameof(purpose));

        if (!ExternalAuthenticationReturnPath.IsAllowed(returnPath))
            throw new ArgumentException(
                "Invalid return destination.", nameof(returnPath));

        if (purpose == ExternalAuthenticationPurpose.LinkAccount)
        {
            if (string.IsNullOrWhiteSpace(userId) ||
                userId.Length > 450 ||
                sessionId is null ||
                sessionId == Guid.Empty ||
                string.IsNullOrWhiteSpace(securityStamp) ||
                securityStamp.Length > 256 ||
                rememberMe)
            {
                throw new ArgumentException(
                    "Invalid account linking context.");
            }
        }
        else if (userId is not null ||
                 sessionId is not null ||
                 securityStamp is not null)
        {
            throw new ArgumentException(
                "Unexpected authenticated account context.");
        }

        ct.ThrowIfCancellationRequested();

        await cleanup.DeleteExpiredBatchAsync(ct);

        var state = tokens.Generate();
        var browserBinding = tokens.Generate();

        if (!tokens.TryHash(state, out var stateHash) ||
            !tokens.TryHash(browserBinding, out var browserHash))
        {
            throw new InvalidOperationException(
                "Unable to generate external authentication tokens.");
        }

        var now = timeProvider.GetUtcNow();

        var operation = new ExternalAuthenticationOperation
        {
            Id = Guid.NewGuid(),
            Provider = provider,
            Purpose = purpose,
            StateHash = stateHash,
            BrowserBindingHash = browserHash,
            UserId = userId,
            SessionId = sessionId,
            SecurityStamp = securityStamp,
            RememberMe = rememberMe,
            ReturnPath = returnPath,
            CreatedAt = now,
            ExpiresAt = now.Add(
                ExternalAuthenticationSecurity.ChallengeLifetime)
        };

        db.ExternalAuthenticationOperations.Add(operation);

        await db.SaveChangesAsync(ct);

        return new ExternalAuthenticationIssuedOperation(
            operation.Id,
            state,
            browserBinding,
            operation.ExpiresAt);
    }
}

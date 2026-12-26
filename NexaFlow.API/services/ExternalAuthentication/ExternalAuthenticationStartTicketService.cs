using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationStartTicketService(
    ITimeLimitedDataProtector protector,
    ExternalAuthenticationTokenService tokens)
{
    private const int MaximumTicketLength = 8192;

    public string Protect(ExternalAuthenticationStartTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        if (!IsValid(ticket))
            throw new ArgumentException("Invalid external authentication ticket.");

        return protector.Protect(
            JsonSerializer.Serialize(ticket),
            ExternalAuthenticationSecurity.ChallengeLifetime);
    }

    public bool TryUnprotect(
        string? protectedTicket,
        out ExternalAuthenticationStartTicket? ticket)
    {
        ticket = null;

        if (string.IsNullOrWhiteSpace(protectedTicket) ||
            protectedTicket.Length > MaximumTicketLength)
            return false;

        try
        {
            var payload = protector.Unprotect(
                protectedTicket,
                out var expiration);

            if (expiration <= DateTimeOffset.UtcNow)
                return false;

            var candidate =
                JsonSerializer.Deserialize<ExternalAuthenticationStartTicket>(
                    payload);

            if (candidate is null || !IsValid(candidate))
                return false;

            ticket = candidate;
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private bool IsValid(ExternalAuthenticationStartTicket ticket)
    {
        return ticket.OperationId != Guid.Empty &&
            ExternalAuthenticationProviders.IsSupported(ticket.Provider) &&
            tokens.TryHash(ticket.State, out _) &&
            Enum.IsDefined(ticket.Purpose) &&
            ExternalAuthenticationReturnPath.IsAllowed(ticket.ReturnPath) &&
            (ticket.Purpose != ExternalAuthenticationPurpose.LinkAccount ||
             !ticket.RememberMe);
    }
}

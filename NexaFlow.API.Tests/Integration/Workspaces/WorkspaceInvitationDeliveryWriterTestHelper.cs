using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceInvitationDeliveryWriterTestHelper
{
    public WorkspaceInvitationTokenService Tokens { get; } =
        new(new AccountVerificationTokenService());

    public WorkspaceInvitationTokenProtector Protector { get; }

    public WorkspaceInvitationDeliveryWriterTestHelper()
    {
        Protector = new WorkspaceInvitationTokenProtector(
            new EphemeralDataProtectionProvider(),
            Tokens);
    }

    public WorkspaceInvitationDeliveryWriter CreateWriter(
        AppDbContext db)
    {
        return new WorkspaceInvitationDeliveryWriter(
            db,
            Tokens,
            Protector,
            TimeProvider.System);
    }

    public string AssignToken(
        WorkspaceInvitation invitation)
    {
        var token = Tokens.GenerateToken();

        invitation.TokenHash = Tokens.HashToken(token);

        return token;
    }
}

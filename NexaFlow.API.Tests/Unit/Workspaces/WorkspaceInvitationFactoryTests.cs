using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationFactoryTests
{
    private static readonly DateTimeOffset FixedTime =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly WorkspaceInvitationTokenService tokens =
        new(new AccountVerificationTokenService());

    private WorkspaceInvitationFactory CreateFactory(
        int expirationHours = 24)
    {
        return new WorkspaceInvitationFactory(
            new WorkspaceInvitationRecipientService(
                new UpperInvariantLookupNormalizer()),
            tokens,
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationOptions
                {
                    ExpirationHours = expirationHours
                }),
            new FixedTimeProvider());
    }

    [Fact]
    public void Create_ProducesPendingInvitation()
    {
        var workspaceId = Guid.NewGuid();

        var invitation = CreateFactory().Create(
            workspaceId,
            "owner-id",
            " Member@example.com ",
            out var token);

        Assert.NotEqual(Guid.Empty, invitation.Id);
        Assert.Equal(workspaceId, invitation.WorkspaceId);
        Assert.Equal("owner-id", invitation.InvitedByUserId);
        Assert.Equal("Member@example.com", invitation.RecipientEmail);

        Assert.Equal(
            "MEMBER@EXAMPLE.COM",
            invitation.NormalizedRecipientEmail);

        Assert.Equal(FixedTime.UtcDateTime, invitation.CreatedAt);

        Assert.Null(invitation.AcceptedAt);
        Assert.Null(invitation.AcceptedByUserId);
        Assert.Null(invitation.DeclinedAt);
        Assert.Null(invitation.RevokedAt);

        Assert.NotEqual(Guid.Empty, invitation.ConcurrencyStamp);
        Assert.True(tokens.IsValidToken(token));
        Assert.True(tokens.MatchesToken(
            token, invitation.TokenHash));
        Assert.NotEqual(token, invitation.TokenHash);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(24)]
    [InlineData(168)]
    public void Create_UsesConfiguredExpiration(int hours)
    {
        var invitation = CreateFactory(hours).Create(
            Guid.NewGuid(),
            "owner-id",
            "member@example.com",
            out _);

        Assert.Equal(
            FixedTime.UtcDateTime.AddHours(hours),
            invitation.ExpiresAt);
    }

    [Fact]
    public void SeparateInvitations_UseIndependentTokens()
    {
        var factory = CreateFactory();
        var workspaceId = Guid.NewGuid();

        var first = factory.Create(
            workspaceId,
            "owner-id",
            "member@example.com",
            out var firstToken);

        var second = factory.Create(
            workspaceId,
            "owner-id",
            "member@example.com",
            out var secondToken);

        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(firstToken, secondToken);
        Assert.NotEqual(first.TokenHash, second.TokenHash);
    }

    [Fact]
    public void EmptyWorkspaceIdentifier_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Guid.Empty,
                "owner-id",
                "member@example.com",
                out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("owner\nid")]
    public void InvalidOwnerIdentifier_IsRejected(string ownerId)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Guid.NewGuid(),
                ownerId,
                "member@example.com",
                out _));
    }

    [Fact]
    public void OversizedOwnerIdentifier_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Guid.NewGuid(),
                new string('a', 451),
                "member@example.com",
                out _));
    }

    [Fact]
    public void InvalidRecipient_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Guid.NewGuid(),
                "owner-id",
                "invalid",
                out _));
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return FixedTime;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PendingEmailChangeConstraintTests
{
    [Fact]
    public async Task ValidPendingRequest_IsStored()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("pending-valid");

        var request = CreateRequest(user);

        fixture.Db.PendingEmailChanges.Add(request);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.PendingEmailChanges
            .SingleAsync(item => item.Id == request.Id);

        Assert.Equal(user.Id, stored.UserId);
        Assert.Equal(user.Email, stored.OriginalEmail);
        Assert.Equal(request.NewEmail, stored.NewEmail);
        Assert.Equal(request.TokenHash, stored.TokenHash);
        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);
    }

    [Fact]
    public async Task SecondActiveRequestForSameUser_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("pending-duplicate");

        fixture.Db.PendingEmailChanges.Add(
            CreateRequest(user));

        await fixture.Db.SaveChangesAsync();

        fixture.Db.PendingEmailChanges.Add(
            CreateRequest(user));

        await AssertConstraintViolationAsync(
            fixture,
            PostgresErrorCodes.UniqueViolation,
            "UX_PendingEmailChanges_ActiveUser");
    }

    [Fact]
    public async Task DifferentUsers_CanHaveActiveRequests()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var firstUser =
            await fixture.CreateUserAsync("pending-first");

        var secondUser =
            await fixture.CreateUserAsync("pending-second");

        var firstRequest = CreateRequest(firstUser);
        var secondRequest = CreateRequest(secondUser);

        fixture.Db.PendingEmailChanges.AddRange(
            firstRequest,
            secondRequest);

        await fixture.Db.SaveChangesAsync();

        var count = await fixture.Db.PendingEmailChanges
            .CountAsync(request =>
                request.Id == firstRequest.Id ||
                request.Id == secondRequest.Id);

        Assert.Equal(2, count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CompletedRequest_AllowsReplacement(
        bool cancelled)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("pending-replacement");

        var firstRequest = CreateRequest(user);

        fixture.Db.PendingEmailChanges.Add(firstRequest);

        await fixture.Db.SaveChangesAsync();

        if (cancelled)
        {
            firstRequest.CancelledAt = DateTime.UtcNow;
        }
        else
        {
            firstRequest.ConsumedAt = DateTime.UtcNow;
        }

        firstRequest.ConcurrencyStamp = Guid.NewGuid();

        await fixture.Db.SaveChangesAsync();

        var replacement = CreateRequest(user);

        fixture.Db.PendingEmailChanges.Add(replacement);

        await fixture.Db.SaveChangesAsync();

        var activeRequest =
            await fixture.Db.PendingEmailChanges
                .SingleAsync(request =>
                    request.UserId == user.Id &&
                    request.CancelledAt == null &&
                    request.ConsumedAt == null);

        Assert.Equal(replacement.Id, activeRequest.Id);
    }

    [Fact]
    public async Task ExpiredUncancelledRequest_BlocksReplacement()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("pending-expired");

        var expiredRequest = CreateRequest(user);

        expiredRequest.CreatedAt =
            DateTime.UtcNow.AddHours(-2);

        expiredRequest.ExpiresAt =
            DateTime.UtcNow.AddHours(-1);

        fixture.Db.PendingEmailChanges.Add(expiredRequest);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.PendingEmailChanges.Add(
            CreateRequest(user));

        await AssertConstraintViolationAsync(
            fixture,
            PostgresErrorCodes.UniqueViolation,
            "UX_PendingEmailChanges_ActiveUser");
    }

    [Fact]
    public async Task NonexistentUser_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var nonexistentUser = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            Email = "nonexistent@example.com"
        };

        fixture.Db.PendingEmailChanges.Add(
            CreateRequest(nonexistentUser));

        await AssertConstraintViolationAsync(
            fixture,
            PostgresErrorCodes.ForeignKeyViolation,
            "FK_PendingEmailChanges_AspNetUsers_UserId");
    }

    [Fact]
    public async Task AccountDeletion_RemovesPendingRequests()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("pending-cascade");

        var request = CreateRequest(user);

        fixture.Db.PendingEmailChanges.Add(request);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var deleted = await fixture.Db.Users
            .Where(item => item.Id == user.Id)
            .ExecuteDeleteAsync();

        Assert.Equal(1, deleted);

        Assert.False(
            await fixture.Db.PendingEmailChanges
                .AnyAsync(item => item.Id == request.Id));
    }

    private static PendingEmailChange CreateRequest(
        ApplicationUser user)
    {
        var email =
            $"replacement-{Guid.NewGuid():N}@example.com";

        return new PendingEmailChange
        {
            UserId = user.Id,
            OriginalEmail = user.Email!,
            NewEmail = email,
            NormalizedNewEmail = email.ToUpperInvariant(),
            TokenHash = new string('A', 64),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };
    }

    private static async Task AssertConstraintViolationAsync(
        AuthenticationTestFixture fixture,
        string expectedSqlState,
        string expectedConstraint)
    {
        try
        {
            var exception =
                await Assert.ThrowsAsync<DbUpdateException>(
                    () => fixture.Db.SaveChangesAsync());

            var postgresException =
                Assert.IsType<PostgresException>(
                    exception.InnerException);

            Assert.Equal(
                expectedSqlState,
                postgresException.SqlState);

            Assert.Equal(
                expectedConstraint,
                postgresException.ConstraintName);
        }
        finally
        {
            fixture.Db.ChangeTracker.Clear();
        }
    }
}
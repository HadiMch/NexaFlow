using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyHttpManagementTests
{
    private static AccountPasskey CreatePasskey(
        string userId, string name, byte credentialByte)
    {
        return new AccountPasskey
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CredentialId = [credentialByte, .. Guid.NewGuid().ToByteArray()],
            PublicKey = [1, 2, 3, 4],
            AaGuid = Guid.NewGuid(),
            Name = name,
            Transports = "[]",
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private static async Task AuthenticateAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.LoginAsync(csrf, email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(fixture.SelectedSessionId);
    }

    private static async Task<HttpResponseMessage> RevokeAsync(
        AuthenticationTestFixture fixture,
        Guid passkeyId,
        string csrf)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/account/passkeys/{passkeyId}");

        request.Headers.Add("X-CSRF-TOKEN", csrf);

        return await fixture.Client.SendAsync(request);
    }

    [Fact]
    public async Task List_RequiresAuthentication()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/account/passkeys");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsOnlyAuthenticatedAccountsPasskeys()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-http-owner");
        var other = await fixture.CreateUserAsync("passkey-http-other");

        var owned = CreatePasskey(owner.Id, "Laptop", 71);
        var foreign = CreatePasskey(other.Id, "Foreign device", 72);

        fixture.Db.Set<AccountPasskey>().AddRange(owned, foreign);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, owner.Email!);

        using var response = await fixture.Client.GetAsync(
            "/api/account/passkeys");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<List<PasskeyResponse>>();

        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal(owned.Id, result[0].Id);
        Assert.Equal("Laptop", result[0].Name);

        Assert.Equal(
            "no-store",
            response.Headers.CacheControl?.NoStore == true
                ? "no-store"
                : null);
    }

    [Fact]
    public async Task Revoke_RequiresCsrfToken()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-http-csrf");
        var passkey = CreatePasskey(owner.Id, "Laptop", 73);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, owner.Email!);

        using var request = new HttpRequestMessage(
            HttpMethod.Delete,
            $"/api/account/passkeys/{passkey.Id}");

        using var response = await fixture.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Null(stored.RevokedAt);
    }

    [Fact]
    public async Task Revoke_RevokesOwnedPasskey()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-http-revoke");
        var passkey = CreatePasskey(owner.Id, "Laptop", 74);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, owner.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await RevokeAsync(
            fixture, passkey.Id, csrf);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.NotNull(stored.RevokedAt);
    }

    [Fact]
    public async Task Revoke_RejectsAnotherAccountsPasskey()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-http-foreign-owner");
        var attacker = await fixture.CreateUserAsync("passkey-http-attacker");

        var passkey = CreatePasskey(owner.Id, "Private laptop", 75);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, attacker.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await RevokeAsync(
            fixture, passkey.Id, csrf);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Null(stored.RevokedAt);
    }

    [Fact]
    public async Task Revoke_RejectsRepeatedRevocation()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-http-repeat");
        var passkey = CreatePasskey(owner.Id, "Laptop", 76);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, owner.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var first = await RevokeAsync(fixture, passkey.Id, csrf);
        using var second = await RevokeAsync(fixture, passkey.Id, csrf);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    private sealed record PasskeyResponse(
        Guid Id,
        string Name,
        DateTimeOffset CreatedAt,
        DateTimeOffset? LastUsedAt);
}

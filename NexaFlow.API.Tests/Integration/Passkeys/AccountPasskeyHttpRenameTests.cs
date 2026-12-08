using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyHttpRenameTests
{
    private static AccountPasskey CreatePasskey(
        string userId,
        string name,
        byte credentialByte)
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

    private static async Task<HttpResponseMessage> RenameAsync(
        AuthenticationTestFixture fixture,
        Guid passkeyId,
        string name,
        string? csrf)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/account/passkeys/{passkeyId}")
        {
            Content = JsonContent.Create(new { name })
        };

        if (csrf is not null)
            request.Headers.Add("X-CSRF-TOKEN", csrf);

        return await fixture.Client.SendAsync(request);
    }

    [Fact]
    public async Task Rename_UpdatesAuthenticatedAccountsPasskey()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-rename-http-owner");
        var passkey = CreatePasskey(owner.Id, "Old laptop", 91);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, owner.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await RenameAsync(
            fixture, passkey.Id, "New laptop", csrf);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal("New laptop", stored.Name);
    }

    [Fact]
    public async Task Rename_RejectsMissingCsrfToken()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-rename-http-csrf");
        var passkey = CreatePasskey(owner.Id, "Original laptop", 92);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, owner.Email!);

        using var response = await RenameAsync(
            fixture, passkey.Id, "Modified laptop", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal("Original laptop", stored.Name);
    }

    [Fact]
    public async Task Rename_RejectsAnotherAccountsPasskey()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-rename-http-foreign");
        var attacker = await fixture.CreateUserAsync("passkey-rename-http-attacker");

        var passkey = CreatePasskey(owner.Id, "Private laptop", 93);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, attacker.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await RenameAsync(
            fixture, passkey.Id, "Unauthorized rename", csrf);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Set<AccountPasskey>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == passkey.Id);

        Assert.Equal("Private laptop", stored.Name);
    }

    [Fact]
    public async Task Rename_RejectsEmptyName()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("passkey-rename-http-empty");
        var passkey = CreatePasskey(owner.Id, "Original laptop", 94);

        fixture.Db.Set<AccountPasskey>().Add(passkey);
        await fixture.Db.SaveChangesAsync();

        await AuthenticateAsync(fixture, owner.Email!);

        var csrf = await fixture.GetCsrfAsync();

        using var response = await RenameAsync(
            fixture, passkey.Id, "   ", csrf);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

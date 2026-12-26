using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Passkeys;

public sealed class AccountPasskeyAuthenticationChallengeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Begin_ReturnsChallengeAndPersistsCeremony(bool rememberMe)
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/options",
            csrf,
            new { RememberMe = rememberMe });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var root = document.RootElement;
        var ceremonyId = root.GetProperty("ceremonyId").GetGuid();
        var publicKey = root.GetProperty("publicKey");

        Assert.NotEqual(Guid.Empty, ceremonyId);

        Assert.Equal(
            "required",
            publicKey.GetProperty("userVerification").GetString());
        Assert.False(string.IsNullOrWhiteSpace(
            publicKey.GetProperty("challenge").GetString()));

        Assert.True(
            publicKey.GetProperty("allowCredentials").GetArrayLength() == 0);

        var ceremony = await fixture.Db
            .Set<AccountPasskeyCeremony>()
            .AsNoTracking()
            .SingleAsync(x => x.Id == ceremonyId);

        Assert.Equal(
            AccountPasskeyCeremonyPurpose.Authentication,
            ceremony.Purpose);

        Assert.Equal(rememberMe, ceremony.RememberMe);
        Assert.Null(ceremony.UserId);
        Assert.Null(ceremony.ConsumedAt);
        Assert.True(ceremony.ExpiresAt > ceremony.CreatedAt);
    }

    [Fact]
    public async Task Begin_RejectsMissingCsrfToken()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableAccountPasskeys: true);

        await fixture.AssertDatabaseReadyAsync();

        var ceremoniesBefore = await fixture.Db
            .Set<AccountPasskeyCeremony>()
            .CountAsync();

        using var response = await fixture.Client.PostAsync(
            "/api/auth/passkeys/options",
            null);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var ceremoniesAfter = await fixture.Db
            .Set<AccountPasskeyCeremony>()
            .CountAsync();

        Assert.Equal(ceremoniesBefore, ceremoniesAfter);
    }

    [Fact]
    public async Task Begin_WhenDisabled_ReturnsNotFound()
    {
        await using var fixture = new AuthenticationTestFixture();

        await fixture.AssertDatabaseReadyAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            "/api/auth/passkeys/options",
            csrf);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }
}

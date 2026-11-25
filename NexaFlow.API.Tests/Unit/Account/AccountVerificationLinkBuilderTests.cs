using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountVerificationLinkBuilderTests
{
    [Theory]
    [InlineData("https://localhost:5173")]
    [InlineData("https://localhost:5173/")]
    [InlineData("https://app.example.com")]
    public void Link_UsesConfiguredTrustedOrigin(string origin)
    {
        var builder = CreateBuilder(origin);

        var link = builder.BuildEmailChangeLink(
            Guid.NewGuid(),
            "verification-token");

        var uri = new Uri(link);

        Assert.Equal(
            new Uri(origin).GetLeftPart(UriPartial.Authority),
            uri.GetLeftPart(UriPartial.Authority));

        Assert.Equal("https", uri.Scheme);
    }

    [Fact]
    public void Link_UsesFixedConfirmationRoute()
    {
        var builder = CreateBuilder();

        var link = builder.BuildEmailChangeLink(
            Guid.NewGuid(),
            "verification-token");

        var uri = new Uri(link);

        Assert.Equal(
            "/account/confirm-email-change",
            uri.AbsolutePath);
    }

    [Fact]
    public void RequestIdentifier_IsPreserved()
    {
        var builder = CreateBuilder();
        var requestId = Guid.NewGuid();

        var link = builder.BuildEmailChangeLink(
            requestId,
            "verification-token");

        var parameters = ReadFragment(link);

        Assert.Equal(
            requestId.ToString("D"),
            parameters["requestId"]);
    }

    [Theory]
    [InlineData("simple-token")]
    [InlineData("abc+/==")]
    [InlineData("token&redirect=https://evil.example")]
    [InlineData("token#fragment?value=test")]
    [InlineData("verification-رمز")]
    public void Token_CanBeDecodedWithoutModification(
        string token)
    {
        var builder = CreateBuilder();

        var link = builder.BuildEmailChangeLink(
            Guid.NewGuid(),
            token);

        var parameters = ReadFragment(link);

        var decoded = Encoding.UTF8.GetString(
            WebEncoders.Base64UrlDecode(
                parameters["token"].ToString()));

        Assert.Equal(token, decoded);
        Assert.Equal(2, parameters.Count);
    }

    [Fact]
    public void Token_IsNotIncludedInQueryString()
    {
        var builder = CreateBuilder();

        var link = builder.BuildEmailChangeLink(
            Guid.NewGuid(),
            "sensitive-verification-token");

        var uri = new Uri(link);

        Assert.Empty(uri.Query);
        Assert.NotEmpty(uri.Fragment);

        Assert.DoesNotContain(
            "sensitive-verification-token",
            uri.GetLeftPart(UriPartial.Path));
    }

    [Fact]
    public void MaliciousToken_CannotChangeDestination()
    {
        var builder = CreateBuilder();

        var link = builder.BuildEmailChangeLink(
            Guid.NewGuid(),
            "https://evil.example/steal?token=123");

        var uri = new Uri(link);

        Assert.Equal("localhost", uri.Host);
        Assert.Equal(5173, uri.Port);

        Assert.Equal(
            "/account/confirm-email-change",
            uri.AbsolutePath);

        Assert.Empty(uri.Query);
    }

    [Fact]
    public void EmptyRequestIdentifier_IsRejected()
    {
        var builder = CreateBuilder();

        Assert.Throws<ArgumentException>(
            () => builder.BuildEmailChangeLink(
                Guid.Empty,
                "verification-token"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void MissingToken_IsRejected(string? token)
    {
        var builder = CreateBuilder();

        Assert.Throws<ArgumentException>(
            () => builder.BuildEmailChangeLink(
                Guid.NewGuid(),
                token!));
    }

    [Fact]
    public void OversizedToken_IsRejected()
    {
        var builder = CreateBuilder();

        Assert.Throws<ArgumentException>(
            () => builder.BuildEmailChangeLink(
                Guid.NewGuid(),
                new string('a', 4097)));
    }

    private static Dictionary<
        string,
        Microsoft.Extensions.Primitives.StringValues>
        ReadFragment(string link)
    {
        var uri = new Uri(link);

        return QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));
    }

    private static AccountVerificationLinkBuilder CreateBuilder(
        string origin = "https://localhost:5173")
    {
        var options = new AccountSecurityOptions
        {
            FrontendBaseUrl = origin,
            EmailChangeExpirationMinutes = 30
        };

        return new AccountVerificationLinkBuilder(
            Microsoft.Extensions.Options.Options.Create(options));
    }

    [Fact]
    public void MaximumEncodedTokenLength_IsAccepted()
    {
        var builder = CreateBuilder();

        var link = builder.BuildEmailChangeLink(
            Guid.NewGuid(),
            new string('a', 3072));

        var parameters = ReadFragment(link);

        Assert.Equal(
            4096,
            parameters["token"].ToString().Length);
    }

    [Fact]
    public void TokenExceedingEncodedLengthLimit_IsRejected()
    {
        var builder = CreateBuilder();

        Assert.Throws<ArgumentException>(
            () => builder.BuildEmailChangeLink(
                Guid.NewGuid(),
                new string('a', 3073)));
    }

    [Fact]
    public void TokenContainingControlCharacters_IsRejected()
    {
        var builder = CreateBuilder();

        Assert.Throws<ArgumentException>(
            () => builder.BuildEmailChangeLink(
                Guid.NewGuid(),
                "verification-token\r\n"));
    }
}

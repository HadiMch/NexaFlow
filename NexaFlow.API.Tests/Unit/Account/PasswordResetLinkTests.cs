using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetLinkTests
{
    private const string Token = "RecoveryToken+123/=";

    [Fact]
    public void ResetLink_UsesDedicatedHttpsRoute()
    {
        var builder = CreateBuilder();

        var uri = new Uri(
            builder.BuildPasswordResetLink(
                Guid.NewGuid(),
                Token));

        Assert.Equal("https", uri.Scheme);
        Assert.Equal("localhost", uri.Host);
        Assert.Equal(5173, uri.Port);
        Assert.Equal("/account/reset-password", uri.AbsolutePath);
    }

    [Fact]
    public void ResetCredentials_AppearOnlyInFragment()
    {
        var requestId = Guid.NewGuid();

        var uri = new Uri(
            CreateBuilder().BuildPasswordResetLink(
                requestId,
                Token));

        Assert.Empty(uri.Query);

        var parameters = QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));

        Assert.Equal(2, parameters.Count);

        Assert.Equal(
            requestId.ToString("D"),
            parameters["requestId"].ToString());

        var tokenService = new AccountVerificationTokenService();

        Assert.True(tokenService.TryDecodeToken(
            parameters["token"].ToString(),
            out var decoded));

        Assert.Equal(Token, decoded);
    }

    [Fact]
    public void EmptyRequestId_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateBuilder().BuildPasswordResetLink(
                Guid.Empty,
                Token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("token\r\ninjection")]
    [InlineData("token\0value")]
    public void InvalidToken_IsRejected(string? token)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateBuilder().BuildPasswordResetLink(
                Guid.NewGuid(),
                token!));
    }

    [Fact]
    public void ExcessiveEncodedTokenLength_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateBuilder().BuildPasswordResetLink(
                Guid.NewGuid(),
                new string('A', 4096)));
    }

    [Fact]
    public void EmailChangeAndPasswordReset_UseSeparateRoutes()
    {
        var builder = CreateBuilder();
        var requestId = Guid.NewGuid();

        var emailChange = new Uri(
            builder.BuildEmailChangeLink(requestId, Token));

        var passwordReset = new Uri(
            builder.BuildPasswordResetLink(requestId, Token));

        Assert.Equal(
            "/account/confirm-email-change",
            emailChange.AbsolutePath);

        Assert.Equal(
            "/account/reset-password",
            passwordReset.AbsolutePath);

        Assert.NotEqual(
            emailChange.AbsolutePath,
            passwordReset.AbsolutePath);
    }

    private static AccountVerificationLinkBuilder CreateBuilder() =>
        new(Microsoft.Extensions.Options.Options.Create(
            new AccountSecurityOptions
            {
                FrontendBaseUrl = "https://localhost:5173"
            }));
}

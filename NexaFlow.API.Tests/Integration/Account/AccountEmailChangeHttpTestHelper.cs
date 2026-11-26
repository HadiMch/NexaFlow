using System.Net;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountEmailChangeHttpTestHelper
{
    internal const string RequestEndpoint =
        "/api/account/email-change/request";

    internal const string ConfirmEndpoint =
        "/api/account/email-change/confirm";

    internal static async Task<string> LoginAsync(
        AuthenticationTestFixture fixture,
        string email)
    {
        var csrf = await fixture.GetCsrfAsync();

        using var response =
            await fixture.LoginAsync(csrf, email);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await fixture.GetCsrfAsync();
    }

    internal static string CreateEmail()
    {
        return $"replacement-{Guid.NewGuid():N}@example.com";
    }

    internal static object CreateRequest(
        string email,
        string password = AuthenticationTestFixture.Password)
    {
        return new
        {
            NewEmail = email,
            CurrentPassword = password
        };
    }

    internal static (Guid RequestId, string Token)
        ReadVerification(AuthenticationTestFixture fixture)
    {
        var message = Assert.Single(
            fixture.EmailSender.Messages);

        var link = message.TextBody
            .Split('\n')
            .Select(line => line.Trim())
            .Single(line => line.StartsWith(
                "https://",
                StringComparison.Ordinal));

        var uri = new Uri(link);

        Assert.Empty(uri.Query);

        var parameters = QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));

        var requestId = Guid.Parse(
            parameters["requestId"].ToString());

        var token = parameters["token"].ToString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        return (requestId, token);
    }
}

using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class EmailChangeConfirmationTestHelper
{
    internal static EmailChangeConfirmationValidator CreateValidator(
        AuthenticationTestFixture fixture,
        TimeProvider? timeProvider = null)
    {
        return new EmailChangeConfirmationValidator(
            fixture.Users,
            new AccountVerificationTokenService(),
            timeProvider ?? TimeProvider.System);
    }

    internal static async Task<(
        PendingEmailChange Request,
        string EncodedToken)> CreateRequestAsync(
            AuthenticationTestFixture fixture,
            ApplicationUser user)
    {
        var result = await fixture.EmailChangeRequests
            .RequestAsync(
                user,
                new RequestEmailChangeDto
                {
                    NewEmail =
                        $"replacement-{Guid.NewGuid():N}@example.com",

                    CurrentPassword =
                        AuthenticationTestFixture.Password
                });

        Assert.True(result.Succeeded);

        var message = fixture.EmailSender.Messages.Last();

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

        var encodedToken =
            parameters["token"].ToString();

        Assert.False(
            string.IsNullOrWhiteSpace(encodedToken));

        var request = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == requestId);

        Assert.Equal(user.Id, request.UserId);

        return (request, encodedToken);
    }
}
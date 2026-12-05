using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountVerificationLinkBuilder(
    IOptions<AccountSecurityOptions> securityOptions)
{
    private readonly AccountSecurityOptions options =
        securityOptions.Value;

    public string BuildEmailChangeLink(
        Guid requestId,
        string token)
    {
        return BuildLink(
            "/account/confirm-email-change",
            requestId,
            token);
    }

    public string BuildPasswordResetLink(
        Guid requestId,
        string token)
    {
        return BuildLink(
            "/account/reset-password",
            requestId,
            token);
    }

    public string BuildRegistrationLink(
        Guid requestId,
        string token)
    {
        return BuildLink(
            "/account/verify-registration",
            requestId,
            token);
    }

    private string BuildLink(
        string path,
        Guid requestId,
        string token)
    {
        if (requestId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid request identifier is required.",
                nameof(requestId));
        }

        if (string.IsNullOrWhiteSpace(token) ||
            token.Length >
                AccountVerificationTokenService.MaxEncodedTokenLength ||
            token.Any(char.IsControl))
        {
            throw new ArgumentException(
                "A valid verification token is required.",
                nameof(token));
        }

        var encodedToken = WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(token));

        if (encodedToken.Length >
            AccountVerificationTokenService.MaxEncodedTokenLength)
        {
            throw new ArgumentException(
                "The verification token exceeds the allowed length.",
                nameof(token));
        }

        var origin = new Uri(
            options.FrontendBaseUrl,
            UriKind.Absolute);

        var verificationUrl = new Uri(origin, path);

        var fragment = QueryHelpers.AddQueryString(
            string.Empty,
            new Dictionary<string, string?>
            {
                ["requestId"] = requestId.ToString("D"),
                ["token"] = encodedToken
            });

        return verificationUrl.AbsoluteUri +
            "#" + fragment.TrimStart('?');
    }
}

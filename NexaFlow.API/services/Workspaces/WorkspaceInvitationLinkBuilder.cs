using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationLinkBuilder(
    IOptions<AccountSecurityOptions> securityOptions,
    WorkspaceInvitationTokenService tokens)
{
    public string BuildLink(
        Guid invitationId,
        string token)
    {
        if (invitationId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid invitation identifier is required.",
                nameof(invitationId));
        }

        if (!tokens.IsValidToken(token))
        {
            throw new ArgumentException(
                "A valid invitation token is required.",
                nameof(token));
        }

        var origin = new Uri(
            securityOptions.Value.FrontendBaseUrl,
            UriKind.Absolute);

        var invitationUrl = new Uri(
            origin,
            "/workspaces/invitation");

        var fragment = QueryHelpers.AddQueryString(
            string.Empty,
            new Dictionary<string, string?>
            {
                ["invitationId"] = invitationId.ToString("D"),
                ["token"] = token
            });

        return invitationUrl.AbsoluteUri +
            "#" + fragment.TrimStart('?');
    }
}

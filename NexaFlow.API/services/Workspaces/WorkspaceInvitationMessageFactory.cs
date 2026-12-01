using System.Text.Encodings.Web;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationMessageFactory(
    WorkspaceInvitationLinkBuilder links)
{
    public EmailMessage Create(
        string recipientEmail,
        string workspaceName,
        Guid invitationId,
        string token,
        DateTime expiresAt)
    {
        if (!EmailAddressValidator.IsValid(recipientEmail))
        {
            throw new ArgumentException(
                "A valid recipient address is required.",
                nameof(recipientEmail));
        }

        if (string.IsNullOrWhiteSpace(workspaceName) ||
            workspaceName.Length > 120 ||
            workspaceName.Any(char.IsControl))
        {
            throw new ArgumentException(
                "A valid workspace name is required.",
                nameof(workspaceName));
        }

        var link = links.BuildLink(invitationId, token);

        var safeName = HtmlEncoder.Default.Encode(workspaceName);
        var safeLink = HtmlEncoder.Default.Encode(link);

        var expiration =
            expiresAt.ToUniversalTime().ToString(
                "yyyy-MM-dd HH:mm 'UTC'",
                System.Globalization.CultureInfo.InvariantCulture);

        const string subject =
            "NexaFlow - Workspace invitation";

        var text = $"""
            You have been invited to join a NexaFlow workspace.

            Workspace: {workspaceName}

            Review your invitation:
            {link}

            Expires: {expiration}

            You can accept or decline the invitation.

            No membership will be created without your acceptance.

            If you did not expect this invitation,
            you can safely ignore this message.

            NexaFlow
            """;

        var html = $"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="background:#f3f4f6;padding:24px;
                         font-family:Arial,sans-serif;color:#1f2937;">
                <div style="max-width:560px;margin:auto;
                            background:#ffffff;padding:32px;
                            border-radius:12px;">
                    <h1 style="color:#2563eb;">NexaFlow</h1>

                    <h2>Workspace invitation</h2>

                    <p>You have been invited to join:</p>

                    <p><strong>{safeName}</strong></p>

                    <p>Review the invitation before deciding
                    whether to join this workspace.</p>

                    <p>
                        <a href="{safeLink}"
                           style="display:inline-block;
                                  background:#2563eb;color:white;
                                  padding:12px 20px;border-radius:8px;
                                  text-decoration:none;">
                            Review invitation
                        </a>
                    </p>

                    <p>Expires: {expiration}</p>

                    <p>No membership will be created
                    without your acceptance.</p>

                    <p>If you did not expect this invitation,
                    you can safely ignore this message.</p>
                </div>
            </body>
            </html>
            """;

        return new EmailMessage(
            recipientEmail,
            subject,
            text,
            html);
    }
}

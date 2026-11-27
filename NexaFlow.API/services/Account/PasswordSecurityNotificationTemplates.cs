using System.Text.Encodings.Web;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

internal static class PasswordSecurityNotificationTemplates
{
    internal static EmailMessage CreatePasswordChanged(
        string recipientEmail)
    {
        return Create(
            recipientEmail,
            "Your password has been changed",
            "The password associated with your NexaFlow account " +
            "has been successfully changed.");
    }

    internal static EmailMessage CreatePasswordReset(
        string recipientEmail)
    {
        return Create(
            recipientEmail,
            "Your password has been reset",
            "The password associated with your NexaFlow account " +
            "has been successfully reset through account recovery.");
    }

    private static EmailMessage Create(
        string recipientEmail,
        string title,
        string description)
    {
        var subject = $"NexaFlow - {title}";

        var textBody = $"""
            NexaFlow Account Security

            {description}

            Your previous authentication sessions
            have been invalidated to help protect your account.

            If you did not authorize this action,
            contact NexaFlow support immediately through
            an official support channel.

            If you authorized this action,
            no further action is required.

            NexaFlow Account Security
            """;

        var safeTitle = HtmlEncoder.Default.Encode(title);
        var safeDescription = HtmlEncoder.Default.Encode(description);

        var htmlBody = $"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="margin:0;padding:24px;background:#f3f4f6;
                         font-family:Arial,sans-serif;color:#1f2937;">

                <div style="max-width:560px;margin:auto;
                            background:#ffffff;padding:32px;
                            border-radius:12px;">

                    <h1 style="color:#2563eb;">NexaFlow</h1>

                    <p style="font-size:13px;color:#6b7280;">
                        ACCOUNT SECURITY NOTIFICATION
                    </p>

                    <h2>{safeTitle}</h2>

                    <p>{safeDescription}</p>

                    <p>
                        Your previous authentication sessions
                        have been invalidated to help protect
                        your account.
                    </p>

                    <div style="background:#fef2f2;
                                border-left:4px solid #dc2626;
                                padding:16px;margin:24px 0;">

                        <strong>
                            Didn't authorize this action?
                        </strong>

                        <p>
                            Contact NexaFlow support immediately
                            through an official support channel.
                        </p>

                    </div>

                    <p>
                        If you authorized this action,
                        no further action is required.
                    </p>

                    <hr style="border:0;border-top:1px solid #e5e7eb;">

                    <p style="font-size:13px;color:#6b7280;">
                        NexaFlow Account Security
                    </p>

                </div>
            </body>
            </html>
            """;

        return new EmailMessage(
            recipientEmail,
            subject,
            textBody,
            htmlBody);
    }
}

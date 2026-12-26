using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationMessageFactory
{
    public EmailMessage Create(
        AccountSecurityNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);

        if (!EmailAddressValidator.IsValid(
                notification.RecipientEmail))
        {
            throw new ArgumentException(
                "A valid recipient address is required.",
                nameof(notification));
        }

        return notification.Type switch
        {
            AccountSecurityNotificationType.WorkspaceOwnershipRequested =>
                WorkspaceOwnershipRequestedNotificationTemplate.Create(
                    notification.RecipientEmail),

            AccountSecurityNotificationType.AlreadyRegistered =>
                AlreadyRegisteredNotificationTemplate.Create(
                    notification.RecipientEmail),

            AccountSecurityNotificationType.EmailChanged =>
                CreateEmailChanged(
                    notification.RecipientEmail),

            AccountSecurityNotificationType.PasswordChanged =>
                PasswordSecurityNotificationTemplates
                    .CreatePasswordChanged(
                        notification.RecipientEmail),

            AccountSecurityNotificationType.PasswordReset =>
                PasswordSecurityNotificationTemplates
                    .CreatePasswordReset(
                        notification.RecipientEmail),

            AccountSecurityNotificationType.MfaEnabled or
            AccountSecurityNotificationType.MfaDisabled or
            AccountSecurityNotificationType.MfaRecoveryCodesRegenerated =>
                AccountMfaNotificationTemplates.Create(
                    notification.Type,
                    notification.RecipientEmail),

            _ => throw new ArgumentOutOfRangeException(
                nameof(notification),
                "Unsupported account security notification type.")
        };
    }

    public EmailMessage CreateFromClaim(
        AccountSecurityNotificationClaim claim)
    {
        ArgumentNullException.ThrowIfNull(claim);

        return Create(new AccountSecurityNotification
        {
            Type = claim.Type,
            RecipientEmail = claim.RecipientEmail
        });
    }

    private static EmailMessage CreateEmailChanged(
        string recipientEmail)
    {
        const string subject =
            "NexaFlow - Your email address has been changed";

        const string textBody = """
            NexaFlow Account Security

            The email address associated with your
            NexaFlow account has been successfully changed.

            Your previous authentication sessions
            have been invalidated to help protect your account.

            If you did not authorize this change,
            contact NexaFlow support immediately through
            an official support channel.

            If you authorized this change,
            no further action is required.

            NexaFlow Account Security
            """;

        const string htmlBody = """
            <!DOCTYPE html>
            <html lang="en">
            <body style="margin:0;padding:24px;background:#f3f4f6;
                         font-family:Arial,sans-serif;color:#1f2937;">

                <div style="max-width:560px;margin:auto;
                            background:#ffffff;padding:32px;
                            border-radius:12px;">

                    <h1 style="color:#2563eb;margin-top:0;">
                        NexaFlow
                    </h1>

                    <p style="font-size:13px;color:#6b7280;">
                        ACCOUNT SECURITY NOTIFICATION
                    </p>

                    <h2>Your email address has been changed</h2>

                    <p>
                        The email address associated with your
                        NexaFlow account has been successfully
                        changed.
                    </p>

                    <p>
                        Your previous authentication sessions
                        have been invalidated to help protect
                        your account.
                    </p>

                    <div style="background:#fef2f2;
                                border-left:4px solid #dc2626;
                                padding:16px;margin:24px 0;">

                        <strong>
                            Didn't authorize this change?
                        </strong>

                        <p>
                            Contact NexaFlow support immediately
                            through an official support channel.
                        </p>

                    </div>

                    <p>
                        If you authorized this change,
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
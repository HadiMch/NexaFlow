using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

internal static class AccountMfaNotificationTemplates
{
    public static EmailMessage Create(
        AccountSecurityNotificationType type,
        string recipient)
    {
        var description = type switch
        {
            AccountSecurityNotificationType.MfaEnabled =>
                "Two-factor authentication has been enabled",

            AccountSecurityNotificationType.MfaDisabled =>
                "Two-factor authentication has been disabled",

            AccountSecurityNotificationType.MfaRecoveryCodesRegenerated =>
                "Your recovery codes have been regenerated",

            _ => throw new ArgumentOutOfRangeException(
                nameof(type))
        };

        var subject = $"NexaFlow - {description}";

        var textBody = $"""
            NexaFlow Account Security

            {description} on your NexaFlow account.

            Your previous authentication sessions have been
            invalidated to help protect your account.

            If you did not authorize this change, contact
            NexaFlow support immediately through an official
            support channel.

            Never share your password, authenticator codes,
            setup key, or recovery codes.

            NexaFlow Account Security
            """;

        var htmlBody = $"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="font-family:Arial,sans-serif;padding:24px;">
                <div style="max-width:560px;margin:auto;">
                    <h1>NexaFlow</h1>
                    <p>ACCOUNT SECURITY NOTIFICATION</p>

                    <h2>{description}</h2>

                    <p>
                        Your account security settings have changed.
                        Previous authentication sessions have been invalidated.
                    </p>

                    <p>
                        If you did not authorize this change,
                        contact NexaFlow support immediately
                        through an official support channel.
                    </p>

                    <p>
                        Never share your password, authenticator codes,
                        setup key, or recovery codes.
                    </p>

                    <p>NexaFlow Account Security</p>
                </div>
            </body>
            </html>
            """;

        return new EmailMessage(
            recipient,
            subject,
            textBody,
            htmlBody);
    }
}

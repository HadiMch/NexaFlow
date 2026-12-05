using System.Globalization;
using System.Text.Encodings.Web;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationEmailMessageFactory(
    AccountVerificationLinkBuilder linkBuilder,
    AccountRegistrationTokenService tokens)
{
    public EmailMessage Create(
        string recipientEmail,
        Guid registrationId,
        string token,
        DateTime expiresAt)
    {
        if (!EmailAddressValidator.IsValid(recipientEmail))
        {
            throw new ArgumentException(
                "A valid recipient address is required.",
                nameof(recipientEmail));
        }

        if (!tokens.IsValidToken(token))
        {
            throw new ArgumentException(
                "A valid registration token is required.",
                nameof(token));
        }

        if (expiresAt.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Registration expiration must use UTC.",
                nameof(expiresAt));
        }

        var link = linkBuilder.BuildRegistrationLink(
            registrationId, token);

        var encodedLink = HtmlEncoder.Default.Encode(link);

        var expiration = expiresAt.ToString(
            "yyyy-MM-dd HH:mm:ss 'UTC'",
            CultureInfo.InvariantCulture);

        var textBody = $"""
            Welcome to NexaFlow

            Verify your email address to complete your account registration.

            Open the following link:

            {link}

            This verification link expires at {expiration}
            and can only be used once.

            If you did not request this account,
            you can safely ignore this email.

            Never share this verification link with anyone.

            NexaFlow Account Security
            """;

        var htmlBody = $"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="margin:0;padding:24px;background:#f3f4f6;
                         font-family:Arial,sans-serif;color:#1f2937;">
                <div style="max-width:560px;margin:auto;background:#ffffff;
                            padding:32px;border-radius:12px;">
                    <h1 style="color:#2563eb;">NexaFlow</h1>
                    <h2>Verify your email address</h2>

                    <p>
                        Welcome to NexaFlow. Verify your email address
                        to complete your account registration.
                    </p>

                    <p style="margin:32px 0;">
                        <a href="{encodedLink}"
                           style="background:#2563eb;color:#ffffff;
                                  padding:14px 24px;text-decoration:none;
                                  border-radius:8px;display:inline-block;">
                            Verify email address
                        </a>
                    </p>

                    <p>
                        This verification link expires at
                        <strong>{expiration}</strong>
                        and can only be used once.
                    </p>

                    <p>
                        If you did not request this account,
                        you can safely ignore this email.
                    </p>

                    <p>
                        Never share this verification link with anyone.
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
            "NexaFlow - Verify your email address",
            textBody,
            htmlBody);
    }
}

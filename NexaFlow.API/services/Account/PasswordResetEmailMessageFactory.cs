using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetEmailMessageFactory(
    AccountVerificationLinkBuilder linkBuilder,
    IOptions<AccountSecurityOptions> securityOptions)
{
    private readonly AccountSecurityOptions options =
        securityOptions.Value;

    public EmailMessage Create(
        string recipientEmail,
        Guid requestId,
        string token)
    {
        if (!EmailAddressValidator.IsValid(recipientEmail))
        {
            throw new ArgumentException(
                "A valid recipient address is required.",
                nameof(recipientEmail));
        }

        var link = linkBuilder.BuildPasswordResetLink(
            requestId,
            token);

        var encodedLink = HtmlEncoder.Default.Encode(link);

        var expiration =
            options.PasswordResetExpirationMinutes;

        var textBody = $"""
            NexaFlow Account Security

            A password reset was requested for your NexaFlow account.

            To choose a new password, open the following link:

            {link}

            This link expires after {expiration} minutes
            and can only be used once.

            Your password will remain unchanged until you
            successfully complete the reset.

            If you did not request a password reset,
            you can safely ignore this email.

            Never share this verification link with anyone.

            NexaFlow Account Security
            """;

        var htmlBody = $"""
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

                    <h2>Reset your password</h2>

                    <p>
                        A password reset was requested for
                        your NexaFlow account.
                    </p>

                    <p style="margin:32px 0;">
                        <a href="{encodedLink}"
                           style="background:#2563eb;color:#ffffff;
                                  padding:14px 24px;
                                  text-decoration:none;
                                  border-radius:8px;
                                  display:inline-block;">
                            Reset password
                        </a>
                    </p>

                    <p>
                        This link expires after
                        <strong>{expiration} minutes</strong>
                        and can only be used once.
                    </p>

                    <p>
                        Your password will remain unchanged until
                        you successfully complete the reset.
                    </p>

                    <p>
                        If you did not request a password reset,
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
            "NexaFlow - Reset your password",
            textBody,
            htmlBody);
    }
}

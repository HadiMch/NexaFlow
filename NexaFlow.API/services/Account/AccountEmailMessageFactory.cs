using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AccountEmailMessageFactory(
    AccountVerificationLinkBuilder linkBuilder,
    IOptions<AccountSecurityOptions> securityOptions)
{
    private readonly AccountSecurityOptions options =
        securityOptions.Value;

    public EmailMessage CreateEmailChangeVerification(
        string newEmail,
        Guid requestId,
        string token)
    {
        if (!EmailAddressValidator.IsValid(newEmail))
        {
            throw new ArgumentException(
                "A valid recipient address is required.",
                nameof(newEmail));
        }

        var link = linkBuilder.BuildEmailChangeLink(
            requestId,
            token);

        var encodedLink = HtmlEncoder.Default.Encode(link);

        var expiration =
            options.EmailChangeExpirationMinutes;

        var textBody = $"""
            NexaFlow Account Security

            A request was made to use this email address
            for a NexaFlow account.

            Confirm the email change using the following link:

            {link}

            This link expires after {expiration} minutes
            and can only be used once.

            If you did not request this change,
            you can safely ignore this email.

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

                    <h2>Confirm your new email address</h2>

                    <p>
                        A request was made to use this email
                        address for a NexaFlow account.
                    </p>

                    <p>
                        Confirm the change using the button below.
                    </p>

                    <p style="margin:32px 0;">
                        <a href="{encodedLink}"
                           style="background:#2563eb;color:#ffffff;
                                  padding:14px 24px;
                                  text-decoration:none;
                                  border-radius:8px;
                                  display:inline-block;">
                            Confirm email change
                        </a>
                    </p>

                    <p>
                        This link expires after
                        <strong>{expiration} minutes</strong>
                        and can only be used once.
                    </p>

                    <p>
                        If you did not request this change,
                        you can safely ignore this email.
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
            newEmail,
            "NexaFlow - Confirm your new email address",
            textBody,
            htmlBody);
    }
}
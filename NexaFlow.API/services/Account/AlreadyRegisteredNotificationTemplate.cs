using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

internal static class AlreadyRegisteredNotificationTemplate
{
    internal static EmailMessage Create(string recipientEmail)
    {
        const string subject =
            "NexaFlow - You already have an account";

        const string textBody = """
            NexaFlow Account Information

            A registration attempt was made using your email address.

            You already have a NexaFlow account.
            There is no need to register again or verify your email.

            Open NexaFlow and sign in to your existing account.
            If you have forgotten your password, use the
            Forgot Password option on the sign-in page.

            If you did not request this, you can safely ignore
            this email. No changes have been made to your account.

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
                        ACCOUNT INFORMATION
                    </p>
                    <h2>You already have an account</h2>
                    <p>
                        A registration attempt was made using
                        your email address.
                    </p>
                    <div style="background:#eff6ff;
                                border-left:4px solid #2563eb;
                                padding:16px;margin:24px 0;">
                        Your NexaFlow account is already registered.
                        There is no need to register again or
                        verify your email.
                    </div>
                    <p>
                        Open NexaFlow and sign in to your
                        existing account.
                    </p>
                    <p>
                        If you have forgotten your password,
                        use the Forgot Password option on
                        the sign-in page.
                    </p>
                    <p>
                        If you did not request this, you can
                        safely ignore this email. No changes
                        have been made to your account.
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
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

internal static class WorkspaceOwnershipRequestedNotificationTemplate
{
    internal static EmailMessage Create(string recipientEmail)
    {
        const string subject =
            "NexaFlow - Workspace ownership transfer request";

        const string textBody = """
            NexaFlow Workspace Management

            A workspace owner has requested to transfer
            workspace ownership to your NexaFlow account.

            Sign in to NexaFlow and open Notifications
            to review the request and identify the workspace.

            You can accept or decline the request.

            Ownership will not change unless you explicitly
            accept an eligible, pending transfer.

            If you do not recognize this request,
            you can decline it or allow it to expire.

            NexaFlow Workspace Management
            """;

        const string htmlBody = """
            <!DOCTYPE html>
            <html lang="en">
            <body style="margin:0;padding:24px;background:#f3f4f6;
                         font-family:Arial,sans-serif;color:#1f2937;">
                <div style="max-width:560px;margin:auto;
                            background:#ffffff;padding:32px;
                            border-radius:12px;">
                    <h1 style="color:#2563eb;">NexaFlow</h1>
                    <p style="font-size:13px;color:#6b7280;">
                        WORKSPACE MANAGEMENT
                    </p>
                    <h2>Ownership transfer request</h2>
                    <p>
                        A workspace owner has requested to transfer
                        workspace ownership to your NexaFlow account.
                    </p>
                    <div style="background:#eff6ff;padding:16px;
                                border-left:4px solid #2563eb;">
                        Sign in to NexaFlow and open Notifications
                        to review the workspace and accept or decline
                        the request.
                    </div>
                    <p>
                        Ownership will not change unless you explicitly
                        accept an eligible, pending transfer.
                    </p>
                    <p>
                        If you do not recognize this request,
                        decline it or allow it to expire.
                    </p>
                    <hr>
                    <p style="font-size:13px;color:#6b7280;">
                        NexaFlow Workspace Management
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
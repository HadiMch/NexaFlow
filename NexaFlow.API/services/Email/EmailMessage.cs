namespace NexaFlow.API.Services.Email;

public sealed record EmailMessage(
    string ToAddress,
    string Subject,
    string TextBody,
    string? HtmlBody = null);
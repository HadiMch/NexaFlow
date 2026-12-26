using Microsoft.AspNetCore.DataProtection;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationTitleProtector(
    IDataProtectionProvider provider)
{
    private const string Purpose =
        "NexaFlow.AI.ConversationTitle.v1";

    public string Protect(
        AiConversationScope scope,
        Guid conversationId,
        string title)
    {
        var normalized = AiConversationTitles.Normalize(title)
            ?? throw new ArgumentException("Invalid conversation title.");

        return CreateProtector(
            scope, conversationId).Protect(normalized);
    }

    public string Unprotect(
        AiConversationScope scope,
        Guid conversationId,
        string encryptedTitle)
    {
        return CreateProtector(
            scope, conversationId).Unprotect(encryptedTitle);
    }

    private IDataProtector CreateProtector(
        AiConversationScope scope,
        Guid conversationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope.UserId);

        if (scope.WorkspaceId == Guid.Empty ||
            conversationId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid conversation title scope.");
        }

        return provider
            .CreateProtector(Purpose)
            .CreateProtector(scope.UserId)
            .CreateProtector(scope.WorkspaceId.ToString("N"))
            .CreateProtector(conversationId.ToString("N"));
    }
}

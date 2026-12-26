using Microsoft.AspNetCore.DataProtection;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationContentProtector(
    IDataProtectionProvider provider)
{
    private const string Purpose =
        "NexaFlow.AI.ConversationContent.v1";

    public string Protect(
        AiConversationScope scope,
        Guid conversationId,
        Guid messageId,
        string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        return CreateProtector(
            scope,
            conversationId,
            messageId).Protect(content);
    }

    public string Unprotect(
        AiConversationScope scope,
        Guid conversationId,
        Guid messageId,
        string protectedContent)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            protectedContent);

        return CreateProtector(
            scope,
            conversationId,
            messageId).Unprotect(protectedContent);
    }

    private IDataProtector CreateProtector(
        AiConversationScope scope,
        Guid conversationId,
        Guid messageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            scope.UserId);

        if (scope.WorkspaceId == Guid.Empty ||
            conversationId == Guid.Empty ||
            messageId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid conversation encryption scope.");
        }

        return provider
            .CreateProtector(Purpose)
            .CreateProtector(scope.UserId)
            .CreateProtector(scope.WorkspaceId.ToString("N"))
            .CreateProtector(conversationId.ToString("N"))
            .CreateProtector(messageId.ToString("N"));
    }
}

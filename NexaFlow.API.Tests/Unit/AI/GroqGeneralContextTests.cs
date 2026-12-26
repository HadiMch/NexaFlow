using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class GroqGeneralContextTests
{
    [Fact]
    public void GeneralQuestion_DoesNotIncludeWorkspaceStatistics()
    {
        var messages =
            GroqMessageBuilder.BuildWithoutBusinessContext(
                "Explain project management.",
                Array.Empty<ChatHistoryMessageDto>());

        Assert.Equal(3, messages.Count);

        Assert.Equal("system", messages[0].Role);
        Assert.Equal("system", messages[1].Role);
        Assert.Equal("user", messages[2].Role);

        Assert.Contains(
            "No current workspace statistics",
            messages[1].Content);

        Assert.DoesNotContain(
            messages,
            message => message.Content.StartsWith(
                "Current NexaFlow aggregate business statistics:",
                StringComparison.Ordinal));

        Assert.Equal(
            "Explain project management.",
            messages[2].Content);
    }

    [Fact]
    public void GeneralQuestion_ExplicitlyProhibitsInventedFigures()
    {
        var messages =
            GroqMessageBuilder.BuildWithoutBusinessContext(
                "How profitable is my business?",
                Array.Empty<ChatHistoryMessageDto>());

        Assert.Contains(
            "Do not invent business figures",
            messages[1].Content);
    }
}

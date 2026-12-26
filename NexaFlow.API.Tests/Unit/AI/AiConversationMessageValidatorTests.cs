using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationMessageValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\t")]
    [InlineData("Invalid\0message")]
    [InlineData("Invalid\u0001message")]
    public void RejectsInvalidUserMessages(string? input)
    {
        Assert.Null(
            AiConversationMessageValidator
                .NormalizeUserMessage(input));
    }

    [Fact]
    public void PreservesMultilineMessages()
    {
        Assert.Equal(
            "First line\nSecond line",
            AiConversationMessageValidator
                .NormalizeUserMessage(
                    "  First line\nSecond line  "));
    }

    [Fact]
    public void AcceptsValidUnicode()
    {
        const string input = "Business insights \U0001F4CA";

        Assert.Equal(
            input,
            AiConversationMessageValidator
                .NormalizeUserMessage(input));
    }

    [Fact]
    public void RejectsInvalidUnicode()
    {
        Assert.Null(
            AiConversationMessageValidator
                .NormalizeUserMessage("\uD800"));
    }

    [Fact]
    public void EnforcesUserMessageLimit()
    {
        Assert.NotNull(
            AiConversationMessageValidator.NormalizeUserMessage(
                new string('a', 1000)));

        Assert.Null(
            AiConversationMessageValidator.NormalizeUserMessage(
                new string('a', 1001)));
    }

    [Fact]
    public void EnforcesAssistantMessageLimit()
    {
        Assert.NotNull(
            AiConversationMessageValidator
                .NormalizeAssistantMessage(
                    new string('a', 65536)));

        Assert.Null(
            AiConversationMessageValidator
                .NormalizeAssistantMessage(
                    new string('a', 65537)));
    }
}

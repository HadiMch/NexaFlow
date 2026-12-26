using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationTitlesTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Invalid\nTitle")]
    [InlineData("Invalid\tTitle")]
    public void Normalize_RejectsInvalidTitles(string? title)
    {
        Assert.Null(AiConversationTitles.Normalize(title));
    }

    [Fact]
    public void Normalize_TrimsAndCollapsesWhitespace()
    {
        Assert.Equal(
            "Business performance review",
            AiConversationTitles.Normalize(
                "  Business   performance  review  "));
    }

    [Fact]
    public void Normalize_RejectsOversizedTitles()
    {
        Assert.Null(
            AiConversationTitles.Normalize(
                new string('a', 161)));
    }

    [Fact]
    public void Normalize_AcceptsMaximumLength()
    {
        var title = new string('a', 160);

        Assert.Equal(
            title,
            AiConversationTitles.Normalize(title));
    }

    [Fact]
    public void FromPrompt_HandlesEmptyInput()
    {
        Assert.Equal(
            AiConversationTitles.DefaultTitle,
            AiConversationTitles.FromPrompt("   "));
    }

    [Fact]
    public void FromPrompt_NormalizesMultilineInput()
    {
        Assert.Equal(
            "Analyze my business",
            AiConversationTitles.FromPrompt(
                "Analyze\nmy business"));
    }

    [Fact]
    public void FromPrompt_TruncatesLongInput()
    {
        var result = AiConversationTitles.FromPrompt(
            new string('a', 300));

        Assert.Equal(80, result.Length);
        Assert.EndsWith("...", result);
    }

    [Fact]
    public void FromPrompt_PreservesSurrogatePairBoundaries()
    {
        var prompt = new string('a', 76) +
            "\U0001F600" +
            new string('b', 20);

        var result = AiConversationTitles.FromPrompt(prompt);

        Assert.Equal(
            new string('a', 76) + "...",
            result);
    }
}

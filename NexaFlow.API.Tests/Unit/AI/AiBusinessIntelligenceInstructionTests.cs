using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiBusinessIntelligenceInstructionTests
{
    [Theory]
    [InlineData("Never invent")]
    [InlineData("Missing information must not be interpreted as zero")]
    [InlineData("Do not infer trends from a single snapshot")]
    [InlineData("read-only business intelligence assistant")]
    [InlineData("Data limitations")]
    [InlineData("Do not claim that recommendations have been executed")]
    public void InstructionsContainRequiredSafeguards(
        string requirement)
    {
        Assert.Contains(
            requirement,
            AiBusinessIntelligenceInstructions.Value);
    }
}

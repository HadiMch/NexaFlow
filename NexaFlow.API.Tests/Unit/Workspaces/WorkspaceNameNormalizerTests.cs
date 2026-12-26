using NexaFlow.API.Services.Workspaces;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceNameNormalizerTests
{
    [Theory]
    [InlineData("Operations", "OPERATIONS")]
    [InlineData(" operations ", "OPERATIONS")]
    [InlineData("\u3000\uFF26\uFF49\uFF4E\uFF41\uFF4E\uFF43\uFF45\u3000", "FINANCE")]
    [InlineData("\uFB03", "FFI")]
    [InlineData("Finance & HR", "FINANCE & HR")]
    [InlineData("Caf\u00E9", "CAF\u00C9")]
    [InlineData("\uFF26\uFF49\uFF4E\uFF41\uFF4E\uFF43\uFF45", "FINANCE")]
    [InlineData("Cafe\u0301", "CAF\u00C9")]
    public void Normalize_TrimsAndUsesInvariantUppercase(
        string input,
        string expected)
    {
        var result = WorkspaceNameNormalizer.Normalize(input);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData("\r\n")]
    public void Normalize_RejectsWhitespace(string input)
    {
        Assert.Throws<ArgumentException>(
            () => WorkspaceNameNormalizer.Normalize(input));
    }

    [Fact]
    public void Normalize_RejectsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => WorkspaceNameNormalizer.Normalize(null!));
    }
}
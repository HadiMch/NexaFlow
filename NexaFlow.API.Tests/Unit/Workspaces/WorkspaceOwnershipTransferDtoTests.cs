using System.ComponentModel.DataAnnotations;
using NexaFlow.API.DTOs.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceOwnershipTransferDtoTests
{
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(450, 256, true)]
    [InlineData(0, 10, false)]
    [InlineData(451, 10, false)]
    [InlineData(10, 0, false)]
    [InlineData(10, 257, false)]
    public void IssuanceDto_ValidatesInputLengths(
        int recipientLength,
        int passwordLength,
        bool expected)
    {
        var request = new CreateWorkspaceOwnershipTransferDto
        {
            RecipientUserId = new string('a', recipientLength),
            Password = new string('b', passwordLength)
        };

        Assert.Equal(expected, IsValid(request));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(256, true)]
    [InlineData(257, false)]
    public void AcceptanceDto_ValidatesPasswordLength(
        int length,
        bool expected)
    {
        var request = new AcceptWorkspaceOwnershipTransferDto
        {
            Password = new string('a', length)
        };

        Assert.Equal(expected, IsValid(request));
    }

    private static bool IsValid(object request)
    {
        return Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            new List<ValidationResult>(),
            validateAllProperties: true);
    }
}

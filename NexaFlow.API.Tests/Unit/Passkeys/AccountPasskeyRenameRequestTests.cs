using NexaFlow.API.DTOs.Passkeys;
using System.ComponentModel.DataAnnotations;

namespace NexaFlow.API.Tests.Unit.Passkeys;

public sealed class AccountPasskeyRenameRequestTests
{
    [Fact]
    public void ValidName_PassesValidation()
    {
        var request = new AccountPasskeyRenameRequest
        {
            Name = "Personal laptop"
        };

        var results = new List<ValidationResult>();

        Assert.True(Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            results,
            true));
    }

    [Fact]
    public void NameLongerThan100Characters_FailsValidation()
    {
        var request = new AccountPasskeyRenameRequest
        {
            Name = new string('A', 101)
        };

        var results = new List<ValidationResult>();

        Assert.False(Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            results,
            true));
    }

    [Fact]
    public void EmptyName_FailsValidation()
    {
        var request = new AccountPasskeyRenameRequest
        {
            Name = string.Empty
        };

        var results = new List<ValidationResult>();

        Assert.False(Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            results,
            true));
    }
}

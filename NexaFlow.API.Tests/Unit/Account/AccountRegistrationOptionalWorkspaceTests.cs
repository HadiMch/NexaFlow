using NexaFlow.API.Services.Account;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationOptionalWorkspaceTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingWorkspaceName_UsesDefault(string? name)
    {
        Assert.True(
            AccountRegistrationValidation.IsValidWorkspaceName(name));

        Assert.Equal(
            "My Workspace",
            AccountRegistrationValidation.NormalizeWorkspaceName(name));
    }

    [Theory]
    [InlineData("Business Workspace", "Business Workspace")]
    [InlineData("  My Company  ", "My Company")]
    public void SuppliedWorkspaceName_IsPreserved(
        string name,
        string expected)
    {
        Assert.True(
            AccountRegistrationValidation.IsValidWorkspaceName(name));

        Assert.Equal(
            expected,
            AccountRegistrationValidation.NormalizeWorkspaceName(name));
    }

    [Theory]
    [InlineData("Invalid\nWorkspace")]
    [InlineData("Invalid\tWorkspace")]
    [InlineData("Invalid\0Workspace")]
    public void ControlCharacters_AreRejected(string name)
    {
        Assert.False(
            AccountRegistrationValidation.IsValidWorkspaceName(name));

        Assert.Throws<ArgumentException>(() =>
            AccountRegistrationValidation.NormalizeWorkspaceName(name));
    }

    [Fact]
    public void ExcessivelyLongWorkspaceName_IsRejected()
    {
        var name = new string('A', 121);

        Assert.False(
            AccountRegistrationValidation.IsValidWorkspaceName(name));
    }

    [Fact]
    public void MaximumLengthWorkspaceName_IsAccepted()
    {
        var name = new string('A', 120);

        Assert.True(
            AccountRegistrationValidation.IsValidWorkspaceName(name));
    }
}

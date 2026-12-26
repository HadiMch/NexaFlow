using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Account;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationValidationTests
{
    [Theory]
    [InlineData("member@example.com")]
    [InlineData(" member@example.com ")]
    [InlineData("member+test@example.com")]
    public void ValidEmail_IsAccepted(string email)
    {
        Assert.True(
            AccountRegistrationValidation.IsValidEmail(email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("member example@example.com")]
    [InlineData("member\r\n@example.com")]
    public void InvalidEmail_IsRejected(string? email)
    {
        Assert.False(
            AccountRegistrationValidation.IsValidEmail(email));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short")]
    [InlineData("aaaaaaaaaaaaaa")]
    [InlineData("              ")]
    [InlineData("LongPassword123\n")]
    public void InvalidPassword_IsRejected(string? password)
    {
        Assert.False(
            AccountRegistrationValidation.IsValidPassword(password));
    }

    [Fact]
    public void PasswordBoundaryLengths_AreEnforced()
    {
        Assert.True(AccountRegistrationValidation.IsValidPassword(
            "abcd" + new string('x', 10)));

        Assert.True(AccountRegistrationValidation.IsValidPassword(
            "abcd" + new string('x', 124)));

        Assert.False(AccountRegistrationValidation.IsValidPassword(
            "abcd" + new string('x', 125)));
    }

    [Theory]
    [InlineData("Workspace\nName")]
    [InlineData("Workspace\tName")]
    [InlineData("Workspace\0Name")]
    public void InvalidWorkspaceName_IsRejected(string? name)
    {
        Assert.False(
            AccountRegistrationValidation.IsValidWorkspaceName(name));
    }

    [Fact]
    public void WorkspaceNameBoundary_IsEnforced()
    {
        Assert.True(AccountRegistrationValidation.IsValidWorkspaceName(
            new string('A', 120)));

        Assert.False(AccountRegistrationValidation.IsValidWorkspaceName(
            new string('A', 121)));
    }

    [Fact]
    public void ValidRequest_IsAccepted()
    {
        Assert.True(AccountRegistrationValidation.IsValidRequest(
            CreateRequest()));
    }

    [Fact]
    public void PasswordMismatch_IsRejected()
    {
        var request = CreateRequest();
        request.ConfirmPassword = "DifferentPassword123";

        Assert.False(
            AccountRegistrationValidation.IsValidRequest(request));
    }

    [Fact]
    public void NullRequest_IsRejected()
    {
        Assert.False(
            AccountRegistrationValidation.IsValidRequest(null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Invalid\nName")]
    public void InvalidDisplayName_IsRejected(string? name)
    {
        Assert.False(AccountRegistrationValidation.IsValidDisplayName(name));
    }

    [Fact]
    public void DisplayNameBoundary_IsEnforced()
    {
        Assert.True(AccountRegistrationValidation.IsValidDisplayName(
            new string('A', 100)));

        Assert.False(AccountRegistrationValidation.IsValidDisplayName(
            new string('A', 101)));
    }

    private static RegisterRequestDto CreateRequest()
    {
        return new RegisterRequestDto
        {
            Email = "member@example.com",
            Password = "SecurePassword123",
            ConfirmPassword = "SecurePassword123",
            DisplayName = "Test User",
            WorkspaceName = "Initial Workspace"
        };
    }
}

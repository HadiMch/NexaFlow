using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeConfirmationAccountTests
{
    [Fact]
    public async Task InactiveAccount_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-inactive");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        user.IsActive = false;

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task MissingUserId_IsRejected(
        string invalidUserId)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-missing-id");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        user.Id = invalidUserId;

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task OriginalEmailMismatch_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-original-email");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        verification.Request.OriginalEmail =
            $"different-{Guid.NewGuid():N}@example.com";

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task NormalizedTargetEmailMismatch_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-normalized-email");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        verification.Request.NormalizedNewEmail =
            "INCORRECT@EXAMPLE.COM";

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task ModifiedTargetEmail_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-target-email");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var differentEmail =
            $"different-{Guid.NewGuid():N}@example.com";

        verification.Request.NewEmail =
            differentEmail;

        verification.Request.NormalizedNewEmail =
            fixture.Users.NormalizeEmail(differentEmail)!;

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task SecurityStampRotation_InvalidatesToken()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "confirmation-security-stamp");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.True(
            await validator.ValidateAsync(
                user,
                verification.Request,
                verification.EncodedToken));

        var originalSecurityStamp =
            user.SecurityStamp;

        var result =
            await fixture.Users.UpdateSecurityStampAsync(user);

        Assert.True(result.Succeeded);

        var updatedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(
            originalSecurityStamp,
            updatedUser.SecurityStamp);

        Assert.False(
            await validator.ValidateAsync(
                updatedUser,
                verification.Request,
                verification.EncodedToken));
    }

    [Fact]
    public async Task AnotherUsersToken_WithMatchingRequestOwner_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var originalUser =
            await fixture.CreateUserAsync(
                "confirmation-identity-owner");

        var otherUser =
            await fixture.CreateUserAsync(
                "confirmation-identity-other");

        var verification =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, originalUser);

        verification.Request.UserId =
            otherUser.Id;

        verification.Request.OriginalEmail =
            otherUser.Email!;

        var validator =
            EmailChangeConfirmationTestHelper
                .CreateValidator(fixture);

        Assert.False(
            await validator.ValidateAsync(
                otherUser,
                verification.Request,
                verification.EncodedToken));
    }
}
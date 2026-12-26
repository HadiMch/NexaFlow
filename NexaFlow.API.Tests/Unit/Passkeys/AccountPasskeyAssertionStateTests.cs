using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Tests.Unit.Passkeys;

public sealed class AccountPasskeyAssertionStateTests
{
    private static byte[] AuthenticatorData(byte flags)
    {
        var data = new byte[37];
        data[32] = flags;
        return data;
    }

    [Fact]
    public void TryValidate_AcceptsValidNonBackedUpCredential()
    {
        var result = AccountPasskeyAssertionState.TryValidate(
            AuthenticatorData(0x01),
            false, 0, 1,
            out var backupState);

        Assert.True(result);
        Assert.False(backupState);
    }

    [Fact]
    public void TryValidate_AcceptsValidBackedUpCredential()
    {
        var result = AccountPasskeyAssertionState.TryValidate(
            AuthenticatorData(0x19),
            true, 4, 5,
            out var backupState);

        Assert.True(result);
        Assert.True(backupState);
    }

    [Fact]
    public void TryValidate_RejectsNullAuthenticatorData()
    {
        Assert.False(AccountPasskeyAssertionState.TryValidate(
            null, false, 0, 1, out _));
    }

    [Fact]
    public void TryValidate_RejectsShortAuthenticatorData()
    {
        Assert.False(AccountPasskeyAssertionState.TryValidate(
            new byte[36], false, 0, 1, out _));
    }

    [Fact]
    public void TryValidate_RejectsChangedBackupEligibility()
    {
        Assert.False(AccountPasskeyAssertionState.TryValidate(
            AuthenticatorData(0x09),
            false, 0, 1,
            out _));
    }

    [Fact]
    public void TryValidate_RejectsBackupStateWithoutEligibility()
    {
        Assert.False(AccountPasskeyAssertionState.TryValidate(
            AuthenticatorData(0x11),
            false, 0, 1,
            out _));
    }

    [Theory]
    [InlineData(5u, 5u)]
    [InlineData(5u, 4u)]
    public void TryValidate_RejectsNonIncreasingCounters(
        uint stored,
        uint received)
    {
        Assert.False(AccountPasskeyAssertionState.TryValidate(
            AuthenticatorData(0x01),
            false, stored, received,
            out _));
    }

    [Theory]
    [InlineData(0u, 0u)]
    [InlineData(0u, 5u)]
    [InlineData(5u, 0u)]
    public void TryValidate_AcceptsAuthenticatorsWithUnsupportedCounters(
        uint stored,
        uint received)
    {
        Assert.True(AccountPasskeyAssertionState.TryValidate(
            AuthenticatorData(0x01),
            false, stored, received,
            out _));
    }

    [Fact]
    public void TryValidate_ResetsBackupStateWhenValidationFails()
    {
        var result = AccountPasskeyAssertionState.TryValidate(
            AuthenticatorData(0x11),
            false, 0, 1,
            out var backupState);

        Assert.False(result);
        Assert.False(backupState);
    }
}
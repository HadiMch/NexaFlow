using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Tests.Unit.Passkeys;

public sealed class AccountPasskeyChallengeIntegrityTests
{
    [Fact]
    public void HashFromOptions_ProducesStableHash()
    {
        const string json = """{"challenge":"AQID","rpId":"localhost"}""";

        var first = AccountPasskeyChallenge.HashFromOptions(json);
        var second = AccountPasskeyChallenge.HashFromOptions(json);

        Assert.Equal(first, second);
        Assert.False(string.IsNullOrWhiteSpace(first));
    }

    [Fact]
    public void HashFromOptions_DetectsChangedChallenge()
    {
        const string original = """{"challenge":"AQID"}""";
        const string changed = """{"challenge":"BAUG"}""";

        Assert.NotEqual(
            AccountPasskeyChallenge.HashFromOptions(original),
            AccountPasskeyChallenge.HashFromOptions(changed));
    }
}

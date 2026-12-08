using System.Text;
using NexaFlow.API.Services.Mfa;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Mfa;

public sealed class AccountMfaTotpTests
{
    private const string Key =
        "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    [Theory]
    [InlineData("", "")]
    [InlineData("f", "MY")]
    [InlineData("fo", "MZXQ")]
    [InlineData("foo", "MZXW6")]
    [InlineData("foob", "MZXW6YQ")]
    [InlineData("fooba", "MZXW6YTB")]
    [InlineData("foobar", "MZXW6YTBOI")]
    public void Base32_EncodesKnownVectors(
        string input,
        string expected)
    {
        Assert.Equal(
            expected,
            AccountMfaBase32.Encode(
                Encoding.ASCII.GetBytes(input)));
    }

    [Theory]
    [InlineData("MY", "f")]
    [InlineData("MZXQ", "fo")]
    [InlineData("MZXW6", "foo")]
    [InlineData("MZXW6YQ", "foob")]
    [InlineData("MZXW6YTB", "fooba")]
    [InlineData("MZXW6YTBOI", "foobar")]
    public void Base32_DecodesKnownVectors(
        string input,
        string expected)
    {
        Assert.True(
            AccountMfaBase32.TryDecode(input, out var bytes));

        Assert.Equal(
            expected,
            Encoding.ASCII.GetString(bytes));
    }

    [Theory]
    [InlineData("")]
    [InlineData("MZ")]
    [InlineData("A")]
    [InlineData("abc")]
    [InlineData("MY======")]
    [InlineData("012345")]
    public void Base32_RejectsInvalidInput(string input)
    {
        Assert.False(
            AccountMfaBase32.TryDecode(input, out _));
    }

    [Theory]
    [InlineData(59L, "287082")]
    [InlineData(1111111109L, "081804")]
    [InlineData(1111111111L, "050471")]
    [InlineData(1234567890L, "005924")]
    [InlineData(2000000000L, "279037")]
    [InlineData(20000000000L, "353130")]
    public void Totp_MatchesRfc6238Vectors(
        long unixSeconds,
        string expected)
    {
        var secret = Encoding.ASCII.GetBytes(
            "12345678901234567890");

        Assert.Equal(
            expected,
            AccountMfaTotpService.GenerateCode(
                secret,
                unixSeconds / 30));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void Totp_AcceptsAllowedTimeWindow(int offset)
    {
        const long currentStep = 100;

        var service = CreateService(currentStep);

        var code = GenerateCode(currentStep + offset);

        Assert.True(service.TryVerify(
            Key, code, null, out var accepted));

        Assert.Equal(currentStep + offset, accepted);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(2)]
    [InlineData(-10)]
    [InlineData(10)]
    public void Totp_RejectsOutsideTimeWindow(int offset)
    {
        const long currentStep = 100;

        var service = CreateService(currentStep);

        Assert.False(service.TryVerify(
            Key,
            GenerateCode(currentStep + offset),
            null,
            out _));
    }

    [Fact]
    public void Totp_RejectsReplayedTimeStep()
    {
        var service = CreateService(100);

        Assert.False(service.TryVerify(
            Key,
            GenerateCode(100),
            100,
            out _));
    }

    [Fact]
    public void Totp_RejectsOlderTimeStep()
    {
        var service = CreateService(100);

        Assert.False(service.TryVerify(
            Key,
            GenerateCode(99),
            100,
            out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12345a")]
    [InlineData(" 123456")]
    [InlineData("１２３４５６")]
    public void Totp_RejectsMalformedCodes(string? code)
    {
        Assert.False(CreateService(100).TryVerify(
            Key, code, null, out _));
    }

    private static AccountMfaTotpService CreateService(
        long timeStep)
    {
        return new AccountMfaTotpService(
            new FixedTimeProvider(
                DateTimeOffset.FromUnixTimeSeconds(
                    timeStep * 30)));
    }

    private static string GenerateCode(long timeStep)
    {
        return AccountMfaTotpService.GenerateCode(
            Encoding.ASCII.GetBytes(
                "12345678901234567890"),
            timeStep);
    }

    private sealed class FixedTimeProvider(
        DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}

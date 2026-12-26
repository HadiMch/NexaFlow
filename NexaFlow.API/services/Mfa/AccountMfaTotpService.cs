using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaTotpService(
    TimeProvider timeProvider)
{
    public bool TryVerify(
        string key,
        string? code,
        long? lastAcceptedTimeStep,
        out long acceptedTimeStep)
    {
        acceptedTimeStep = -1;

        if (code is null ||
            code.Length != AccountMfaSecurity.AuthenticatorCodeLength ||
            code.Any(character =>
                character is < '0' or > '9'))
        {
            return false;
        }

        if (key is null ||
            key.Length != 32 ||
            !AccountMfaBase32.TryDecode(key, out var secret))
        {
            return false;
        }

        try
        {
            var currentStep =
                timeProvider.GetUtcNow().ToUnixTimeSeconds() /
                AccountMfaSecurity.AuthenticatorPeriodSeconds;

            var supplied = Encoding.ASCII.GetBytes(code);

            for (var offset = -1; offset <= 1; offset++)
            {
                var step = currentStep + offset;

                if (step < 0 ||
                    (lastAcceptedTimeStep.HasValue &&
                     step <= lastAcceptedTimeStep.Value))
                {
                    continue;
                }

                var expected = Encoding.ASCII.GetBytes(
                    GenerateCode(secret, step));

                if (CryptographicOperations.FixedTimeEquals(
                    supplied,
                    expected))
                {
                    acceptedTimeStep = Math.Max(
                        acceptedTimeStep,
                        step);
                }
            }

            return acceptedTimeStep >= 0;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }
    }

    internal static string GenerateCode(
        ReadOnlySpan<byte> secret,
        long timeStep)
    {
        Span<byte> counter = stackalloc byte[8];

        BinaryPrimitives.WriteInt64BigEndian(
            counter,
            timeStep);

        var hash = HMACSHA1.HashData(secret, counter);

        try
        {
            var offset = hash[^1] & 0x0F;

            var value = BinaryPrimitives.ReadInt32BigEndian(
                hash.AsSpan(offset, 4)) & int.MaxValue;

            return (value % 1_000_000).ToString(
                "D6",
                CultureInfo.InvariantCulture);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
        }
    }
}

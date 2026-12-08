using System.Security.Cryptography;
using System.Text;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaRecoveryCodeService
{
    public IReadOnlyList<string> GenerateCodes()
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);

        while (codes.Count < AccountMfaSecurity.RecoveryCodeCount)
        {
            var bytes = RandomNumberGenerator.GetBytes(
                AccountMfaSecurity.RecoveryCodeBytes);

            try
            {
                var raw = Convert.ToHexString(bytes);

                var formatted = string.Join(
                    "-",
                    Enumerable.Range(0, 8)
                        .Select(index =>
                            raw.Substring(index * 4, 4)));

                codes.Add(formatted);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(bytes);
            }
        }

        return codes.ToArray();
    }

    public static bool TryNormalize(
        string? input,
        out string normalized)
    {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(input) ||
            input.Length > 64)
            return false;

        var candidate = input.Trim()
            .Replace("-", string.Empty)
            .ToUpperInvariant();

        if (candidate.Length !=
            AccountMfaSecurity.RecoveryCodeBytes * 2)
            return false;

        if (candidate.Any(character =>
            !(character is >= '0' and <= '9' ||
              character is >= 'A' and <= 'F')))
            return false;

        normalized = candidate;
        return true;
    }

    public static string Hash(string code)
    {
        if (!TryNormalize(code, out var normalized))
            throw new ArgumentException(
                "Invalid recovery code.",
                nameof(code));

        var bytes = Encoding.ASCII.GetBytes(normalized);

        try
        {
            return Convert.ToHexString(
                SHA256.HashData(bytes));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }
}

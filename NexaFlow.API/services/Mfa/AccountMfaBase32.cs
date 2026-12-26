namespace NexaFlow.API.Services.Mfa;

public static class AccountMfaBase32
{
    private const string Alphabet =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string Encode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
            return string.Empty;

        var result = new System.Text.StringBuilder(
            (bytes.Length * 8 + 4) / 5);

        var buffer = 0;
        var bits = 0;

        foreach (var value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;

            while (bits >= 5)
            {
                bits -= 5;
                result.Append(Alphabet[(buffer >> bits) & 31]);
            }

            buffer &= (1 << bits) - 1;
        }

        if (bits > 0)
            result.Append(Alphabet[(buffer << (5 - bits)) & 31]);

        return result.ToString();
    }

    public static bool TryDecode(
        string? input,
        out byte[] bytes)
    {
        bytes = Array.Empty<byte>();

        if (string.IsNullOrEmpty(input) ||
            input.Length > 1024)
            return false;

        var result = new byte[input.Length * 5 / 8];

        var buffer = 0;
        var bits = 0;
        var index = 0;

        foreach (var character in input)
        {
            var value = Alphabet.IndexOf(character);

            if (value < 0)
                return false;

            buffer = (buffer << 5) | value;
            bits += 5;

            if (bits >= 8)
            {
                bits -= 8;
                result[index++] = (byte)(buffer >> bits);
                buffer &= (1 << bits) - 1;
            }
        }

        if (buffer != 0 ||
            !string.Equals(
                Encode(result),
                input,
                StringComparison.Ordinal))
        {
            return false;
        }

        bytes = result;
        return true;
    }
}

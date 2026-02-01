using System.Security.Cryptography;
using System.Text;

namespace FastPixBff.Auth;

public static class SecretHasher
{
    public static string Hash(string secret)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public static bool Verify(string secret, string expectedHash)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(expectedHash))
            return false;

        var computed = Hash(secret);
        var normalizedExpected = expectedHash.Trim().ToLowerInvariant();

        if (computed.Length != normalizedExpected.Length)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computed),
            Encoding.UTF8.GetBytes(normalizedExpected));
    }
}

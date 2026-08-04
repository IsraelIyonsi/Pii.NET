using System.Security.Cryptography;
using System.Text;

namespace PiiNet.Internal;

/// <summary>
/// Correlation-preserving pseudonymization: lowercase SHA-256 hex of (salt + value),
/// optionally truncated. The same value and salt always produce the same token.
/// </summary>
internal static class Hasher
{
    internal static string Hash(string value, RedactionOptions options)
    {
        var payload = options.HashSalt is null ? value : options.HashSalt + value;
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        var hex = Convert.ToHexString(digest).ToLowerInvariant();
        return options.HashLength >= hex.Length ? hex : hex[..options.HashLength];
    }
}

using System.Security.Cryptography;

namespace PiiNet.Internal;

/// <summary>
/// The per-call vault token nonce: six lowercase hex characters from a cryptographic source,
/// so text that arrives already containing token-shaped strings like <c>&lt;CARD:1&gt;</c>
/// (accidentally or planted) can never collide with the tokens a redaction call generates.
/// Vault tokens are therefore deliberately not deterministic.
/// </summary>
internal static class VaultNonce
{
    private const int NonceBytes = 3;
    internal const int NonceHexLength = NonceBytes * 2;

    internal static string Create()
    {
        Span<byte> bytes = stackalloc byte[NonceBytes];
        RandomNumberGenerator.Fill(bytes);
        return HexFormat.ToLowerHex(bytes, NonceHexLength);
    }
}

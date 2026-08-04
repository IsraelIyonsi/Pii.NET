namespace PiiNet;

/// <summary>
/// The reversible side of <see cref="RedactionMode.Vault"/> redaction: a map from each
/// <c>&lt;TYPE:n:nonce&gt;</c> token to the original value it replaced.
/// </summary>
/// <remarks>
/// <para>
/// The nonce is six lowercase hex characters drawn from a cryptographic source once per
/// redaction call, so input that already contains token-shaped text such as
/// <c>&lt;CARD:1&gt;</c> can never collide with generated tokens; <see cref="Restore"/>
/// replaces exact nonce-bearing tokens only and leaves such literals untouched.
/// </para>
/// <para>
/// The vault lives in memory only and is never persisted by this library. It contains the
/// original PII in clear text: whoever holds the vault can undo the redaction, so treat it
/// with the same care as the unredacted input. Persistence, encryption, and retention are
/// deliberately the caller's responsibility.
/// </para>
/// </remarks>
public sealed class PiiVault
{
    private readonly Dictionary<string, string> _entries;

    internal PiiVault(Dictionary<string, string> entries)
    {
        _entries = entries;
    }

    /// <summary>The token-to-original entries, in match order.</summary>
    public IReadOnlyDictionary<string, string> Entries => _entries;

    /// <summary>The number of vaulted values.</summary>
    public int Count => _entries.Count;

    /// <summary>Replaces every vault token in <paramref name="text"/> with its original value.</summary>
    /// <param name="text">Text containing vault tokens, typically the redacted output or a derivative of it.</param>
    /// <returns>The text with all tokens restored; restoring the redacted text round-trips to the original input.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    public string Restore(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var restored = text;
        foreach (var (token, original) in _entries)
        {
            restored = restored.Replace(token, original, StringComparison.Ordinal);
        }

        return restored;
    }
}

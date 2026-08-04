namespace PiiNet;

/// <summary>How detected PII is rewritten in the output text.</summary>
public enum RedactionMode
{
    /// <summary>
    /// Type-aware masking that preserves the original length and separators: cards keep the
    /// first six and last four digits (PCI DSS 3.4 style, configurable to full), phones keep
    /// the country code and last two digits, SSNs keep the last four.
    /// </summary>
    Mask,

    /// <summary>
    /// Stable typed tokens such as <c>&lt;CARD:visa:4242&gt;</c>, <c>&lt;EMAIL&gt;</c>,
    /// <c>&lt;IBAN:GB&gt;</c>. The token shapes are documented and stable across versions.
    /// </summary>
    Placeholder,

    /// <summary>
    /// SHA-256 hex of the matched value (optionally salted and truncated): the same value
    /// always produces the same token, so correlation survives pseudonymization.
    /// </summary>
    Hash,

    /// <summary>
    /// Reversible tokenization: matches become <c>&lt;TYPE:n:nonce&gt;</c> tokens and the
    /// returned <see cref="PiiVault"/> maps each token back to the original for later
    /// restoration. The six-hex-character nonce is generated per call from a cryptographic
    /// source, so token-shaped text already present in the input (accidental or planted)
    /// never collides with generated tokens; vault tokens are therefore not deterministic.
    /// </summary>
    Vault,
}

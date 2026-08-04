namespace PiiNet;

/// <summary>How strongly the evidence supports a match.</summary>
public enum PiiConfidence
{
    /// <summary>
    /// Structurally plausible but not checksum-proven: context-gated identifiers,
    /// formatted phone variants, pragmatic IPv6, bearer tokens.
    /// </summary>
    Medium,

    /// <summary>
    /// Checksum-validated (Luhn, mod-97) or a highly distinctive structure
    /// (E.164 phone, decoded JWT header, provider-prefixed API key).
    /// </summary>
    High,
}

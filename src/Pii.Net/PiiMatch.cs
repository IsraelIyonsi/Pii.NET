namespace PiiNet;

/// <summary>A single piece of PII found in the scanned text.</summary>
public sealed class PiiMatch
{
    /// <summary>Creates a match. Custom <see cref="IPiiRecognizer"/> implementations use this constructor.</summary>
    /// <param name="type">The category of the detected PII.</param>
    /// <param name="start">Zero-based UTF-16 offset of the match in the scanned text.</param>
    /// <param name="length">Length of the match in UTF-16 code units; must be positive.</param>
    /// <param name="value">The matched text exactly as it appears in the input.</param>
    /// <param name="confidence">How strongly the evidence supports the match.</param>
    /// <param name="metadata">Type-specific detail; see <see cref="Metadata"/>.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="value"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="start"/> is negative or <paramref name="length"/> is not positive.</exception>
    /// <exception cref="ArgumentException">When the value length does not equal <paramref name="length"/>.</exception>
    public PiiMatch(PiiType type, int start, int length, string value, PiiConfidence confidence, string? metadata = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(start);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        if (value.Length != length)
        {
            throw new ArgumentException("The value must have exactly the match length.", nameof(value));
        }

        Type = type;
        Start = start;
        Length = length;
        Value = value;
        Confidence = confidence;
        Metadata = metadata;
    }

    /// <summary>The category of the detected PII.</summary>
    public PiiType Type { get; }

    /// <summary>Zero-based UTF-16 offset of the match in the scanned text.</summary>
    public int Start { get; }

    /// <summary>Length of the match in UTF-16 code units.</summary>
    public int Length { get; }

    /// <summary>Exclusive end offset: <see cref="Start"/> + <see cref="Length"/>.</summary>
    public int End => Start + Length;

    /// <summary>The matched text exactly as it appears in the input.</summary>
    public string Value { get; }

    /// <summary>How strongly the evidence supports the match.</summary>
    public PiiConfidence Confidence { get; }

    /// <summary>
    /// Type-specific detail: the card network (<c>visa</c>, <c>verve</c>, ...), the IBAN country code
    /// (<c>GB</c>), the IP version (<c>v4</c>/<c>v6</c>), the secret provenance (<c>jwt</c>,
    /// <c>aws-access-key-id</c>, ...), or the phone form (<c>e164</c>/<c>formatted</c>). Null when not applicable.
    /// </summary>
    public string? Metadata { get; }
}

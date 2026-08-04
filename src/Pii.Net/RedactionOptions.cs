namespace PiiNet;

/// <summary>Options controlling <see cref="PiiRedactor"/>. The defaults mask everything with every recognizer.</summary>
public sealed class RedactionOptions
{
    /// <summary>The smallest allowed <see cref="HashLength"/>.</summary>
    public const int MinHashLength = 8;

    /// <summary>The largest allowed <see cref="HashLength"/>: a full SHA-256 hex digest.</summary>
    public const int MaxHashLength = 64;

    internal static readonly RedactionOptions Default = new();

    private readonly int _hashLength = MaxHashLength;

    /// <summary>How detected PII is rewritten. Defaults to <see cref="RedactionMode.Mask"/>.</summary>
    public RedactionMode Mode { get; init; } = RedactionMode.Mask;

    /// <summary>
    /// The recognizer names to scan with (see <see cref="RecognizerNames"/>), or null for all.
    /// An empty set or an unknown name throws when redacting: a silently empty scan is the
    /// worst possible failure for a redaction library.
    /// </summary>
    public IReadOnlyList<string>? Recognizers { get; init; }

    /// <summary>
    /// In mask mode, keep the first six and last four card digits (PCI DSS 3.4 style).
    /// Set false to mask every digit. Defaults to true.
    /// </summary>
    public bool MaskCardKeepFirstSixLastFour { get; init; } = true;

    /// <summary>
    /// In mask mode, keep the email domain and mask only the local part.
    /// Defaults to false: the whole address is masked.
    /// </summary>
    public bool MaskEmailKeepDomain { get; init; }

    /// <summary>
    /// In hash mode, a salt prepended to the value before hashing. Without a salt, common
    /// values can be reversed by hashing guesses; supply one for anything security-relevant.
    /// </summary>
    public string? HashSalt { get; init; }

    /// <summary>
    /// In hash mode, the number of hex characters kept from the SHA-256 digest,
    /// between <see cref="MinHashLength"/> and <see cref="MaxHashLength"/>. Defaults to 64.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">When set outside the allowed range.</exception>
    public int HashLength
    {
        get => _hashLength;
        init
        {
            if (value is < MinHashLength or > MaxHashLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value), value, $"HashLength must be between {MinHashLength} and {MaxHashLength}.");
            }

            _hashLength = value;
        }
    }
}

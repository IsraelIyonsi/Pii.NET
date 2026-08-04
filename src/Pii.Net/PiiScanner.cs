using PiiNet.Internal;

namespace PiiNet;

/// <summary>
/// Composes recognizers and scans text for PII. Overlapping matches are resolved
/// longest-wins-then-leftmost (ties then go to the higher confidence, then to the
/// earlier-registered recognizer), so a card number inside an email address is reported once,
/// as the email. Instances are immutable and thread-safe.
/// </summary>
public sealed class PiiScanner
{
    private readonly IPiiRecognizer[] _recognizers;

    /// <summary>Creates a scanner with every built-in recognizer.</summary>
    public PiiScanner()
    {
        _recognizers = RecognizerRegistry.ResolveAll();
        Recognizers = _recognizers;
    }

    /// <summary>Creates a scanner with a subset of the built-in recognizers.</summary>
    /// <param name="recognizerNames">Names from <see cref="RecognizerNames"/>.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="recognizerNames"/> is null.</exception>
    /// <exception cref="ArgumentException">When the set is empty or contains an unknown or null name.</exception>
    public PiiScanner(params string[] recognizerNames)
    {
        ArgumentNullException.ThrowIfNull(recognizerNames);
        _recognizers = RecognizerRegistry.Resolve(recognizerNames);
        Recognizers = _recognizers;
    }

    /// <summary>Creates a scanner from recognizer instances, built-in or custom.</summary>
    /// <param name="recognizers">The recognizers to compose, in priority order for tie-breaking.</param>
    /// <exception cref="ArgumentNullException">When <paramref name="recognizers"/> is null.</exception>
    /// <exception cref="ArgumentException">When the set is empty or contains a null element.</exception>
    public PiiScanner(IEnumerable<IPiiRecognizer> recognizers)
    {
        ArgumentNullException.ThrowIfNull(recognizers);
        _recognizers = recognizers.ToArray();
        if (_recognizers.Length == 0)
        {
            throw new ArgumentException(
                "At least one recognizer is required; an empty recognizer set would silently scan nothing.",
                nameof(recognizers));
        }

        if (_recognizers.Any(static recognizer => recognizer is null))
        {
            throw new ArgumentException("Recognizers must not contain null elements.", nameof(recognizers));
        }

        Recognizers = _recognizers;
    }

    /// <summary>The composed recognizers, in registration order.</summary>
    public IReadOnlyList<IPiiRecognizer> Recognizers { get; }

    /// <summary>Scans <paramref name="text"/> and returns the resolved matches ordered by position.</summary>
    /// <param name="text">The text to scan.</param>
    /// <returns>Non-overlapping matches sorted by <see cref="PiiMatch.Start"/>; empty when nothing was found.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    public IReadOnlyList<PiiMatch> Scan(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return [];
        }

        var candidates = new List<(PiiMatch Match, int RecognizerIndex)>();
        for (var i = 0; i < _recognizers.Length; i++)
        {
            foreach (var match in _recognizers[i].Detect(text))
            {
                candidates.Add((match, i));
            }
        }

        return MatchResolver.Resolve(candidates);
    }

    /// <summary>Scans without throwing: null input or a faulty custom recognizer yields false.</summary>
    /// <param name="text">The text to scan; may be null.</param>
    /// <param name="matches">The resolved matches when successful; empty otherwise.</param>
    /// <returns>True when the scan completed.</returns>
    public bool TryScan(string? text, out IReadOnlyList<PiiMatch> matches)
    {
        matches = [];
        if (text is null)
        {
            return false;
        }

        try
        {
            matches = Scan(text);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

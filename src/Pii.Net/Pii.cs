namespace PiiNet;

/// <summary>
/// One-line convenience entry points with safe defaults: every recognizer enabled, mask mode.
/// <c>Pii.Redact(userMessage).Text</c> is the string to send outside your perimeter.
/// </summary>
public static class Pii
{
    private static readonly PiiScanner DefaultScanner = new();

    /// <summary>Scans <paramref name="text"/> with every built-in recognizer.</summary>
    /// <param name="text">The text to scan.</param>
    /// <returns>Non-overlapping matches sorted by position; empty when nothing was found.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    public static IReadOnlyList<PiiMatch> Scan(string text) => DefaultScanner.Scan(text);

    /// <summary>Scans with every built-in recognizer without throwing.</summary>
    /// <param name="text">The text to scan; may be null.</param>
    /// <param name="matches">The matches when successful; empty otherwise.</param>
    /// <returns>True when the scan completed.</returns>
    public static bool TryScan(string? text, out IReadOnlyList<PiiMatch> matches) =>
        DefaultScanner.TryScan(text, out matches);

    /// <summary>Redacts <paramref name="text"/> with safe defaults: every recognizer, mask mode.</summary>
    /// <param name="text">The text to redact.</param>
    /// <returns>The redacted text and the matches.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    public static RedactionResult Redact(string text) => PiiRedactor.Redact(text);

    /// <summary>Redacts with safe defaults without throwing.</summary>
    /// <param name="text">The text to redact; may be null.</param>
    /// <param name="result">The redaction result when successful; null otherwise.</param>
    /// <returns>True when redaction completed.</returns>
    public static bool TryRedact(string? text, out RedactionResult? result) => PiiRedactor.TryRedact(text, out result);
}

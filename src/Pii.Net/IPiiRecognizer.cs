namespace PiiNet;

/// <summary>
/// Detects one category of PII in plain text. Implementations must be deterministic,
/// thread-safe, and side-effect free; <see cref="PiiScanner"/> composes them and resolves overlaps.
/// </summary>
public interface IPiiRecognizer
{
    /// <summary>The stable configuration name of this recognizer (see <see cref="RecognizerNames"/> for the built-ins).</summary>
    string Name { get; }

    /// <summary>Finds every occurrence of this recognizer's PII category in <paramref name="text"/>.</summary>
    /// <param name="text">The text to scan; never null when called through <see cref="PiiScanner"/>.</param>
    /// <returns>The matches in any order; an empty list when nothing was found.</returns>
    IReadOnlyList<PiiMatch> Detect(string text);
}

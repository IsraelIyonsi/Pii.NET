using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// Detection for fixed-length national identifiers that have no checksum (Nigerian NIN and BVN):
/// a contiguous digit run of the exact length, gated on a nearby context keyword to control
/// false positives. Without the keyword the digits never match.
/// </summary>
internal sealed class ContextGatedNumberRecognizer : IPiiRecognizer
{
    internal const int NigerianIdentifierLength = 11;

    private readonly PiiType _type;
    private readonly int _digitLength;
    private readonly string[] _keywords;

    internal ContextGatedNumberRecognizer(string name, PiiType type, int digitLength, string[] keywords)
    {
        Name = name;
        _type = type;
        _digitLength = digitLength;
        _keywords = keywords;
    }

    public string Name { get; }

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        var i = 0;
        while (i < text.Length)
        {
            if (!char.IsAsciiDigit(text[i]) || (i > 0 && char.IsLetterOrDigit(text[i - 1])))
            {
                i++;
                continue;
            }

            var end = i;
            while (end < text.Length && char.IsAsciiDigit(text[end]))
            {
                end++;
            }

            var runLength = end - i;
            var boundedByWordChar = end < text.Length && char.IsLetterOrDigit(text[end]);
            if (runLength == _digitLength
                && !boundedByWordChar
                && ContextGate.HasKeyword(text, i, runLength, _keywords))
            {
                matches ??= [];
                matches.Add(new PiiMatch(_type, i, runLength, text[i..end], PiiConfidence.Medium));
            }

            i = end + 1;
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }
}

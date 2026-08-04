using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// Payment card detection: 13 to 19 digits validated with the Luhn checksum. Digit groups may
/// be joined by a single dash or by short whitespace bridges (space, tab, CR, LF, up to two
/// characters), so double-spaced and line-wrapped card numbers pasted from emails still
/// redact instead of leaking. A digit run of any other total length never matches, so a card
/// embedded in a longer reference number is not reported; the flip side, pinned by tests, is
/// that two card numbers separated by a single space merge into one over-long run and are
/// both dropped. Network identification covers Visa, Mastercard, Amex, Verve, Discover, and
/// JCB; a Luhn-valid number outside the known network tables is reported at medium confidence.
/// </summary>
internal sealed class CardRecognizer : IPiiRecognizer
{
    internal const int MinDigits = 13;
    internal const int MaxDigits = 19;
    private const int MaxWhitespaceBridge = 2;

    public string Name => RecognizerNames.Card;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        var i = 0;
        while (i < text.Length)
        {
            if (!char.IsAsciiDigit(text[i]))
            {
                i++;
                continue;
            }

            if (i > 0 && char.IsLetterOrDigit(text[i - 1]))
            {
                while (i < text.Length && char.IsAsciiDigit(text[i]))
                {
                    i++;
                }

                continue;
            }

            var end = ParseRun(text, i, out var digits, out var digitCount);
            var boundedByWordChar = end < text.Length && char.IsLetterOrDigit(text[end]);
            if (!boundedByWordChar
                && digitCount >= MinDigits
                && digitCount <= MaxDigits
                && Luhn.IsValid(digits))
            {
                var network = CardNetworks.Identify(digits);
                var confidence = network is null ? PiiConfidence.Medium : PiiConfidence.High;
                matches ??= [];
                matches.Add(new PiiMatch(PiiType.PaymentCard, i, end - i, text[i..end], confidence, network));
            }

            i = Math.Max(end, i + 1);
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    private static int ParseRun(string text, int start, out ReadOnlySpan<char> digits, out int digitCount)
    {
        Span<char> buffer = stackalloc char[MaxDigits];
        digitCount = 0;
        var j = start;
        var end = start;
        while (j < text.Length)
        {
            var ch = text[j];
            if (char.IsAsciiDigit(ch))
            {
                if (digitCount < MaxDigits)
                {
                    buffer[digitCount] = ch;
                }

                digitCount++;
                j++;
                end = j;
            }
            else if (ch == '-' && j + 1 < text.Length && char.IsAsciiDigit(text[j + 1]))
            {
                j++;
            }
            else if (IsBridgeableWhitespace(ch))
            {
                var bridged = 0;
                while (j + bridged < text.Length
                    && bridged < MaxWhitespaceBridge
                    && IsBridgeableWhitespace(text[j + bridged]))
                {
                    bridged++;
                }

                if (j + bridged >= text.Length || !char.IsAsciiDigit(text[j + bridged]))
                {
                    break;
                }

                j += bridged;
            }
            else
            {
                break;
            }
        }

        digits = new string(buffer[..Math.Min(digitCount, MaxDigits)]).AsSpan();
        return end;
    }

    private static bool IsBridgeableWhitespace(char ch) => ch is ' ' or '\t' or '\r' or '\n';
}

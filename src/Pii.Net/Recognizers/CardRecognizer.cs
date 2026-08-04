using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// Payment card detection: 13 to 19 digits, optionally grouped with single spaces or dashes,
/// validated with the Luhn checksum. A digit run of any other length never matches, so a card
/// number embedded in a longer reference number is not reported. Network identification covers
/// Visa, Mastercard, Amex, Verve, Discover, and JCB; a Luhn-valid number outside the known
/// network tables is still reported at medium confidence.
/// </summary>
internal sealed class CardRecognizer : IPiiRecognizer
{
    internal const int MinDigits = 13;
    internal const int MaxDigits = 19;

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

            var end = ParseRun(text, i, out var digits);
            var boundedByWordChar = end < text.Length && char.IsLetterOrDigit(text[end]);
            if (!boundedByWordChar
                && digits.Length is >= MinDigits and <= MaxDigits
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

    private static int ParseRun(string text, int start, out ReadOnlySpan<char> digits)
    {
        Span<char> buffer = stackalloc char[MaxDigits + 1];
        var digitCount = 0;
        var j = start;
        var end = start;
        while (j < text.Length)
        {
            var ch = text[j];
            if (char.IsAsciiDigit(ch))
            {
                if (digitCount < buffer.Length)
                {
                    buffer[digitCount] = ch;
                }

                digitCount++;
                j++;
                end = j;
            }
            else if (ch is ' ' or '-' && j + 1 < text.Length && char.IsAsciiDigit(text[j + 1]))
            {
                j++;
            }
            else
            {
                break;
            }
        }

        digits = new string(buffer[..Math.Min(digitCount, buffer.Length)]).AsSpan();
        return end;
    }
}

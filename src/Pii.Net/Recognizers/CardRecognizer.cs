using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// Payment card detection: 13 to 19 digits validated with the Luhn checksum. Digit groups may
/// be joined by a single dash or by short whitespace bridges (space, tab, CR, LF, up to two
/// characters), so double-spaced and line-wrapped card numbers pasted from emails still
/// redact instead of leaking. A whole bridged run is reported when its total length is a valid
/// card length and it passes Luhn. When it is not (a card followed by an amount, reference, or
/// CVV column, or two cards side by side), the run is not dropped wholesale: card-length
/// Luhn-valid windows aligned to the whitespace or dash boundaries are extracted so the real
/// card still redacts while the trailing noise is left intact. Sub-windowing never splits a
/// single contiguous digit run, so a long reference number that merely happens to contain a
/// Luhn-valid window is not misreported. Network identification covers Visa, Mastercard, Amex,
/// Verve, Discover, and JCB; a Luhn-valid number outside the known network tables is reported
/// at medium confidence.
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
        var groups = new List<(int Start, int End)>();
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

            var end = ParseRun(text, i, groups, out var totalDigits);
            var boundedByWordChar = end < text.Length && char.IsLetterOrDigit(text[end]);
            if (!boundedByWordChar)
            {
                AppendCards(text, groups, totalDigits, ref matches);
            }

            i = Math.Max(end, i + 1);
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    private static void AppendCards(
        string text, List<(int Start, int End)> groups, int totalDigits, ref List<PiiMatch>? matches)
    {
        if (groups.Count == 0)
        {
            return;
        }

        if (totalDigits is >= MinDigits and <= MaxDigits && LuhnValid(text, groups[0].Start, groups[^1].End))
        {
            AddMatch(text, groups[0].Start, groups[^1].End, ref matches);
            return;
        }

        // The run as a whole is not a card. Extract card-length Luhn-valid windows aligned to the
        // group boundaries, preferring the longest window from each start so a card that spans
        // several groups still redacts. A single contiguous group is never split, so a long
        // digit run that only happens to contain a Luhn-valid window is not misreported.
        var startGroup = 0;
        while (startGroup < groups.Count)
        {
            var matchedEndGroup = -1;
            var windowDigits = 0;
            for (var endGroup = startGroup; endGroup < groups.Count; endGroup++)
            {
                windowDigits += groups[endGroup].End - groups[endGroup].Start;
                if (windowDigits > MaxDigits)
                {
                    break;
                }

                if (windowDigits >= MinDigits
                    && LuhnValid(text, groups[startGroup].Start, groups[endGroup].End))
                {
                    matchedEndGroup = endGroup;
                }
            }

            if (matchedEndGroup >= 0)
            {
                AddMatch(text, groups[startGroup].Start, groups[matchedEndGroup].End, ref matches);
                startGroup = matchedEndGroup + 1;
            }
            else
            {
                startGroup++;
            }
        }
    }

    private static void AddMatch(string text, int start, int end, ref List<PiiMatch>? matches)
    {
        Span<char> buffer = stackalloc char[MaxDigits];
        var network = CardNetworks.Identify(CopyDigits(text, start, end, buffer));
        var confidence = network is null ? PiiConfidence.Medium : PiiConfidence.High;
        matches ??= [];
        matches.Add(new PiiMatch(
            PiiType.PaymentCard, start, end - start, text[start..end], confidence, network));
    }

    private static bool LuhnValid(string text, int start, int end)
    {
        Span<char> buffer = stackalloc char[MaxDigits];
        return Luhn.IsValid(CopyDigits(text, start, end, buffer));
    }

    private static ReadOnlySpan<char> CopyDigits(string text, int start, int end, Span<char> buffer)
    {
        var count = 0;
        for (var i = start; i < end && count < buffer.Length; i++)
        {
            if (char.IsAsciiDigit(text[i]))
            {
                buffer[count++] = text[i];
            }
        }

        return buffer[..count];
    }

    private static int ParseRun(string text, int start, List<(int Start, int End)> groups, out int totalDigits)
    {
        groups.Clear();
        totalDigits = 0;
        var groupStart = start;
        var j = start;
        var end = start;
        while (j < text.Length)
        {
            var ch = text[j];
            if (char.IsAsciiDigit(ch))
            {
                totalDigits++;
                j++;
                end = j;
            }
            else if (ch == '-' && j + 1 < text.Length && char.IsAsciiDigit(text[j + 1]))
            {
                CloseGroup(groups, groupStart, end);
                j++;
                groupStart = j;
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

                CloseGroup(groups, groupStart, end);
                j += bridged;
                groupStart = j;
            }
            else
            {
                break;
            }
        }

        CloseGroup(groups, groupStart, end);
        return end;
    }

    private static void CloseGroup(List<(int Start, int End)> groups, int start, int end)
    {
        if (end > start)
        {
            groups.Add((start, end));
        }
    }

    private static bool IsBridgeableWhitespace(char ch) => ch is ' ' or '\t' or '\r' or '\n';
}

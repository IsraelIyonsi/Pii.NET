namespace PiiNet.Recognizers;

/// <summary>
/// Phone number detection: E.164 (<c>+2347032050662</c>) and common formatted variants with
/// spaces, dashes, and parentheses. Bare unformatted digit runs are deliberately not matched
/// (they are usually invoice or reference numbers); a candidate needs a leading <c>+</c> or at
/// least one separator, 8 to 15 digits in total, and dash-separated date shapes
/// (12-05-1990, 1990-05-12) and the US SSN shape (AAA-GG-SSSS) are rejected.
/// </summary>
internal sealed class PhoneRecognizer : IPiiRecognizer
{
    internal const int MinDigits = 8;
    internal const int MaxDigits = 15;
    private const int CountryCodeMaxDigits = 3;
    private const string E164Metadata = "e164";
    private const string FormattedMetadata = "formatted";

    public string Name => RecognizerNames.Phone;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        var i = 0;
        while (i < text.Length)
        {
            var ch = text[i];
            var startsCandidate = ch == '+'
                || char.IsAsciiDigit(ch)
                || (ch == '(' && i + 1 < text.Length && char.IsAsciiDigit(text[i + 1]));
            if (!startsCandidate)
            {
                i++;
                continue;
            }

            if (i > 0 && char.IsLetterOrDigit(text[i - 1]))
            {
                i = Math.Max(SkipDigitCluster(text, i), i + 1);
                continue;
            }

            var end = ParseCandidate(text, i, out var digitCount, out var hasPlus, out var hasSeparator, out var balanced);
            var valid = balanced
                && digitCount is >= MinDigits and <= MaxDigits
                && (hasPlus || hasSeparator)
                && (end >= text.Length || !char.IsLetterOrDigit(text[end]))
                && !LooksLikeDateOrSsn(text.AsSpan(i, end - i));

            if (valid)
            {
                matches ??= [];
                var value = text[i..end];
                var confidence = hasPlus ? PiiConfidence.High : PiiConfidence.Medium;
                var metadata = hasPlus && !hasSeparator ? E164Metadata : FormattedMetadata;
                matches.Add(new PiiMatch(PiiType.Phone, i, end - i, value, confidence, metadata));
            }

            i = Math.Max(end, i + 1);
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    private static int ParseCandidate(
        string text, int start, out int digitCount, out bool hasPlus, out bool hasSeparator, out bool balanced)
    {
        digitCount = 0;
        hasSeparator = false;
        var open = false;
        var j = start;
        hasPlus = text[j] == '+';
        if (hasPlus)
        {
            j++;
        }

        var end = j;
        while (j < text.Length)
        {
            var ch = text[j];
            if (char.IsAsciiDigit(ch))
            {
                digitCount++;
                j++;
                end = j;
            }
            else if (ch == '(' && !open && j + 1 < text.Length && char.IsAsciiDigit(text[j + 1]))
            {
                open = true;
                j++;
            }
            else if (ch == ')' && open)
            {
                open = false;
                hasSeparator = true;
                j++;
                end = j;
            }
            else if (ch is ' ' or '-'
                && j + 1 < text.Length
                && (char.IsAsciiDigit(text[j + 1]) || (text[j + 1] == '(' && !open)))
            {
                hasSeparator = true;
                j++;
            }
            else
            {
                break;
            }
        }

        balanced = !open;
        return end;
    }

    private static int SkipDigitCluster(string text, int index)
    {
        if (index < text.Length && text[index] == '+')
        {
            index++;
        }

        while (index < text.Length && char.IsAsciiDigit(text[index]))
        {
            index++;
        }

        return index;
    }

    private static bool LooksLikeDateOrSsn(ReadOnlySpan<char> candidate)
    {
        Span<int> partLengths = stackalloc int[3];
        var part = 0;
        var lengthOfPart = 0;
        foreach (var ch in candidate)
        {
            if (char.IsAsciiDigit(ch))
            {
                lengthOfPart++;
            }
            else if (ch == '-')
            {
                if (part >= 2)
                {
                    return false;
                }

                partLengths[part++] = lengthOfPart;
                lengthOfPart = 0;
            }
            else
            {
                return false;
            }
        }

        if (part != 2)
        {
            return false;
        }

        partLengths[2] = lengthOfPart;
        var dayMonthYear = partLengths[0] <= 2 && partLengths[1] <= 2 && lengthOfPart is 2 or 4;
        var isoOrder = partLengths[0] == 4 && partLengths[1] == 2 && lengthOfPart == 2;
        var ssnShape = partLengths[0] == 3 && partLengths[1] == 2 && lengthOfPart == 4;
        return dayMonthYear || isoOrder || ssnShape;
    }
}

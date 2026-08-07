using System.Text.RegularExpressions;

namespace PiiNet.Recognizers;

/// <summary>
/// US Social Security number detection in the dashed AAA-GG-SSSS form, with the ranges the
/// SSA never issues rejected: area 000, 666, or 900-999; group 00; serial 0000. SSNs have no
/// checksum, so confidence is medium.
/// </summary>
internal sealed partial class SsnRecognizer : IPiiRecognizer
{
    private const int InvalidAreaZero = 0;
    private const int InvalidArea666 = 666;
    private const int InvalidAreaRangeStart = 900;
    private const int InvalidGroup = 0;
    private const int InvalidSerial = 0;

    public string Name => RecognizerNames.Ssn;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        foreach (Match match in Pattern().Matches(text))
        {
            var area = int.Parse(match.Groups[1].ValueSpan, System.Globalization.CultureInfo.InvariantCulture);
            var group = int.Parse(match.Groups[2].ValueSpan, System.Globalization.CultureInfo.InvariantCulture);
            var serial = int.Parse(match.Groups[3].ValueSpan, System.Globalization.CultureInfo.InvariantCulture);
            if (area is InvalidAreaZero or InvalidArea666 || area >= InvalidAreaRangeStart
                || group == InvalidGroup
                || serial == InvalidSerial)
            {
                continue;
            }

            matches ??= [];
            matches.Add(new PiiMatch(PiiType.Ssn, match.Index, match.Length, match.Value, PiiConfidence.Medium));
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    [GeneratedRegex(
        @"(?<![0-9\-])([0-9]{3})-([0-9]{2})-([0-9]{4})(?![0-9\-])",
        RegexOptions.None,
        Internal.RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex Pattern();
}

using System.Text.RegularExpressions;

namespace PiiNet.Recognizers;

/// <summary>
/// MAC address detection: six two-digit hex groups joined by a uniform separator,
/// colon or dash, with hex-run boundary guards so fragments of longer identifiers never match.
/// </summary>
internal sealed partial class MacAddressRecognizer : IPiiRecognizer
{
    public string Name => RecognizerNames.Mac;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        foreach (Match match in Pattern().Matches(text))
        {
            matches ??= [];
            matches.Add(new PiiMatch(PiiType.MacAddress, match.Index, match.Length, match.Value, PiiConfidence.High));
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    [GeneratedRegex(
        @"(?<![0-9A-Fa-f])(?<![0-9A-Fa-f][:\-])[0-9A-Fa-f]{2}([:\-])(?:[0-9A-Fa-f]{2}\1){4}[0-9A-Fa-f]{2}(?![0-9A-Fa-f])(?![:\-][0-9A-Fa-f])",
        RegexOptions.None,
        Internal.RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex Pattern();
}

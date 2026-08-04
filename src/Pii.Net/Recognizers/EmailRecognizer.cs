using System.Text.RegularExpressions;

namespace PiiNet.Recognizers;

/// <summary>
/// RFC-pragmatic email detection: a common-subset local part, at least one domain label,
/// and an alphabetic top-level domain of two or more letters.
/// </summary>
internal sealed partial class EmailRecognizer : IPiiRecognizer
{
    public string Name => RecognizerNames.Email;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        foreach (Match match in Pattern().Matches(text))
        {
            matches ??= [];
            matches.Add(new PiiMatch(PiiType.Email, match.Index, match.Length, match.Value, PiiConfidence.High));
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    [GeneratedRegex(@"(?<![A-Za-z0-9_%+\-@])[A-Za-z0-9_][A-Za-z0-9_.%+\-]*@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}(?![A-Za-z0-9\-])")]
    private static partial Regex Pattern();
}

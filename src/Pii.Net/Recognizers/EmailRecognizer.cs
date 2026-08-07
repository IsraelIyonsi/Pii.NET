using System.Text.RegularExpressions;

namespace PiiNet.Recognizers;

/// <summary>
/// RFC-pragmatic email detection: a common-subset local part bounded at the RFC 5321 limit of
/// 64 characters (the bound also keeps backtracking linear on hostile dotted digit runs), at
/// least one domain label, an alphabetic top-level domain, and a 255-character domain cap.
/// </summary>
internal sealed partial class EmailRecognizer : IPiiRecognizer
{
    internal const int MaxLocalPartLength = 64;
    internal const int MaxDomainLength = 255;

    public string Name => RecognizerNames.Email;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        foreach (Match match in Pattern().Matches(text))
        {
            var domainLength = match.Length - match.Value.IndexOf('@') - 1;
            if (domainLength > MaxDomainLength)
            {
                continue;
            }

            matches ??= [];
            matches.Add(new PiiMatch(PiiType.Email, match.Index, match.Length, match.Value, PiiConfidence.High));
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    [GeneratedRegex(
        @"(?<![A-Za-z0-9_%+\-@])[A-Za-z0-9_][A-Za-z0-9_.%+\-]{0,63}@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}(?![A-Za-z0-9\-])",
        RegexOptions.None,
        Internal.RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex Pattern();
}

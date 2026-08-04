using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace PiiNet.Recognizers;

/// <summary>
/// IP address detection. IPv4 is matched with per-octet range validation (0-255, no leading
/// zeros) and version-string guards, so <c>1.2.3.4.5</c> never matches. IPv6 is pragmatic:
/// colon-hex candidates are verified with the framework parser, so times and MAC addresses
/// never slip through, but unusual textual forms may be missed.
/// </summary>
internal sealed partial class IpAddressRecognizer : IPiiRecognizer
{
    private const string V4Metadata = "v4";
    private const string V6Metadata = "v6";

    public string Name => RecognizerNames.Ip;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;

        foreach (Match match in V6Candidate().Matches(text))
        {
            var length = match.Length;
            while (length > 0 && match.ValueSpan[length - 1] == '.')
            {
                length--;
            }

            if (length == 0)
            {
                continue;
            }

            var candidate = match.Value[..length];
            if (IPAddress.TryParse(candidate, out var parsed)
                && parsed.AddressFamily == AddressFamily.InterNetworkV6)
            {
                matches ??= [];
                matches.Add(new PiiMatch(
                    PiiType.IpAddress, match.Index, length, candidate, PiiConfidence.Medium, V6Metadata));
            }
        }

        var v6Count = matches?.Count ?? 0;
        foreach (Match match in V4Pattern().Matches(text))
        {
            if (OverlapsAnyV6(matches, v6Count, match.Index, match.Length))
            {
                continue;
            }

            matches ??= [];
            matches.Add(new PiiMatch(
                PiiType.IpAddress, match.Index, match.Length, match.Value, PiiConfidence.High, V4Metadata));
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    private static bool OverlapsAnyV6(List<PiiMatch>? matches, int v6Count, int start, int length)
    {
        if (matches is null)
        {
            return false;
        }

        var end = start + length;
        for (var i = 0; i < v6Count; i++)
        {
            if (start < matches[i].End && matches[i].Start < end)
            {
                return true;
            }
        }

        return false;
    }

    [GeneratedRegex(@"(?<![0-9])(?<![0-9]\.)(?:(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])\.){3}(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])(?!\.?[0-9])")]
    private static partial Regex V4Pattern();

    [GeneratedRegex(@"(?<![A-Za-z0-9:.])(?:[0-9A-Fa-f]{1,4}:|:){2,}[0-9A-Fa-f:.]*(?![A-Za-z0-9:])")]
    private static partial Regex V6Candidate();
}

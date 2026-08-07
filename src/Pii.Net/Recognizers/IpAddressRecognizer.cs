using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// IP address detection. IPv4 is matched with per-octet range validation (0-255, no leading
/// zeros) and version-string guards, so <c>1.2.3.4.5</c> never matches; a four-part dotted
/// quad is still structurally identical to a version number, so IPv4 is high confidence only
/// when network context (ip, host, server, ...) appears nearby and medium otherwise. IPv6 is
/// pragmatic: colon-hex candidates are found by a single linear scan and verified with the
/// framework parser, so times and MAC addresses never slip through, but unusual textual forms
/// may be missed. The candidate scan is deliberately a hand-scanner rather than a regex: a
/// colon-hex candidate regex is prone to catastrophic backtracking on long colon-hex blobs.
/// </summary>
internal sealed partial class IpAddressRecognizer : IPiiRecognizer
{
    private const string V4Metadata = "v4";
    private const string V6Metadata = "v6";
    private const int MinColonsForV6Candidate = 2;

    private static readonly string[] ContextKeywords =
        ["ip", "ipv4", "ipv6", "address", "addr", "host", "server", "gateway", "dns", "client", "peer"];

    public string Name => RecognizerNames.Ip;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;

        var i = 0;
        while (i < text.Length)
        {
            if (!IsColonHexDotChar(text[i]) || (i > 0 && IsLeftBoundaryBlocker(text[i - 1])))
            {
                i++;
                continue;
            }

            var runEnd = i;
            var colons = 0;
            while (runEnd < text.Length && IsColonHexDotChar(text[runEnd]))
            {
                if (text[runEnd] == ':')
                {
                    colons++;
                }

                runEnd++;
            }

            if (colons >= MinColonsForV6Candidate)
            {
                AppendV6Match(text, i, runEnd, ref matches);
            }

            i = runEnd + 1;
        }

        var v6Count = matches?.Count ?? 0;
        foreach (Match match in V4Pattern().Matches(text))
        {
            if (OverlapsAnyV6(matches, v6Count, match.Index, match.Length))
            {
                continue;
            }

            var confidence = ContextGate.HasKeyword(text, match.Index, match.Length, ContextKeywords)
                ? PiiConfidence.High
                : PiiConfidence.Medium;
            matches ??= [];
            matches.Add(new PiiMatch(
                PiiType.IpAddress, match.Index, match.Length, match.Value, confidence, V4Metadata));
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    private static void AppendV6Match(string text, int start, int runEnd, ref List<PiiMatch>? matches)
    {
        // A run butted directly against non-hex text (only a non-hex letter can terminate a run
        // here) cannot be taken whole: the address then only ends right before a dot, as in
        // "fe80::1.example" -> "fe80::1". Test each dot boundary from the longest prefix down.
        if (runEnd < text.Length && char.IsAsciiLetter(text[runEnd]))
        {
            for (var dot = runEnd - 1; dot > start; dot--)
            {
                if (text[dot] == '.' && TryAddV6(text, start, dot, ref matches))
                {
                    return;
                }
            }

            return;
        }

        // Trailing dots are never part of an address (a sentence-ending "::1." for example).
        var end = runEnd;
        while (end > start && text[end - 1] == '.')
        {
            end--;
        }

        TryAddV6(text, start, end, ref matches);
    }

    private static bool TryAddV6(string text, int start, int end, ref List<PiiMatch>? matches)
    {
        var candidate = text[start..end];
        if (IPAddress.TryParse(candidate, out var parsed)
            && parsed.AddressFamily == AddressFamily.InterNetworkV6)
        {
            matches ??= [];
            matches.Add(new PiiMatch(
                PiiType.IpAddress, start, end - start, candidate, PiiConfidence.Medium, V6Metadata));
            return true;
        }

        return false;
    }

    private static bool IsColonHexDotChar(char ch) =>
        ch == ':' || ch == '.' || char.IsAsciiHexDigit(ch);

    private static bool IsLeftBoundaryBlocker(char ch) =>
        ch == ':' || ch == '.' || char.IsAsciiLetterOrDigit(ch);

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

    [GeneratedRegex(
        @"(?<![0-9])(?<![0-9]\.)(?:(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])\.){3}(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])(?!\.?[0-9])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex V4Pattern();
}

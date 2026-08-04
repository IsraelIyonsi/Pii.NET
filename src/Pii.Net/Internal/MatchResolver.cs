namespace PiiNet.Internal;

/// <summary>
/// Overlap resolution across recognizers: the longest match wins, ties go to the leftmost,
/// then to the higher confidence, then to the earlier-registered recognizer. Acceptance is
/// tracked in a coverage bitmap so resolution stays linear in scanned text size.
/// </summary>
internal static class MatchResolver
{
    internal static IReadOnlyList<PiiMatch> Resolve(List<(PiiMatch Match, int RecognizerIndex)> candidates)
    {
        if (candidates.Count == 0)
        {
            return [];
        }

        candidates.Sort(static (left, right) =>
        {
            var byLength = right.Match.Length.CompareTo(left.Match.Length);
            if (byLength != 0)
            {
                return byLength;
            }

            var byStart = left.Match.Start.CompareTo(right.Match.Start);
            if (byStart != 0)
            {
                return byStart;
            }

            var byConfidence = right.Match.Confidence.CompareTo(left.Match.Confidence);
            if (byConfidence != 0)
            {
                return byConfidence;
            }

            return left.RecognizerIndex.CompareTo(right.RecognizerIndex);
        });

        var coverageLength = 0;
        foreach (var (match, _) in candidates)
        {
            coverageLength = Math.Max(coverageLength, match.End);
        }

        var covered = new bool[coverageLength];
        var accepted = new List<PiiMatch>();
        foreach (var (match, _) in candidates)
        {
            if (!OverlapsCovered(covered, match))
            {
                accepted.Add(match);
                Cover(covered, match);
            }
        }

        accepted.Sort(static (left, right) => left.Start.CompareTo(right.Start));
        return accepted;
    }

    private static bool OverlapsCovered(bool[] covered, PiiMatch match)
    {
        for (var i = match.Start; i < match.End; i++)
        {
            if (covered[i])
            {
                return true;
            }
        }

        return false;
    }

    private static void Cover(bool[] covered, PiiMatch match)
    {
        for (var i = match.Start; i < match.End; i++)
        {
            covered[i] = true;
        }
    }
}

namespace PiiNet.Internal;

/// <summary>
/// Accepts matches in priority rounds while keeping the accepted set sorted and disjoint.
/// Each round's candidates must arrive in ascending position order and be self-disjoint
/// (regex enumeration guarantees both), so the overlap probe is a binary search and the
/// round merge is linear: recognizers stay linear even on match-dense hostile text.
/// </summary>
internal sealed class DisjointMatchAccumulator
{
    private List<PiiMatch> _accepted = [];
    private List<PiiMatch> _round = [];

    internal bool OverlapsAccepted(int start, int end)
    {
        var low = 0;
        var high = _accepted.Count - 1;
        var candidate = -1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (_accepted[middle].Start < end)
            {
                candidate = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return candidate >= 0 && _accepted[candidate].End > start;
    }

    internal void AddToRound(PiiMatch match) => _round.Add(match);

    internal void CompleteRound()
    {
        if (_round.Count == 0)
        {
            return;
        }

        if (_accepted.Count == 0)
        {
            (_accepted, _round) = (_round, _accepted);
            return;
        }

        var merged = new List<PiiMatch>(_accepted.Count + _round.Count);
        var acceptedIndex = 0;
        var roundIndex = 0;
        while (acceptedIndex < _accepted.Count || roundIndex < _round.Count)
        {
            var takeAccepted = roundIndex >= _round.Count
                || (acceptedIndex < _accepted.Count && _accepted[acceptedIndex].Start <= _round[roundIndex].Start);
            merged.Add(takeAccepted ? _accepted[acceptedIndex++] : _round[roundIndex++]);
        }

        _accepted = merged;
        _round = [];
    }

    internal IReadOnlyList<PiiMatch> ToMatches() => _accepted.Count == 0 ? [] : _accepted;
}

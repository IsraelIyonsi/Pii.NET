namespace PiiNet.Internal;

/// <summary>
/// Keyword gating for identifiers that have no checksum: the match only counts when a
/// keyword such as "bvn" or "born" appears within a fixed window before or after it.
/// </summary>
internal static class ContextGate
{
    internal const int WindowLength = 40;

    internal static bool HasKeyword(string text, int matchStart, int matchLength, string[] keywords)
    {
        var windowStart = Math.Max(0, matchStart - WindowLength);
        var windowEnd = Math.Min(text.Length, matchStart + matchLength + WindowLength);

        foreach (var keyword in keywords)
        {
            var searchFrom = windowStart;
            while (searchFrom < windowEnd)
            {
                var index = text.IndexOf(keyword, searchFrom, windowEnd - searchFrom, StringComparison.OrdinalIgnoreCase);
                if (index < 0)
                {
                    break;
                }

                if (IsStandalone(text, index, keyword.Length))
                {
                    return true;
                }

                searchFrom = index + 1;
            }
        }

        return false;
    }

    private static bool IsStandalone(string text, int index, int length)
    {
        var beforeIsWordy = index > 0 && char.IsLetterOrDigit(text[index - 1]);
        var afterIndex = index + length;
        var afterIsWordy = afterIndex < text.Length && char.IsLetterOrDigit(text[afterIndex]);
        return !beforeIsWordy && !afterIsWordy;
    }
}

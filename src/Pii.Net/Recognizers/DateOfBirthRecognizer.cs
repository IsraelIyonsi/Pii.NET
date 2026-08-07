using System.Globalization;
using System.Text.RegularExpressions;
using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// Date-of-birth detection. A date alone is not PII, so a date pattern only matches when a
/// birth-related keyword (dob, born, birth, ...) appears within the context window. Supported
/// shapes: ISO (1990-05-14), numeric with a uniform separator (14/05/1990), and month names
/// (14 May 1990, May 14, 1990). Implausible months and days are rejected.
/// </summary>
internal sealed partial class DateOfBirthRecognizer : IPiiRecognizer
{
    private const int MinMonth = 1;
    private const int MaxMonth = 12;
    private const int MinDay = 1;
    private const int MaxDay = 31;
    private const int MinPlausibleYear = 1900;
    private const int MaxPlausibleYear = 2099;

    private static readonly string[] ContextKeywords =
        ["dob", "d.o.b", "date of birth", "born", "birth", "birthday", "birthdate", "birth date"];

    public string Name => RecognizerNames.DateOfBirth;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        var accumulator = new DisjointMatchAccumulator();

        CollectIso(text, accumulator);
        CollectNumeric(text, accumulator);
        CollectMonthName(DayMonthNamePattern(), dayGroup: 1, yearGroup: 3, text, accumulator);
        CollectMonthName(MonthNameDayPattern(), dayGroup: 2, yearGroup: 3, text, accumulator);

        return accumulator.ToMatches();
    }

    private static void CollectIso(string text, DisjointMatchAccumulator accumulator)
    {
        foreach (Match match in IsoPattern().Matches(text))
        {
            var year = ParseGroup(match, 1);
            var month = ParseGroup(match, 2);
            var day = ParseGroup(match, 3);
            if (year is >= MinPlausibleYear and <= MaxPlausibleYear
                && month is >= MinMonth and <= MaxMonth
                && day is >= MinDay and <= MaxDay)
            {
                Add(text, match.Index, match.Length, match.Value, accumulator);
            }
        }

        accumulator.CompleteRound();
    }

    private static void CollectNumeric(string text, DisjointMatchAccumulator accumulator)
    {
        foreach (Match match in NumericPattern().Matches(text))
        {
            var first = ParseGroup(match, 1);
            var second = ParseGroup(match, 3);
            var yearText = match.Groups[4].ValueSpan;
            var year = int.Parse(yearText, CultureInfo.InvariantCulture);
            var plausibleYear = yearText.Length == 2 || year is >= MinPlausibleYear and <= MaxPlausibleYear;
            var plausibleDayMonth = first is >= MinDay and <= MaxDay
                && second is >= MinDay and <= MaxDay
                && Math.Min(first, second) <= MaxMonth
                && first > 0
                && second > 0;
            if (plausibleYear && plausibleDayMonth)
            {
                Add(text, match.Index, match.Length, match.Value, accumulator);
            }
        }

        accumulator.CompleteRound();
    }

    private static void CollectMonthName(
        Regex pattern, int dayGroup, int yearGroup, string text, DisjointMatchAccumulator accumulator)
    {
        foreach (Match match in pattern.Matches(text))
        {
            var day = ParseGroup(match, dayGroup);
            var year = ParseGroup(match, yearGroup);
            if (day is >= MinDay and <= MaxDay && year is >= MinPlausibleYear and <= MaxPlausibleYear)
            {
                Add(text, match.Index, match.Length, match.Value, accumulator);
            }
        }

        accumulator.CompleteRound();
    }

    private static void Add(string text, int start, int length, string value, DisjointMatchAccumulator accumulator)
    {
        if (!ContextGate.HasKeyword(text, start, length, ContextKeywords))
        {
            return;
        }

        if (accumulator.OverlapsAccepted(start, start + length))
        {
            return;
        }

        accumulator.AddToRound(new PiiMatch(PiiType.DateOfBirth, start, length, value, PiiConfidence.Medium));
    }

    private static int ParseGroup(Match match, int group) =>
        int.Parse(match.Groups[group].ValueSpan, CultureInfo.InvariantCulture);

    [GeneratedRegex(
        @"(?<![0-9])([0-9]{4})-([0-9]{2})-([0-9]{2})(?![0-9])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex IsoPattern();

    [GeneratedRegex(
        @"(?<![0-9])([0-9]{1,2})([/\-.])([0-9]{1,2})\2([0-9]{4}|[0-9]{2})(?![0-9])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex NumericPattern();

    private const string MonthNameAlternation =
        "Jan(?:uary)?|Feb(?:ruary)?|Mar(?:ch)?|Apr(?:il)?|May|Jun(?:e)?|Jul(?:y)?|Aug(?:ust)?|Sep(?:t(?:ember)?)?|Oct(?:ober)?|Nov(?:ember)?|Dec(?:ember)?";

    [GeneratedRegex(
        @"(?<![A-Za-z0-9])([0-9]{1,2})(?:st|nd|rd|th)?[ ]+(" + MonthNameAlternation + @")[.,]?[ ]+([0-9]{4})(?![0-9])",
        RegexOptions.IgnoreCase,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex DayMonthNamePattern();

    [GeneratedRegex(
        @"(?<![A-Za-z0-9])(" + MonthNameAlternation + @")[ ]+([0-9]{1,2})(?:st|nd|rd|th)?,?[ ]+([0-9]{4})(?![0-9])",
        RegexOptions.IgnoreCase,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex MonthNameDayPattern();
}

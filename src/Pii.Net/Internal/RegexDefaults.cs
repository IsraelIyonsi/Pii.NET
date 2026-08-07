namespace PiiNet.Internal;

/// <summary>
/// Shared defaults for the source-generated regexes. The match timeout is a defense-in-depth
/// backstop: every recognizer is designed to run in linear time, so this ceiling should never
/// be reached. When it is, the framework throws <see cref="System.Text.RegularExpressions.RegexMatchTimeoutException"/>,
/// which propagates out of <c>Scan</c>/<c>Redact</c> (fail loud) and is surfaced as <c>false</c>
/// by the <c>Try*</c> variants. A timeout is never swallowed in a way that returns the original,
/// unredacted text as if it were clean.
/// </summary>
internal static class RegexDefaults
{
    internal const int MatchTimeoutMilliseconds = 1000;
}

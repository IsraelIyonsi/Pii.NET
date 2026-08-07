using System.Text;
using System.Text.RegularExpressions;
using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// Credential detection with named provenance. JWTs are validated by base64url-decoding the
/// header and requiring a JSON object with an <c>alg</c> member, not just three dotted segments.
/// API key shapes carry the provenance of their prefix; generic bearer tokens are the loosest
/// shape and are reported at medium confidence.
/// </summary>
internal sealed partial class SecretRecognizer : IPiiRecognizer
{
    internal const string JwtProvenance = "jwt";
    internal const string AwsAccessKeyProvenance = "aws-access-key-id";
    internal const string GitHubTokenProvenance = "github-token";
    internal const string SlackTokenProvenance = "slack-token";
    internal const string OpenAiKeyProvenance = "openai-api-key";
    internal const string BearerTokenProvenance = "bearer-token";

    private const string JwtHeaderAlgMarker = "\"alg\"";

    public string Name => RecognizerNames.Secret;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        var accumulator = new DisjointMatchAccumulator();

        Collect(JwtPattern(), text, JwtProvenance, PiiConfidence.High, IsJwtWithDecodableHeader, accumulator);
        Collect(AwsPattern(), text, AwsAccessKeyProvenance, PiiConfidence.High, validator: null, accumulator);
        Collect(GitHubPattern(), text, GitHubTokenProvenance, PiiConfidence.High, validator: null, accumulator);
        Collect(SlackPattern(), text, SlackTokenProvenance, PiiConfidence.High, validator: null, accumulator);
        Collect(OpenAiPattern(), text, OpenAiKeyProvenance, PiiConfidence.High, validator: null, accumulator);
        CollectBearer(text, accumulator);

        return accumulator.ToMatches();
    }

    private static void Collect(
        Regex pattern,
        string text,
        string provenance,
        PiiConfidence confidence,
        Func<string, bool>? validator,
        DisjointMatchAccumulator accumulator)
    {
        foreach (Match match in pattern.Matches(text))
        {
            if (validator is not null && !validator(match.Value))
            {
                continue;
            }

            if (accumulator.OverlapsAccepted(match.Index, match.Index + match.Length))
            {
                continue;
            }

            accumulator.AddToRound(
                new PiiMatch(PiiType.Secret, match.Index, match.Length, match.Value, confidence, provenance));
        }

        accumulator.CompleteRound();
    }

    private static void CollectBearer(string text, DisjointMatchAccumulator accumulator)
    {
        foreach (Match match in BearerPattern().Matches(text))
        {
            var token = match.Groups[1];
            var length = token.Length;
            while (length > 0 && token.ValueSpan[length - 1] == '.')
            {
                length--;
            }

            if (length == 0 || !ContainsAsciiDigit(token.ValueSpan[..length]))
            {
                continue;
            }

            if (accumulator.OverlapsAccepted(token.Index, token.Index + length))
            {
                continue;
            }

            accumulator.AddToRound(new PiiMatch(
                PiiType.Secret, token.Index, length, token.Value[..length], PiiConfidence.Medium, BearerTokenProvenance));
        }

        accumulator.CompleteRound();
    }

    private static bool ContainsAsciiDigit(ReadOnlySpan<char> value)
    {
        foreach (var ch in value)
        {
            if (char.IsAsciiDigit(ch))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsJwtWithDecodableHeader(string token)
    {
        var headerEnd = token.IndexOf('.', StringComparison.Ordinal);
        if (headerEnd <= 0 || !Base64Url.TryDecode(token.AsSpan(0, headerEnd), out var headerBytes))
        {
            return false;
        }

        var header = Encoding.UTF8.GetString(headerBytes).TrimStart();
        return header.StartsWith('{') && header.Contains(JwtHeaderAlgMarker, StringComparison.Ordinal);
    }

    [GeneratedRegex(
        @"(?<![A-Za-z0-9_\-.])eyJ[A-Za-z0-9_-]*\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+(?![A-Za-z0-9_-])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex JwtPattern();

    [GeneratedRegex(
        @"(?<![A-Za-z0-9])AKIA[0-9A-Z]{16}(?![A-Za-z0-9])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex AwsPattern();

    [GeneratedRegex(
        @"(?<![A-Za-z0-9_])gh[pousr]_[A-Za-z0-9]{36,251}(?![A-Za-z0-9])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex GitHubPattern();

    [GeneratedRegex(
        @"(?<![A-Za-z0-9])xox[baprs]-[A-Za-z0-9\-]{10,48}(?![A-Za-z0-9\-])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex SlackPattern();

    [GeneratedRegex(
        @"(?<![A-Za-z0-9_\-])sk-[A-Za-z0-9_\-]{20,}(?![A-Za-z0-9_\-])",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex OpenAiPattern();

    [GeneratedRegex(
        @"(?<![A-Za-z0-9])[Bb]earer[ \t]+([A-Za-z0-9._\-+/~]{16,}={0,2})",
        RegexOptions.None,
        RegexDefaults.MatchTimeoutMilliseconds)]
    private static partial Regex BearerPattern();
}

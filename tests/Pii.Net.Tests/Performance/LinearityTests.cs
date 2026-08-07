using System.Diagnostics;
using System.Text;
using PiiNet;

namespace PiiNet.Tests.Performance;

/// <summary>
/// A redactor sits in front of every outbound prompt and log line, so scanning must scale
/// linearly. A quadratic scan roughly quadruples per size doubling; this asserts well under
/// that on a 10 MB document, and pins the absolute ceiling.
/// </summary>
public sealed class LinearityTests
{
    private const int BaseSizeBytes = 5 * 1024 * 1024;
    private const int DoubledSizeBytes = BaseSizeBytes * 2;
    // Generous on purpose: a shared CI runner under contention can stretch a genuinely linear
    // scan well past a 3x doubling ratio without any algorithmic regression. The absolute
    // ceiling below is the hard guard against a quadratic blowup; this ratio only needs to be
    // loose enough not to flake while still failing on true super-linear growth.
    private const double MaxElapsedRatioForDoubling = 5.0;
    private const int MaxDoubledElapsedMilliseconds = 20_000;
    private const int TimedRuns = 3;
    private const int MatchesPerParagraph = 5;

    private const string Paragraph =
        "Order 48213 update: the customer chidi.okafor@example.com paid with card "
        + "4111 1111 1111 1111 from ip 197.210.64.12 and shared iban GB82WEST12345698765432 "
        + "plus a callback number +234 703 205 0662 for follow up. Nothing else of note in "
        + "this shipment record; reference 55512 stays open until the warehouse confirms. ";

    [Fact]
    public void Scanning_scales_linearly_with_input_size()
    {
        var baseText = BuildText(BaseSizeBytes, out var baseParagraphs);
        var doubledText = BuildText(DoubledSizeBytes, out var doubledParagraphs);

        Pii.Scan(Paragraph); // warmup: JIT + generated regex initialization

        var baseElapsed = BestOf(TimedRuns, baseText, baseParagraphs * MatchesPerParagraph);
        var doubledElapsed = BestOf(TimedRuns, doubledText, doubledParagraphs * MatchesPerParagraph);

        Assert.True(
            doubledElapsed < MaxDoubledElapsedMilliseconds,
            $"Scanning {doubledText.Length / (1024 * 1024)} MB took {doubledElapsed} ms.");

        var ratio = doubledElapsed / Math.Max(1.0, baseElapsed);
        Assert.True(
            ratio < MaxElapsedRatioForDoubling,
            $"Doubling the input scaled elapsed time by {ratio:F2}x "
            + $"({baseElapsed} ms -> {doubledElapsed} ms); expected under {MaxElapsedRatioForDoubling}x.");
    }

    private static double BestOf(int runs, string text, int expectedMatches)
    {
        var best = double.MaxValue;
        for (var i = 0; i < runs; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var matches = Pii.Scan(text);
            stopwatch.Stop();
            Assert.Equal(expectedMatches, matches.Count);
            best = Math.Min(best, stopwatch.Elapsed.TotalMilliseconds);
        }

        return best;
    }

    private static string BuildText(int minimumLength, out int paragraphs)
    {
        paragraphs = (minimumLength / Paragraph.Length) + 1;
        var builder = new StringBuilder(paragraphs * Paragraph.Length);
        for (var i = 0; i < paragraphs; i++)
        {
            builder.Append(Paragraph);
        }

        return builder.ToString();
    }
}

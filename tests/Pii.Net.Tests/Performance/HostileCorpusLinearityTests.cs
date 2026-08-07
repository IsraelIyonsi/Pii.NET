using System.Diagnostics;
using System.Text;
using PiiNet;

namespace PiiNet.Tests.Performance;

/// <summary>
/// Adversarial corpora that historically triggered superlinear behavior: dotted digit runs
/// (email local-part backtracking) and date-dense text (per-add overlap scans). Each corpus
/// must scan in roughly linear time with every recognizer enabled.
/// </summary>
public sealed class HostileCorpusLinearityTests
{
    private const int BaseSizeBytes = 1024 * 1024;
    // See LinearityTests: kept generous so contention on a shared runner cannot flake it, while
    // the absolute ceiling still fails on a true super-linear blowup.
    private const double MaxElapsedRatioForDoubling = 5.0;
    private const int MaxDoubledElapsedMilliseconds = 10_000;
    private const int TimedRuns = 3;

    [Fact]
    public void Dotted_digit_runs_scan_in_linear_time()
    {
        AssertLinear(size => string.Concat(Enumerable.Repeat("1.2.3.", size / 6)));
    }

    [Fact]
    public void Date_dense_text_scans_in_linear_time()
    {
        AssertLinear(size =>
        {
            const string Unit = "dob 14/05/1990 ";
            var builder = new StringBuilder(size + Unit.Length);
            while (builder.Length < size)
            {
                builder.Append(Unit);
            }

            return builder.ToString();
        });
    }

    [Fact]
    public void Secret_dense_text_scans_in_linear_time()
    {
        AssertLinear(size =>
        {
            const string Unit = "key sk-AbCdEf1234567890GhIjKl and Bearer d4f8a9b2c3e17654abcd here ";
            var builder = new StringBuilder(size + Unit.Length);
            while (builder.Length < size)
            {
                builder.Append(Unit);
            }

            return builder.ToString();
        });
    }

    private static void AssertLinear(Func<int, string> corpus)
    {
        var baseText = corpus(BaseSizeBytes);
        var doubledText = corpus(BaseSizeBytes * 2);

        Pii.Scan(baseText[..1024]); // warmup: JIT + generated regex initialization

        var baseElapsed = BestOf(TimedRuns, baseText);
        var doubledElapsed = BestOf(TimedRuns, doubledText);

        Assert.True(
            doubledElapsed < MaxDoubledElapsedMilliseconds,
            $"Scanning the doubled hostile corpus took {doubledElapsed} ms.");

        var ratio = doubledElapsed / Math.Max(1.0, baseElapsed);
        Assert.True(
            ratio < MaxElapsedRatioForDoubling,
            $"Doubling the hostile corpus scaled elapsed time by {ratio:F2}x "
            + $"({baseElapsed} ms -> {doubledElapsed} ms); expected under {MaxElapsedRatioForDoubling}x.");
    }

    private static double BestOf(int runs, string text)
    {
        var best = double.MaxValue;
        for (var i = 0; i < runs; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            Pii.Scan(text);
            stopwatch.Stop();
            best = Math.Min(best, stopwatch.Elapsed.TotalMilliseconds);
        }

        return best;
    }
}

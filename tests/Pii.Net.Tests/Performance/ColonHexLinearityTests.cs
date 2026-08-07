using System.Diagnostics;
using System.Text;
using PiiNet;

namespace PiiNet.Tests.Performance;

/// <summary>
/// Regression guard for the IPv6 colon-hex ReDoS. A long colon-hex blob (an IPv6, MAC, or
/// config paste) once drove the IPv6 candidate regex into catastrophic backtracking that was
/// measured at O(n^2): 128 KB took roughly four seconds. The candidate scan is now a linear
/// hand-scanner, so a blob many times that size must finish in a small fraction of a second.
/// Thresholds are deliberately loose so a contended CI runner cannot flake them; the pre-fix
/// blowup was orders of magnitude over these bounds, so the guard stays meaningful.
/// </summary>
public sealed class ColonHexLinearityTests
{
    private const int BaseSizeBytes = 128 * 1024;
    private const int DoubledSizeBytes = BaseSizeBytes * 2;
    private const double MaxElapsedRatioForDoubling = 5.0;
    private const int MaxDoubledElapsedMilliseconds = 2_000;
    private const int TimedRuns = 3;

    [Fact]
    public void Colon_hex_blobs_scan_in_linear_time()
    {
        var baseText = Blob(BaseSizeBytes);
        var doubledText = Blob(DoubledSizeBytes);

        Pii.Scan(Blob(1024)); // warmup: JIT + generated regex initialization

        var baseElapsed = BestOf(TimedRuns, baseText);
        var doubledElapsed = BestOf(TimedRuns, doubledText);

        Assert.True(
            doubledElapsed < MaxDoubledElapsedMilliseconds,
            $"Scanning a {DoubledSizeBytes / 1024} KB colon-hex blob took {doubledElapsed} ms; "
            + $"a quadratic scan would take multiple seconds.");

        var ratio = doubledElapsed / Math.Max(1.0, baseElapsed);
        Assert.True(
            ratio < MaxElapsedRatioForDoubling,
            $"Doubling the colon-hex blob scaled elapsed time by {ratio:F2}x "
            + $"({baseElapsed} ms -> {doubledElapsed} ms); expected under {MaxElapsedRatioForDoubling}x.");
    }

    [Fact]
    public void A_128kb_colon_hex_blob_scans_well_under_the_pre_fix_time()
    {
        var text = Blob(BaseSizeBytes);
        Pii.Scan(Blob(1024));

        var elapsed = BestOf(TimedRuns, text);

        Assert.True(
            elapsed < MaxDoubledElapsedMilliseconds,
            $"Scanning a {BaseSizeBytes / 1024} KB colon-hex blob took {elapsed} ms; "
            + "the pre-fix regex took roughly four seconds.");
    }

    private static string Blob(int bytes)
    {
        var builder = new StringBuilder(bytes + 1);
        while (builder.Length < bytes)
        {
            builder.Append("abcd:");
        }

        builder.Append('z'); // trailing non-hex letter: the worst case for the old backtracking regex
        return builder.ToString();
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

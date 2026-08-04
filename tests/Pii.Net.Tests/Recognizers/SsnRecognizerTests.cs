using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class SsnRecognizerTests
{
    private static readonly PiiScanner Scanner = new(RecognizerNames.Ssn);

    [Theory]
    [InlineData("123-45-6789")]
    [InlineData("856-45-6789")]
    [InlineData("001-01-0001")]
    [InlineData("899-99-9999")]
    public void Detects_plausible_ssns(string ssn)
    {
        var match = TestSupport.AssertSingle(Scanner, $"SSN: {ssn} on record", PiiType.Ssn);
        Assert.Equal(ssn, match.Value);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Theory]
    [InlineData("000-45-6789")]
    [InlineData("666-45-6789")]
    [InlineData("900-45-6789")]
    [InlineData("999-45-6789")]
    public void Rejects_areas_the_ssa_never_issues(string invalid)
    {
        TestSupport.AssertNone(Scanner, $"SSN: {invalid} on record");
    }

    [Fact]
    public void Rejects_group_00_and_serial_0000()
    {
        TestSupport.AssertNone(Scanner, "SSN: 123-00-6789 on record");
        TestSupport.AssertNone(Scanner, "SSN: 123-45-0000 on record");
    }

    [Theory]
    [InlineData("123456789")]
    [InlineData("123 45 6789")]
    [InlineData("1123-45-6789")]
    [InlineData("123-45-67890")]
    [InlineData("123-456-789")]
    public void Rejects_shapes_that_are_not_dashed_ssns(string text)
    {
        TestSupport.AssertNone(Scanner, $"ref {text} end");
    }

    [Fact]
    public void Reports_correct_offsets()
    {
        const string Text = "primary 123-45-6789 and spouse 856-45-6789";
        var matches = Scanner.Scan(Text);

        Assert.Equal(2, matches.Count);
        Assert.Equal(Text.IndexOf("123", StringComparison.Ordinal), matches[0].Start);
        Assert.Equal("856-45-6789", matches[1].Value);
    }
}

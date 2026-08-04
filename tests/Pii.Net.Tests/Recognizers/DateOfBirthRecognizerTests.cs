using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class DateOfBirthRecognizerTests
{
    private static readonly PiiScanner Scanner = new(RecognizerNames.DateOfBirth);

    [Theory]
    [InlineData("DOB: 1990-05-14", "1990-05-14")]
    [InlineData("born 14/05/1990", "14/05/1990")]
    [InlineData("born on 05/14/1990", "05/14/1990")]
    [InlineData("d.o.b 14.05.90", "14.05.90")]
    [InlineData("date of birth 14-05-1990", "14-05-1990")]
    [InlineData("Birthday: May 14, 1990", "May 14, 1990")]
    [InlineData("birth date 14 May 1990", "14 May 1990")]
    [InlineData("born 3rd March 1985", "3rd March 1985")]
    [InlineData("birthdate January 1, 2001", "January 1, 2001")]
    public void Detects_dates_gated_on_birth_context(string text, string expected)
    {
        var match = TestSupport.AssertSingle(Scanner, text, PiiType.DateOfBirth);
        Assert.Equal(expected, match.Value);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Theory]
    [InlineData("meeting on 14/05/1990")]
    [InlineData("deadline 1990-05-14")]
    [InlineData("released May 14, 1990")]
    [InlineData("invoice dated 14-05-2026")]
    public void Dates_without_birth_context_never_match(string text)
    {
        TestSupport.AssertNone(Scanner, text);
    }

    [Theory]
    [InlineData("born 25/25/1990")]
    [InlineData("born 1990-13-14")]
    [InlineData("born 1990-05-32")]
    [InlineData("born 0/05/1990")]
    [InlineData("born 32 May 1990")]
    [InlineData("born May 0, 1990")]
    [InlineData("born 14 May 1789")]
    public void Implausible_dates_never_match(string text)
    {
        TestSupport.AssertNone(Scanner, text);
    }

    [Fact]
    public void Mixed_numeric_separators_never_match()
    {
        TestSupport.AssertNone(Scanner, "born 14/05-1990");
    }

    [Fact]
    public void Context_beyond_the_window_does_not_count()
    {
        const string Text = "born is a word that appears many characters before the actual value 14/05/1990";
        TestSupport.AssertNone(Scanner, Text);
    }

    [Fact]
    public void Context_after_the_date_counts()
    {
        var match = TestSupport.AssertSingle(Scanner, "14/05/1990 is her date of birth", PiiType.DateOfBirth);
        Assert.Equal("14/05/1990", match.Value);
    }

    [Fact]
    public void Overlapping_shapes_report_a_single_match()
    {
        var matches = Scanner.Scan("dob 14/05/1990 dob");
        Assert.Single(matches);
    }
}

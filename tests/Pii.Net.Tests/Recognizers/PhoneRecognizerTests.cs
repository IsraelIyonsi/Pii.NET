using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class PhoneRecognizerTests
{
    private static readonly PiiScanner Scanner = new(RecognizerNames.Phone);

    [Theory]
    [InlineData("+2347032050662")]
    [InlineData("+14155552671")]
    [InlineData("+442079460958")]
    public void Detects_e164_numbers_at_high_confidence(string phone)
    {
        var match = TestSupport.AssertSingle(Scanner, $"call {phone} now", PiiType.Phone);
        Assert.Equal(phone, match.Value);
        Assert.Equal(PiiConfidence.High, match.Confidence);
        Assert.Equal("e164", match.Metadata);
    }

    [Theory]
    [InlineData("+234 703 205 0662")]
    [InlineData("+44 20 7946 0958")]
    public void Detects_formatted_international_numbers_at_high_confidence(string phone)
    {
        var match = TestSupport.AssertSingle(Scanner, $"call {phone} now", PiiType.Phone);
        Assert.Equal(phone, match.Value);
        Assert.Equal(PiiConfidence.High, match.Confidence);
        Assert.Equal("formatted", match.Metadata);
    }

    [Theory]
    [InlineData("(415) 555-2671")]
    [InlineData("0803-123-4567")]
    [InlineData("070 3205 0662")]
    [InlineData("0703 205 0662")]
    public void Detects_formatted_local_numbers_at_medium_confidence(string phone)
    {
        var match = TestSupport.AssertSingle(Scanner, $"call {phone} now", PiiType.Phone);
        Assert.Equal(phone, match.Value);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
        Assert.Equal("formatted", match.Metadata);
    }

    [Theory]
    [InlineData("invoice 12345678")]
    [InlineData("order number 123456789012345")]
    [InlineData("+1234567")]
    [InlineData("call 123-4567")]
    [InlineData("date 12-05-1990")]
    [InlineData("date 1990-05-12")]
    [InlineData("ssn 123-45-6789")]
    [InlineData("+1234567890123456")]
    [InlineData("id 1234-5678-9012-34567890")]
    [InlineData("ref A2347032050662")]
    [InlineData("ext 5555")]
    public void Rejects_non_phone_digit_runs(string text)
    {
        TestSupport.AssertNone(Scanner, text);
    }

    [Fact]
    public void Bare_unformatted_digit_runs_are_documented_as_not_matched()
    {
        TestSupport.AssertNone(Scanner, "my number is 07032050662");
    }

    [Fact]
    public void Digit_boundaries_prevent_matching_inside_longer_runs()
    {
        TestSupport.AssertNone(Scanner, "id 9+2347032050662");
        TestSupport.AssertNone(Scanner, "+23470320506629999999 is too long");
    }

    [Fact]
    public void Unbalanced_parenthesis_is_rejected()
    {
        TestSupport.AssertNone(Scanner, "call (0803 123 4567x now");
    }

    [Theory]
    [InlineData("backup on 1990 05 12 confirmed")]
    [InlineData("released 2026 12 05")]
    [InlineData("archived 2026 1 2 3")]
    public void Year_led_space_separated_date_shapes_are_rejected(string text)
    {
        TestSupport.AssertNone(Scanner, text);
    }

    [Theory]
    [InlineData("meeting 04 08 2026 14:30 sharp")]
    [InlineData("stamp 12 05 2026 09:15")]
    public void Candidates_immediately_followed_by_a_time_pattern_are_rejected(string text)
    {
        TestSupport.AssertNone(Scanner, text);
    }

    [Fact]
    public void A_time_suffix_further_away_does_not_reject_a_real_phone()
    {
        var match = TestSupport.AssertSingle(Scanner, "call 0803-123-4567 at 14:30", PiiType.Phone);
        Assert.Equal("0803-123-4567", match.Value);
    }

    [Fact]
    public void Reports_correct_offsets()
    {
        const string Text = "office +2347032050662 or (415) 555-2671";
        var matches = Scanner.Scan(Text);

        Assert.Equal(2, matches.Count);
        Assert.Equal("+2347032050662", matches[0].Value);
        Assert.Equal(Text.IndexOf('+'), matches[0].Start);
        Assert.Equal("(415) 555-2671", matches[1].Value);
        Assert.Equal(Text.IndexOf('('), matches[1].Start);
    }
}

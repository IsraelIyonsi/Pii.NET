using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class IbanRecognizerTests
{
    private static readonly PiiScanner Scanner = new(RecognizerNames.Iban);

    [Theory]
    [InlineData("GB82WEST12345698765432", "GB")]
    [InlineData("DE89370400440532013000", "DE")]
    [InlineData("FR1420041010050500013M02606", "FR")]
    [InlineData("NL91ABNA0417164300", "NL")]
    [InlineData("BE68539007547034", "BE")]
    [InlineData("CH9300762011623852957", "CH")]
    [InlineData("NO9386011117947", "NO")]
    [InlineData("MT84MALT011000012345MTLCAST001S", "MT")]
    public void Detects_valid_ibans_across_country_lengths(string iban, string country)
    {
        var match = TestSupport.AssertSingle(Scanner, $"transfer to {iban} today", PiiType.Iban);
        Assert.Equal(iban, match.Value);
        Assert.Equal(country, match.Metadata);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("GB82 WEST 1234 5698 7654 32")]
    [InlineData("DE89 3704 0044 0532 0130 00")]
    public void Detects_ibans_grouped_with_spaces(string iban)
    {
        var match = TestSupport.AssertSingle(Scanner, $"IBAN: {iban}.", PiiType.Iban);
        Assert.Equal(iban, match.Value);
    }

    [Theory]
    [InlineData("GB82WEST12345698765433")]
    [InlineData("DE89370400440532013001")]
    [InlineData("GB00WEST12345698765432")]
    public void Rejects_failed_mod97_checksums(string invalid)
    {
        TestSupport.AssertNone(Scanner, $"transfer to {invalid} today");
    }

    [Theory]
    [InlineData("GB82WEST123456987654")]
    [InlineData("GB82WEST1234569876543")]
    [InlineData("NL91ABNA04171643")]
    public void Rejects_wrong_length_for_the_country(string invalid)
    {
        TestSupport.AssertNone(Scanner, $"transfer to {invalid} today");
    }

    [Fact]
    public void Rejects_length_overruns_bounded_by_more_alphanumerics()
    {
        TestSupport.AssertNone(Scanner, "transfer to GB82WEST1234569876543299 today");
    }

    [Fact]
    public void Rejects_unknown_country_codes()
    {
        TestSupport.AssertNone(Scanner, "transfer to ZZ82WEST12345698765432 today");
    }

    [Theory]
    [InlineData("gb82west12345698765432")]
    [InlineData("gb82 west 1234 5698 7654 32")]
    [InlineData("Gb82West12345698765432")]
    public void Detects_lowercase_and_mixed_case_ibans_humans_type_them(string iban)
    {
        var match = TestSupport.AssertSingle(Scanner, $"transfer to {iban} today", PiiType.Iban);
        Assert.Equal(iban, match.Value);
        Assert.Equal("GB", match.Metadata);
    }

    [Fact]
    public void Lowercase_prose_that_is_not_an_iban_still_never_matches()
    {
        TestSupport.AssertNone(Scanner, "it19 is not an iban and neither is de89 in this sentence");
    }

    [Fact]
    public void Rejects_ibans_embedded_in_alphanumeric_tokens()
    {
        TestSupport.AssertNone(Scanner, "ref XGB82WEST12345698765432 today");
    }

    [Fact]
    public void Trailing_digits_after_a_space_are_not_swallowed()
    {
        const string Text = "pay GB82 WEST 1234 5698 7654 32 500 units";
        var match = TestSupport.AssertSingle(Scanner, Text, PiiType.Iban);
        Assert.Equal("GB82 WEST 1234 5698 7654 32", match.Value);
    }
}

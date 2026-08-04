using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class NinBvnRecognizerTests
{
    private static readonly PiiScanner NinScanner = new(RecognizerNames.Nin);
    private static readonly PiiScanner BvnScanner = new(RecognizerNames.Bvn);

    [Theory]
    [InlineData("my NIN is 12345678901")]
    [InlineData("NIN: 12345678901")]
    [InlineData("national id 12345678901")]
    [InlineData("National Identification Number 12345678901")]
    [InlineData("12345678901 is my nin")]
    public void Detects_nin_with_context_keywords(string text)
    {
        var match = TestSupport.AssertSingle(NinScanner, text, PiiType.Nin);
        Assert.Equal("12345678901", match.Value);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Theory]
    [InlineData("my BVN is 22212345678")]
    [InlineData("bvn: 22212345678")]
    [InlineData("bank verification number 22212345678")]
    [InlineData("22212345678 is my BVN")]
    public void Detects_bvn_with_context_keywords(string text)
    {
        var match = TestSupport.AssertSingle(BvnScanner, text, PiiType.Bvn);
        Assert.Equal("22212345678", match.Value);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Theory]
    [InlineData("12345678901")]
    [InlineData("account 12345678901 credited")]
    [InlineData("invoice ref 12345678901")]
    public void Eleven_digits_without_context_never_match(string text)
    {
        TestSupport.AssertNone(NinScanner, text);
        TestSupport.AssertNone(BvnScanner, text);
    }

    [Theory]
    [InlineData("NIN 1234567890")]
    [InlineData("NIN 123456789012")]
    [InlineData("bvn 1234567890")]
    public void Wrong_digit_counts_never_match(string text)
    {
        TestSupport.AssertNone(NinScanner, text);
        TestSupport.AssertNone(BvnScanner, text);
    }

    [Fact]
    public void Keyword_embedded_in_a_word_does_not_count_as_context()
    {
        TestSupport.AssertNone(NinScanner, "this morning 12345678901 arrived");
        TestSupport.AssertNone(BvnScanner, "obvnx 22212345678");
    }

    [Fact]
    public void Keyword_outside_the_context_window_does_not_count()
    {
        const string Text = "nin was mentioned way earlier in this sentence but far too distant 12345678901";
        TestSupport.AssertNone(NinScanner, Text);
    }

    [Fact]
    public void Digits_bounded_by_letters_never_match()
    {
        TestSupport.AssertNone(NinScanner, "nin ref12345678901");
        TestSupport.AssertNone(NinScanner, "nin 12345678901x");
    }

    [Fact]
    public void Nin_and_bvn_scanners_are_independent()
    {
        TestSupport.AssertNone(NinScanner, "my BVN is 22212345678");
        TestSupport.AssertNone(BvnScanner, "my NIN is 12345678901");
    }
}

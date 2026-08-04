using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class EmailRecognizerTests
{
    private static readonly PiiScanner Scanner = new(RecognizerNames.Email);

    [Theory]
    [InlineData("john.doe@example.com")]
    [InlineData("j@x.io")]
    [InlineData("user+tag@sub.domain.co.uk")]
    [InlineData("USER_1%test@EXAMPLE.ORG")]
    [InlineData("first-last@my-host.ng")]
    [InlineData("a_b@d.museum")]
    public void Detects_common_email_shapes(string email)
    {
        var match = TestSupport.AssertSingle(Scanner, $"contact {email} today", PiiType.Email);
        Assert.Equal(email, match.Value);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("john at example dot com")]
    [InlineData("@example.com")]
    [InlineData("john@")]
    [InlineData("john@example")]
    [InlineData("john@example.c")]
    [InlineData("john@@example.com")]
    [InlineData("john@example..com")]
    [InlineData("john@example.com123")]
    [InlineData("plain words only")]
    [InlineData("100% of 4 people")]
    public void Rejects_non_emails(string text)
    {
        TestSupport.AssertNone(Scanner, text);
    }

    [Fact]
    public void Reports_correct_offsets_for_multiple_emails()
    {
        const string Text = "reach me at a@b.co and c.d@e-f.org today";
        var matches = Scanner.Scan(Text);

        Assert.Equal(2, matches.Count);
        Assert.Equal("a@b.co", matches[0].Value);
        Assert.Equal(Text.IndexOf("a@b.co", StringComparison.Ordinal), matches[0].Start);
        Assert.Equal("c.d@e-f.org", matches[1].Value);
        Assert.Equal(Text.IndexOf("c.d@e-f.org", StringComparison.Ordinal), matches[1].Start);
    }

    [Fact]
    public void Email_at_start_and_end_of_text_is_detected()
    {
        Assert.Single(Scanner.Scan("a@b.co"));
        Assert.Single(Scanner.Scan("mail a@b.co"));
        Assert.Single(Scanner.Scan("a@b.co mailed"));
    }

    [Fact]
    public void Trailing_sentence_punctuation_is_not_included()
    {
        var match = TestSupport.AssertSingle(Scanner, "Write to john@example.com.", PiiType.Email);
        Assert.Equal("john@example.com", match.Value);
    }

    [Fact]
    public void Local_part_at_the_rfc_5321_limit_of_64_characters_is_detected()
    {
        var local = new string('a', 64);
        var match = TestSupport.AssertSingle(Scanner, $"mail {local}@example.com now", PiiType.Email);
        Assert.Equal($"{local}@example.com", match.Value);
    }

    [Fact]
    public void Local_part_over_64_characters_is_invalid_per_rfc_5321_and_never_matches()
    {
        var local = new string('a', 65);
        TestSupport.AssertNone(Scanner, $"mail {local}@example.com now");
    }

    [Fact]
    public void Domain_over_255_characters_is_invalid_per_rfc_5321_and_never_matches()
    {
        var longDomain = string.Join('.', Enumerable.Repeat(new string('d', 60), 5)) + ".com";
        TestSupport.AssertNone(Scanner, $"mail john@{longDomain} now");
    }
}

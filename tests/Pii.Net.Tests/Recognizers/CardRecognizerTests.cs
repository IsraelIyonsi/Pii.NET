using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class CardRecognizerTests
{
    private static readonly PiiScanner Scanner = new(RecognizerNames.Card);

    [Theory]
    [InlineData("4111111111111111", "visa")]
    [InlineData("4012888888881881", "visa")]
    [InlineData("4222222222222", "visa")]
    [InlineData("4111111111111111110", "visa")]
    [InlineData("5500005555555559", "mastercard")]
    [InlineData("5555555555554444", "mastercard")]
    [InlineData("2221000000000009", "mastercard")]
    [InlineData("378282246310005", "amex")]
    [InlineData("371449635398431", "amex")]
    [InlineData("6011111111111117", "discover")]
    [InlineData("6011000990139424", "discover")]
    [InlineData("3530111333300000", "jcb")]
    [InlineData("3560111111111119", "jcb")]
    public void Detects_luhn_valid_cards_and_identifies_the_network(string card, string network)
    {
        var match = TestSupport.AssertSingle(Scanner, $"card {card} on file", PiiType.PaymentCard);
        Assert.Equal(card, match.Value);
        Assert.Equal(network, match.Metadata);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("5060990000000008")]
    [InlineData("5078650000000008")]
    [InlineData("6500020000000000009")]
    public void Detects_verve_cards_including_the_prefix_block_inside_discovers_65_range(string card)
    {
        var match = TestSupport.AssertSingle(Scanner, $"paid with {card}", PiiType.PaymentCard);
        Assert.Equal("verve", match.Metadata);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("4111 1111 1111 1111")]
    [InlineData("4111-1111-1111-1111")]
    [InlineData("3782 822463 10005")]
    [InlineData("5060 9900 0000 0008")]
    public void Detects_cards_grouped_with_spaces_or_dashes(string card)
    {
        var match = TestSupport.AssertSingle(Scanner, $"card: {card}.", PiiType.PaymentCard);
        Assert.Equal(card, match.Value);
    }

    [Fact]
    public void Luhn_valid_number_outside_known_networks_matches_at_medium_confidence()
    {
        var match = TestSupport.AssertSingle(Scanner, "card 9999999999999995 unknown", PiiType.PaymentCard);
        Assert.Null(match.Metadata);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Theory]
    [InlineData("4111111111111112")]
    [InlineData("5500005555555558")]
    [InlineData("5060990000000009")]
    public void One_digit_off_luhn_failures_never_match(string notACard)
    {
        TestSupport.AssertNone(Scanner, $"card {notACard} on file");
    }

    [Fact]
    public void Sixteen_digits_failing_luhn_never_match_unlike_regex_only_tools()
    {
        TestSupport.AssertNone(Scanner, "number 1234567890123456 looks like a card but is not one");
    }

    [Theory]
    [InlineData("123456789012")]
    [InlineData("94111111111111111120")]
    public void Contiguous_digit_runs_outside_13_to_19_digits_never_match(string run)
    {
        TestSupport.AssertNone(Scanner, $"ref {run} end");
    }

    [Theory]
    [InlineData("4111111111111111234567")]
    [InlineData("2004111111111111111000")]
    public void A_luhn_valid_window_inside_a_longer_contiguous_run_is_never_extracted(string run)
    {
        TestSupport.AssertNone(Scanner, $"ref {run} end");
    }

    [Theory]
    [InlineData("A4111111111111111")]
    [InlineData("4111111111111111X")]
    [InlineData("id20264111111111111111")]
    public void Cards_embedded_in_alphanumeric_tokens_never_match(string token)
    {
        TestSupport.AssertNone(Scanner, $"see {token} here");
    }

    [Fact]
    public void Reports_correct_offsets()
    {
        const string Text = "old 4111111111111111 new 5500005555555559";
        var matches = Scanner.Scan(Text);

        Assert.Equal(2, matches.Count);
        Assert.Equal(Text.IndexOf('4'), matches[0].Start);
        Assert.Equal("5500005555555559", matches[1].Value);
    }

    [Theory]
    [InlineData("4111  1111  1111  1111")]
    [InlineData("4111\t1111\t1111\t1111")]
    [InlineData("4111 1111 1111\n1111")]
    [InlineData("4111 1111 1111\r\n1111")]
    public void Whitespace_bridged_cards_do_not_leak(string card)
    {
        var match = TestSupport.AssertSingle(Scanner, $"card is {card} thanks", PiiType.PaymentCard);
        Assert.Equal(card, match.Value);
        Assert.Equal("visa", match.Metadata);
    }

    [Fact]
    public void Bare_line_wrapped_card_halves_are_bridged_into_one_card()
    {
        var match = TestSupport.AssertSingle(Scanner, "Card number: 41111111\n11111111 exp 12/27", PiiType.PaymentCard);
        Assert.Equal("41111111\n11111111", match.Value);
    }

    [Fact]
    public void Full_scan_of_a_line_wrapped_card_reports_the_card_not_a_phone()
    {
        var matches = new PiiScanner().Scan("card is 4111 1111 1111\n1111 thanks");

        var match = Assert.Single(matches);
        Assert.Equal(PiiType.PaymentCard, match.Type);
        Assert.Equal("4111 1111 1111\n1111", match.Value);
    }

    [Fact]
    public void Three_or_more_whitespace_characters_break_the_run()
    {
        TestSupport.AssertNone(Scanner, "card is 4111   1111   1111   1111 thanks");
    }

    [Fact]
    public void Two_adjacent_space_separated_cards_are_both_redacted()
    {
        var matches = Scanner.Scan("cards 4111111111111111 5500005555555559 end");

        Assert.Equal(2, matches.Count);
        Assert.Equal("4111111111111111", matches[0].Value);
        Assert.Equal("5500005555555559", matches[1].Value);
    }

    [Theory]
    [InlineData("Paid with 4111111111111111 200 naira", "4111111111111111")]
    [InlineData("4111 1111 1111 1111 200", "4111 1111 1111 1111")]
    [InlineData("4111111111111111\n200", "4111111111111111")]
    [InlineData("card 4111111111111111  1234 end", "4111111111111111")]
    [InlineData("card 4111111111111111\t9999 end", "4111111111111111")]
    public void Card_followed_by_whitespace_and_more_digits_still_redacts_the_pan(string text, string pan)
    {
        var match = TestSupport.AssertSingle(Scanner, text, PiiType.PaymentCard);
        Assert.Equal(pan, match.Value);
        Assert.Equal("visa", match.Metadata);
    }

    [Fact]
    public void The_trailing_amount_after_a_pan_is_left_intact()
    {
        var result = PiiRedactor.Redact("Paid with 4111111111111111 200 naira");

        Assert.Equal("Paid with 411111******1111 200 naira", result.Text);
    }

    [Fact]
    public void A_leading_luhn_valid_card_in_a_grouped_run_is_redacted()
    {
        var match = TestSupport.AssertSingle(Scanner, "4111 1111 1111 1111 1111 1111", PiiType.PaymentCard);
        Assert.Equal("4111 1111 1111 1111", match.Value);
    }

    [Fact]
    public void Short_trailing_digit_groups_that_are_not_cards_are_not_reported()
    {
        TestSupport.AssertNone(Scanner, "amount 4111111111111112 200 ngn");
    }
}

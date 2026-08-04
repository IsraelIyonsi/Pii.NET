using PiiNet;

namespace PiiNet.Tests.Scanning;

public sealed class OverlapResolutionTests
{
    private static readonly PiiScanner FullScanner = new();

    [Fact]
    public void Card_number_inside_a_longer_digit_run_is_not_reported()
    {
        Assert.Empty(FullScanner.Scan("ref 94111111111111111120 end"));
    }

    [Fact]
    public void Email_containing_a_phone_like_digit_string_is_reported_once_as_email()
    {
        var match = Assert.Single(FullScanner.Scan("mail user+2347032050662@example.com please"));
        Assert.Equal(PiiType.Email, match.Type);
        Assert.Equal("user+2347032050662@example.com", match.Value);
    }

    [Fact]
    public void Jwt_containing_digit_runs_is_reported_once_as_secret()
    {
        var match = Assert.Single(FullScanner.Scan($"token {TestSupport.TestJwt} end"));
        Assert.Equal(PiiType.Secret, match.Type);
        Assert.Equal("jwt", match.Metadata);
    }

    [Fact]
    public void Spaced_amex_that_also_parses_as_a_phone_wins_as_card_on_confidence()
    {
        var match = Assert.Single(FullScanner.Scan("charge 3782 822463 10005 now"));
        Assert.Equal(PiiType.PaymentCard, match.Type);
        Assert.Equal("amex", match.Metadata);
    }

    [Fact]
    public void Dashed_ssn_is_reported_as_ssn_not_phone()
    {
        var match = Assert.Single(FullScanner.Scan("ssn 123-45-6789 end"));
        Assert.Equal(PiiType.Ssn, match.Type);
    }

    [Fact]
    public void Iban_digit_tail_is_not_also_reported_as_card_or_phone()
    {
        var match = Assert.Single(FullScanner.Scan("pay GB82WEST12345698765432 now"));
        Assert.Equal(PiiType.Iban, match.Type);
    }

    [Fact]
    public void Disjoint_matches_of_different_types_are_all_reported_in_position_order()
    {
        var matches = FullScanner.Scan("bvn 22212345678 card 5060990000000008 ip 197.210.64.12");

        Assert.Equal(3, matches.Count);
        Assert.Equal(PiiType.Bvn, matches[0].Type);
        Assert.Equal(PiiType.PaymentCard, matches[1].Type);
        Assert.Equal(PiiType.IpAddress, matches[2].Type);
    }

    [Fact]
    public void Longest_match_wins_regardless_of_recognizer_registration_order()
    {
        var scanner = new PiiScanner(
        [
            new StubRecognizer("short", [new PiiMatch(PiiType.Phone, 0, 5, "01234", PiiConfidence.High)]),
            new StubRecognizer("long", [new PiiMatch(PiiType.Nin, 0, 8, "01234567", PiiConfidence.Medium)]),
        ]);

        var match = Assert.Single(scanner.Scan("01234567"));
        Assert.Equal(PiiType.Nin, match.Type);
    }

    [Fact]
    public void Equal_length_overlaps_go_to_the_leftmost_match()
    {
        var scanner = new PiiScanner(
        [
            new StubRecognizer("right", [new PiiMatch(PiiType.Phone, 2, 5, "23456", PiiConfidence.High)]),
            new StubRecognizer("left", [new PiiMatch(PiiType.Nin, 0, 5, "01234", PiiConfidence.Medium)]),
        ]);

        var match = Assert.Single(scanner.Scan("0123456789"));
        Assert.Equal(PiiType.Nin, match.Type);
    }

    [Fact]
    public void Identical_spans_go_to_the_higher_confidence()
    {
        var scanner = new PiiScanner(
        [
            new StubRecognizer("medium", [new PiiMatch(PiiType.Phone, 0, 5, "01234", PiiConfidence.Medium)]),
            new StubRecognizer("high", [new PiiMatch(PiiType.Ssn, 0, 5, "01234", PiiConfidence.High)]),
        ]);

        var match = Assert.Single(scanner.Scan("0123456789"));
        Assert.Equal(PiiType.Ssn, match.Type);
    }

    [Fact]
    public void Identical_spans_and_confidence_go_to_the_earlier_registered_recognizer()
    {
        var scanner = new PiiScanner(
        [
            new StubRecognizer("first", [new PiiMatch(PiiType.Phone, 0, 5, "01234", PiiConfidence.Medium)]),
            new StubRecognizer("second", [new PiiMatch(PiiType.Ssn, 0, 5, "01234", PiiConfidence.Medium)]),
        ]);

        var match = Assert.Single(scanner.Scan("0123456789"));
        Assert.Equal(PiiType.Phone, match.Type);
    }

    private sealed class StubRecognizer(string name, IReadOnlyList<PiiMatch> matches) : IPiiRecognizer
    {
        public string Name => name;

        public IReadOnlyList<PiiMatch> Detect(string text) => matches;
    }
}

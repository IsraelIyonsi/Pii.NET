using PiiNet;

namespace PiiNet.Tests.Api;

public sealed class PublicApiTests
{
    [Fact]
    public void Null_arguments_throw_argument_null_exception()
    {
        Assert.Throws<ArgumentNullException>(() => Pii.Scan(null!));
        Assert.Throws<ArgumentNullException>(() => Pii.Redact(null!));
        Assert.Throws<ArgumentNullException>(() => new PiiScanner().Scan(null!));
        Assert.Throws<ArgumentNullException>(() => PiiRedactor.Redact(null!));
        Assert.Throws<ArgumentNullException>(() => new PiiScanner((IEnumerable<IPiiRecognizer>)null!));
    }

    [Fact]
    public void Try_variants_return_false_on_null_instead_of_throwing()
    {
        Assert.False(Pii.TryScan(null, out var matches));
        Assert.Empty(matches);

        Assert.False(Pii.TryRedact(null, out var result));
        Assert.Null(result);

        Assert.False(new PiiScanner().TryScan(null, out _));
        Assert.False(PiiRedactor.TryRedact(null, out _));
    }

    [Fact]
    public void Pii_redact_uses_mask_mode_and_all_recognizers_by_default()
    {
        var result = Pii.Redact("mail a@b.co bvn 22212345678");

        Assert.Equal("mail *@**** bvn ***********", result.Text);
        Assert.Equal(2, result.Matches.Count);
        Assert.Null(result.Vault);
    }

    [Fact]
    public void Pii_scan_equals_a_default_scanner_scan()
    {
        const string Text = "mail a@b.co card 4111111111111111";
        var viaStatic = Pii.Scan(Text);
        var viaScanner = new PiiScanner().Scan(Text);

        Assert.Equal(viaScanner.Count, viaStatic.Count);
        for (var i = 0; i < viaStatic.Count; i++)
        {
            Assert.Equal(viaScanner[i].Type, viaStatic[i].Type);
            Assert.Equal(viaScanner[i].Start, viaStatic[i].Start);
            Assert.Equal(viaScanner[i].Value, viaStatic[i].Value);
        }
    }

    [Fact]
    public void Matches_reference_offsets_in_the_original_text()
    {
        const string Text = "pay 4111111111111111 to a@b.co";
        var result = Pii.Redact(Text);

        foreach (var match in result.Matches)
        {
            Assert.Equal(match.Value, Text.Substring(match.Start, match.Length));
            Assert.Equal(match.Start + match.Length, match.End);
        }
    }

    [Fact]
    public void PiiMatch_constructor_validates_its_arguments()
    {
        Assert.Throws<ArgumentNullException>(() => new PiiMatch(PiiType.Email, 0, 4, null!, PiiConfidence.High));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PiiMatch(PiiType.Email, -1, 4, "a@bc", PiiConfidence.High));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PiiMatch(PiiType.Email, 0, 0, "", PiiConfidence.High));
        Assert.Throws<ArgumentException>(() => new PiiMatch(PiiType.Email, 0, 5, "a@bc", PiiConfidence.High));
    }

    [Fact]
    public void Try_scan_succeeds_on_ordinary_text()
    {
        Assert.True(Pii.TryScan("mail a@b.co", out var matches));
        Assert.Single(matches);
    }

    [Fact]
    public void Try_redact_succeeds_on_ordinary_text()
    {
        Assert.True(Pii.TryRedact("mail a@b.co", out var result));
        Assert.Equal("mail *@****", result!.Text);
    }

    [Fact]
    public void Redaction_options_defaults_are_documented_values()
    {
        var options = new RedactionOptions();

        Assert.Equal(RedactionMode.Mask, options.Mode);
        Assert.Null(options.Recognizers);
        Assert.True(options.MaskCardKeepFirstSixLastFour);
        Assert.False(options.MaskEmailKeepDomain);
        Assert.Null(options.HashSalt);
        Assert.Equal(RedactionOptions.MaxHashLength, options.HashLength);
    }
}

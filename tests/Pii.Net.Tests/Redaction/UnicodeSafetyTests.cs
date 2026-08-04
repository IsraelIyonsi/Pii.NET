using PiiNet;

namespace PiiNet.Tests.Redaction;

public sealed class UnicodeSafetyTests
{
    [Fact]
    public void Offsets_are_correct_after_astral_plane_emoji()
    {
        const string Text = "\U0001F389\U0001F389 contact john@example.com now";
        var match = Assert.Single(Pii.Scan(Text));

        Assert.Equal(Text.IndexOf("john@example.com", StringComparison.Ordinal), match.Start);
        Assert.Equal("john@example.com", Text.Substring(match.Start, match.Length));
    }

    [Fact]
    public void Redaction_preserves_surrounding_emoji()
    {
        const string Text = "\U0001F4E7 john@example.com \U0001F389";
        var options = new RedactionOptions { Mode = RedactionMode.Placeholder };
        Assert.Equal("\U0001F4E7 <EMAIL> \U0001F389", PiiRedactor.Redact(Text, options).Text);
    }

    [Fact]
    public void Pii_adjacent_to_emoji_without_spaces_is_still_detected()
    {
        const string Text = "\U0001F4E7john@example.com\U0001F389";
        var match = Assert.Single(Pii.Scan(Text));
        Assert.Equal("john@example.com", match.Value);
    }

    [Fact]
    public void Pii_inside_rtl_text_is_detected_with_correct_offsets()
    {
        const string Text = "اتصل +2347032050662 الآن";
        var match = Assert.Single(Pii.Scan(Text));

        Assert.Equal(PiiType.Phone, match.Type);
        Assert.Equal("+2347032050662", match.Value);
        Assert.Equal(Text.IndexOf('+'), match.Start);
    }

    [Fact]
    public void Vault_round_trip_preserves_unicode_exactly()
    {
        const string Text = "\U0001F510 card 4111111111111111 مرحبا a@b.co \U0001F389";
        var result = PiiRedactor.Redact(Text, new RedactionOptions { Mode = RedactionMode.Vault });

        Assert.Equal(2, result.Matches.Count);
        Assert.Equal(Text, result.Vault!.Restore(result.Text));
    }

    [Fact]
    public void Mask_mode_keeps_unicode_outside_matches_untouched()
    {
        const string Text = "Über: a@b.co fertig";
        var result = Pii.Redact(Text);
        Assert.Equal("Über: *@**** fertig", result.Text);
    }
}

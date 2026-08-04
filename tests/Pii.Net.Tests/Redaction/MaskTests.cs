using PiiNet;

namespace PiiNet.Tests.Redaction;

public sealed class MaskTests
{
    [Fact]
    public void Card_mask_keeps_first_six_and_last_four_digits_by_default()
    {
        var result = Pii.Redact("card 4111 1111 1111 1111 on file");
        Assert.Equal("card 4111 11** **** 1111 on file", result.Text);
    }

    [Fact]
    public void Card_mask_can_be_configured_to_mask_every_digit()
    {
        var options = new RedactionOptions { MaskCardKeepFirstSixLastFour = false };
        var result = PiiRedactor.Redact("card 4111 1111 1111 1111 on file", options);
        Assert.Equal("card **** **** **** **** on file", result.Text);
    }

    [Fact]
    public void Email_mask_hides_everything_but_the_at_sign_by_default()
    {
        var result = Pii.Redact("from john.doe@example.com today");
        Assert.Equal("from ********@*********** today", result.Text);
    }

    [Fact]
    public void Email_mask_can_keep_the_domain()
    {
        var options = new RedactionOptions { MaskEmailKeepDomain = true };
        var result = PiiRedactor.Redact("from john.doe@example.com today", options);
        Assert.Equal("from ********@example.com today", result.Text);
    }

    [Fact]
    public void Phone_mask_keeps_the_country_code_and_last_two_digits()
    {
        var result = Pii.Redact("call +234 703 205 0662 now");
        Assert.Equal("call +234 *** *** **62 now", result.Text);
    }

    [Fact]
    public void Local_phone_mask_keeps_only_the_last_two_digits()
    {
        var result = Pii.Redact("call 0803-123-4567 now");
        Assert.Equal("call ****-***-**67 now", result.Text);
    }

    [Fact]
    public void Ssn_mask_keeps_the_last_four_digits()
    {
        var result = Pii.Redact("ssn 123-45-6789 end");
        Assert.Equal("ssn ***-**-6789 end", result.Text);
    }

    [Fact]
    public void Iban_mask_keeps_the_country_code_and_last_four_characters()
    {
        var result = Pii.Redact("iban GB82WEST12345698765432 end");
        Assert.Equal("iban GB****************5432 end", result.Text);
    }

    [Fact]
    public void Nin_and_bvn_masks_hide_every_digit()
    {
        Assert.Equal("nin *********** end", Pii.Redact("nin 12345678901 end").Text);
        Assert.Equal("bvn *********** end", Pii.Redact("bvn 22212345678 end").Text);
    }

    [Fact]
    public void Ip_mask_keeps_the_separators()
    {
        Assert.Equal("ip ***.***.**.** end", Pii.Redact("ip 197.210.64.12 end").Text);
        Assert.Equal("host ****:***::* end", Pii.Redact("host 2001:db8::1 end").Text);
    }

    [Fact]
    public void Mac_mask_keeps_the_separators()
    {
        var result = Pii.Redact("mac 00:1A:2B:3C:4D:5E end");
        Assert.Equal("mac **:**:**:**:**:** end", result.Text);
    }

    [Fact]
    public void Secret_mask_hides_every_character()
    {
        var result = Pii.Redact("key sk-AbCdEf1234567890GhIjKl end");
        Assert.Equal($"key {new string('*', "sk-AbCdEf1234567890GhIjKl".Length)} end", result.Text);
    }

    [Fact]
    public void Dob_mask_keeps_the_separators()
    {
        var result = Pii.Redact("born 14/05/1990 in Lagos");
        Assert.Equal("born **/**/**** in Lagos", result.Text);
    }

    [Fact]
    public void Mask_mode_preserves_the_overall_text_length()
    {
        const string Text = "mail a@b.co card 4111111111111111 ip 8.8.8.8 iban GB82WEST12345698765432";
        var result = Pii.Redact(Text);
        Assert.Equal(Text.Length, result.Text.Length);
    }

    [Fact]
    public void Text_without_pii_is_returned_unchanged()
    {
        const string Text = "no personal data in this sentence at all";
        var result = Pii.Redact(Text);
        Assert.Same(Text, result.Text);
        Assert.Empty(result.Matches);
    }
}

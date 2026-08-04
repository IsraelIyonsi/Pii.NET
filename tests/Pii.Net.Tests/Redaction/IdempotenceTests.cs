using PiiNet;

namespace PiiNet.Tests.Redaction;

/// <summary>
/// Redacting already-redacted text must change nothing: replacement shapes are chosen so
/// they never re-trigger a recognizer. The one documented exception is hash mode inside a
/// gating context (a hex digest after the word Bearer still looks like a token), so the hash
/// input here avoids bearer-prefixed secrets.
/// </summary>
public sealed class IdempotenceTests
{
    private const string Ticket =
        "From chidi.okafor@example.com: my Verve card 5060 9900 0000 0008 was charged twice, "
        + "bvn 22212345678, ssn 123-45-6789, iban GB82WEST12345698765432, call +234 703 205 0662, "
        + "dob 14/05/1990, ip 197.210.64.12, mac 00:1A:2B:3C:4D:5E, key sk-AbCdEf1234567890GhIjKl.";

    [Theory]
    [InlineData(RedactionMode.Mask)]
    [InlineData(RedactionMode.Placeholder)]
    [InlineData(RedactionMode.Vault)]
    public void Redacting_redacted_text_changes_nothing(RedactionMode mode)
    {
        var options = new RedactionOptions { Mode = mode };
        var once = PiiRedactor.Redact(Ticket, options).Text;
        var twice = PiiRedactor.Redact(once, options).Text;

        Assert.Equal(once, twice);
    }

    [Fact]
    public void Hash_redaction_is_idempotent_outside_gating_contexts()
    {
        const string Text = "mail a@b.co card 4111111111111111 iban GB82WEST12345698765432 ip 8.8.8.8";
        var options = new RedactionOptions { Mode = RedactionMode.Hash };
        var once = PiiRedactor.Redact(Text, options).Text;
        var twice = PiiRedactor.Redact(once, options).Text;

        Assert.Equal(once, twice);
    }

    [Fact]
    public void Masked_output_produces_no_further_matches()
    {
        var once = Pii.Redact(Ticket);
        var again = Pii.Scan(once.Text);

        Assert.NotEmpty(once.Matches);
        Assert.Empty(again);
    }
}

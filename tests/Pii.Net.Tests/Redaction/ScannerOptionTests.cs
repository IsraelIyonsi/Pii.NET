using PiiNet;

namespace PiiNet.Tests.Redaction;

public sealed class ScannerOptionTests
{
    [Fact]
    public void A_custom_scanner_drives_all_redaction_modes()
    {
        var options = new RedactionOptions
        {
            Scanner = new PiiScanner(RecognizerNames.Email),
        };
        var result = PiiRedactor.Redact("mail a@b.co card 4111111111111111", options);

        Assert.Equal("mail *@**** card 4111111111111111", result.Text);
        Assert.Single(result.Matches);
    }

    [Fact]
    public void A_custom_recognizer_flows_through_vault_mode()
    {
        var options = new RedactionOptions
        {
            Mode = RedactionMode.Vault,
            Scanner = new PiiScanner([new TicketIdRecognizer()]),
        };
        const string Original = "escalate TICKET-9271 to tier two";
        var result = PiiRedactor.Redact(Original, options);

        var entry = Assert.Single(result.Vault!.Entries);
        Assert.Equal("TICKET-9271", entry.Value);
        Assert.DoesNotContain("TICKET-9271", result.Text, StringComparison.Ordinal);
        Assert.Equal(Original, result.Vault.Restore(result.Text));
    }

    [Fact]
    public void A_custom_recognizer_flows_through_placeholder_and_hash_modes()
    {
        var scanner = new PiiScanner([new TicketIdRecognizer()]);

        var placeholder = PiiRedactor.Redact(
            "escalate TICKET-9271 now", new RedactionOptions { Mode = RedactionMode.Placeholder, Scanner = scanner });
        Assert.Equal("escalate <SECRET:ticket> now", placeholder.Text);

        var hash = PiiRedactor.Redact(
            "escalate TICKET-9271 now", new RedactionOptions { Mode = RedactionMode.Hash, HashLength = 16, Scanner = scanner });
        Assert.DoesNotContain("TICKET-9271", hash.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Setting_both_scanner_and_recognizers_throws()
    {
        var options = new RedactionOptions
        {
            Scanner = new PiiScanner(),
            Recognizers = [RecognizerNames.Email],
        };

        Assert.Throws<ArgumentException>(() => PiiRedactor.Redact("text", options));
        Assert.False(PiiRedactor.TryRedact("text", options, out var result));
        Assert.Null(result);
    }

    [Fact]
    public void Scanner_option_defaults_to_null()
    {
        Assert.Null(new RedactionOptions().Scanner);
    }

    private sealed class TicketIdRecognizer : IPiiRecognizer
    {
        private const string Prefix = "TICKET-";

        public string Name => "ticket";

        public IReadOnlyList<PiiMatch> Detect(string text)
        {
            var index = text.IndexOf(Prefix, StringComparison.Ordinal);
            if (index < 0)
            {
                return [];
            }

            var end = index + Prefix.Length;
            while (end < text.Length && char.IsAsciiDigit(text[end]))
            {
                end++;
            }

            return [new PiiMatch(PiiType.Secret, index, end - index, text[index..end], PiiConfidence.High, "ticket")];
        }
    }
}

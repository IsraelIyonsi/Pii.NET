using PiiNet;

namespace PiiNet.Tests.EndToEnd;

/// <summary>
/// One realistic support-ticket paragraph, asserted end to end: every expected match,
/// then the exact output of every redaction mode.
/// </summary>
public sealed class SupportTicketTests
{
    private const string Email = "chidi.okafor@example.com";
    private const string VerveCard = "5060 9900 0000 0008";
    private const string Bvn = "22212345678";
    private const string Ip = "197.210.64.12";

    private static readonly string Ticket =
        "Subject: double charge on order 48213. Hi team, my card was charged twice. "
        + $"Customer email: {Email}. I paid with my Verve card {VerveCard} and my bvn is {Bvn} "
        + $"if you need it for verification. Session token: {TestSupport.TestJwt} came from IP {Ip}.";

    [Fact]
    public void Every_expected_match_is_found_with_type_confidence_and_metadata()
    {
        var matches = Pii.Scan(Ticket);

        Assert.Equal(5, matches.Count);

        Assert.Equal(PiiType.Email, matches[0].Type);
        Assert.Equal(Email, matches[0].Value);
        Assert.Equal(PiiConfidence.High, matches[0].Confidence);

        Assert.Equal(PiiType.PaymentCard, matches[1].Type);
        Assert.Equal(VerveCard, matches[1].Value);
        Assert.Equal("verve", matches[1].Metadata);
        Assert.Equal(PiiConfidence.High, matches[1].Confidence);

        Assert.Equal(PiiType.Bvn, matches[2].Type);
        Assert.Equal(Bvn, matches[2].Value);
        Assert.Equal(PiiConfidence.Medium, matches[2].Confidence);

        Assert.Equal(PiiType.Secret, matches[3].Type);
        Assert.Equal(TestSupport.TestJwt, matches[3].Value);
        Assert.Equal("jwt", matches[3].Metadata);

        Assert.Equal(PiiType.IpAddress, matches[4].Type);
        Assert.Equal(Ip, matches[4].Value);
        Assert.Equal("v4", matches[4].Metadata);
    }

    [Fact]
    public void Mask_mode_masks_every_match_type_aware()
    {
        var expected = Ticket
            .Replace(Email, "************@***********", StringComparison.Ordinal)
            .Replace(VerveCard, "5060 99** **** 0008", StringComparison.Ordinal)
            .Replace(Bvn, "***********", StringComparison.Ordinal)
            .Replace(TestSupport.TestJwt, new string('*', TestSupport.TestJwt.Length), StringComparison.Ordinal)
            .Replace(Ip, "***.***.**.**", StringComparison.Ordinal);

        Assert.Equal(expected, Pii.Redact(Ticket).Text);
    }

    [Fact]
    public void Placeholder_mode_emits_stable_typed_tokens()
    {
        var expected = Ticket
            .Replace(Email, "<EMAIL>", StringComparison.Ordinal)
            .Replace(VerveCard, "<CARD:verve:0008>", StringComparison.Ordinal)
            .Replace(Bvn, "<BVN>", StringComparison.Ordinal)
            .Replace(TestSupport.TestJwt, "<SECRET:jwt>", StringComparison.Ordinal)
            .Replace(Ip, "<IP:v4>", StringComparison.Ordinal);

        var result = PiiRedactor.Redact(Ticket, new RedactionOptions { Mode = RedactionMode.Placeholder });
        Assert.Equal(expected, result.Text);
    }

    [Fact]
    public void Hash_mode_removes_every_original_value_deterministically()
    {
        var options = new RedactionOptions { Mode = RedactionMode.Hash, HashSalt = "ticket", HashLength = 16 };
        var first = PiiRedactor.Redact(Ticket, options);
        var second = PiiRedactor.Redact(Ticket, options);

        Assert.Equal(first.Text, second.Text);
        Assert.DoesNotContain(Email, first.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(VerveCard, first.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(Bvn, first.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(TestSupport.TestJwt, first.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(Ip, first.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Vault_mode_tokenizes_and_restores_the_original_ticket()
    {
        var result = PiiRedactor.Redact(Ticket, new RedactionOptions { Mode = RedactionMode.Vault });

        Assert.Equal(5, result.Vault!.Count);
        var nonceMatch = System.Text.RegularExpressions.Regex.Match(result.Text, "<EMAIL:1:([0-9a-f]{6})>");
        Assert.True(nonceMatch.Success, "expected a nonce-bearing <EMAIL:1:nonce> token");
        var nonce = nonceMatch.Groups[1].Value;
        Assert.Contains($"<CARD:2:{nonce}>", result.Text, StringComparison.Ordinal);
        Assert.Contains($"<BVN:3:{nonce}>", result.Text, StringComparison.Ordinal);
        Assert.Contains($"<SECRET:4:{nonce}>", result.Text, StringComparison.Ordinal);
        Assert.Contains($"<IP:5:{nonce}>", result.Text, StringComparison.Ordinal);
        Assert.Equal(Ticket, result.Vault.Restore(result.Text));
    }

    [Fact]
    public void The_llm_prompt_one_liner_from_the_readme_works()
    {
        var safe = Pii.Redact(Ticket).Text;

        Assert.DoesNotContain(Email, safe, StringComparison.Ordinal);
        Assert.DoesNotContain("5060 9900", safe, StringComparison.Ordinal);
        Assert.DoesNotContain(Bvn, safe, StringComparison.Ordinal);
    }
}

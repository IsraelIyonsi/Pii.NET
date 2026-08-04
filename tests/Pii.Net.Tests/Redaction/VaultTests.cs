using System.Text.RegularExpressions;
using PiiNet;

namespace PiiNet.Tests.Redaction;

public sealed partial class VaultTests
{
    private static readonly RedactionOptions Options = new() { Mode = RedactionMode.Vault };

    [GeneratedRegex("^<([A-Z]+):([0-9]+):([0-9a-f]{6})>$")]
    private static partial Regex TokenShape();

    private static string NonceOf(RedactionResult result)
    {
        var key = result.Vault!.Entries.Keys.First();
        var match = TokenShape().Match(key);
        Assert.True(match.Success, $"vault key '{key}' does not have the <TYPE:n:nonce> shape");
        return match.Groups[3].Value;
    }

    [Fact]
    public void Vault_tokens_are_typed_ordinal_and_nonce_bearing()
    {
        var result = PiiRedactor.Redact("mail a@b.co card 4111111111111111 ip 8.8.8.8", Options);

        var nonce = NonceOf(result);
        Assert.Equal($"mail <EMAIL:1:{nonce}> card <CARD:2:{nonce}> ip <IP:3:{nonce}>", result.Text);
    }

    [Fact]
    public void Every_token_in_one_call_shares_one_nonce_and_calls_differ()
    {
        var first = PiiRedactor.Redact("mail a@b.co and c@d.org", Options);
        var second = PiiRedactor.Redact("mail a@b.co and c@d.org", Options);

        var firstNonces = first.Vault!.Entries.Keys
            .Select(key => TokenShape().Match(key).Groups[3].Value)
            .ToArray();
        Assert.Equal(2, firstNonces.Length);
        Assert.Equal(firstNonces[0], firstNonces[1]);
        Assert.NotEqual(NonceOf(first), NonceOf(second));
    }

    [Fact]
    public void Restore_survives_literal_token_in_input()
    {
        const string Original = "one <CARD:2> literal, then card 4111111111111111 and email a@b.co";
        var result = PiiRedactor.Redact(Original, Options);

        Assert.Contains("<CARD:2> literal", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("4111111111111111", result.Text, StringComparison.Ordinal);
        Assert.Equal(Original, result.Vault!.Restore(result.Text));
    }

    [Fact]
    public void Planted_tokens_stay_literal_and_real_pii_returns_only_to_its_original_position()
    {
        const string Original =
            "note <CARD:1> and <EMAIL:1> are literals; real mail chidi@example.com card 4111111111111111";
        var result = PiiRedactor.Redact(Original, Options);

        Assert.Contains("note <CARD:1> and <EMAIL:1> are literals;", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("chidi@example.com", result.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("4111111111111111", result.Text, StringComparison.Ordinal);

        var restored = result.Vault!.Restore(result.Text);
        Assert.Equal(Original, restored);
        Assert.Equal(
            Original.IndexOf("chidi@example.com", StringComparison.Ordinal),
            restored.IndexOf("chidi@example.com", StringComparison.Ordinal));
        Assert.Equal(
            restored.IndexOf("chidi@example.com", StringComparison.Ordinal),
            restored.LastIndexOf("chidi@example.com", StringComparison.Ordinal));
    }

    [Fact]
    public void Restore_round_trips_to_the_original_text()
    {
        const string Original = "mail a@b.co, card 4111 1111 1111 1111, bvn 22212345678, ip 197.210.64.12";
        var result = PiiRedactor.Redact(Original, Options);

        Assert.NotNull(result.Vault);
        Assert.DoesNotContain("a@b.co", result.Text, StringComparison.Ordinal);
        Assert.Equal(Original, result.Vault!.Restore(result.Text));
    }

    [Fact]
    public void Duplicate_values_get_distinct_tokens_and_both_restore()
    {
        const string Original = "first a@b.co then a@b.co again";
        var result = PiiRedactor.Redact(Original, Options);

        var nonce = NonceOf(result);
        Assert.Equal($"first <EMAIL:1:{nonce}> then <EMAIL:2:{nonce}> again", result.Text);
        Assert.Equal(2, result.Vault!.Count);
        Assert.Equal(Original, result.Vault.Restore(result.Text));
    }

    [Fact]
    public void Vault_entries_map_tokens_to_original_values()
    {
        var result = PiiRedactor.Redact("card 4111111111111111 end", Options);

        var entry = Assert.Single(result.Vault!.Entries);
        var shape = TokenShape().Match(entry.Key);
        Assert.True(shape.Success, $"vault key '{entry.Key}' does not have the <TYPE:n:nonce> shape");
        Assert.Equal("CARD", shape.Groups[1].Value);
        Assert.Equal("1", shape.Groups[2].Value);
        Assert.Equal("4111111111111111", entry.Value);
    }

    [Fact]
    public void Restore_leaves_unrelated_text_unchanged()
    {
        var result = PiiRedactor.Redact("mail a@b.co now", Options);
        Assert.Equal("no tokens here", result.Vault!.Restore("no tokens here"));
    }

    [Fact]
    public void Restore_of_null_throws()
    {
        var result = PiiRedactor.Redact("mail a@b.co now", Options);
        Assert.Throws<ArgumentNullException>(() => result.Vault!.Restore(null!));
    }

    [Fact]
    public void Vault_mode_with_no_matches_returns_an_empty_vault()
    {
        var result = PiiRedactor.Redact("nothing sensitive here", Options);
        Assert.NotNull(result.Vault);
        Assert.Equal(0, result.Vault!.Count);
    }

    [Fact]
    public void Non_vault_modes_return_a_null_vault()
    {
        Assert.Null(Pii.Redact("mail a@b.co now").Vault);
        Assert.Null(PiiRedactor.Redact("mail a@b.co now", new RedactionOptions { Mode = RedactionMode.Placeholder }).Vault);
        Assert.Null(PiiRedactor.Redact("mail a@b.co now", new RedactionOptions { Mode = RedactionMode.Hash }).Vault);
    }

    [Fact]
    public void Vault_count_matches_the_match_count()
    {
        var result = PiiRedactor.Redact("a@b.co and 4111111111111111 and 8.8.8.8", Options);
        Assert.Equal(result.Matches.Count, result.Vault!.Count);
        Assert.Equal(3, result.Vault.Count);
    }
}

using PiiNet;

namespace PiiNet.Tests.Redaction;

public sealed class VaultTests
{
    private static readonly RedactionOptions Options = new() { Mode = RedactionMode.Vault };

    [Fact]
    public void Vault_tokens_are_typed_and_ordinal()
    {
        var result = PiiRedactor.Redact("mail a@b.co card 4111111111111111 ip 8.8.8.8", Options);
        Assert.Equal("mail <EMAIL:1> card <CARD:2> ip <IP:3>", result.Text);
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

        Assert.Equal("first <EMAIL:1> then <EMAIL:2> again", result.Text);
        Assert.Equal(2, result.Vault!.Count);
        Assert.Equal(Original, result.Vault.Restore(result.Text));
    }

    [Fact]
    public void Vault_entries_map_tokens_to_original_values()
    {
        var result = PiiRedactor.Redact("card 4111111111111111 end", Options);

        var entry = Assert.Single(result.Vault!.Entries);
        Assert.Equal("<CARD:1>", entry.Key);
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

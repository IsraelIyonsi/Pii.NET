using System.Security.Cryptography;
using System.Text;
using PiiNet;

namespace PiiNet.Tests.Redaction;

public sealed class HashTests
{
    private const string Text = "contact a@b.co about the account";

    [Fact]
    public void Hash_replacement_is_the_lowercase_sha256_hex_of_the_value()
    {
        var options = new RedactionOptions { Mode = RedactionMode.Hash };
        var result = PiiRedactor.Redact(Text, options);

        var expected = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("a@b.co"))).ToLowerInvariant();
        Assert.Equal($"contact {expected} about the account", result.Text);
    }

    [Fact]
    public void Hashing_is_deterministic_across_calls()
    {
        var options = new RedactionOptions { Mode = RedactionMode.Hash };
        Assert.Equal(PiiRedactor.Redact(Text, options).Text, PiiRedactor.Redact(Text, options).Text);
    }

    [Fact]
    public void The_same_value_hashes_identically_for_correlation()
    {
        var options = new RedactionOptions { Mode = RedactionMode.Hash, HashLength = 16 };
        var result = PiiRedactor.Redact("a@b.co wrote to a@b.co", options);

        var tokens = result.Text.Split(" wrote to ");
        Assert.Equal(tokens[0], tokens[1]);
        Assert.Equal(16, tokens[0].Length);
    }

    [Fact]
    public void A_salt_changes_the_hash()
    {
        var unsalted = PiiRedactor.Redact(Text, new RedactionOptions { Mode = RedactionMode.Hash });
        var salted = PiiRedactor.Redact(Text, new RedactionOptions { Mode = RedactionMode.Hash, HashSalt = "pepper" });
        Assert.NotEqual(unsalted.Text, salted.Text);
    }

    [Fact]
    public void Salted_hash_matches_a_manual_computation()
    {
        var options = new RedactionOptions { Mode = RedactionMode.Hash, HashSalt = "s1", HashLength = 24 };
        var result = PiiRedactor.Redact(Text, options);

        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("s1a@b.co"))).ToLowerInvariant();
        Assert.Equal($"contact {digest[..24]} about the account", result.Text);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(0)]
    [InlineData(65)]
    [InlineData(-1)]
    public void Hash_length_outside_the_allowed_range_throws(int badLength)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RedactionOptions { HashLength = badLength });
    }

    [Theory]
    [InlineData(RedactionOptions.MinHashLength)]
    [InlineData(RedactionOptions.MaxHashLength)]
    public void Hash_length_boundaries_are_accepted(int length)
    {
        var options = new RedactionOptions { Mode = RedactionMode.Hash, HashLength = length };
        var result = PiiRedactor.Redact(Text, options);
        Assert.DoesNotContain("a@b.co", result.Text, StringComparison.Ordinal);
        Assert.Equal(Text.Length - "a@b.co".Length + length, result.Text.Length);
    }
}

using PiiNet;

namespace PiiNet.Tests.Redaction;

public sealed class PlaceholderTests
{
    private static readonly RedactionOptions Options = new() { Mode = RedactionMode.Placeholder };

    [Theory]
    [InlineData("pay with 4111111111111111 now", "pay with <CARD:visa:1111> now")]
    [InlineData("pay with 5060990000000008 now", "pay with <CARD:verve:0008> now")]
    [InlineData("pay with 378282246310005 now", "pay with <CARD:amex:0005> now")]
    [InlineData("pay with 9999999999999995 now", "pay with <CARD:unknown:9995> now")]
    public void Card_placeholders_carry_network_and_last_four(string text, string expected)
    {
        Assert.Equal(expected, PiiRedactor.Redact(text, Options).Text);
    }

    [Theory]
    [InlineData("from a@b.co now", "from <EMAIL> now")]
    [InlineData("call +2347032050662 now", "call <PHONE> now")]
    [InlineData("iban GB82WEST12345698765432 now", "iban <IBAN:GB> now")]
    [InlineData("nin 12345678901 now", "nin <NIN> now")]
    [InlineData("bvn 22212345678 now", "bvn <BVN> now")]
    [InlineData("ssn 123-45-6789 now", "ssn <SSN> now")]
    [InlineData("ip 197.210.64.12 now", "ip <IP:v4> now")]
    [InlineData("host ::1 now", "host <IP:v6> now")]
    [InlineData("mac 00:1A:2B:3C:4D:5E now", "mac <MAC> now")]
    [InlineData("key AKIAIOSFODNN7EXAMPLE now", "key <SECRET:aws-access-key-id> now")]
    [InlineData("born 14/05/1990 now", "born <DOB> now")]
    public void Placeholder_shapes_are_stable_and_typed(string text, string expected)
    {
        Assert.Equal(expected, PiiRedactor.Redact(text, Options).Text);
    }

    [Fact]
    public void Jwt_placeholder_names_the_provenance()
    {
        var result = PiiRedactor.Redact($"token {TestSupport.TestJwt} end", Options);
        Assert.Equal("token <SECRET:jwt> end", result.Text);
    }

    [Fact]
    public void Multiple_matches_each_get_their_own_placeholder()
    {
        var result = PiiRedactor.Redact("a@b.co and c@d.org", Options);
        Assert.Equal("<EMAIL> and <EMAIL>", result.Text);
    }
}

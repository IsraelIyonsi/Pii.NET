using PiiNet;

namespace PiiNet.Tests.Recognizers;

public sealed class SecretRecognizerTests
{
    private static readonly PiiScanner Scanner = new(RecognizerNames.Secret);

    [Fact]
    public void Detects_a_jwt_and_names_the_provenance()
    {
        var match = TestSupport.AssertSingle(Scanner, $"session {TestSupport.TestJwt} expired", PiiType.Secret);
        Assert.Equal(TestSupport.TestJwt, match.Value);
        Assert.Equal("jwt", match.Metadata);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Fact]
    public void Rejects_three_dotted_segments_whose_header_lacks_an_alg_member()
    {
        TestSupport.AssertNone(Scanner, "value eyJ0eXAiOiJKV1QifQ.eyJhIjoxfQ.c2lnbmF0dXJl here");
    }

    [Fact]
    public void Rejects_three_dotted_segments_whose_header_is_not_a_json_object_with_alg()
    {
        TestSupport.AssertNone(Scanner, "value eyJa.eyJhIjoxfQ.c2lnbmF0dXJl here");
    }

    [Fact]
    public void Detects_an_aws_access_key_id()
    {
        var match = TestSupport.AssertSingle(Scanner, "key AKIAIOSFODNN7EXAMPLE leaked", PiiType.Secret);
        Assert.Equal("AKIAIOSFODNN7EXAMPLE", match.Value);
        Assert.Equal("aws-access-key-id", match.Metadata);
        Assert.Equal(PiiConfidence.High, match.Confidence);
    }

    [Theory]
    [InlineData("AKIAIOSFODNN7EXAMPL")]
    [InlineData("AKIAIOSFODNN7EXAMPLES")]
    [InlineData("AKIAIOSFODNN7example")]
    public void Rejects_wrong_length_or_case_aws_keys(string invalid)
    {
        TestSupport.AssertNone(Scanner, $"key {invalid} leaked");
    }

    [Fact]
    public void Detects_a_github_token()
    {
        const string Token = "ghp_0123456789abcdefghijABCDEFGHIJklmnop";
        var match = TestSupport.AssertSingle(Scanner, $"push with {Token} failed", PiiType.Secret);
        Assert.Equal(Token, match.Value);
        Assert.Equal("github-token", match.Metadata);
    }

    [Fact]
    public void Detects_a_slack_token()
    {
        const string Token = "xoxb-123456789012-abcdefABCDEF";
        var match = TestSupport.AssertSingle(Scanner, $"bot uses {Token} today", PiiType.Secret);
        Assert.Equal(Token, match.Value);
        Assert.Equal("slack-token", match.Metadata);
    }

    [Fact]
    public void Detects_an_sk_prefixed_api_key()
    {
        const string Key = "sk-AbCdEf1234567890GhIjKl";
        var match = TestSupport.AssertSingle(Scanner, $"OPENAI_API_KEY={Key}", PiiType.Secret);
        Assert.Equal(Key, match.Value);
        Assert.Equal("openai-api-key", match.Metadata);
    }

    [Fact]
    public void Detects_a_bearer_token_at_medium_confidence()
    {
        const string Text = "Authorization: Bearer d4f8a9b2c3e17654abcd";
        var match = TestSupport.AssertSingle(Scanner, Text, PiiType.Secret);
        Assert.Equal("d4f8a9b2c3e17654abcd", match.Value);
        Assert.Equal("bearer-token", match.Metadata);
        Assert.Equal(PiiConfidence.Medium, match.Confidence);
    }

    [Fact]
    public void A_bearer_jwt_is_reported_once_with_jwt_provenance()
    {
        var match = TestSupport.AssertSingle(Scanner, $"Authorization: Bearer {TestSupport.TestJwt}", PiiType.Secret);
        Assert.Equal("jwt", match.Metadata);
    }

    [Theory]
    [InlineData("the bearer of good news arrived")]
    [InlineData("Bearer goodnewseveryonehere")]
    [InlineData("Bearer short1")]
    public void Rejects_prose_after_the_word_bearer(string text)
    {
        TestSupport.AssertNone(Scanner, text);
    }

    [Theory]
    [InlineData("sk-tooshort12345")]
    [InlineData("ghp_shorttoken")]
    [InlineData("xoxq-123456789012-abcdef")]
    public void Rejects_key_shapes_that_do_not_meet_their_contract(string invalid)
    {
        TestSupport.AssertNone(Scanner, $"value {invalid} here");
    }

    [Fact]
    public void Reports_correct_offsets()
    {
        const string Text = "first AKIAIOSFODNN7EXAMPLE then sk-AbCdEf1234567890GhIjKl";
        var matches = Scanner.Scan(Text);

        Assert.Equal(2, matches.Count);
        Assert.Equal(Text.IndexOf("AKIA", StringComparison.Ordinal), matches[0].Start);
        Assert.Equal(Text.IndexOf("sk-", StringComparison.Ordinal), matches[1].Start);
    }
}

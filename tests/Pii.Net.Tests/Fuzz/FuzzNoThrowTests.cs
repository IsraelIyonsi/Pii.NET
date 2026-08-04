using System.Text;
using PiiNet;

namespace PiiNet.Tests.Fuzz;

public sealed class FuzzNoThrowTests
{
    private const int FuzzIterations = 1000;
    private const int MaxFuzzLength = 300;
    private const int DeterministicSeed = 20260804;

    private static readonly char[] Palette =
    [
        'a', 'Z', '0', '9', '1', '5', ' ', '\t', '\n', '\r',
        '+', '-', '(', ')', '.', ':', '@', '/', '_', '%', '#', '<', '>', '"', '\'',
        'é', 'ل', 'א', '‏', '́', '�',
        '\ud83d', '\ude00', '\ud800', '\udfff',
        '\0', '\u001b',
    ];

    private static readonly string[] Seeds =
    [
        "bvn", "nin", "dob", "born", "Bearer", "sk-", "AKIA", "eyJ", "GB82",
        "4111111111111111", "+234", "123-45-", "::", "..", "@@",
    ];

    [Fact]
    public void Try_apis_never_throw_on_a_thousand_deterministic_nasty_inputs()
    {
        var random = new Random(DeterministicSeed);
        var modes = new[] { RedactionMode.Mask, RedactionMode.Placeholder, RedactionMode.Hash, RedactionMode.Vault };

        for (var iteration = 0; iteration < FuzzIterations; iteration++)
        {
            var input = BuildInput(random);

            Assert.True(Pii.TryScan(input, out _));
            foreach (var mode in modes)
            {
                var options = new RedactionOptions { Mode = mode };
                Assert.True(PiiRedactor.TryRedact(input, options, out var result));
                Assert.NotNull(result);

                if (mode == RedactionMode.Vault)
                {
                    Assert.Equal(input, result!.Vault!.Restore(result.Text));
                }
            }
        }
    }

    [Theory]
    [InlineData("\ud83d")]
    [InlineData("\ude00\ude00")]
    [InlineData("a@b.co\ud83d")]
    [InlineData("+234703205\ude00 0662")]
    [InlineData("bvn 2221234\ud8005678")]
    [InlineData("card 4111 1111 1111 1111\udfff")]
    public void Lone_surrogates_never_break_scanning_or_redaction(string input)
    {
        Assert.True(Pii.TryScan(input, out _));
        Assert.True(Pii.TryRedact(input, out var result));
        Assert.NotNull(result);
    }

    [Fact]
    public void Empty_string_scans_and_redacts_cleanly()
    {
        Assert.True(Pii.TryScan(string.Empty, out var matches));
        Assert.Empty(matches);
        Assert.True(Pii.TryRedact(string.Empty, out var result));
        Assert.Equal(string.Empty, result!.Text);
    }

    [Fact]
    public void A_huge_pathological_input_does_not_throw()
    {
        var builder = new StringBuilder(1_100_000);
        var random = new Random(DeterministicSeed + 1);
        while (builder.Length < 1_000_000)
        {
            builder.Append(BuildInput(random));
        }

        Assert.True(Pii.TryScan(builder.ToString(), out _));
    }

    private static string BuildInput(Random random)
    {
        var length = random.Next(MaxFuzzLength);
        var builder = new StringBuilder(length + 20);
        while (builder.Length < length)
        {
            if (random.Next(5) == 0)
            {
                builder.Append(Seeds[random.Next(Seeds.Length)]);
            }
            else
            {
                builder.Append(Palette[random.Next(Palette.Length)]);
            }

            if (random.Next(20) == 0)
            {
                builder.Append('1', random.Next(25));
            }
        }

        return builder.ToString();
    }
}

using System.Text.RegularExpressions;
using PiiNet;

namespace PiiNet.Tests.Errors;

public sealed class ErrorHandlingTests
{
    [Fact]
    public void Unknown_recognizer_name_in_options_throws_when_redacting()
    {
        var options = new RedactionOptions { Recognizers = ["email", "telepathy"] };
        var exception = Assert.Throws<ArgumentException>(() => PiiRedactor.Redact("text", options));
        Assert.Contains("telepathy", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Valid names", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_recognizer_set_in_options_throws_when_redacting()
    {
        var options = new RedactionOptions { Recognizers = [] };
        var exception = Assert.Throws<ArgumentException>(() => PiiRedactor.Redact("text", options));
        Assert.Contains("silently", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Try_redact_returns_false_for_invalid_options_instead_of_throwing()
    {
        var options = new RedactionOptions { Recognizers = ["telepathy"] };
        Assert.False(PiiRedactor.TryRedact("text", options, out var result));
        Assert.Null(result);
    }

    [Fact]
    public void Options_with_valid_subset_redact_only_those_types()
    {
        var options = new RedactionOptions { Recognizers = [RecognizerNames.Email] };
        var result = PiiRedactor.Redact("mail a@b.co card 4111111111111111", options);

        Assert.Equal("mail *@**** card 4111111111111111", result.Text);
        Assert.Single(result.Matches);
    }

    [Fact]
    public void A_throwing_custom_recognizer_fails_scan_but_not_try_scan()
    {
        var scanner = new PiiScanner([new ThrowingRecognizer()]);

        Assert.Throws<InvalidOperationException>(() => scanner.Scan("anything"));
        Assert.False(scanner.TryScan("anything", out var matches));
        Assert.Empty(matches);
    }

    [Fact]
    public void A_match_timeout_never_fails_open_by_returning_the_unredacted_text()
    {
        const string Secret = "card 4111111111111111 leaks if we fail open";
        var scanner = new PiiScanner([new TimingOutRecognizer()]);
        var options = new RedactionOptions { Scanner = scanner };

        // Fail loud: the timeout propagates rather than being swallowed.
        Assert.Throws<RegexMatchTimeoutException>(() => PiiRedactor.Redact(Secret, options));

        // Fail safe: the Try* path reports failure and never hands back the original text.
        Assert.False(PiiRedactor.TryRedact(Secret, options, out var result));
        Assert.Null(result);
    }

    private sealed class ThrowingRecognizer : IPiiRecognizer
    {
        public string Name => "boom";

        public IReadOnlyList<PiiMatch> Detect(string text) => throw new InvalidOperationException("boom");
    }

    private sealed class TimingOutRecognizer : IPiiRecognizer
    {
        public string Name => "timeout";

        public IReadOnlyList<PiiMatch> Detect(string text) =>
            throw new RegexMatchTimeoutException(text, string.Empty, TimeSpan.Zero);
    }
}

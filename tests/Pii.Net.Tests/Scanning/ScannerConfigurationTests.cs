using PiiNet;

namespace PiiNet.Tests.Scanning;

public sealed class ScannerConfigurationTests
{
    [Fact]
    public void Default_scanner_composes_every_builtin_recognizer()
    {
        var scanner = new PiiScanner();
        Assert.Equal(RecognizerNames.All.Count, scanner.Recognizers.Count);
        Assert.Equal(RecognizerNames.All, scanner.Recognizers.Select(recognizer => recognizer.Name).ToArray());
    }

    [Fact]
    public void All_names_list_has_eleven_entries()
    {
        Assert.Equal(11, RecognizerNames.All.Count);
    }

    [Fact]
    public void Subset_scanner_only_detects_its_own_types()
    {
        var scanner = new PiiScanner(RecognizerNames.Email);
        var matches = scanner.Scan("mail a@b.co or call +2347032050662");

        var match = Assert.Single(matches);
        Assert.Equal(PiiType.Email, match.Type);
    }

    [Fact]
    public void Recognizer_names_are_case_insensitive()
    {
        var scanner = new PiiScanner("EMAIL", "Phone");
        Assert.Equal(2, scanner.Recognizers.Count);
    }

    [Fact]
    public void Unknown_recognizer_name_throws_and_lists_the_valid_names()
    {
        var exception = Assert.Throws<ArgumentException>(() => new PiiScanner("email", "nope"));
        Assert.Contains("nope", exception.Message, StringComparison.Ordinal);
        Assert.Contains(RecognizerNames.Email, exception.Message, StringComparison.Ordinal);
        Assert.Contains(RecognizerNames.DateOfBirth, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_recognizer_name_set_throws()
    {
        Assert.Throws<ArgumentException>(() => new PiiScanner(Array.Empty<string>()));
    }

    [Fact]
    public void Null_recognizer_name_array_throws()
    {
        Assert.Throws<ArgumentNullException>(() => new PiiScanner((string[])null!));
    }

    [Fact]
    public void Empty_recognizer_instance_set_throws()
    {
        Assert.Throws<ArgumentException>(() => new PiiScanner(Enumerable.Empty<IPiiRecognizer>()));
    }

    [Fact]
    public void Null_recognizer_instance_throws()
    {
        Assert.Throws<ArgumentException>(() => new PiiScanner(new IPiiRecognizer[] { null! }));
    }

    [Fact]
    public void Custom_recognizer_participates_in_scanning()
    {
        var scanner = new PiiScanner([new WordRecognizer()]);
        var match = Assert.Single(scanner.Scan("the codeword is here"));
        Assert.Equal("codeword", match.Value);
    }

    [Fact]
    public void Scan_of_empty_text_returns_empty()
    {
        Assert.Empty(new PiiScanner().Scan(string.Empty));
    }

    private sealed class WordRecognizer : IPiiRecognizer
    {
        public string Name => "codeword";

        public IReadOnlyList<PiiMatch> Detect(string text)
        {
            var index = text.IndexOf("codeword", StringComparison.Ordinal);
            return index < 0
                ? []
                : [new PiiMatch(PiiType.Secret, index, "codeword".Length, "codeword", PiiConfidence.High, "custom")];
        }
    }
}

namespace PiiNet;

/// <summary>The outcome of a redaction pass.</summary>
public sealed class RedactionResult
{
    internal RedactionResult(string text, IReadOnlyList<PiiMatch> matches, PiiVault? vault)
    {
        Text = text;
        Matches = matches;
        Vault = vault;
    }

    /// <summary>The redacted text, safe to send onward.</summary>
    public string Text { get; }

    /// <summary>The matches that were redacted, with offsets into the original text.</summary>
    public IReadOnlyList<PiiMatch> Matches { get; }

    /// <summary>
    /// In <see cref="RedactionMode.Vault"/> mode, the token-to-original map for restoration;
    /// null in every other mode.
    /// </summary>
    public PiiVault? Vault { get; }
}

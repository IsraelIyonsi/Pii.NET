using System.Text;
using PiiNet.Internal;

namespace PiiNet;

/// <summary>Scans text and rewrites every detected piece of PII according to the chosen mode.</summary>
public static class PiiRedactor
{
    private static readonly PiiScanner DefaultScanner = new();

    /// <summary>Redacts every detected piece of PII in <paramref name="text"/>.</summary>
    /// <param name="text">The text to redact.</param>
    /// <param name="options">Redaction options; null uses the defaults (mask mode, all recognizers).</param>
    /// <returns>The redacted text, the matches, and in vault mode the restoration vault.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="text"/> is null.</exception>
    /// <exception cref="ArgumentException">
    /// When the options name an unknown recognizer, an empty recognizer set, or set both
    /// <see cref="RedactionOptions.Scanner"/> and <see cref="RedactionOptions.Recognizers"/>.
    /// </exception>
    public static RedactionResult Redact(string text, RedactionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        options ??= RedactionOptions.Default;
        var matches = ResolveScanner(options).Scan(text);

        Dictionary<string, string>? vaultEntries = options.Mode == RedactionMode.Vault ? [] : null;
        if (matches.Count == 0)
        {
            return new RedactionResult(text, matches, vaultEntries is null ? null : new PiiVault(vaultEntries));
        }

        var nonce = vaultEntries is null ? null : VaultNonce.Create();
        var builder = new StringBuilder(text.Length);
        var cursor = 0;
        var ordinal = 0;
        foreach (var match in matches)
        {
            builder.Append(text, cursor, match.Start - cursor);
            builder.Append(Replacement(match, options, vaultEntries, nonce, ref ordinal));
            cursor = match.End;
        }

        builder.Append(text, cursor, text.Length - cursor);
        return new RedactionResult(
            builder.ToString(), matches, vaultEntries is null ? null : new PiiVault(vaultEntries));
    }

    private static PiiScanner ResolveScanner(RedactionOptions options)
    {
        if (options.Scanner is not null && options.Recognizers is not null)
        {
            throw new ArgumentException(
                "Set either Scanner or Recognizers, not both; the scanner already defines its recognizers.",
                nameof(options));
        }

        if (options.Scanner is not null)
        {
            return options.Scanner;
        }

        return options.Recognizers is null ? DefaultScanner : new PiiScanner([.. options.Recognizers]);
    }

    /// <summary>Redacts without throwing: null input or invalid options yield false.</summary>
    /// <param name="text">The text to redact; may be null.</param>
    /// <param name="result">The redaction result when successful; null otherwise.</param>
    /// <returns>True when redaction completed.</returns>
    public static bool TryRedact(string? text, out RedactionResult? result) => TryRedact(text, options: null, out result);

    /// <summary>Redacts without throwing, with options.</summary>
    /// <param name="text">The text to redact; may be null.</param>
    /// <param name="options">Redaction options; null uses the defaults.</param>
    /// <param name="result">The redaction result when successful; null otherwise.</param>
    /// <returns>True when redaction completed.</returns>
    public static bool TryRedact(string? text, RedactionOptions? options, out RedactionResult? result)
    {
        result = null;
        if (text is null)
        {
            return false;
        }

        try
        {
            result = Redact(text, options);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string Replacement(
        PiiMatch match, RedactionOptions options, Dictionary<string, string>? vaultEntries, string? nonce, ref int ordinal)
    {
        switch (options.Mode)
        {
            case RedactionMode.Mask:
                return Masker.Mask(match, options);
            case RedactionMode.Placeholder:
                return Placeholders.For(match);
            case RedactionMode.Hash:
                return Hasher.Hash(match.Value, options);
            case RedactionMode.Vault:
                ordinal++;
                var token = $"<{TypeTokens.For(match.Type)}:{ordinal}:{nonce}>";
                vaultEntries![token] = match.Value;
                return token;
            default:
                throw new ArgumentException($"Unknown redaction mode '{options.Mode}'.", nameof(options));
        }
    }
}

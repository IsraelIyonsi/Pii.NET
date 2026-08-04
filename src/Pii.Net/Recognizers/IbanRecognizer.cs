using PiiNet.Internal;

namespace PiiNet.Recognizers;

/// <summary>
/// IBAN detection with full ISO 13616 validation: two country letters, two check digits, the
/// exact BBAN length for that country (compact or grouped with single spaces), and the mod-97
/// checksum. Case is normalized before validation because humans type IBANs in lowercase; the
/// checksum keeps lowercase prose from matching. Unknown countries, wrong lengths, and failed
/// checksums never match.
/// </summary>
internal sealed class IbanRecognizer : IPiiRecognizer
{
    public string Name => RecognizerNames.Iban;

    public IReadOnlyList<PiiMatch> Detect(string text)
    {
        List<PiiMatch>? matches = null;
        var i = 0;
        while (i < text.Length)
        {
            if (!char.IsAsciiLetter(text[i])
                || (i > 0 && char.IsLetterOrDigit(text[i - 1]))
                || i + IbanRegistry.CountryAndCheckDigitLength > text.Length
                || !char.IsAsciiLetter(text[i + 1])
                || !char.IsAsciiDigit(text[i + 2])
                || !char.IsAsciiDigit(text[i + 3]))
            {
                i++;
                continue;
            }

            if (!IbanRegistry.TryGetExpectedLength(
                char.ToUpperInvariant(text[i]), char.ToUpperInvariant(text[i + 1]), out var expectedLength))
            {
                i++;
                continue;
            }

            if (TryConsume(text, i, expectedLength, out var end, out var compact)
                && (end >= text.Length || !char.IsLetterOrDigit(text[end]))
                && IbanRegistry.HasValidCheckDigits(compact))
            {
                matches ??= [];
                matches.Add(new PiiMatch(
                    PiiType.Iban, i, end - i, text[i..end], PiiConfidence.High, compact[..2]));
                i = end;
                continue;
            }

            i++;
        }

        return matches ?? (IReadOnlyList<PiiMatch>)[];
    }

    private static bool TryConsume(string text, int start, int expectedLength, out int end, out string compact)
    {
        var builder = new char[expectedLength];
        var taken = 0;
        var j = start;
        while (j < text.Length && taken < expectedLength)
        {
            var ch = text[j];
            if (char.IsAsciiLetter(ch) || char.IsAsciiDigit(ch))
            {
                builder[taken++] = char.ToUpperInvariant(ch);
                j++;
            }
            else if (ch == ' '
                && taken > 0
                && j + 1 < text.Length
                && (char.IsAsciiLetter(text[j + 1]) || char.IsAsciiDigit(text[j + 1])))
            {
                j++;
            }
            else
            {
                break;
            }
        }

        end = j;
        compact = new string(builder, 0, taken);
        return taken == expectedLength;
    }
}

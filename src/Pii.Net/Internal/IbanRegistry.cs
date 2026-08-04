namespace PiiNet.Internal;

/// <summary>
/// ISO 13616 IBAN validation: the per-country length table and the mod-97 check
/// (rearrange the first four characters to the end, map letters to 10-35, remainder must be 1).
/// </summary>
internal static class IbanRegistry
{
    internal const int MinLength = 15;
    internal const int MaxLength = 34;
    internal const int CountryAndCheckDigitLength = 4;

    private const int Mod97Divisor = 97;
    private const int Mod97ExpectedRemainder = 1;
    private const int LetterBaseValue = 10;

    private static readonly Dictionary<string, int> LengthByCountry = new(StringComparer.Ordinal)
    {
        ["AD"] = 24, ["AE"] = 23, ["AL"] = 28, ["AT"] = 20, ["AZ"] = 28,
        ["BA"] = 20, ["BE"] = 16, ["BG"] = 22, ["BH"] = 22, ["BR"] = 29, ["BY"] = 28,
        ["CH"] = 21, ["CR"] = 22, ["CY"] = 28, ["CZ"] = 24,
        ["DE"] = 22, ["DK"] = 18, ["DO"] = 28,
        ["EE"] = 20, ["EG"] = 29, ["ES"] = 24,
        ["FI"] = 18, ["FO"] = 18, ["FR"] = 27,
        ["GB"] = 22, ["GE"] = 22, ["GI"] = 23, ["GL"] = 18, ["GR"] = 27, ["GT"] = 28,
        ["HR"] = 21, ["HU"] = 28,
        ["IE"] = 22, ["IL"] = 23, ["IQ"] = 23, ["IS"] = 26, ["IT"] = 27,
        ["JO"] = 30,
        ["KW"] = 30, ["KZ"] = 20,
        ["LB"] = 28, ["LC"] = 32, ["LI"] = 21, ["LT"] = 20, ["LU"] = 20, ["LV"] = 21,
        ["MC"] = 27, ["MD"] = 24, ["ME"] = 22, ["MK"] = 19, ["MR"] = 27, ["MT"] = 31, ["MU"] = 30,
        ["NL"] = 18, ["NO"] = 15,
        ["PK"] = 24, ["PL"] = 28, ["PS"] = 29, ["PT"] = 25,
        ["QA"] = 29,
        ["RO"] = 24, ["RS"] = 22,
        ["SA"] = 24, ["SC"] = 31, ["SE"] = 24, ["SI"] = 19, ["SK"] = 24, ["SM"] = 27, ["ST"] = 25, ["SV"] = 28,
        ["TL"] = 23, ["TN"] = 24, ["TR"] = 26,
        ["UA"] = 29,
        ["VA"] = 22, ["VG"] = 24,
        ["XK"] = 20,
    };

    internal static bool TryGetExpectedLength(char first, char second, out int length) =>
        LengthByCountry.TryGetValue(string.Create(2, (first, second), static (span, pair) =>
        {
            span[0] = pair.first;
            span[1] = pair.second;
        }), out length);

    internal static bool HasValidCheckDigits(ReadOnlySpan<char> compactIban)
    {
        var remainder = 0;
        for (var i = 0; i < compactIban.Length; i++)
        {
            var ch = compactIban[(i + CountryAndCheckDigitLength) % compactIban.Length];
            if (char.IsAsciiDigit(ch))
            {
                remainder = (remainder * 10 + (ch - '0')) % Mod97Divisor;
            }
            else
            {
                var letterValue = ch - 'A' + LetterBaseValue;
                remainder = (remainder * 100 + letterValue) % Mod97Divisor;
            }
        }

        return remainder == Mod97ExpectedRemainder;
    }
}

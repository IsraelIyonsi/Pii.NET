namespace PiiNet.Internal;

/// <summary>
/// Card network identification from issuer prefixes and lengths. Verve is checked before
/// Discover because the Verve 650002-650027 block sits inside Discover's 65 range.
/// </summary>
internal static class CardNetworks
{
    internal const string Visa = "visa";
    internal const string Mastercard = "mastercard";
    internal const string Amex = "amex";
    internal const string Verve = "verve";
    internal const string Discover = "discover";
    internal const string Jcb = "jcb";

    private const int VerveRange1Start = 506099;
    private const int VerveRange1End = 506198;
    private const int VerveRange2Start = 507865;
    private const int VerveRange2End = 507964;
    private const int VerveRange3Start = 650002;
    private const int VerveRange3End = 650027;
    private const int VerveMinLength = 16;
    private const int VerveMaxLength = 19;

    private const char VisaFirstDigit = '4';
    private const int VisaShortLength = 13;
    private const int VisaStandardLength = 16;
    private const int VisaLongLength = 19;

    private const int MastercardLegacyPrefixStart = 51;
    private const int MastercardLegacyPrefixEnd = 55;
    private const int MastercardSeriesTwoPrefixStart = 2221;
    private const int MastercardSeriesTwoPrefixEnd = 2720;
    private const int MastercardLength = 16;

    private const int AmexPrefix34 = 34;
    private const int AmexPrefix37 = 37;
    private const int AmexLength = 15;

    private const int DiscoverPrefix6011 = 6011;
    private const int DiscoverPrefix644Start = 644;
    private const int DiscoverPrefix649End = 649;
    private const int DiscoverPrefix65 = 65;
    private const int DiscoverMinLength = 16;
    private const int DiscoverMaxLength = 19;

    private const int JcbPrefixStart = 3528;
    private const int JcbPrefixEnd = 3589;
    private const int JcbMinLength = 16;
    private const int JcbMaxLength = 19;

    internal static string? Identify(ReadOnlySpan<char> digits)
    {
        var length = digits.Length;
        var prefix2 = ParsePrefix(digits, 2);
        var prefix3 = ParsePrefix(digits, 3);
        var prefix4 = ParsePrefix(digits, 4);
        var prefix6 = ParsePrefix(digits, 6);

        if (IsVervePrefix(prefix6) && length is >= VerveMinLength and <= VerveMaxLength)
        {
            return Verve;
        }

        if (digits[0] == VisaFirstDigit && length is VisaShortLength or VisaStandardLength or VisaLongLength)
        {
            return Visa;
        }

        if ((prefix2 is >= MastercardLegacyPrefixStart and <= MastercardLegacyPrefixEnd
                || prefix4 is >= MastercardSeriesTwoPrefixStart and <= MastercardSeriesTwoPrefixEnd)
            && length == MastercardLength)
        {
            return Mastercard;
        }

        if (prefix2 is AmexPrefix34 or AmexPrefix37 && length == AmexLength)
        {
            return Amex;
        }

        if ((prefix4 == DiscoverPrefix6011
                || prefix3 is >= DiscoverPrefix644Start and <= DiscoverPrefix649End
                || prefix2 == DiscoverPrefix65)
            && length is >= DiscoverMinLength and <= DiscoverMaxLength)
        {
            return Discover;
        }

        if (prefix4 is >= JcbPrefixStart and <= JcbPrefixEnd && length is >= JcbMinLength and <= JcbMaxLength)
        {
            return Jcb;
        }

        return null;
    }

    private static bool IsVervePrefix(int prefix6) =>
        prefix6 is (>= VerveRange1Start and <= VerveRange1End)
            or (>= VerveRange2Start and <= VerveRange2End)
            or (>= VerveRange3Start and <= VerveRange3End);

    private static int ParsePrefix(ReadOnlySpan<char> digits, int count)
    {
        var value = 0;
        for (var i = 0; i < count; i++)
        {
            value = value * 10 + (digits[i] - '0');
        }

        return value;
    }
}

namespace PiiNet.Internal;

/// <summary>
/// Type-aware masking that preserves length and separators. The masked output never
/// re-triggers a recognizer, so masking is idempotent.
/// </summary>
internal static class Masker
{
    private const char MaskChar = '*';
    private const int CardKeepLeadingDigits = 6;
    private const int CardKeepTrailingDigits = 4;
    private const int PhoneCountryCodeKeepDigits = 3;
    private const int PhoneKeepTrailingDigits = 2;
    private const int SsnKeepTrailingDigits = 4;
    private const int IbanKeepLeadingChars = 2;
    private const int IbanKeepTrailingChars = 4;

    internal static string Mask(PiiMatch match, RedactionOptions options) => match.Type switch
    {
        PiiType.Email => MaskEmail(match.Value, options.MaskEmailKeepDomain),
        PiiType.Phone => MaskPhone(match.Value),
        PiiType.PaymentCard => MaskDigits(
            match.Value,
            options.MaskCardKeepFirstSixLastFour ? CardKeepLeadingDigits : 0,
            options.MaskCardKeepFirstSixLastFour ? CardKeepTrailingDigits : 0),
        PiiType.Iban => MaskAlphanumeric(match.Value, IbanKeepLeadingChars, IbanKeepTrailingChars),
        PiiType.Nin => MaskEverything(match.Value),
        PiiType.Bvn => MaskEverything(match.Value),
        PiiType.Ssn => MaskDigits(match.Value, keepLeading: 0, SsnKeepTrailingDigits),
        PiiType.IpAddress => MaskAlphanumeric(match.Value, keepLeading: 0, keepTrailing: 0),
        PiiType.MacAddress => MaskAlphanumeric(match.Value, keepLeading: 0, keepTrailing: 0),
        PiiType.Secret => MaskEverything(match.Value),
        PiiType.DateOfBirth => MaskAlphanumeric(match.Value, keepLeading: 0, keepTrailing: 0),
        _ => MaskEverything(match.Value),
    };

    private static string MaskEmail(string value, bool keepDomain)
    {
        var separator = value.LastIndexOf('@');
        var chars = value.ToCharArray();
        var maskEnd = keepDomain ? separator : chars.Length;
        for (var i = 0; i < maskEnd; i++)
        {
            if (chars[i] != '@')
            {
                chars[i] = MaskChar;
            }
        }

        return new string(chars);
    }

    private static string MaskPhone(string value)
    {
        var chars = value.ToCharArray();
        var digitCount = CountAsciiDigits(value);
        var hasPlus = chars[0] == '+';
        var keepLeading = hasPlus ? PhoneCountryCodeKeepDigits : 0;
        var seen = 0;
        for (var i = 0; i < chars.Length; i++)
        {
            if (!char.IsAsciiDigit(chars[i]))
            {
                continue;
            }

            seen++;
            var keep = seen <= keepLeading || seen > digitCount - PhoneKeepTrailingDigits;
            if (!keep)
            {
                chars[i] = MaskChar;
            }
        }

        return new string(chars);
    }

    private static string MaskDigits(string value, int keepLeading, int keepTrailing)
    {
        var chars = value.ToCharArray();
        var digitCount = CountAsciiDigits(value);
        var seen = 0;
        for (var i = 0; i < chars.Length; i++)
        {
            if (!char.IsAsciiDigit(chars[i]))
            {
                continue;
            }

            seen++;
            if (seen > keepLeading && seen <= digitCount - keepTrailing)
            {
                chars[i] = MaskChar;
            }
        }

        return new string(chars);
    }

    private static string MaskAlphanumeric(string value, int keepLeading, int keepTrailing)
    {
        var chars = value.ToCharArray();
        var alphanumericCount = 0;
        foreach (var ch in chars)
        {
            if (char.IsLetterOrDigit(ch))
            {
                alphanumericCount++;
            }
        }

        var seen = 0;
        for (var i = 0; i < chars.Length; i++)
        {
            if (!char.IsLetterOrDigit(chars[i]))
            {
                continue;
            }

            seen++;
            if (seen > keepLeading && seen <= alphanumericCount - keepTrailing)
            {
                chars[i] = MaskChar;
            }
        }

        return new string(chars);
    }

    private static string MaskEverything(string value) => new(MaskChar, value.Length);

    private static int CountAsciiDigits(string value)
    {
        var count = 0;
        foreach (var ch in value)
        {
            if (char.IsAsciiDigit(ch))
            {
                count++;
            }
        }

        return count;
    }
}

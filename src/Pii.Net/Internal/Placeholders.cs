namespace PiiNet.Internal;

/// <summary>
/// Placeholder token formatting. The shapes are stable public contract:
/// <c>&lt;EMAIL&gt;</c>, <c>&lt;PHONE&gt;</c>, <c>&lt;CARD:network:last4&gt;</c>,
/// <c>&lt;IBAN:CC&gt;</c>, <c>&lt;NIN&gt;</c>, <c>&lt;BVN&gt;</c>, <c>&lt;SSN&gt;</c>,
/// <c>&lt;IP:v4|v6&gt;</c>, <c>&lt;MAC&gt;</c>, <c>&lt;SECRET:provenance&gt;</c>, <c>&lt;DOB&gt;</c>.
/// </summary>
internal static class Placeholders
{
    private const string UnknownNetwork = "unknown";
    private const int CardLastDigits = 4;

    internal static string For(PiiMatch match) => match.Type switch
    {
        PiiType.PaymentCard => $"<CARD:{match.Metadata ?? UnknownNetwork}:{LastDigits(match.Value)}>",
        PiiType.Iban => $"<IBAN:{match.Metadata}>",
        PiiType.IpAddress => $"<IP:{match.Metadata}>",
        PiiType.Secret => $"<SECRET:{match.Metadata}>",
        _ => $"<{TypeTokens.For(match.Type)}>",
    };

    private static string LastDigits(string value)
    {
        Span<char> last = stackalloc char[CardLastDigits];
        var filled = 0;
        for (var i = value.Length - 1; i >= 0 && filled < CardLastDigits; i--)
        {
            if (char.IsAsciiDigit(value[i]))
            {
                last[CardLastDigits - 1 - filled] = value[i];
                filled++;
            }
        }

        return new string(last);
    }
}

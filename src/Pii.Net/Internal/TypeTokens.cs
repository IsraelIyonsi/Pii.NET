namespace PiiNet.Internal;

/// <summary>The stable uppercase token names used by placeholder and vault redaction.</summary>
internal static class TypeTokens
{
    internal static string For(PiiType type) => type switch
    {
        PiiType.Email => "EMAIL",
        PiiType.Phone => "PHONE",
        PiiType.PaymentCard => "CARD",
        PiiType.Iban => "IBAN",
        PiiType.Nin => "NIN",
        PiiType.Bvn => "BVN",
        PiiType.Ssn => "SSN",
        PiiType.IpAddress => "IP",
        PiiType.MacAddress => "MAC",
        PiiType.Secret => "SECRET",
        PiiType.DateOfBirth => "DOB",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown PII type."),
    };
}

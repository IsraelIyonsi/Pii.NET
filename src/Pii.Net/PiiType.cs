namespace PiiNet;

/// <summary>The category of a detected piece of personally identifiable information.</summary>
public enum PiiType
{
    /// <summary>An email address.</summary>
    Email,

    /// <summary>A phone number: E.164 or a common formatted variant.</summary>
    Phone,

    /// <summary>A payment card number that passes the Luhn checksum.</summary>
    PaymentCard,

    /// <summary>An IBAN that passes the ISO 13616 mod-97 checksum for its country.</summary>
    Iban,

    /// <summary>A Nigerian National Identification Number, context-gated (no checksum exists).</summary>
    Nin,

    /// <summary>A Nigerian Bank Verification Number, context-gated (no checksum exists).</summary>
    Bvn,

    /// <summary>A United States Social Security number with invalid ranges rejected.</summary>
    Ssn,

    /// <summary>An IP address, v4 or v6; the match metadata carries the version.</summary>
    IpAddress,

    /// <summary>A MAC address in colon or dash notation.</summary>
    MacAddress,

    /// <summary>A credential: JWT, API key, or bearer token; the match metadata names the provenance.</summary>
    Secret,

    /// <summary>A date of birth: a date pattern gated on nearby birth-related context.</summary>
    DateOfBirth,
}

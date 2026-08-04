namespace PiiNet;

/// <summary>The configuration names of the built-in recognizers.</summary>
public static class RecognizerNames
{
    /// <summary>Email addresses.</summary>
    public const string Email = "email";

    /// <summary>Phone numbers (E.164 and common formatted variants).</summary>
    public const string Phone = "phone";

    /// <summary>Luhn-validated payment card numbers.</summary>
    public const string Card = "card";

    /// <summary>Mod-97-validated IBANs.</summary>
    public const string Iban = "iban";

    /// <summary>Nigerian National Identification Numbers (context-gated).</summary>
    public const string Nin = "nin";

    /// <summary>Nigerian Bank Verification Numbers (context-gated).</summary>
    public const string Bvn = "bvn";

    /// <summary>US Social Security numbers.</summary>
    public const string Ssn = "ssn";

    /// <summary>IPv4 and IPv6 addresses.</summary>
    public const string Ip = "ip";

    /// <summary>MAC addresses.</summary>
    public const string Mac = "mac";

    /// <summary>JWTs, API keys, and bearer tokens.</summary>
    public const string Secret = "secret";

    /// <summary>Context-gated dates of birth.</summary>
    public const string DateOfBirth = "dob";

    /// <summary>Every built-in recognizer name, in registration order.</summary>
    public static IReadOnlyList<string> All { get; } =
        [Email, Phone, Card, Iban, Nin, Bvn, Ssn, Ip, Mac, Secret, DateOfBirth];
}

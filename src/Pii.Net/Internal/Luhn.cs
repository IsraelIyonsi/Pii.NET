namespace PiiNet.Internal;

/// <summary>The Luhn (mod 10) checksum over a run of ASCII digits.</summary>
internal static class Luhn
{
    private const int Modulus = 10;
    private const int DoubledDigitFold = 9;

    internal static bool IsValid(ReadOnlySpan<char> digits)
    {
        var sum = 0;
        var doubleThis = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var digit = digits[i] - '0';
            if (doubleThis)
            {
                digit *= 2;
                if (digit > DoubledDigitFold)
                {
                    digit -= DoubledDigitFold;
                }
            }

            sum += digit;
            doubleThis = !doubleThis;
        }

        return sum % Modulus == 0;
    }
}

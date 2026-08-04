namespace PiiNet.Internal;

/// <summary>Single-pass lowercase hex formatting without intermediate uppercase strings.</summary>
internal static class HexFormat
{
    private const string HexDigits = "0123456789abcdef";

    internal static string ToLowerHex(ReadOnlySpan<byte> bytes, int hexLength)
    {
        var length = Math.Min(hexLength, bytes.Length * 2);
        return string.Create(length, bytes.ToArray(), static (span, source) =>
        {
            for (var i = 0; i < span.Length; i++)
            {
                var value = source[i / 2];
                span[i] = (i & 1) == 0 ? HexDigits[value >> 4] : HexDigits[value & 0xF];
            }
        });
    }
}

namespace PiiNet.Internal;

/// <summary>Base64url decoding for JWT segment validation.</summary>
internal static class Base64Url
{
    private const int Base64BlockLength = 4;
    private const char UrlSafeDash = '-';
    private const char UrlSafeUnderscore = '_';
    private const char StandardPlus = '+';
    private const char StandardSlash = '/';
    private const char Padding = '=';

    internal static bool TryDecode(ReadOnlySpan<char> segment, out byte[] bytes)
    {
        bytes = [];
        var remainder = segment.Length % Base64BlockLength;
        if (remainder == 1)
        {
            return false;
        }

        var paddedLength = remainder == 0 ? segment.Length : segment.Length + (Base64BlockLength - remainder);
        Span<char> padded = paddedLength <= 512 ? stackalloc char[paddedLength] : new char[paddedLength];
        for (var i = 0; i < segment.Length; i++)
        {
            padded[i] = segment[i] switch
            {
                UrlSafeDash => StandardPlus,
                UrlSafeUnderscore => StandardSlash,
                var ch => ch,
            };
        }

        for (var i = segment.Length; i < paddedLength; i++)
        {
            padded[i] = Padding;
        }

        var buffer = System.Buffers.ArrayPool<byte>.Shared.Rent(paddedLength);
        try
        {
            if (!Convert.TryFromBase64Chars(padded, buffer, out var written))
            {
                return false;
            }

            bytes = buffer.AsSpan(0, written).ToArray();
            return true;
        }
        finally
        {
            System.Buffers.ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}

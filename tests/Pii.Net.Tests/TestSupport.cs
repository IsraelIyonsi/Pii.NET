using PiiNet;

namespace PiiNet.Tests;

internal static class TestSupport
{
    internal const string TestJwt =
        "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIiwiaWF0IjoxNTE2MjM5MDIyfQ.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c";

    internal static PiiMatch AssertSingle(PiiScanner scanner, string text, PiiType expectedType)
    {
        var matches = scanner.Scan(text);
        var match = Assert.Single(matches);
        Assert.Equal(expectedType, match.Type);
        Assert.Equal(match.Value, text.Substring(match.Start, match.Length));
        return match;
    }

    internal static void AssertNone(PiiScanner scanner, string text)
    {
        Assert.Empty(scanner.Scan(text));
    }
}

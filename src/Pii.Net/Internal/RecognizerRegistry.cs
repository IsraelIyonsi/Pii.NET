using PiiNet.Recognizers;

namespace PiiNet.Internal;

/// <summary>The built-in recognizer singletons, resolvable by configuration name.</summary>
internal static class RecognizerRegistry
{
    private static readonly string[] NinKeywords = ["nin", "national id", "national identity", "national identification"];
    private static readonly string[] BvnKeywords = ["bvn", "bank verification"];

    private static readonly Dictionary<string, IPiiRecognizer> ByName = BuildRegistry();

    internal static IPiiRecognizer[] ResolveAll() => Resolve(RecognizerNames.All);

    internal static IPiiRecognizer[] Resolve(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            throw new ArgumentException(
                "At least one recognizer name is required; an empty recognizer set would silently scan nothing.",
                nameof(names));
        }

        var resolved = new IPiiRecognizer[names.Count];
        for (var i = 0; i < names.Count; i++)
        {
            var name = names[i] ?? throw new ArgumentException("Recognizer names must not be null.", nameof(names));
            if (!ByName.TryGetValue(name, out var recognizer))
            {
                throw new ArgumentException(
                    $"Unknown recognizer name '{name}'. Valid names: {string.Join(", ", RecognizerNames.All)}.",
                    nameof(names));
            }

            resolved[i] = recognizer;
        }

        return resolved;
    }

    private static Dictionary<string, IPiiRecognizer> BuildRegistry()
    {
        IPiiRecognizer[] recognizers =
        [
            new EmailRecognizer(),
            new PhoneRecognizer(),
            new CardRecognizer(),
            new IbanRecognizer(),
            new ContextGatedNumberRecognizer(
                RecognizerNames.Nin, PiiType.Nin, ContextGatedNumberRecognizer.NigerianIdentifierLength, NinKeywords),
            new ContextGatedNumberRecognizer(
                RecognizerNames.Bvn, PiiType.Bvn, ContextGatedNumberRecognizer.NigerianIdentifierLength, BvnKeywords),
            new SsnRecognizer(),
            new IpAddressRecognizer(),
            new MacAddressRecognizer(),
            new SecretRecognizer(),
            new DateOfBirthRecognizer(),
        ];

        var registry = new Dictionary<string, IPiiRecognizer>(StringComparer.OrdinalIgnoreCase);
        foreach (var recognizer in recognizers)
        {
            registry.Add(recognizer.Name, recognizer);
        }

        return registry;
    }
}

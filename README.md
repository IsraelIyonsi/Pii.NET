# Pii.NET

Deterministic PII detection and redaction for text leaving your perimeter: LLM prompts, logs, support tickets, exports. Zero external dependencies.

```csharp
using PiiNet;

var safe = Pii.Redact(userMessage).Text;   // then send it to any model
```

Every team wiring user text into a third-party LLM has the same problem: the prompt is a support ticket, and the support ticket contains a card number, a bank verification number, and a session token. Under GDPR, Nigeria's NDPA, or PCI DSS, that content should never have crossed the wire. Python teams reach for `presidio-analyzer` (6.3M downloads a month); it is Python-only, and the managed .NET answer is a paid cloud service. `Microsoft.Extensions.Compliance.Redaction` redacts values you already classified with attributes; it cannot *find* a card number leaked into free text. Pii.NET does, offline and deterministically, before the wire.

## Honest scope

Pii.NET is deterministic: it finds PII that has **structure and checksums**, and it validates instead of pattern-matching alone. A 16-digit number that fails the Luhn checksum is not reported as a card. That is the moat over regex-only tools, and also the boundary: **names, addresses, and free-form PII are out of scope** in this version. If you need NER, use Presidio or an ML service; this is the zero-dependency 80% that runs in-process on every prompt and log line.

## Install

```
dotnet add package Pii.Net
```

## Recognizers

| Recognizer | Name | Validation | Confidence |
|---|---|---|---|
| Email addresses | `email` | RFC-pragmatic structure | High |
| Phone numbers | `phone` | E.164 or formatted, 8-15 digits, digit-run guards | High (`+`), Medium (formatted) |
| Payment cards | `card` | **Luhn checksum**, 13-19 digits, network identification: Visa, Mastercard, Amex, **Verve**, Discover, JCB | High (known network), Medium |
| IBAN | `iban` | **ISO 13616 mod-97 checksum** plus exact per-country length | High |
| Nigerian NIN | `nin` | 11 digits, context-gated (`nin`, `national id`, ...) | Medium |
| Nigerian BVN | `bvn` | 11 digits, context-gated (`bvn`, `bank verification`) | Medium |
| US SSN | `ssn` | AAA-GG-SSSS with never-issued ranges rejected (000, 666, 900+, group 00, serial 0000) | Medium |
| IP addresses | `ip` | v4 with octet range validation; v6 verified by the framework parser | High (v4), Medium (v6) |
| MAC addresses | `mac` | Six hex pairs, uniform separator, boundary guards | High |
| Secrets | `secret` | JWT (header base64url-decodes to a JSON object with `alg`), API keys with named provenance (`sk-`, `AKIA`, `ghp_`, `xoxb-`), bearer tokens | High, Medium (bearer) |
| Dates of birth | `dob` | Date shapes gated on context (`dob`, `born`, `birth`, ...); a date alone is not PII | Medium |

The Nigerian coverage is deliberate: NIN, BVN, and the Verve card network (prefix blocks 506099-506198, 507865-507964, 650002-650027, checked before Discover's 65 range) ship in the box. NIN and BVN have no checksum, so they are context-gated: eleven digits only match near a keyword, which keeps invoice and reference numbers out of your redactions.

## Scanning

```csharp
using PiiNet;

var matches = Pii.Scan("card 4111 1111 1111 1111, contact chidi@example.com");
foreach (var match in matches)
{
    Console.WriteLine($"{match.Type} [{match.Start}..{match.End}) {match.Confidence} {match.Metadata}");
}
// PaymentCard [5..24) High visa
// Email [34..51) High
```

`PiiMatch` carries `Type`, `Start`, `Length`, `Value`, `Confidence` (`High`/`Medium`), and type-specific `Metadata`: the card network, the IBAN country, the IP version, the secret provenance, or the phone form.

Compose a subset, or your own recognizer:

```csharp
using PiiNet;

var scanner = new PiiScanner(RecognizerNames.Card, RecognizerNames.Iban);
var matches = scanner.Scan("pay GB82WEST12345698765432 or 5060 9900 0000 0008");
Console.WriteLine(string.Join(", ", matches.Select(m => $"{m.Type}:{m.Metadata}")));
// Iban:GB, PaymentCard:verve
```

Overlaps are resolved deterministically: the longest match wins, ties go to the leftmost, then to the higher confidence, then to the earlier-registered recognizer. An email whose local part contains a phone-shaped digit run is one email, not an email plus a phone.

Fail-loud configuration: an unknown recognizer name throws, and an empty recognizer set throws. A redaction library that silently scans for nothing is the worst possible bug.

## Redaction modes

### Mask (default)

Type-aware, length-preserving, PCI-style for cards (first six and last four kept per PCI DSS 3.4, configurable to full):

```csharp
using PiiNet;

Console.WriteLine(Pii.Redact("card 4111 1111 1111 1111, ssn 123-45-6789, call +234 703 205 0662").Text);
// card 4111 11** **** 1111, ssn ***-**-6789, call +234 *** *** **62
```

| Type | Example output | Policy |
|---|---|---|
| Card | `4111 11** **** 1111` | first6/last4 (or full with `MaskCardKeepFirstSixLastFour = false`) |
| Email | `********@***********` | everything but `@` (domain kept with `MaskEmailKeepDomain = true`) |
| Phone | `+234 *** *** **62` | country code and last two digits |
| SSN | `***-**-6789` | last four |
| IBAN | `GB****************5432` | country code and last four |
| NIN/BVN/Secret | `***********` | everything |
| IP/MAC/DOB | `***.***.**.**` | separators kept |

### Placeholder

Stable typed tokens. The shapes are a documented contract: `<EMAIL>`, `<PHONE>`, `<CARD:network:last4>`, `<IBAN:CC>`, `<NIN>`, `<BVN>`, `<SSN>`, `<IP:v4|v6>`, `<MAC>`, `<SECRET:provenance>`, `<DOB>`.

```csharp
using PiiNet;

var options = new RedactionOptions { Mode = RedactionMode.Placeholder };
Console.WriteLine(PiiRedactor.Redact("Verve 5060 9900 0000 0008 and token sk-AbCdEf1234567890GhIjKl", options).Text);
// Verve <CARD:verve:0008> and token <SECRET:openai-api-key>
```

### Hash

Correlation-preserving pseudonymization: lowercase SHA-256 hex of the value, with an optional salt and truncation. The same value always produces the same token, so joins and analytics survive.

```csharp
using PiiNet;

var options = new RedactionOptions { Mode = RedactionMode.Hash, HashSalt = "tenant-42", HashLength = 16 };
Console.WriteLine(PiiRedactor.Redact("chidi@example.com wrote to chidi@example.com", options).Text);
// both addresses become the same 16-hex-char token
```

Supply a salt for anything security-relevant: unsalted hashes of guessable values (phone numbers, emails) can be reversed by hashing guesses.

### Vault (reversible)

Replace with tokens, keep the originals, restore later:

```csharp
using PiiNet;

var result = PiiRedactor.Redact("mail chidi@example.com about card 4111111111111111",
    new RedactionOptions { Mode = RedactionMode.Vault });
Console.WriteLine(result.Text);                        // mail <EMAIL:1> about card <CARD:2>
Console.WriteLine(result.Vault!.Restore(result.Text)); // the original text, exactly
```

Send the redacted text to the model, then `vault.Restore(modelResponse)` re-inserts the originals into whatever the model echoed back. **Security caveat**: the vault is in-memory only and holds the original PII in clear text. Whoever holds the vault can undo the redaction. Persistence, encryption, and retention are deliberately yours.

## API surface

| Call | Behavior |
|---|---|
| `Pii.Scan(text)` / `Pii.Redact(text)` | Safe defaults: all recognizers, mask mode |
| `new PiiScanner(names...)` / `.Scan(text)` | Configurable subset; unknown or empty set throws |
| `PiiRedactor.Redact(text, options)` | Full control: mode, recognizers, mask/hash options |
| `Pii.TryScan` / `Pii.TryRedact` / `PiiScanner.TryScan` / `PiiRedactor.TryRedact` | Never throw, fuzz-tested; null in, `false` out |

Null arguments to non-`Try` methods throw `ArgumentNullException`; configuration errors throw `ArgumentException` immediately, never degrade to a no-op scan.

## Compliance framing

Pii.NET is an engineering control, not a compliance certification. It helps you implement data minimization before text reaches a third party (GDPR art. 5(1)(c) and the NDPA's equivalent minimization duty) and PCI DSS 3.4-style PAN masking in logs and tickets. Whether a given redaction satisfies a given obligation is a question for your DPO, not for a NuGet package.

## Limitations

Read this before you ship.

- **No names, no addresses, no NER.** Deterministic structure and checksums only. "My name is Chidi Okafor and I live at 14 Marina Road" passes through untouched.
- **Phone detection trades recall for precision.** Bare unformatted digit runs (`07032050662`) are not matched, because they are indistinguishable from invoice numbers; a number only matches with a leading `+` or internal formatting. Formatted runs that are not phone numbers (`1234-5678`) can still match. Both tradeoffs are deliberate and tested.
- **Context gating is a heuristic.** NIN, BVN, and dates of birth only match near a keyword (40-character window). An identifier without its keyword is missed; eleven digits near the word "bvn" that are not a BVN are matched.
- **Redaction is idempotent by construction** (masked output never re-triggers a recognizer), with one documented exception: in hash mode, a hex digest that lands in a live gating context (right after the word `Bearer`, for example) can be re-detected as a token.
- **Offsets are UTF-16 code units** into the original string, the same units `string.Substring` uses. Emoji and RTL neighborhoods are covered by tests.
- **IPv6 is pragmatic.** Candidates are verified with the framework parser, so times and MAC addresses never match, but exotic textual forms may be missed.
- The scanner is culture-independent and ASCII-focused; fullwidth digits and other exotic Unicode digit shapes are not treated as digits.

## Performance

Measured by the committed linearity test (`tests/Pii.Net.Tests/Performance/LinearityTests.cs`, Release, .NET 8), scanning a realistic mixed document with all recognizers enabled:

- 10 MB: ~0.5 s and ~160,000 matches, linear in input size (5 MB takes ~0.23 s)
- The test asserts the doubling ratio stays under 3x and pins an absolute ceiling, so a quadratic regression fails CI.

## Roadmap

- `Pii.Net.Extensions.AI`: `IChatClient` middleware that redacts prompts on the way into any `Microsoft.Extensions.AI` pipeline, as a separate package
- NER adapter interface so an ML name/address detector can plug into the same `PiiScanner` and redaction modes
- Streaming spans: scan `ReadOnlySpan<char>` windows over large files without materializing strings
- More national identifiers where a deterministic rule exists

## Sibling packages

Sanctions.Net screens who you deal with; Pii.NET screens what you say about them.

## License

MIT. See [LICENSE](LICENSE).

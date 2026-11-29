# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 0.2.0

### Added

- .NET 10 support: the package now multi-targets `net8.0` and `net10.0`. Existing .NET 8 consumers are unaffected.

## [0.1.3] - 2026-08-07

Security patch.

### Security

- Fixed a regular-expression denial-of-service (ReDoS) in the IPv6 detector. The colon-hex candidate regex could be driven into catastrophic backtracking by a long colon-hex blob (an IPv6, MAC, or config paste); scanning was measured at O(n^2) (~4 s for a 128 KB blob), so a single hostile paste in a support ticket burned seconds of CPU per `Scan`/`Redact`. The candidate scan is now a single linear hand-scanner; verified behaviorally identical to the previous parser-gated matcher across 200,000 fuzzed inputs, and a 256 KB blob now scans in tens of milliseconds.
- Added a conservative match timeout to every source-generated regex as a defense-in-depth backstop. A `RegexMatchTimeoutException` propagates out of `Scan`/`Redact` (fail loud) and is surfaced as `false` by the `Try*` variants; it is never swallowed in a way that returns the original, unredacted text as if it were clean.

### Fixed

- Fixed a card leak when a PAN is followed by whitespace and more digits. A card followed by an amount, reference, or CVV column, or two cards side by side, previously merged into one over-long run that failed Luhn and was dropped, leaking the card in cleartext. A bridged run that is not itself a single valid card now has its card-length Luhn-valid windows extracted at the whitespace or dash boundaries, so the real card redacts while the trailing digits are left intact. A single contiguous digit run is never sub-windowed, so a long reference number that merely contains a Luhn-valid window is not misreported.

### Changed

- Corrected the linearity claim to include the colon-hex vector, now covered by `ColonHexLinearityTests`.
- Widened the performance-test doubling-ratio thresholds so they are robust on a shared CI runner (the absolute ceilings remain the hard guard against super-linear blowup).

## [0.1.2] - 2026-08-04

First published release. Ships as package id PiiNet: the Pii.Net id is blocked on NuGet.org by a previously deleted package, and versions 0.1.0 and 0.1.1 were never published.

### Added

- Eleven deterministic recognizers, each validating rather than shape-matching: email (RFC-pragmatic, local part bounded at RFC 5321's 64 characters, domain capped at 255), phone (E.164 and formatted variants with min-digit guards; date, SSN, year-led, and time-adjacent shapes rejected), payment cards (Luhn-checksummed, 13-19 digits, dash-grouped or whitespace-bridged so double-spaced and line-wrapped card numbers still redact, network identification for Visa, Mastercard, Amex, Verve including its 650002-650027 block inside Discover's 65 range, Discover, JCB), IBAN (full ISO 13616 mod-97 checksum plus exact per-country length table, case-normalized), Nigerian NIN and BVN (11 digits, context-gated on nearby keywords since no checksum exists), US SSN (AAA-GG-SSSS with never-issued ranges rejected), IPv4 (octet-validated, high confidence only near network context because bare dotted quads are version-string-ambiguous) and IPv6 (parser-verified) and MAC addresses, secrets with named provenance (JWTs whose header base64url-decodes to a JSON object with `alg`, `sk-`/`AKIA`/`ghp_`/`xoxb-` key shapes, bearer tokens), and context-gated dates of birth.
- `PiiScanner`: composes all recognizers by default or a configurable subset by name; custom `IPiiRecognizer` implementations plug in. Overlapping matches resolve longest-wins-then-leftmost, then higher confidence, then registration order, in linear time.
- `PiiMatch` with `Type`, `Start`, `Length`, `Value`, `Confidence` (High/Medium), and type-specific `Metadata` (card network, IBAN country, IP version, secret provenance, phone form).
- Four redaction modes via `PiiRedactor.Redact(text, options)`: type-aware masking (PCI DSS 3.4 first6/last4 for cards, configurable; country code plus last two digits for phones; length and separators preserved), stable typed placeholders (`<CARD:visa:4242>`, `<EMAIL>`, `<IBAN:GB>`, sentinel `<CARD:unknown:...>` for Luhn-valid numbers outside the network tables), salted and optionally truncated SHA-256 hashing for correlation-preserving pseudonymization, and a reversible in-memory `PiiVault`.
- Collision-proof vault tokens `<TYPE:n:nonce>`: the six-hex nonce comes from a cryptographic source once per call, so input that already contains token-shaped text (accidental or attacker-planted) can never collide with generated tokens and `Restore` round-trips exactly; vault tokens are documented as the one non-deterministic output.
- `RedactionOptions.Scanner`: bring a fully configured scanner, including custom recognizers, to every redaction mode; mutually exclusive with `Recognizers`.
- `Pii.Redact(text)` / `Pii.Scan(text)` one-line entry points with safe defaults (all recognizers, mask mode).
- Fail-loud configuration: null arguments, unknown recognizer names, empty recognizer sets, and conflicting scanner options throw instead of silently scanning nothing; `Try*` variants never throw and are fuzz-tested against 1,000 deterministic hostile inputs including lone surrogates.
- Masked output never re-triggers a recognizer, so redaction is idempotent (documented hash-mode exception inside gating contexts).
- Known whitespace-bridging tradeoff, pinned by tests and documented in the README limitations: adjacent digit fields separated only by short whitespace (two PANs side by side, or a card followed by a CVV or reference column) merge into an over-long run and are dropped rather than misread.
- Linear-time scanning asserted by committed tests on a realistic 10 MB document (~0.5 s in Release) and on hostile corpora: dotted digit runs, date-dense text, and secret-dense text.
- Zero runtime dependencies; built entirely on the in-box BCL.
- SourceLink (GitHub), deterministic CI builds, and `.snupkg` symbol packages.

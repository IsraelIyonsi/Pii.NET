# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-08-04

### Added

- Eleven deterministic recognizers, each validating rather than shape-matching: email (RFC-pragmatic), phone (E.164 and formatted variants with min-digit guards, date and SSN shapes rejected), payment cards (Luhn-checksummed, 13-19 digits, spaces/dashes, network identification for Visa, Mastercard, Amex, Verve including its 650002-650027 block inside Discover's 65 range, Discover, JCB), IBAN (full ISO 13616 mod-97 checksum plus exact per-country length table), Nigerian NIN and BVN (11 digits, context-gated on nearby keywords since no checksum exists), US SSN (AAA-GG-SSSS with never-issued ranges rejected), IPv4 (octet-validated) and IPv6 (parser-verified) and MAC addresses, secrets with named provenance (JWTs whose header base64url-decodes to a JSON object with `alg`, `sk-`/`AKIA`/`ghp_`/`xoxb-` key shapes, bearer tokens), and context-gated dates of birth.
- `PiiScanner`: composes all recognizers by default or a configurable subset by name; custom `IPiiRecognizer` implementations plug in. Overlapping matches resolve longest-wins-then-leftmost, then higher confidence, then registration order, in linear time.
- `PiiMatch` with `Type`, `Start`, `Length`, `Value`, `Confidence` (High/Medium), and type-specific `Metadata` (card network, IBAN country, IP version, secret provenance, phone form).
- Four redaction modes via `PiiRedactor.Redact(text, options)`: type-aware masking (PCI DSS 3.4 first6/last4 for cards, configurable; country code plus last two digits for phones; length and separators preserved), stable typed placeholders (`<CARD:visa:4242>`, `<EMAIL>`, `<IBAN:GB>`), salted and optionally truncated SHA-256 hashing for correlation-preserving pseudonymization, and a reversible in-memory `PiiVault` whose `Restore` round-trips the original text.
- `Pii.Redact(text)` / `Pii.Scan(text)` one-line entry points with safe defaults (all recognizers, mask mode).
- Fail-loud configuration: null arguments, unknown recognizer names, and empty recognizer sets throw instead of silently scanning nothing; `Try*` variants never throw and are fuzz-tested against 1,000 deterministic hostile inputs including lone surrogates.
- Masked output never re-triggers a recognizer, so redaction is idempotent (documented hash-mode exception inside gating contexts).
- Linear-time scanning asserted by a committed 10 MB linearity test (~0.5 s in Release on the test document).
- Zero runtime dependencies; built entirely on the in-box BCL.
- SourceLink (GitHub), deterministic CI builds, and `.snupkg` symbol packages.

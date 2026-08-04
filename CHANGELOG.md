# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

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

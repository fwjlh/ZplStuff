# Current status

Updated: 2026-11-28

Latest implementation commit: `98ff457d1938e7234aaa9b0613417b303edbf55e`
Latest session-log commit: `2e1bec1369ab329c59cc50f9fe2a79f2c8cb0f4f`

## Active repository

- Repository: `fwjlh/ZplStuff`
- Branch: `main`
- Keep `fwjlh/DocumentBarcodeScanner` separate. A documentation-only provenance acknowledgement was added there; no scanner application source, dependencies or configuration were changed.
- Latest implementation work is committed directly to `main`.
- Latest recursive tree review: 116 tracked files; no GitHub Actions workflows; no source/test file exceeds 25 KB. The cumulative activity log is intentionally larger.

## Current feature: label image export and automatic barcode proof-reading

- Local renderer produces PNG images for each label.
- Selected label can be exported as PNG or JPEG.
- JPEG bytes are proof-read before the download starts.
- Every rendered page is proof-read automatically after rendering; Labelary pages are individually rendered and scanned as one multi-label job.
- Scanner uses ZXing.Net with the SkiaSharp binding.
- Decoded symbology and value are compared with the exact ZPL used to render the image.
- Template/database preview endpoints return substituted ZPL so the comparison checks the actual row/sample values, not unresolved placeholders.
- Report verdicts: `passed`, `failed`, `inconclusive`, and `no-barcodes`.
- Aggregate proof-read reports can be exported as versioned JSON or spreadsheet-friendly CSV, including summary totals and per-label findings. CSV cells are escaped and guarded against spreadsheet formula injection.
- Findings distinguish matched, missing, unexpected and inconclusive values. Repeated identical barcode values are preserved as separate physical detections so duplicate ZPL fields can be matched one-for-one.
- Local renderer and Labelary online mode both proof-read every page in a multi-label job, aggregate the results, and identify findings by label. Labelary pages are rendered individually at their corresponding page indices before local ZXing scanning.
- Static comparison supports Code 128, Code 39, Code 93, PDF417, EAN-8, EAN-13, ITF, Codabar, Aztec, QR Code, UPC-A, UPC-E and Data Matrix command mappings.
- QR mode prefixes and generated EAN-8/EAN-13/UPC-A check digits are normalized.
- Valid `^B9` UPC-E fields use Zebra's ten-digit full manufacturer/product payload; the four documented zero-suppression cases and UPC-A-derived check digit are normalized to the eight-digit UPC-E value returned by ZXing.
- Invalid UPC-E lengths, non-digits and values outside the documented zero-suppression bands remain inconclusive. ASCII `^FH` escapes are decoded with default/custom indicators; non-ASCII bytes are decoded using Zebra CP850 under `^CI13`, Windows-1252 under `^CI27`, and strict UTF-8 under `^CI28`. Invalid UTF-8, undefined Windows-1252 bytes, default/national character sets and other code pages remain inconclusive. Code 128 mode N subset selectors/switches, FNC1 and supported literal invocation characters are normalized; other function codes and modes A/U/D remain inconclusive. Dynamic `^FV` and unimplemented barcode commands also remain inconclusive rather than false failures.
- Image decoding checks encoded byte length and image dimensions before bitmap allocation. Malformed or incomplete `^FH` hexadecimal escapes are explicitly inconclusive rather than being interpreted as literal data.
- Expected-barcode findings identify their ordinal ZPL field number, making missing and inconclusive findings easier to locate on labels with multiple barcodes.
- Decoded findings retain approximate ZXing image-pixel bounds and source image dimensions. The local preview now overlays matched, unexpected and inconclusive decoded locations, scaled to the scanned image and filtered to the selected page in multi-label jobs. Findings without decoder geometry remain visible in the report without invented coordinates.

## Latest hardening

- Hardened barcode expectation extraction against control-prefixed command lookalikes. `~FD`, `~FV`, `~FH`, `~FS` and `~CT` tokens no longer get mistaken for command-prefixed field data, field terminators, hex indicators or control-prefix changes. Added regressions proving a decoy `~FD`/`~FS` cannot replace the actual barcode payload and a control-prefixed `~CT` cannot invalidate a valid `^FH` indicator. Tests are committed but not executed.

- Tightened ZPL command-prefix state changes: only command-prefixed `^CC` and `^CT` now alter the active command/control introducers. Control-prefixed `~CC` and `~CT` are tokenized but cannot mutate parser state. Added regressions proving subsequent `^FO` and `~HS` retain their original introducers. Tests are committed but not executed.

- Corrected ZPL tokenization for binary/compressed-binary `^GF` graphic fields. The tokenizer now reads the declared byte count and skips the exact payload length, rather than searching binary bytes for `^FS`; embedded command-like bytes therefore cannot create phantom commands or label boundaries. Incomplete headers, invalid counts, truncated payloads and non-single-byte source characters stop tokenization with a diagnostic. ASCII `^GFA` retains terminator-based handling. Regression coverage includes embedded `^FS`/control-prefix sequences, both binary compression types, custom command prefixes, malformed headers and truncated payloads. Tests are authored but not executed.

- Printer test-print validation now uses parsed ZPL command tokens and structural analysis instead of raw regular expressions. It rejects malformed token streams, nested/multiple labels and unsafe print quantities while respecting custom command prefixes and ignoring command-like text inside field payloads. Regression tests added; execution remains deferred.
- Added a three-second, TCP-only printer connection check that sends no data, with browser control, endpoint, zero-byte regression test and explicit limitations: port reachability does not establish printer model, ZPL support or readiness.
- Added an explicit read-only Zebra SGD product-name probe with a three-second timeout, bounded response parsing and conservative identification outcomes. It is opt-in and does not modify printer settings or print; it does not establish firmware, readiness or print quality.
- Hardened the local-only middleware against cross-origin browser requests by requiring exact Origin scheme/host/port matching and rejecting cross-site Fetch Metadata, with regression coverage and static-verifier assertions. This remains local-only protection, not authentication or permission to host the app on a network.
- Expanded the ZPL fixture corpus with two hand-authored shipping-label command mixes covering label sizing/positioning, UTF-8 mode, Code 128, QR, graphic boxes, field comments and quantity control. Exact token sequences and structural inspection are covered; fixtures are explicitly not represented as physical-printer captures.

- Incomplete and malformed `^FH` escape sequences are reported as inconclusive; they are not guessed as literal barcode data.
- Matched, missing and inconclusive expected-field findings now include the ZPL barcode field ordinal. Decoded findings also carry approximate image-pixel bounds from ZXing result points, displayed in the browser report. Regression tests and documentation are committed; runtime execution remains deferred.

## Scanner project provenance

- ZplStuff adopted and adapted the barcode-scanning approach from `fwjlh/DocumentBarcodeScanner`; the two projects remain independent and there is no runtime project reference.
- Acknowledgement and detailed improvement record: [DocumentBarcodeScanner/activity/2026-11-28-zplstuff-barcode-proofreading-adoption.md](https://github.com/fwjlh/DocumentBarcodeScanner/blob/main/activity/2026-11-28-zplstuff-barcode-proofreading-adoption.md).
- ZplStuff-specific additions are recorded there: bounded image input, ZPL-derived expectations, symbology-aware one-to-one matching (including repeated values), conservative inconclusive outcomes, ZPL encoding/format normalization, whole-job checking and JSON/CSV reports.
- No ZplStuff implementation changes were pushed into DocumentBarcodeScanner.

## Tests added (not yet executed)

- Core tests for ZPL barcode extraction, QR mode handling, GTIN/UPC-E check digits, ASCII `^FH` decoding/custom indicators and malformed-escape handling, Code 128 mode-N subset and invocation normalization, unsupported formats, dynamic fields, and multi-label selection.
- Web tests for pass/fail/inconclusive comparison, duplicate values, wrong symbology, unexpected barcodes and ZPL field-number diagnostics.
- Scanner tests for invalid input, oversize images, text-only labels, rendered Code 128 PNG and JPEG decoding, and approximate barcode image bounds.
- Comparator tests for carrying decoded image bounds and source dimensions into matched findings.
- Browser static-verifier checks for barcode overlay wiring, page scoping, coordinate scaling and outcome styling.
- Endpoint tests for a rendered Code 128 pass, content mismatch and selected-label handling in multi-label jobs.
- Template preview integration assertion that the endpoint returns the exact substituted ZPL.
- Browser static verifier assertions for automatic checks, page selection, substituted source binding, JPEG proof-reading, whole-job Labelary scanning and safe JSON/CSV report exports.

## Verification status

**NOT BUILD-VERIFIED**

- Per the current development constraint, assume the implementation is acceptable and continue feature work without blocking on unavailable local build/test execution. This is a workflow decision, not a claim that build/tests passed.
- .NET 10 SDK is not installed in the current execution environment.
- No restore, build, xUnit test run, browser test or coverage report has been executed for this feature.
- Do not state that tests passed until they have actually been run in a .NET 10 environment.

## Next work

1. Obtain and document genuine printer-originated ZPL captures (model, firmware and capture provenance), then continue printer capability discovery beyond TCP reachability and additional barcode encoding coverage. Network-hosted use remains blocked pending real authentication, authorization, HTTPS and deployment hardening.
2. Extend `^CI` decoding only with authoritative fixtures for additional character sets (including national variants and Asian encodings), and extend Code 128 invocation coverage using documented examples and real scanner fixtures. Keep unresolved `^FV` fields inconclusive.
3. Validate barcode reading across renderer DPI, label size, rotation, quiet zones and JPEG quality settings when a suitable execution environment is available.
4. Keep physical print quality claims separate from image-decoding results; test with real printers/scanners before claiming print verification.


## Additional parser hardening — 2026-11-28

- Closed a malformed binary graphic header gap. Once `^GFB` or `^GFC` is detected, the required comma after the one-character compression selector must be present. Missing delimiters now produce `ZPL006` and stop tokenization; malformed binary data cannot fall back to terminator scanning and expose command-looking bytes as ZPL.
- Added regression cases for a selector with no header, a missing selector delimiter and a malformed compressed header. Existing valid B/C, custom-prefix, embedded-command-byte and truncated-payload cases remain in place.
- Updated the lexical-analysis guide to distinguish binary framing safety from full graphic semantic validation.
- Commits: `4155b9e0b391cd2d14a8def42493708bb847158e` (implementation), `98ff457d1938e7234aaa9b0613417b303edbf55e` (tests).
- Tests have not been executed; this change is source-reviewed only.

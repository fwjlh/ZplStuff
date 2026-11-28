# Current status

Updated: 2026-11-28

Latest implementation/log commit: `0db466326e0a5410cf9f5fc14c28c8800559d80d`

## Active repository

- Repository: `fwjlh/ZplStuff`
- Branch: `main`
- Keep `fwjlh/DocumentBarcodeScanner` separate; no changes were made there during this work.
- Latest implementation work is committed directly to `main`.
- Recursive tree review: 112 tracked files; no workflows; no source/test file exceeds 25 KB. The cumulative activity log is intentionally larger.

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
- Image decoding checks encoded byte length and image dimensions before bitmap allocation.

## Tests added (not yet executed)

- Core tests for ZPL barcode extraction, QR mode handling, GTIN/UPC-E check digits, ASCII `^FH` decoding/custom indicators, Code 128 mode-N subset and invocation normalization, unsupported formats, dynamic fields, and multi-label selection.
- Web tests for pass/fail/inconclusive comparison, duplicate values, wrong symbology and unexpected barcodes.
- Scanner tests for invalid input, oversize images, text-only labels, rendered Code 128 PNG and JPEG decoding.
- Endpoint tests for a rendered Code 128 pass, content mismatch and selected-label handling in multi-label jobs.
- Template preview integration assertion that the endpoint returns the exact substituted ZPL.
- Browser static verifier assertions for automatic checks, page selection, substituted source binding, JPEG proof-reading, whole-job Labelary scanning and safe JSON/CSV report exports.

## Verification status

**NOT BUILD-VERIFIED**

- .NET 10 SDK is not installed in the current execution environment (`dotnet --version` returns command not found).
- Node 22 is installed, but the container cannot resolve GitHub to clone/materialise the repository; the browser verifier was not run.
- No restore, build, xUnit test run, browser test or coverage report has been executed for this feature.
- Do not state that tests passed until they have been run in a .NET 10 environment.

## Next work

1. On a .NET 10 machine, run `dotnet restore`, `dotnet build`, `dotnet test` and `node scripts/verify-browser.mjs`.
2. Fix every compile, test and browser-verifier failure; measure line and branch coverage.
3. Extend `^CI` decoding only with authoritative fixtures for additional character sets (including the national variants and Asian encodings), and extend Code 128 invocation coverage using documented examples and real scanner fixtures. Keep unresolved `^FV` fields inconclusive. UPC-E normalization and the new `^CI28` tests still need execution in a .NET 10 environment and comparison against real rendered/scanned fixtures.
4. Execute the browser verifier, .NET restore/build/xUnit suite and coverage report on a .NET 10 machine; fix every failure before declaring the feature verified.
5. Validate barcode reading across renderer DPI, label size, rotation, quiet zones and JPEG quality settings.
6. Keep physical print quality claims separate from image-decoding results; test with real printers/scanners before claiming print verification.

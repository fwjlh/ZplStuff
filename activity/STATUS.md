# Current status

Updated: 2026-11-28

Latest implementation/log commit: `4d5f32b0da96ebce5ab0bbd504617b3c9d543abc`

## Active repository

- Repository: `fwjlh/ZplStuff`
- Branch: `main`
- Keep `fwjlh/DocumentBarcodeScanner` separate; no changes were made there during this work.
- Latest implementation work is committed directly to `main`.

## Current feature: label image export and automatic barcode proof-reading

- Local renderer produces PNG images for each label.
- Selected label can be exported as PNG or JPEG.
- JPEG bytes are proof-read before the download starts.
- The selected rendered page is proof-read automatically after rendering and when navigating between pages.
- Scanner uses ZXing.Net with the SkiaSharp binding.
- Decoded symbology and value are compared with the exact ZPL used to render the image.
- Template/database preview endpoints return substituted ZPL so the comparison checks the actual row/sample values, not unresolved placeholders.
- Report verdicts: `passed`, `failed`, `inconclusive`, and `no-barcodes`.
- Findings distinguish matched, missing, unexpected and inconclusive values.
- Local renderer proof-reading automatically scans every returned image and reports findings by label. Labelary online mode checks the currently displayed page as the user navigates.
- Static comparison supports Code 128, Code 39, Code 93, PDF417, EAN-8, EAN-13, ITF, Codabar, Aztec, QR Code, UPC-A and Data Matrix command mappings.
- QR mode prefixes and generated EAN-8/EAN-13/UPC-A check digits are normalized.
- Dynamic `^FV`, `^FH` hexadecimal data, Code 128 subset/function control sequences, UPC-E check-digit rules and unimplemented barcode commands are reported as inconclusive rather than false failures.
- UPC-E (`^B9`) is now explicitly discovered by the extractor; it is reported inconclusive until ZPL number-system/check-digit normalization is implemented.
- Image decoding checks encoded byte length and image dimensions before bitmap allocation.

## Tests added (not yet executed)

- Core tests for ZPL barcode extraction, QR mode handling, GTIN check digits, unsupported formats, dynamic/hex fields, and multi-label selection.
- Web tests for pass/fail/inconclusive comparison, duplicate values, wrong symbology and unexpected barcodes.
- Scanner tests for invalid input, oversize images, text-only labels, rendered Code 128 PNG and JPEG decoding.
- Endpoint tests for a rendered Code 128 pass, content mismatch and selected-label handling in multi-label jobs.
- Template preview integration assertion that the endpoint returns the exact substituted ZPL.
- Browser static verifier assertions for automatic checks, page selection, substituted source binding and JPEG proof-reading.

## Verification status

**NOT BUILD-VERIFIED**

- .NET 10 SDK is not installed in the current execution environment (`dotnet --version` returns command not found).
- Node 22 is installed, but the container cannot resolve GitHub to clone/materialise the repository; the browser verifier was not run.
- No restore, build, xUnit test run, browser test or coverage report has been executed for this feature.
- Do not state that tests passed until they have been run in a .NET 10 environment.

## Next work

1. On a .NET 10 machine, run `dotnet restore`, `dotnet build`, `dotnet test` and `node scripts/verify-browser.mjs`.
2. Fix every compile, test and browser-verifier failure; measure line and branch coverage.
3. Add correct UPC-E and `^FH`/dynamic-field comparison support without guessing; expand command mapping tests from real ZPL samples. UPC-E command discovery is now covered, but its value normalization remains open.
4. Extend whole-job proof-reading to Labelary mode and add an aggregate result export.
5. Validate barcode reading across renderer DPI, label size, rotation, quiet zones and JPEG quality settings.
6. Keep physical print quality claims separate from image-decoding results; test with real printers/scanners before claiming print verification.

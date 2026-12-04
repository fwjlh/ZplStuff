# Local rendering

ZplStuff uses [BinaryKits.Zpl.Viewer](https://github.com/BinaryKits/BinaryKits.Zpl) through the `BinaryKits.Zpl.Viewer` NuGet package (1.3.1). It analyses ZPL and draws a PNG locally using SkiaSharp. Its published examples show text, graphic shapes, barcodes and QR support. The package is MIT-licensed.

## ImageSharp licensing and dependency policy

The application must not add a direct `SixLabors.ImageSharp` or other Six Labors package reference. `BinaryKits.Zpl.Viewer` brings ImageSharp in transitively through `BinaryKits.Zpl.Label`. `Directory.Packages.props` enables central transitive pinning and selects ImageSharp 3.2.1 without adding a direct `PackageReference`. The transitive dependency grant in the Six Labors Split License is Apache 2.0; the build-time key enforcement described by Six Labors applies to direct package references. This keeps the application out of the direct-dependency licence path.

The pin retains the ImageSharp 3.x API line used to build BinaryKits.Zpl.Label while moving from vulnerable 3.1.12 to the 3.2.1 security-backport release. Upstream 3.2.0 release notes record the v3 security backports, and 3.2.1 includes further security fixes. NuGet advisory records may lag those upstream fixes; do not suppress warnings. Verify the resolved graph, current advisory status and runtime compatibility on restore/build before release. If the renderer is replaced or upgraded, inspect the complete restored dependency graph and current upstream licence terms again.

## Request flow

1. The browser sends the editor contents and physical label dimensions to this application's own `/api/preview/render` endpoint.
2. ASP.NET Core validates the source and bounds the requested image size.
3. The local analyzer splits the input into labels and reports unknown commands/errors.
4. The drawer renders each parsed label to PNG.
5. The browser displays the first PNG and reports the number of labels and any warnings.
6. The selected rendered label can be exported locally as PNG or JPEG.
7. Every locally rendered PNG is proof-read automatically and can be re-checked with the button. The browser sends each image, its label index and the exact ZPL source used to render it to the local `/api/preview/proofread` endpoint. For template/database previews, the endpoint returns the substituted ZPL so comparisons use the actual data, not `{{Variable}}` placeholders. The image is not sent to an external service.

No Labelary request is made in this flow. The separate **Verify with Labelary** action sends the current ZPL to `api.labelary.com` using the documented POST endpoint and requests a PNG. This is a deliberate external transfer, not part of live preview. Labelary states that its public API is free for commercial use without sign-up or an API key, subject to shared limits (currently 3 requests/second and 5,000 requests/day on the free tier). The free service has no SLA or privacy guarantees, so it must remain optional and must not be represented as an on-premises or confidential-data renderer. The response is size-limited and is not written to disk or logged.

## Image export and barcode proof-reading

- PNG export downloads the exact rendered PNG. JPEG export converts the selected preview locally in the browser with a white background, then proof-reads that exact JPEG before starting the download.
- Barcode proof-reading runs automatically after a local render and checks every image in a multi-label job, reporting findings by label number. Labelary online mode individually renders and scans every remote page in the job, then aggregates findings by label. Both modes can export the latest completed report as versioned JSON or CSV, including summary counts and individual findings. CSV exports escape cell contents and guard against spreadsheet formula injection. It does not claim to prove print quality, printer firmware compatibility or a physical scan from a printed label.
- Each static barcode `^FD` value is compared with decoded barcode content. QR mode prefixes are removed; EAN-8, EAN-13 and UPC-A check digits are calculated when the ZPL supplies the data digits without a check digit.
- Reports distinguish matched, missing, unexpected and inconclusive fields. When ZXing supplies result points, decoded findings also include approximate pixel bounds in the rendered image (X/Y/width/height); these are decoder result-point envelopes, not full symbol measurements; linear barcode decoders may report a scan line with zero height. They are not measurements of the printed symbol or its quiet zone. Expected-field findings identify the ordinal ZPL barcode field (for example, `ZPL barcode field #2`) so a user can locate the affected barcode in a multi-barcode label. ASCII `^FH` hexadecimal escapes are decoded using the default underscore or a valid custom indicator; indicator-conflict checks use the active command and control prefixes, including prefix changes declared before `^XA`. A former default character may be used as an indicator after both active prefixes have changed. Incomplete or non-hexadecimal escapes remain inconclusive instead of being treated as literal data. Non-ASCII `^FH` bytes are decoded using Zebra code page 850 under `^CI13`, Windows-1252 under `^CI27`, and strict UTF-8 under `^CI28`. Invalid UTF-8, undefined Windows-1252 bytes, the default `^CI0`, national variants `^CI1`–`^CI12`, and other code pages remain inconclusive rather than being guessed. Code 128 mode `N` supports the documented subset selectors/switches (`>9`, `>:`, `>;`, `>5`, `>6`, `>7`), FNC1 (`>8`), and the supported literal `>`/`~` invocations (`>0`, `>=`); other invocation codes and modes `A`, `U` and `D` remain inconclusive. Dynamic `^FV` data, invalid UPC-E zero-suppression payloads and barcode symbologies not yet supported by the comparison extractor are also inconclusive rather than incorrectly failed. For `^B9`, the extractor accepts Zebra's full ten-digit manufacturer/product payload, applies the documented zero-suppression rule and calculates the UPC-A-derived check digit used by the UPC-E symbol. Comparison is exact and case-sensitive.
- The proof-read endpoint accepts Base64 image data up to 7.5 MB and rejects invalid or oversized images. Decoding is local and supports UPC-A/E, EAN-8/13, Code 39/93/128, ITF, Codabar, QR Code, Data Matrix, PDF417 and Aztec.

## ZPL command tokenization and graphic payloads

- `^CC` changes the command prefix and `^CT` changes the control prefix only when they are themselves introduced by the active command prefix. A control-prefixed `~CC` or command-like `~CT` does not mutate tokenizer state. Barcode expectation extraction also ignores control-prefixed `~FD`, `~FV`, `~FH` and `~FS` tokens when locating a barcode's actual field data, terminator and preceding `^FH` field context; these similarly named control commands cannot become false barcode payloads or field boundaries.

- The command tokenizer treats `^GFB` and `^GFC` payloads as length-delimited binary data. It reads the declared `b` byte count after the fourth comma and skips exactly that many single-byte source characters before resuming command parsing. This prevents byte sequences such as `^FS`, `^XA` or control-prefix text inside a graphic from being mistaken for ZPL commands. Incomplete headers, invalid/out-of-range byte counts, truncated payloads and source characters outside the single-byte range produce a structural error and stop further tokenization rather than guessing where the next command begins. `^GFA` remains terminator-delimited ASCII data. The implementation is based on Zebra's documented `^GFa,b,c,d,data` syntax and its distinction between ASCII and binary payloads.

## Units

- UI dimensions are inches.
- The renderer accepts millimetres.
- DPI is converted to dots per millimetre using DPI / 25.4, rounded to the library's integer density.
- Supported UI resolutions: 203, 300 and 600 DPI.

## Resource limits

- Maximum ZPL source: 1,000,000 characters.
- Width: 0.5–12 inches.
- Height: 0.5–24 inches.
- Render area: at most 12 million pixels across the entire preview request, with a maximum of 20 labels and 15 MB combined PNG bytes.

These limits protect the local web process from accidental oversized requests. Revisit them with performance tests before raising them.

## Known limitations

- The first label is displayed initially when input contains multiple labels, with previous/next navigation for the remaining pages. All local rendered images are returned by the API and scanned automatically.
- The viewer documents support for text, graphic shapes, images, Codabar, Code 39, Code 128, EAN-13, Interleaved 2 of 5 and QR codes; this is not full ZPL II coverage.
- Downloaded font commands are not supported by the viewer. Font mapping depends on fonts installed on the host, so Windows, Linux and macOS can render text differently. A successful local preview is not proof of printer-identical output.
- Downloaded graphics and printer-resident resources may differ from a physical printer's installed resources.
- Unsupported commands and analyzer warnings are surfaced, but rendering is not proof that every printer will produce identical output.
- The initial browser-only approximation has been replaced by the server-side local renderer.

## References

- [BinaryKits.Zpl source and examples](https://github.com/BinaryKits/BinaryKits.Zpl)
- [BinaryKits.Zpl.Viewer NuGet package](https://www.nuget.org/packages/BinaryKits.Zpl.Viewer/1.3.1)
- [Zebra ZPL Programming Guide — ^B9 UPC-E](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-b9.html)
- [Zebra ZPL Programming Guide — ^FH hexadecimal fields](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-fh.html)
- [Zebra ZPL Programming Guide — ^CI international character sets and UTF-8](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-ci.html)
- [Zebra ZPL Programming Guide — ^BC Code 128](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-bc.html)
- [GS1 General Specifications — UPC-E zero-suppression rules](https://ref.gs1.org/standards/genspecs/)
- [Zebra ZPL Programming Guide — ^GF graphic field](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-gf.html)


## Request cancellation

Local preview, template preview, template substitution and batch generation observe the HTTP request-aborted token. Batch generation checks between rows and passes the token into each substitution. Local rendering checks before analysis, between label draws and after each draw. Request cancellation is rethrown by endpoints rather than converted into a rendering error.

The underlying ZPL tokenizer, analyzer and individual image-draw calls are synchronous and cannot be interrupted mid-call. Cancellation is observed immediately before/after those calls and between bounded label/row units.


## Cancellation behaviour

The HTTP request-aborted token now reaches ZPL tokenization, structure and parameter analysis, template-variable inspection, template validation, local preview label counting and barcode comparison. Large field-data scans, binary `^GF` header searches and payload traversal check cancellation while iterating. The barcode proof-reader checks around image decoding and immediately before/after the synchronous ZXing multi-format decode, then checks each result while building the response.

Some third-party operations remain synchronous and cannot be interrupted internally: the BinaryKits ZPL analyzer, individual image drawing, Skia codec/bitmap calls, ZXing's `DecodeMultiple`, a single regular-expression match, and the barcode-expectation extractor. The application checks immediately before/after those operations where a request token is available. Cancellation is therefore prompt between operations, not guaranteed during one third-party call.


## Barcode image input safety and compatibility

The proof-reader validates Base64 as canonical, padding-correct input before allocating the decoded image buffer. It checks cancellation during long encoded-input scans, rejects whitespace and non-alphabet characters, and computes the decoded byte count before allocation. Decoded image bytes are cleared from memory after scanning and on decode failure. PNG and JPEG signatures are checked before codec construction and must agree with the codec's reported format. The scanner retains its frame-count, dimension, pixel-area and decoded-bitmap checks.

Regression coverage includes malformed padding, non-canonical pad bits, unsupported signatures, JPEG export, rotated Code 128 labels and labels rendered at 203, 300 and 600 DPI. ZXing automatic rotation remains enabled. Successful decoding is still not a physical print-quality or quiet-zone certification.

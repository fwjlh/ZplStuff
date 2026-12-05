# Local rendering

ZplStuff uses [Bitbeans.Zpl.Viewer 1.1.0](https://www.nuget.org/packages/Bitbeans.Zpl.Viewer/1.1.0) for local ZPL analysis and PNG rendering. It uses SkiaSharp and HarfBuzz and is published under MIT. Its package dependency graph is designed without SixLabors.ImageSharp. The upstream project documents its code lineage from BinaryKits.Zpl and the SkiaSharp port by ivanjx; those acknowledgements and the upstream MIT notice must be retained when redistributing.

The application also uses ZXing.Net with its SkiaSharp binding for barcode proof-reading. The scanner decodes the actual rendered PNG/JPEG and compares values against the ZPL source. It is independent of the renderer's barcode generation path.

## Renderer dependency and platform notes

- The renderer parses ZPL with `ZplAnalyzer` and draws each parsed label with `ZplElementDrawer`.
- The application requests PNG output on an opaque white background. The font manager is owned and disposed by the render operation.
- The package supports text, field blocks, common 1D/2D barcodes, graphic shapes, graphic fields, downloaded graphics/images and stored formats. See the [upstream supported-command matrix](https://github.com/bitbeans/Bitbeans.Zpl/blob/main/docs/viewer-support.md); it is not a complete ZPL II emulator.
- The renderer's documented `^GF` support covers ASCII hexadecimal, supported compressed ASCII forms and ACS data. Binary format B is rejected by the upstream renderer. ZplStuff's own tokenizer safely bounds/skips binary payloads for analysis, but that does not mean those binary graphics are rendered.
- Downloaded font commands are not supported. Font mapping depends on installed/registered typefaces, so Windows, Linux and macOS can render text differently. A successful local preview is not proof of printer-identical output.
- On Linux, the application references `SkiaSharp.NativeAssets.Linux`; the host also needs `libfontconfig1` and at least one usable font. On Debian/Ubuntu, install `fontconfig`, `fonts-dejavu-core` and `fonts-roboto`. The package's HarfBuzz Linux native asset is included transitively.
- Windows and macOS native Skia assets are supplied by the SkiaSharp package graph. Validate self-contained output on each target OS before release.

The application no longer references BinaryKits.Zpl.Viewer or SixLabors.ImageSharp. The next Windows verification run must regenerate the NuGet lock files and the licence audit must confirm that ImageSharp and all other unapproved packages are absent from the complete resolved graph. Do not mark the commercial dependency gate complete until that run and publish-output review succeed.

## Literal field-data compatibility

The upstream analyzer splits ZPL command streams before interpreting field data. To preserve active command/control-prefix characters that the ZplStuff tokenizer has already identified as literal `^FD`/`^FV` content, the adapter inserts a field-local `^FH` indicator and hex-escapes those characters before analysis. The chosen indicator and any occurrences of it in the field data are escaped as well. This preserves literal command-like text without allowing it to become a new renderer command. A regression test compares the resulting PNG byte-for-byte with an explicitly `^FH`-encoded equivalent.

The adapter tracks active `^CC` and `^CT` prefixes when applying this compatibility encoding. Because `^FH` is byte-based, a non-byte command/control prefix used literally inside field data is rejected rather than being mis-encoded. Field data still ends at its actual `^FS` token; the adapter does not reinterpret malformed or unterminated fields.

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

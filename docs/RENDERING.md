# Local rendering

ZplStuff uses [BinaryKits.Zpl.Viewer](https://github.com/BinaryKits/BinaryKits.Zpl) through the `BinaryKits.Zpl.Viewer` NuGet package (1.3.1). It analyses ZPL and draws a PNG locally using SkiaSharp. Its published examples show text, graphic shapes, barcodes and QR support. The package is MIT-licensed.

## Request flow

1. The browser sends the editor contents and physical label dimensions to this application's own `/api/preview/render` endpoint.
2. ASP.NET Core validates the source and bounds the requested image size.
3. The local analyzer splits the input into labels and reports unknown commands/errors.
4. The drawer renders each parsed label to PNG.
5. The browser displays the first PNG and reports the number of labels and any warnings.

No Labelary request is made in this flow. The separate **Verify with Labelary** action sends the current ZPL to `api.labelary.com` using the documented POST endpoint and requests a PNG. This is a deliberate external transfer, not part of live preview. The response is size-limited and is not written to disk or logged.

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

- The first label is displayed when input contains multiple labels; all rendered images are returned by the API.
- The viewer documents support for text, graphic shapes, images, Codabar, Code 39, Code 128, EAN-13, Interleaved 2 of 5 and QR codes; this is not full ZPL II coverage.
- Downloaded font commands are not supported by the viewer. Font mapping depends on fonts installed on the host, so Windows, Linux and macOS can render text differently. A successful local preview is not proof of printer-identical output.
- Downloaded graphics and printer-resident resources may differ from a physical printer's installed resources.
- Unsupported commands and analyzer warnings are surfaced, but rendering is not proof that every printer will produce identical output.
- The initial browser-only approximation has been replaced by the server-side local renderer.

## References

- [BinaryKits.Zpl source and examples](https://github.com/BinaryKits/BinaryKits.Zpl)
- [BinaryKits.Zpl.Viewer NuGet package](https://www.nuget.org/packages/BinaryKits.Zpl.Viewer/1.3.1)

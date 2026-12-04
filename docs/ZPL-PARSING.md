# ZPL lexical analysis

## Current behaviour

The Core tokenizer currently:

- Recognizes two-character caret (^) and tilde (~) command codes.
- Tracks command and control prefixes changed by `^CC` and `^CT`.
- Treats `^FD`, `^FV`, `^FX` and ASCII `^GFA` content as opaque payload through the active `FS` terminator; binary/compressed-binary `^GFB` and `^GFC` payloads are skipped by their declared byte count, with malformed headers and truncated/non-byte-representable payloads reported as fatal tokenization diagnostics.
- Normalizes command codes to uppercase and records zero-based UTF-16 offsets with one-based line/column coordinates.
- Reports malformed introducers and unterminated field payloads as structured diagnostics with stable codes, severity, UTF-16 offsets and one-based line/column positions.
- Checks that format starts and ends are correctly paired, while allowing multiple complete labels in one source.
- Validates `^FO` field-origin syntax against Zebra's documented parameter defaults: optional X/Y coordinates from 0 to 32000 and optional justification 0, 1 or 2. Empty coordinates retain their documented defaults.
- Returns structured inspection diagnostics with local preview responses so the editor can display errors with source locations, including when the renderer rejects a label.

A checked-in fixture corpus exercises ordinary text, custom command delimiters, graphic-field payloads, Code 128 and QR barcodes, graphic boxes, multiple labels and a malformed field origin. The barcode and graphic-box fixtures are based on examples in Zebra's command reference; they broaden lexical regression coverage but do not claim hardware or renderer conformance. Valid fixtures assert exact command sequences and clean format structure; the malformed fixture pins the structured field-origin diagnostic and source position. These are regression examples, not an exhaustive printer compatibility suite.

The `^FO` parameter contract follows the [official Zebra ^FO reference](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-fo.html). This validation is deliberately limited to syntax and documented parameter bounds; printer firmware support for newer justification options is device-specific.

## Important boundaries

This is a growing parser and validator, not yet a complete ZPL II implementation.

It does not yet:

- Validate parameter grammars and numeric ranges for commands other than `^FO`.
- Decode arbitrary `^FH` escapes for every field type and every encoding. Static barcode expectation extraction supports the documented character sets listed below; dynamic fields, custom `^CI` source/destination remapping for character sets 0-13 is applied to byte-oriented field data; Asian conversion-table encodings remain conservative/inconclusive.
- Validate barcode symbologies, font selection, complete graphic parameter semantics or downloaded resource references. Binary `^GFB`/`^GFC` framing is checked for safe tokenization, not full graphic validity.
- Resolve printer models, firmware versions, resident fonts or stored formats.
- Guarantee that a renderer supports every command accepted by a physical printer.

Do not use a successful inspection result as proof that a label is valid or printable. The local image renderer and the optional Labelary verification path remain separate checks. Labelary verification transmits label content externally only after the user explicitly invokes it.

## Next conformance work

1. Expand the fixture corpus with printer-originated samples and malformed-input cases.
2. Add command-specific parsers for field data, barcode and graphic commands.
3. Expand the structured diagnostic catalogue as command-specific validation is introduced.
4. Compare supported render output against golden PNG fixtures and a reference printer/service where available.
5. Record unsupported syntax explicitly rather than silently treating it as valid.

Tokenizer and validator tests live in `tests/ZplStuff.Core.Tests/`. Run the full solution verification described in [TESTING.md](TESTING.md) before release.


### Binary graphic payload framing

The tokenizer recognizes the fixed `B` and `C` compression selectors immediately after `^GF` and requires the following comma before attempting to read the four-part graphic header. It uses the declared binary byte count to skip the payload, so bytes that resemble `^FS`, `^XZ` or another active prefix remain data. A missing compression delimiter, incomplete header, invalid byte count, truncated payload or source character outside the single-byte range stops tokenization with `ZPL006`; the parser does not fall back to scanning malformed binary data for a terminator. ASCII `^GFA` continues to use the field terminator. This is framing protection, not validation of the compressed graphic contents.


## Barcode field character-set decoding

For static barcode field data using `^FH`, the expectation extractor currently decodes Zebra national CP850 variants (`^CI0`-`^CI12`), Zebra Code Page 850 (`^CI13`), Windows-1252 (`^CI27`), UTF-8 (`^CI28`), UTF-16 big-endian/little-endian (`^CI29`/`^CI30`), Zebra Code Page 1250 (`^CI31`) and Code Pages 1251/1253/1254/1255 (`^CI33`-`^CI36`). UTF-8 and UTF-16 use strict decoders: malformed byte sequences, odd UTF-16 byte counts and unpaired surrogates are reported as inconclusive. Undefined Windows code-page bytes are also inconclusive; the extractor does not substitute a host machine's default code page. Custom `^CI` source/destination remapping pairs and Asian conversion-table encodings (`^CI14`-`^CI16`, `^CI24` and `^CI26`) remain inconclusive because their mappings depend on Zebra conversion tables. Zebra documents `^CI29`/`^CI30` for supported x.14-or-later firmware; `^CI31` is G-Series-only with scalable-font limitations; and `^CI33`-`^CI36` require supported x.16-or-later firmware. Actual printer/font support must still be confirmed. See the [official ^CI reference](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-ci.html) and [Zebra's international-character-set table](https://cpws.zebra.com/cpws/docs/zpl/zpl-zbi2-pm-en.pdf).


The `^CI0`-`^CI12` override map is based on Zebra's international-character-set table in the [ZPL Programming Guide, page 135](https://cpws.zebra.com/cpws/docs/zpl/zpl-zbi2-pm-en.pdf). The decoder applies the listed replacements to their documented byte positions and uses the Zebra CP850 table for all other high bytes. Custom `^CI` remapping is supported for character sets 0-13: each documented `s,d` pair maps input byte `d` to output character position `s`, with up to 256 decimal byte pairs. The mapping is applied before the selected single-byte character-set conversion, including ordinary ASCII field data and `^FH` escapes. Incomplete pairs, values outside 0-255, duplicate destination bytes, more than 256 pairs and remapping combined with other character sets remain inconclusive. Zebra documents this feature for firmware x.14 and later; the extractor cannot establish whether a particular printer/firmware/font supports the mapped glyph. See the [official ^CI reference](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-ci.html).

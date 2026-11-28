# ZPL lexical analysis

ZplStuff's Core project contains a small, dependency-free lexical scanner. It is deliberately separate from the renderer: token recognition, renderer support and printer firmware behaviour are different concerns.

## Current lexical behaviour

The scanner currently:

- Recognizes two-character command codes introduced by the active command and control prefixes.
- Starts with the standard `^` command prefix and `~` control prefix.
- Tracks delimiter changes made by `^CC` and `^CT`.
- Normalizes command codes to uppercase while preserving the original introducer, zero-based UTF-16 source offset, and one-based line/column.
- Treats `^FD`, `^FV`, `^FX` and `^GF` payloads as opaque data through the next active `^FS` delimiter.
- Reports malformed introducers, unterminated field payloads and invalid format-boundary sequencing as structured diagnostics with stable codes, severity, UTF-16 offsets and one-based line/column positions.
- Checks that format starts and ends are correctly paired, while allowing multiple complete labels in one source.

## Important boundaries

This is a lexical foundation, not a complete ZPL II parser or validator.

It does not yet:

- Parse and validate command-specific parameter grammars or numeric ranges.
- Decode `^FH` hexadecimal field escapes.
- Validate barcode symbologies, font selection, graphic headers or downloaded resource references.
- Resolve printer models, firmware versions, resident fonts or stored formats.
- Guarantee that a renderer supports every command accepted by a physical printer.

Do not use a successful tokenization result as proof that a label is valid or printable. The local image renderer and the optional Labelary verification path remain separate checks. Labelary verification transmits label content externally only after the user explicitly invokes it.

## Next conformance work

1. Build a versioned corpus of representative real-world ZPL samples with expected token streams and diagnostics.
2. Add command-specific parsers for format boundaries, field origin, field data, barcode and graphic commands.
3. Expand the structured diagnostic catalogue as command-specific validation is introduced.
4. Compare supported render output against golden PNG fixtures and a reference printer/service where available.
5. Record unsupported syntax explicitly rather than silently treating it as valid.

The tokenizer tests live in `tests/ZplStuff.Core.Tests/ZplCommandTokenizerTests.cs`. Run the full solution verification described in [TESTING.md](TESTING.md) before release.

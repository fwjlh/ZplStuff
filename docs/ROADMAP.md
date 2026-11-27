# Roadmap

## Foundation
- [x] .NET 10 ASP.NET Core host and solution.
- [x] Split-pane editor and approximate local preview.
- [x] Width, height and DPI controls.
- [x] Open local ZPL and save .zpl.
- [x] Health endpoint and initial inspection API.
- [x] Initial pure inspection tests.
- [ ] Verify build/test on .NET 10.
- [x] Integrate BinaryKits.Zpl.Viewer for local PNG rendering.
- [x] Add renderer validation tests and a real PNG smoke test.
- [ ] Run the full build/test suite and verify golden-image output on .NET 10.

## ZPL correctness
- [ ] Tokenise commands, validate parameters and report source diagnostics.
- [ ] Common text, graphic, barcode, QR and image support via real renderer.
- [x] Explicit Labelary verification with a timeout, bounded response and generic error reporting.
- [ ] Multi-label output and render diagnostics.

## Templates and data
- [x] Basic `{{Variable}}` substitution, missing/unused variable diagnostics and JSON sample data preview.
- [ ] Typed variable catalogue, formatting rules and saved template definitions.
- [x] JSON batch generation with row diagnostics and bounded output.
- [x] SQL Server and SQLite read-only query adapters with parameterized values.
- [ ] XLS and XLSX data-source adapters.
- [x] Parameterised read-only SQL Server and SQLite profiles (server configuration; encrypted profile storage remains outstanding).
- [x] XLS and XLSX first-sheet import with JSON data preview and bounded batch generation.

## Printing and packaging
- [ ] Printer profiles and capability settings.
- [ ] Explicitly confirmed test print.
- [ ] Diagnostics and portable deployment documentation.
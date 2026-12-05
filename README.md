# ZplStuff

Portable .NET 10 web app for authoring, previewing and exporting Zebra Programming Language labels.

## Run

Requires .NET 10 SDK.

```powershell
dotnet restore
dotnet build
dotnet test
dotnet run --project src/ZplStuff.Web
```

Open the local URL printed by ASP.NET Core. For a full restore/build/test run with coverage, use `./scripts/verify.ps1` on Windows or `bash ./scripts/verify.sh` on Linux/macOS.

## Current scope

- Split ZPL editor and local PNG preview using Bitbeans.Zpl.Viewer and SkiaSharp; the renderer dependency does not include ImageSharp.
- Export the selected rendered label as PNG or JPEG; the exact JPEG export is proof-read before it is downloaded.
- Automatically proof-read every locally rendered label with ZXing.Net and compare decoded values against the exact ZPL source used to render it.
- Report matched, missing, unexpected and inconclusive barcodes with an overall pass/fail/inconclusive verdict; local multi-label jobs are checked page-by-page automatically.
- Decode static `^FH` barcode bytes using Zebra national character sets `^CI0`-`^CI13`, Windows/Zebra code pages `^CI27`, `^CI31`, `^CI33`-`^CI36`, and strict UTF-8/UTF-16 `^CI28`-`^CI30`; custom remapping pairs and unsupported Asian conversion tables remain inconclusive.
- Label width, height and DPI controls.
- Open local .zpl/.txt files and save .zpl.
- Detect `{{Variable}}` placeholders, build a typed variable catalogue with occurrence counts and formatting rules, and auto-populate missing sample-data entries.
- Format template values as invariant-culture text, decimal numbers or UTC-normalized dates.
- Substitute placeholders from editable JSON data, with missing and unused variable diagnostics.
- Preview populated templates locally through `/api/templates/preview`.
- Generate downloadable multi-row ZPL batches from JSON records (up to 500 rows), with row-level missing/unused variable diagnostics.
- Manage password-encrypted SQL Server and SQLite connection profiles, test connections, and run parameterized read-only queries to generate labels from returned rows.
- Import legacy `.xls` and modern `.xlsx` workbooks into the same template/batch workflow.
- Save complete template definitions locally, with version snapshots, restore, deletion and portable JSON import/export.
- Manage local network printer profiles, test TCP reachability without sending data, identify Zebra devices, inspect model/firmware/resolution/memory/options and raw system-status flags through opt-in read-only SGD queries, and send an explicitly confirmed one-label test print over TCP.
- Publish self-contained Windows, Linux or macOS folders with included scripts; launch the local web app and open its browser automatically.
- Switch the main preview between the fast local renderer and Labelary online mode; Labelary mode sends the current ZPL to the external service and supports multi-label navigation. The **Verify with Labelary** action switches the main preview into online mode.
- `/health` endpoint and local PNG rendering API.

The local renderer is powered by the MIT-licensed Bitbeans.Zpl.Viewer package (which acknowledges its BinaryKits.Zpl and ivanjx origins). Barcode proof-reading uses ZXing.Net with its SkiaSharp binding and runs against the rendered image locally. It compares static ZPL barcode data with decoded image values and reports unsupported/dynamic fields as inconclusive rather than inventing a pass. It does not prove physical print quality or guarantee printer-identical output. Unsupported ZPL commands and renderer warnings are surfaced.

See [commercial release licence gate](docs/COMMERCIAL-RELEASE.md), [ZPL lexical analysis scope](docs/ZPL-PARSING.md), [rendering architecture and limitations](docs/RENDERING.md), [database setup and security](docs/DATABASES.md), [Excel import limits](docs/EXCEL.md), [saved templates and version history](docs/TEMPLATES.md), [printer setup and test-print safety](docs/PRINTERS.md), [build/test/coverage instructions](docs/TESTING.md), and [portable deployment](docs/DEPLOYMENT.md) and [security/data handling](docs/SECURITY.md). See [third-party notices](THIRD-PARTY-NOTICES.md) for dependency licences. The renderer and barcode proof-read path still need restore/build/runtime verification on a .NET 10 machine.

## Verification status

The most recent pushed developer verification run (`20261205-104129-298`, .NET SDK 10.0.401) passed the browser source checks for six JavaScript modules, all 30 NuGet-path security tests and the coverage-directory regression test. It then stopped in the old ImageSharp dependency licence audit before the .NET build/test stages; it produced zero TRX files and zero Cobertura reports. The ImageSharp-free renderer migration is now committed, but a fresh restore must regenerate the package lock files and prove that the resolved graph contains no ImageSharp. Browser interactions have not yet been exercised in a real browser. Do not claim a .NET build, xUnit or coverage pass until a new pushed verification run supplies that evidence.

## Roadmap

See [docs/ROADMAP.md](docs/ROADMAP.md) for implemented milestones and remaining work.

Never commit credentials or customer data. Preview must never print. Read `_lookatMe.md` and `activity/` before changes. No GitHub workflows.
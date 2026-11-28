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

- Split ZPL editor and local PNG preview using BinaryKits.Zpl.Viewer.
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
- Manage local network printer profiles and send an explicitly confirmed one-label test print over TCP.
- Publish self-contained Windows, Linux or macOS folders with included scripts; launch the local web app and open its browser automatically.
- Switch the main preview between the fast local renderer and Labelary online mode; Labelary mode sends the current ZPL to the external service and supports multi-label navigation. The **Verify with Labelary** action switches the main preview into online mode.
- `/health` endpoint and local PNG rendering API.

The local renderer is powered by the MIT-licensed BinaryKits.Zpl.Viewer package. It reports unsupported commands and renderer warnings; no renderer can guarantee an exact match for every printer firmware, font or downloaded graphic. The preview stays local.

See [ZPL lexical analysis scope](docs/ZPL-PARSING.md), [rendering architecture and limitations](docs/RENDERING.md), [database setup and security](docs/DATABASES.md), [Excel import limits](docs/EXCEL.md), [saved templates and version history](docs/TEMPLATES.md), [printer setup and test-print safety](docs/PRINTERS.md), [build/test/coverage instructions](docs/TESTING.md), and [portable deployment](docs/DEPLOYMENT.md) and [security/data handling](docs/SECURITY.md). See [third-party notices](THIRD-PARTY-NOTICES.md) for dependency licences. The renderer is integrated; its build, package restore and image output still need to be verified on a .NET 10 machine.

## Verification status

The browser modules pass static syntax/import checks. Unit tests cover core parsing, templates, SQL validation, rendering, PNG validation, database profiles, Excel, printers and storage. HTTP integration tests exercise render, template CRUD/version restore, template processing, Labelary success/failure/timeout, database profile and printer profile routes, Excel rejection and printer test-print validation. The C# solution and tests have **not yet been built or executed** in this environment because the .NET 10 SDK is unavailable here. Treat the suite as written but unverified until `dotnet restore`, `dotnet build` and `dotnet test` succeed on a .NET 10 machine.

## Roadmap

See [docs/ROADMAP.md](docs/ROADMAP.md) for implemented milestones and remaining work.

Never commit credentials or customer data. Preview must never print. Read `_lookatMe.md` and `activity/` before changes. No GitHub workflows.
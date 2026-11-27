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

Open the local URL printed by ASP.NET Core.

## Current scope

- Split ZPL editor and local PNG preview using BinaryKits.Zpl.Viewer.
- Label width, height and DPI controls.
- Open local .zpl/.txt files and save .zpl.
- Substitute `{{Variable}}` placeholders from editable JSON data, with missing and unused variable diagnostics.
- Preview populated templates locally through `/api/templates/preview`.
- Generate downloadable multi-row ZPL batches from JSON records (up to 500 rows), with row-level missing/unused variable diagnostics.
- Query configured SQL Server or SQLite profiles using parameterized, read-only queries and generate labels from returned rows.
- Import legacy `.xls` and modern `.xlsx` workbooks into the same template/batch workflow.
- Save complete template definitions locally, with version snapshots and restore.
- Configure network printer profiles and send an explicitly confirmed one-label test print over TCP.
- Local preview by default; the separate **Verify with Labelary** button is the only path that sends the current label to the external service.
- `/health` endpoint and local PNG rendering API.

The local renderer is powered by the MIT-licensed BinaryKits.Zpl.Viewer package. It reports unsupported commands and renderer warnings; no renderer can guarantee an exact match for every printer firmware, font or downloaded graphic. The preview stays local.

See [rendering architecture and limitations](docs/RENDERING.md), [database setup and security](docs/DATABASES.md), [Excel import limits](docs/EXCEL.md), [saved templates and version history](docs/TEMPLATES.md), [printer setup and test-print safety](docs/PRINTERS.md), and [build/test/coverage instructions](docs/TESTING.md). The renderer is integrated; its build, package restore and image output still need to be verified on a .NET 10 machine.

## Roadmap

1. Renderer golden-image fixtures and supported-command verification.
2. [x] Explicit Labelary verification (remote transfer only on user action).
3. Templates, variable diagnostics and batch generation.
4. Parameterised, read-only-by-default database access.
5. XLS and XLSX import.
6. Printer profiles and confirmed test printing.

Never commit credentials or customer data. Preview must never print. Read `_lookatMe.md` and `activity/` before changes. No GitHub workflows.
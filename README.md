# ZplStuff

Portable .NET 10 web app for authoring, previewing and exporting Zebra Programming Language labels.

## Run

Requires .NET 10 SDK.

```powershell
dotnet restore
dotnet run --project src/ZplStuff.Web
```

Open the local URL printed by ASP.NET Core.

## Current scope

- Split ZPL editor and approximate live SVG preview.
- Label width, height and DPI controls.
- Open local .zpl/.txt files and save .zpl.
- Local preview only; no label data is sent externally automatically.
- `/health` endpoint and initial ZPL inspection API.

The preview is a deliberately limited subset, not a printer emulator. Barcode rendering is not implemented yet.

## Roadmap

1. Accurate local renderer and fixture-based tests.
2. Explicit Labelary verification (remote transfer only on user action).
3. Templates, variable diagnostics and batch generation.
4. Parameterised, read-only-by-default database access.
5. XLS and XLSX import.
6. Printer profiles and confirmed test printing.

Never commit credentials or customer data. Preview must never print. Read `_lookatMe.md` and `activity/` before changes. No GitHub workflows.
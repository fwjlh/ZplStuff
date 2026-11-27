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
- Local preview only; no label data is sent externally automatically.
- `/health` endpoint and local PNG rendering API.

The local renderer is powered by the MIT-licensed BinaryKits.Zpl.Viewer package. It reports unsupported commands and renderer warnings; no renderer can guarantee an exact match for every printer firmware, font or downloaded graphic. The preview stays local.

See [rendering architecture and limitations](docs/RENDERING.md). The renderer is integrated; its build, package restore and image output still need to be verified on a .NET 10 machine.

## Roadmap

1. Renderer golden-image fixtures and supported-command verification.
2. Explicit Labelary verification (remote transfer only on user action).
3. Templates, variable diagnostics and batch generation.
4. Parameterised, read-only-by-default database access.
5. XLS and XLSX import.
6. Printer profiles and confirmed test printing.

Never commit credentials or customer data. Preview must never print. Read `_lookatMe.md` and `activity/` before changes. No GitHub workflows.
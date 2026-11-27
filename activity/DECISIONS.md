# Decisions

- Target .NET 10 with ASP.NET Core and a browser UI for portability.
- Local preview is the default; remote Labelary verification requires explicit user action.
- Start with Web, Core and Core.Tests; add projects only when justified.
- Database queries use parameters and are read-only by default.
- Excel support covers both legacy XLS and XLSX.
- Printing is never an implicit side effect of preview.
- No GitHub Actions/workflows, per owner instruction.
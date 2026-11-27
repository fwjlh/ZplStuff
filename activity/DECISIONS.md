# Decisions

- Target .NET 10 with ASP.NET Core and a browser UI for portability.
- Local preview is the default; remote Labelary verification requires explicit user action.
- Start with Web, Core and Core.Tests; add projects only when justified.
- Database queries use parameters and are read-only by default.
- Excel support covers both legacy XLS and XLSX.
- Printing is never an implicit side effect of preview.
- No GitHub Actions/workflows, per owner instruction.
- Use BinaryKits.Zpl.Viewer 1.3.1 for the first local PNG rendering adapter; keep Labelary as a separate opt-in verification path. The local library is not a guarantee of identical output across printer firmware/fonts.
- Bound render requests to 1 MB source, 0.5–12 inch width, 0.5–24 inch height and 30 million output pixels.

- Labelary verification is a separate, explicit user action using the official POST API; do not invoke it from live preview. Limit request size, dimensions, timeout and response bytes; never log label contents.

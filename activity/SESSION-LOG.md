# Session log

## 2026-11-27 — Initial repository implementation

- Verified GitHub account `fwjlh`, repository `fwjlh/ZplStuff`, push permission and `main` branch.
- Added .NET 10 solution with Web, Core and Core.Tests projects.
- Added split editor/preview UI, dimensions/DPI controls, local file open/save, sample ZPL and health endpoint.
- Added pure ZPL format inspector and xUnit tests for null input, valid format and missing boundaries.
- Browser preview supports a narrow subset of field origin, font, text and graphic boxes. It is not a full interpreter; barcode rendering is not implemented.
- Build/tests: NOT RUN here. Run `dotnet restore`, `dotnet build --no-restore`, and `dotnet test` with .NET 10 SDK.
- Next: verify build/tests, then integrate a real local renderer and golden fixtures.
## Follow-up — GitHub push and static review

- Pushed the initial 16-file implementation directly to `main` using a single tree/commit update.
- Follow-up fixes: explicit xUnit namespace import and corrected the test project's Debug solution mapping.
- Verified the `main` tree contains the solution, three projects, browser assets, sample, docs and activity records.
- Build/tests remain NOT RUN because this session has no .NET SDK/runtime. No CI workflow was added.
- Latest commit at log update: `d93555e7e189389a11b04162c2a8dc3c1c745446`.
- Next: obtain actual .NET build/test results, then implement a real renderer adapter; the current preview remains intentionally approximate.

## Local rendering integration — 2026-11-27

- Added BinaryKits.Zpl.Viewer 1.3.1 as the local ZPL rendering engine. Upstream documentation shows a ZPL analyzer and Skia-based drawer that produce PNG output locally, with barcode and QR command analyzers.
- Added a local-only render endpoint with source-size, physical-size and pixel-area limits, DPI-to-dots-per-millimetre conversion, and warnings/unsupported-command reporting.
- Updated the editor to request local PNG previews and cancel stale render requests. Multi-label input is counted; the first label is displayed for now.
- Build/tests remain NOT RUN because this execution environment has no .NET SDK. Restore and real rendering must be verified on .NET 10 before calling this milestone validated.

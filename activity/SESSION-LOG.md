# Session log

## 2026-11-27 — Initial repository implementation

- Verified GitHub account `fwjlh`, repository `fwjlh/ZplStuff`, push permission and `main` branch.
- Added .NET 10 solution with Web, Core and Core.Tests projects.
- Added split editor/preview UI, dimensions/DPI controls, local file open/save, sample ZPL and health endpoint.
- Added pure ZPL format inspector and xUnit tests for null input, valid format and missing boundaries.
- Browser preview supports a narrow subset of field origin, font, text and graphic boxes. It is not a full interpreter; barcode rendering is not implemented.
- Build/tests: NOT RUN here. Run `dotnet restore`, `dotnet build --no-restore`, and `dotnet test` with .NET 10 SDK.
- Next: verify build/tests, then integrate a real local renderer and golden fixtures.
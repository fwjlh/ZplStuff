# Third-party notices

ZplStuff is intended for commercial redistribution. No dependency may be introduced if it requires a paid licence, recurring maintenance fee, royalty, licence key, or revenue-share payment for the intended use.

The tables below list direct package references. This is not yet the complete transitive dependency inventory; release packaging is blocked until the resolved dependency graph for every target runtime is generated and checked against upstream licence terms and security advisories. Preserve all upstream copyright and licence notices when redistributing.

## Runtime direct dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| BinaryKits.Zpl.Viewer | 1.3.1 | MIT | Local ZPL parsing and PNG rendering |
| ZXing.Net.Bindings.SkiaSharp | 0.16.25 | Apache-2.0 | Barcode decoding from rendered images |
| Microsoft.Data.SqlClient | 6.1.8 | MIT | SQL Server connectivity |
| Microsoft.Data.Sqlite | 10.0.15 | MIT | SQLite connectivity |
| ExcelDataReader | 3.9.0 | MIT | XLS/XLSX workbook reading |

## Test direct dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| Microsoft.NET.Test.Sdk | 18.12.0 | MIT | .NET test host |
| Microsoft.Data.Sqlite | 10.0.15 | MIT | SQLite test fixtures |
| Microsoft.AspNetCore.TestHost | 10.0.15 | MIT | HTTP integration test host |
| xunit | 2.9.3 | Apache-2.0 | Unit and integration tests |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 | VSTest adapter |
| coverlet.collector | 10.1.1 | MIT | Coverage collection |

## Bundled upstream asset

| Asset | Source package | Licence | Redistribution note |
|---|---|---|---|
| `ZplGS.ttf` | BinaryKits.Zpl.Viewer 1.3.1 embedded resource | MIT (upstream repository licence) | The upstream repository's root MIT licence is the only published licence for this repository asset; no separate font licence or restriction is declared. Preserve the upstream MIT notice. |

## Known transitive runtime dependencies

| Package | Version | Licence | Scope |
|---|---:|---|---|
| BinaryKits.Zpl.Label | 3.3.1 | MIT | ZPL element model and image conversion; dependency of BinaryKits.Zpl.Viewer |
| SkiaSharp.HarfBuzz | 3.119.1 | MIT | Text shaping for the local renderer |
| SkiaSharp | 3.119.1 | MIT | 2D rendering engine |
| ZXing.Net | 0.16.11 | Apache-2.0 | Barcode decoding engine |
| HarfBuzzSharp | 8.3.1.2 | MIT | Text shaping engine |
| SkiaSharp.NativeAssets.Linux.NoDependencies | 3.119.1 | MIT | Linux native Skia runtime asset |
| HarfBuzzSharp.NativeAssets.Linux | 8.3.1.2 | MIT | Linux native HarfBuzz runtime asset |

These are known renderer/scanner transitive dependencies, not a complete resolved inventory. The committed lock files and automated audit must supply the authoritative final list for each target platform.

## Known transitive dependency requiring release review

| Package | Pinned version (restore not yet verified) | Licence position | Release status |
|---|---:|---|---|
| SixLabors.ImageSharp | 3.2.1 (central transitive pin) | Six Labors Split License; transitive dependency use is covered by its Apache-2.0 grant | Same-major security backport selected; verify resolved version and audit metadata on restore |

ImageSharp is brought in transitively by BinaryKits.Zpl.Label, which is itself a dependency of BinaryKits.Zpl.Viewer. Do not add a direct ImageSharp package reference as a workaround: the direct-dependency licensing terms differ from the transitive-dependency grant. The ImageSharp version is centrally pinned as a transitive dependency to retain the renderer's 3.x API line and avoid the direct-dependency key path. Keep the transitive boundary intact and confirm the actual resolved version, advisory status and runtime compatibility during restore/build.

## Removed dependency

NPOI 2.8.1 was removed from the test project because its binary package includes an Open Source Maintenance Fee EULA for revenue-generating users. Workbook test fixtures are now generated with .NET's built-in ZIP and XML APIs. The test project no longer accepts that EULA or depends on NPOI.

## Upstream references

- [BinaryKits.Zpl source and licence](https://github.com/BinaryKits/BinaryKits.Zpl)
- [ZXing.Net source and licence](https://github.com/micjahn/ZXing.Net)
- [ZXing.Net.Bindings.SkiaSharp on NuGet](https://www.nuget.org/packages/ZXing.Net.Bindings.SkiaSharp)
- [Microsoft.Data.SqlClient](https://github.com/dotnet/SqlClient)
- [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore)
- [ExcelDataReader](https://github.com/ExcelDataReader/ExcelDataReader)
- [SixLabors ImageSharp licence](https://github.com/SixLabors/ImageSharp/blob/main/LICENSE)
- [SixLabors ImageSharp 3.2.1 release notes](https://github.com/SixLabors/ImageSharp/releases/tag/v3.2.1)
- [SixLabors ImageSharp security advisories](https://github.com/SixLabors/ImageSharp/security/advisories)
- [xUnit](https://github.com/xunit/xunit)
- [Coverlet](https://github.com/coverlet-coverage/coverlet)

Labelary is an external verification service, not an embedded software dependency. Its public API is advertised as free for personal and commercial use without sign-up or an API key, but it has shared usage limits and no SLA or privacy guarantees. ZPL is transmitted to Labelary only when the user explicitly chooses external verification. Do not make Labelary a required runtime dependency or promise its availability. See [Labelary service limits and plans](https://labelary.com/service.html) and [Labelary FAQ](https://labelary.com/faq.html).


## Trademarks

Zebra, ZPL and related Zebra product names are trademarks of Zebra Technologies Corporation. ZplStuff is an independent product and is not affiliated with, endorsed by or sponsored by Zebra Technologies Corporation. Use of these names is solely to identify compatibility with the relevant printer language and devices.

# Third-party notices

ZplStuff is intended for commercial redistribution. No dependency may be introduced if it requires a paid licence, recurring maintenance fee, royalty, licence key, revenue share, or restrictive EULA for the intended use.

The tables below record known direct and renderer-related dependencies. The generated NuGet lock files and the automated licence audit are authoritative for the complete resolved graph. Preserve every upstream copyright and licence notice in published output.

## Runtime direct dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| Bitbeans.Zpl.Viewer | 1.1.0 | MIT | Local ZPL parsing and SkiaSharp rendering |
| ZXing.Net.Bindings.SkiaSharp | 0.16.25 | Apache-2.0 | Barcode decoding from rendered images |
| SkiaSharp.NativeAssets.Linux | 4.154.0 | MIT | Linux native renderer runtime |
| Microsoft.Data.SqlClient | 6.1.8 | MIT | SQL Server connectivity |
| Microsoft.Data.Sqlite | 10.0.15 | MIT | SQLite connectivity |
| ExcelDataReader | 3.9.0 | MIT | XLS/XLSX workbook reading |

## Renderer dependency family

| Package | Expected version | Licence | Purpose |
|---|---:|---|---|
| Bitbeans.Zpl | 1.1.0 | MIT | ZPL element model used by the viewer |
| Bitbeans.Zpl.SkiaSharp | 1.1.0 | MIT | SkiaSharp image conversion adapter |
| SkiaSharp | 4.154.0 | MIT | Cross-platform 2D rendering |
| SkiaSharp.HarfBuzz | 4.154.0 | MIT | Text shaping integration |
| HarfBuzzSharp.NativeAssets.Linux | 14.2.1.400 | MIT | Linux text-shaping native runtime |
| Microsoft.Extensions.Logging.Abstractions | 10.0.14 | MIT | Renderer diagnostic logging |
| ZXing.Net | 0.16.11 | Apache-2.0 | Renderer barcode encoding |

The Bitbeans.Zpl repository's MIT notice includes the upstream BinaryKits.Zpl copyright (2017) and the Bitbeans.Zpl contributors' copyright (2026). Its README also acknowledges the SkiaSharp port by ivanjx. Preserve the package's complete MIT licence text and those origin acknowledgements. The renderer embeds the ZPL symbol font resource covered by that upstream MIT notice.

The Linux application package uses `SkiaSharp.NativeAssets.Linux`; Linux deployments also require fontconfig and usable system fonts. See [rendering platform notes](docs/RENDERING.md).

## Test direct dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| Microsoft.NET.Test.Sdk | 18.12.0 | MIT | .NET test host |
| Microsoft.Data.Sqlite | 10.0.15 | MIT | SQLite test fixtures |
| Microsoft.AspNetCore.TestHost | 10.0.15 | MIT | HTTP integration test host |
| xunit | 2.9.3 | Apache-2.0 | Unit and integration tests |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 | VSTest adapter |
| coverlet.collector | 10.1.1 | MIT | Coverage collection |

## Removed dependencies

- SixLabors.ImageSharp was removed by replacing the BinaryKits.Zpl.Viewer dependency chain with Bitbeans.Zpl.Viewer. The next restore must regenerate all tracked `packages.lock.json` files, and the licence audit must confirm that neither ImageSharp nor any other unapproved package remains in the resolved graph.
- NPOI 2.8.1 was removed from the test project because its binary package includes an Open Source Maintenance Fee EULA for revenue-generating users. Workbook test fixtures are generated with .NET ZIP and XML APIs.

## Upstream references

- [Bitbeans.Zpl source and MIT licence](https://github.com/bitbeans/Bitbeans.Zpl)
- [Bitbeans.Zpl.Viewer on NuGet](https://www.nuget.org/packages/Bitbeans.Zpl.Viewer/1.1.0)
- [Bitbeans.Zpl supported renderer commands](https://github.com/bitbeans/Bitbeans.Zpl/blob/main/docs/viewer-support.md)
- [ZXing.Net source and licence](https://github.com/micjahn/ZXing.Net)
- [ZXing.Net.Bindings.SkiaSharp on NuGet](https://www.nuget.org/packages/ZXing.Net.Bindings.SkiaSharp)
- [SkiaSharp source and licence](https://github.com/mono/SkiaSharp)
- [Microsoft.Data.SqlClient](https://github.com/dotnet/SqlClient)
- [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore)
- [ExcelDataReader](https://github.com/ExcelDataReader/ExcelDataReader)
- [xUnit](https://github.com/xunit/xunit)
- [Coverlet](https://github.com/coverlet-coverage/coverlet)

Labelary is an external verification service, not an embedded software dependency. Its public API is advertised as free for personal and commercial use without sign-up or an API key, but it has shared usage limits and no SLA or privacy guarantees on the free tier. ZPL is transmitted to Labelary only when the user explicitly chooses external verification. Do not make Labelary a required runtime dependency or promise its availability. See [Labelary service limits and plans](https://labelary.com/service.html) and [Labelary FAQ](https://labelary.com/faq.html).

## Trademarks

Zebra, ZPL and related Zebra product names are trademarks of Zebra Technologies Corporation. ZplStuff is an independent product and is not affiliated with, endorsed by or sponsored by Zebra Technologies Corporation. Use of these names is solely to identify compatibility with the relevant printer language and devices.


## Transitive SQL Server driver licensing — release blocker

The MIT licence for the top-level `Microsoft.Data.SqlClient` package does not cover every package it resolves. The current .NET 10 lock graph also contains `Microsoft.Data.SqlClient.SNI.runtime 6.0.3`. The official `dotnet/SqlClient` NOTICE identifies the SNI runtime's terms as the Microsoft .NET Library License, not MIT. Those terms permit object-code redistribution only subject to conditions including use as part of an application, end-user/distributor terms at least as protective, and an indemnity in favour of Microsoft. This conflicts with ZplStuff's stated no-restrictive-EULA release policy; do not treat the top-level SqlClient MIT declaration as sufficient commercial clearance.

The same resolved graph includes `Microsoft.Identity.Client.NativeInterop 0.20.6`, brought in through `Microsoft.Identity.Client.Broker`. Its package nuspec has no SPDX expression, so it remains blocked pending package-local licence/notice verification. Do not infer MIT from the parent MSAL package.

The test-only `xunit.abstractions 2.0.3` also lacks an SPDX expression. NuGet's package License Info points to the xUnit upstream licence text, which includes Apache-2.0 terms and a separately identified MIT-licensed imported-code section. It is not part of the runtime package graph; retain the strict audit failure until a version-and-content-hash-pinned manual review record is added.

The SQL Server provider must be replaced or isolated behind a commercially acceptable, redistributable implementation before release. No licence exception has been added to the audit. See the architecture decision in `activity/DECISIONS.md` and the release gate in `docs/ROADMAP.md`.

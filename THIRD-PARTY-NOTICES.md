# Third-party notices

ZplStuff is intended for commercial redistribution. Microsoft components may be used under Microsoft's applicable licence terms; those terms must be preserved and complied with. Non-Microsoft dependencies must not introduce a paid licence, recurring maintenance fee, royalty, licence key, revenue share or restrictive EULA for the intended use without an explicit product decision.

The tables below record known direct and renderer-related dependencies. The generated NuGet lock files and the automated licence audit are authoritative for the complete resolved graph. Preserve every upstream copyright and licence notice in published output. The runtime notice collector copies package-supplied files; where a package contains only an approved SPDX expression, it bundles the canonical SPDX text plus the package's NuGet attribution metadata. The vendored texts and their upstream provenance are recorded under `scripts/licences/`.

## Runtime direct dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| Bitbeans.Zpl.Viewer | 1.1.0 | MIT | Local ZPL parsing and SkiaSharp rendering |
| ZXing.Net.Bindings.SkiaSharp | 0.16.25 | Apache-2.0 | Barcode decoding from rendered images |
| SkiaSharp.NativeAssets.Linux | 4.154.0 | MIT | Linux native renderer runtime |
| Microsoft.Data.SqlClient | 8.0.0 | MIT | SQL Server connectivity |
| Microsoft.Data.Sqlite | 10.0.15 | MIT | SQLite connectivity |
| ExcelDataReader | 3.9.0 | MIT | XLS/XLSX workbook reading |
| Azure.Identity | 1.21.0 | MIT | Microsoft Entra token acquisition without the broker extension |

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


## Microsoft Entra token callback dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| Azure.Identity | 1.21.0 | MIT | Credential chain, managed identity, workload identity and service principal tokens |

ZplStuff uses the core `Microsoft.Data.SqlClient` `AccessTokenCallback` API with Azure.Identity directly. The optional `Microsoft.Data.SqlClient.Extensions.Azure` package is not included, so the non-redistributable Microsoft broker/NativeInterop component is not shipped. This preserves the supported non-interactive Entra token modes documented in [DATABASES.md](docs/DATABASES.md).

## Microsoft SQL Server driver components

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| Microsoft.Data.SqlClient.SNI.runtime | 8.0.0 | Microsoft .NET Library License | Native SQL Server network transport |
| Microsoft.Data.SqlClient.Extensions.Abstractions | 8.0.0 | MIT | SqlClient extension contracts |
| Microsoft.Data.SqlClient.Internal.Logging | 8.0.0 | MIT | SqlClient internal logging |

The SNI runtime is distributed only as object code as part of the application and remains subject to the Microsoft .NET Library License in the official SqlClient NOTICE. ZplStuff accepts those Microsoft terms. Commercial release remains blocked until the product EULA includes the required downstream protections and the stated indemnity is in place; preserve Microsoft's notices. Preserve the full upstream SqlClient NOTICE in the published `third-party-licenses` directory. The verified copy is vendored at `scripts/licences/Microsoft.Data.SqlClient.NOTICE.txt` and is selected only for the exact SNI package review.

Use the core SqlClient package only in the distributable build. Microsoft moved Entra authentication into the optional `Microsoft.Data.SqlClient.Extensions.Azure` package in SqlClient 7.0. That extension brings in the broker stack, including `Microsoft.Identity.Client.NativeInterop`; the NativeInterop package's own Microsoft Software License Terms prohibit sharing, publishing or distributing the software. Accepting Microsoft's terms means not redistributing that component. Do not include the optional extension or NativeInterop in the product bundle. SQL login and Windows integrated SQL Server connections remain available through the core provider. ZplStuff also implements non-interactive Entra token support through Azure.Identity and the core provider's AccessTokenCallback without shipping the broker component.

## SQL Server authentication and Microsoft licence decisions

The Microsoft.Data.SqlClient 8.0.0 core package is the supported SQL Server provider. It avoids the older 6.1.8 dependency graph's Microsoft.Identity.Client.Broker and Microsoft.Identity.Client.NativeInterop packages while retaining native SQL Server connectivity. Do not replace this provider with ODBC merely to avoid Microsoft's terms.

Microsoft.Data.SqlClient 8.0.0 uses the Microsoft .NET Library License for its SNI runtime. This is accepted for application object-code redistribution under Microsoft's stated conditions. Preserve the official notices and comply with the downstream-terms and indemnity requirements. See [the official SqlClient NOTICE](https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt).

The optional Microsoft.Data.SqlClient.Extensions.Azure package is not included. Its broker dependency includes Microsoft.Identity.Client.NativeInterop, whose package-specific Microsoft Software License Terms prohibit sharing, publishing or distributing the software. See [the package's licence information](https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop). ZplStuff uses Azure.Identity with the core driver's AccessTokenCallback instead, preserving non-interactive Entra token modes without redistributing the broker.

The test-only xunit.abstractions 2.0.3 package has no SPDX expression in its nuspec. NuGet's package License Info points to the xUnit upstream licence text, which covers the project under Apache-2.0 and separately identifies imported .NET Foundation code under MIT. Its exact NuGet package content hash is pinned in scripts/licence-manual-reviews.json; the audit also verifies the restored package's .nupkg.sha512 file.

Official references:
- [SqlClient NOTICE and Microsoft .NET Library License terms](https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt)
- [Microsoft.Data.SqlClient 8.0.0 package](https://www.nuget.org/packages/Microsoft.Data.SqlClient/8.0.0)
- [Microsoft.Identity.Client.NativeInterop 0.20.6 licence terms](https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop/0.20.6/License)
- [xunit.abstractions 2.0.3 package licence information](https://www.nuget.org/packages/xunit.abstractions/2.0.3)

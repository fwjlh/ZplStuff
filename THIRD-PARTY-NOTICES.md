# Third-party notices

ZplStuff uses the following third-party packages. Their licence texts and notices remain with the corresponding packages and upstream repositories; include the applicable notices when redistributing the application.

## Runtime dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| BinaryKits.Zpl.Viewer | 1.3.1 | MIT | Local ZPL analysis and PNG rendering |
| ZXing.Net.Bindings.SkiaSharp | 0.16.25 | Apache-2.0 | Local barcode decoding from rendered images |
| Microsoft.Data.SqlClient | 6.1.8 | MIT | SQL Server connectivity |
| Microsoft.Data.Sqlite | 10.0.15 | MIT | Read-only SQLite connectivity |
| ExcelDataReader | 3.9.0 | MIT | XLS/XLSX workbook reading |
| System.Text.Encoding.CodePages | 10.0.0 | MIT | Legacy XLS code-page support |

## Test dependencies

| Package | Version | Licence | Purpose |
|---|---:|---|---|
| Microsoft.NET.Test.Sdk | 18.12.0 | MIT | .NET test host |
| xunit | 2.9.3 | Apache-2.0 | Unit and integration tests |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 | VSTest adapter |
| coverlet.collector | 10.1.1 | MIT | Line and branch coverage collection |
| NPOI | 2.8.1 | Apache-2.0 | Generate XLS/XLSX test fixtures |

## Upstream references

- [BinaryKits.Zpl source and licence](https://github.com/BinaryKits/BinaryKits.Zpl)
- [ZXing.Net source and licence](https://github.com/micjahn/ZXing.Net)
- [ZXing.Net.Bindings.SkiaSharp on NuGet](https://www.nuget.org/packages/ZXing.Net.Bindings.SkiaSharp)
- [Microsoft.Data.SqlClient](https://github.com/dotnet/SqlClient)
- [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore)
- [ExcelDataReader](https://github.com/ExcelDataReader/ExcelDataReader)
- [NPOI](https://github.com/nissl-lab/npoi)
- [xUnit](https://github.com/xunit/xunit)
- [Coverlet](https://github.com/coverlet-coverage/coverlet)

Labelary is an external verification service, not an embedded software dependency. It is contacted only when the user explicitly chooses verification.
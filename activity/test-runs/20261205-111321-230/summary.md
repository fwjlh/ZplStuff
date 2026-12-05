# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-111321-230
- Finished (UTC): 2026-12-05T11:13:25.1239594Z
- Commit tested: b839ce2f990d12c2bf604ae89282e5c2b95f47ee
- Branch: main
- .NET SDK: 10.0.401
- Node.js: v22.11.0
- Test result files (.trx): 0
- Coverage reports (Cobertura): 0
- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)
- Full console output: verify-output.txt
- Raw test and coverage results: TestEvidence/

## Failure

Third-party licence audit failed. Node.js exit code: 1.
Licence audit blocked:
 - Microsoft.Data.SqlClient.SNI.runtime 6.0.3: no SPDX licence expression in nuspec; manual review required.
 - Microsoft.Identity.Client.NativeInterop 0.20.6: no SPDX licence expression in nuspec; manual review required.
 - xunit.abstractions 2.0.3: no SPDX licence expression in nuspec; manual review required.

PASS Azure.Core 1.50.0 [MIT]
PASS Azure.Identity 1.17.1 [MIT]
PASS Bitbeans.Zpl 1.1.0 [MIT]
PASS Bitbeans.Zpl.SkiaSharp 1.1.0 [MIT]
PASS Bitbeans.Zpl.Viewer 1.1.0 [MIT]
PASS coverlet.collector 10.1.1 [MIT]
PASS ExcelDataReader 3.9.0 [MIT]
PASS HarfBuzzSharp 14.2.1.400 [MIT]
PASS HarfBuzzSharp.NativeAssets.Linux 14.2.1.400 [MIT]
PASS HarfBuzzSharp.NativeAssets.macOS 14.2.1.400 [MIT]
PASS HarfBuzzSharp.NativeAssets.Win32 14.2.1.400 [MIT]
PASS Microsoft.AspNetCore.TestHost 10.0.15 [MIT]
PASS Microsoft.Bcl.AsyncInterfaces 8.0.0 [MIT]
PASS Microsoft.CodeCoverage 18.12.0 [MIT]
PASS Microsoft.Data.SqlClient 6.1.8 [MIT]
PASS Microsoft.Data.Sqlite 10.0.15 [MIT]
PASS Microsoft.Data.Sqlite.Core 10.0.15 [MIT]
PASS Microsoft.Extensions.Caching.Abstractions 9.0.21 [MIT]
PASS Microsoft.Extensions.Caching.Memory 9.0.21 [MIT]
PASS Microsoft.Extensions.DependencyInjection.Abstractions 10.0.14 [MIT]
PASS Microsoft.Extensions.Logging.Abstractions 10.0.14 [MIT]
PASS Microsoft.Extensions.Options 9.0.21 [MIT]
PASS Microsoft.Extensions.Primitives 9.0.21 [MIT]
PASS Microsoft.Identity.Client 4.84.2 [MIT]
PASS Microsoft.Identity.Client.Broker 4.84.2 [MIT]
PASS Microsoft.Identity.Client.Extensions.Msal 4.78.0 [MIT]
PASS Microsoft.IdentityModel.Abstractions 8.14.0 [MIT]
PASS Microsoft.IdentityModel.JsonWebTokens 7.7.1 [MIT]
PASS Microsoft.IdentityModel.Logging 7.7.1 [MIT]
PASS Microsoft.IdentityModel.Protocols 7.7.1 [MIT]
PASS Microsoft.IdentityModel.Protocols.OpenIdConnect 7.7.1 [MIT]
PASS Microsoft.IdentityModel.Tokens 7.7.1 [MIT]
PASS Microsoft.NET.Test.Sdk 18.12.0 [MIT]
PASS Microsoft.SqlServer.Server 1.0.0 [MIT]
PASS Microsoft.TestPlatform.ObjectModel 18.12.0 [MIT]
PASS Microsoft.TestPlatform.TestHost 18.12.0 [MIT]
PASS SkiaSharp 4.154.0 [MIT]
PASS SkiaSharp.HarfBuzz 4.154.0 [MIT]
PASS SkiaSharp.NativeAssets.Linux 4.154.0 [MIT]
PASS SkiaSharp.NativeAssets.macOS 4.154.0 [MIT]
PASS SkiaSharp.NativeAssets.Win32 4.154.0 [MIT]
PASS SQLitePCLRaw.bundle_e_sqlite3 2.1.13 [Apache-2.0]
PASS SQLitePCLRaw.core 2.1.13 [Apache-2.0]
PASS SQLitePCLRaw.lib.e_sqlite3 2.1.13 [Apache-2.0]
PASS SQLitePCLRaw.provider.e_sqlite3 2.1.13 [Apache-2.0]
PASS System.ClientModel 1.8.0 [MIT]
PASS System.Configuration.ConfigurationManager 9.0.21 [MIT]
PASS System.Diagnostics.EventLog 9.0.21 [MIT]
PASS System.IdentityModel.Tokens.Jwt 7.7.1 [MIT]
PASS System.Memory.Data 8.0.1 [MIT]
PASS System.Security.Cryptography.Pkcs 10.0.13 [MIT]
PASS System.Security.Cryptography.ProtectedData 9.0.21 [MIT]
PASS xunit 2.9.3 [Apache-2.0]
PASS xunit.analyzers 1.18.0 [Apache-2.0]
PASS xunit.assert 2.9.3 [Apache-2.0]
PASS xunit.core 2.9.3 [Apache-2.0]
PASS xunit.extensibility.core 2.9.3 [Apache-2.0]
PASS xunit.extensibility.execution 2.9.3 [Apache-2.0]
PASS xunit.runner.visualstudio 3.1.5 [Apache-2.0]
PASS ZXing.Net 0.16.11 [Apache-2.0]
PASS ZXing.Net.Bindings.SkiaSharp 0.16.25 [Apache-2.0]


## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.

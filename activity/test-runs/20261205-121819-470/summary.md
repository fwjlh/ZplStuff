# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-121819-470
- Finished (UTC): 2026-12-05T12:18:24.9167200Z
- Commit tested: 39088d79e72ac58faec55684eff914ce2233ef08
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
 - Azure.Core 1.53.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Azure.Identity 1.21.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Bitbeans.Zpl 1.1.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Bitbeans.Zpl.SkiaSharp 1.1.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Bitbeans.Zpl.Viewer 1.1.0: NuGet cache SHA-512 does not match packages.lock.json.
 - coverlet.collector 10.1.1: NuGet cache SHA-512 does not match packages.lock.json.
 - ExcelDataReader 3.9.0: NuGet cache SHA-512 does not match packages.lock.json.
 - HarfBuzzSharp 14.2.1.400: NuGet cache SHA-512 does not match packages.lock.json.
 - HarfBuzzSharp.NativeAssets.Linux 14.2.1.400: NuGet cache SHA-512 does not match packages.lock.json.
 - HarfBuzzSharp.NativeAssets.macOS 14.2.1.400: NuGet cache SHA-512 does not match packages.lock.json.
 - HarfBuzzSharp.NativeAssets.Win32 14.2.1.400: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.AspNetCore.TestHost 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Bcl.AsyncInterfaces 10.0.3: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Bcl.Cryptography 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.CodeCoverage 18.12.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Data.SqlClient 8.0.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Data.SqlClient.Extensions.Abstractions 8.0.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Data.SqlClient.Internal.Logging 8.0.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Data.SqlClient.SNI.runtime 8.0.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Data.Sqlite 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Data.Sqlite.Core 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Caching.Abstractions 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Caching.Memory 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Configuration.Abstractions 10.0.3: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.DependencyInjection.Abstractions 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Diagnostics.Abstractions 10.0.3: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.FileProviders.Abstractions 10.0.3: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Hosting.Abstractions 10.0.3: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Logging.Abstractions 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Options 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Extensions.Primitives 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Identity.Client 4.83.1: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.Identity.Client.Extensions.Msal 4.83.1: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.IdentityModel.Abstractions 8.14.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.NET.Test.Sdk 18.12.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.SqlServer.Server 1.0.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.TestPlatform.ObjectModel 18.12.0: NuGet cache SHA-512 does not match packages.lock.json.
 - Microsoft.TestPlatform.TestHost 18.12.0: NuGet cache SHA-512 does not match packages.lock.json.
 - SkiaSharp 4.154.0: NuGet cache SHA-512 does not match packages.lock.json.
 - SkiaSharp.HarfBuzz 4.154.0: NuGet cache SHA-512 does not match packages.lock.json.
 - SkiaSharp.NativeAssets.Linux 4.154.0: NuGet cache SHA-512 does not match packages.lock.json.
 - SkiaSharp.NativeAssets.macOS 4.154.0: NuGet cache SHA-512 does not match packages.lock.json.
 - SkiaSharp.NativeAssets.Win32 4.154.0: NuGet cache SHA-512 does not match packages.lock.json.
 - SQLitePCLRaw.bundle_e_sqlite3 2.1.13: NuGet cache SHA-512 does not match packages.lock.json.
 - SQLitePCLRaw.core 2.1.13: NuGet cache SHA-512 does not match packages.lock.json.
 - SQLitePCLRaw.lib.e_sqlite3 2.1.13: NuGet cache SHA-512 does not match packages.lock.json.
 - SQLitePCLRaw.provider.e_sqlite3 2.1.13: NuGet cache SHA-512 does not match packages.lock.json.
 - System.ClientModel 1.10.0: NuGet cache SHA-512 does not match packages.lock.json.
 - System.Configuration.ConfigurationManager 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - System.Diagnostics.EventLog 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - System.Memory.Data 10.0.3: NuGet cache SHA-512 does not match packages.lock.json.
 - System.Security.Cryptography.Pkcs 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - System.Security.Cryptography.ProtectedData 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - System.Threading.RateLimiting 10.0.15: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit 2.9.3: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit.abstractions 2.0.3: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit.analyzers 1.18.0: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit.assert 2.9.3: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit.core 2.9.3: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit.extensibility.core 2.9.3: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit.extensibility.execution 2.9.3: NuGet cache SHA-512 does not match packages.lock.json.
 - xunit.runner.visualstudio 3.1.5: NuGet cache SHA-512 does not match packages.lock.json.
 - ZXing.Net 0.16.11: NuGet cache SHA-512 does not match packages.lock.json.
 - ZXing.Net.Bindings.SkiaSharp 0.16.25: NuGet cache SHA-512 does not match packages.lock.json.


## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.

# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-122148-913
- Finished (UTC): 2026-12-05T12:21:55.7535846Z
- Commit tested: eeff82e598d4cd242670f1b6574687f88a3fa284
- Branch: main
- .NET SDK: 10.0.401
- Node.js: v22.11.0
- Test result files (.trx): 0
- Coverage reports (Cobertura): 0
- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)
- Full console output: verify-output.txt
- Raw test and coverage results: TestEvidence/

## Failure

Third-party licence collection failed. Node.js exit code: 1.
Third-party licence collection blocked:
 - Azure.Core 1.53.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Azure.Identity 1.21.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - ExcelDataReader 3.9.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.Data.SqlClient 8.0.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.Data.SqlClient.Extensions.Abstractions 8.0.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.Data.SqlClient.Internal.Logging 8.0.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.Data.Sqlite 10.0.15: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.Data.Sqlite.Core 10.0.15: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.Identity.Client 4.83.1: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.Identity.Client.Extensions.Msal 4.83.1: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.IdentityModel.Abstractions 8.14.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - Microsoft.SqlServer.Server 1.0.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - SQLitePCLRaw.bundle_e_sqlite3 2.1.13: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - SQLitePCLRaw.core 2.1.13: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - SQLitePCLRaw.lib.e_sqlite3 2.1.13: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - SQLitePCLRaw.provider.e_sqlite3 2.1.13: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - System.ClientModel 1.10.0: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - ZXing.Net 0.16.11: no upstream LICENSE/NOTICE/COPYING file to redistribute.
 - ZXing.Net.Bindings.SkiaSharp 0.16.25: no upstream LICENSE/NOTICE/COPYING file to redistribute.


## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.

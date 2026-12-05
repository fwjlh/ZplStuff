# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-121643-566
- Finished (UTC): 2026-12-05T12:16:46.6309666Z
- Commit tested: 184835423e4f6ac167cde16d764ad829b54baeb5
- Branch: main
- .NET SDK: 10.0.401
- Node.js: v22.11.0
- Test result files (.trx): 0
- Coverage reports (Cobertura): 0
- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)
- Full console output: verify-output.txt
- Raw test and coverage results: TestEvidence/

## Failure

Licence audit regression tests failed. Node.js exit code: 1.
TAP version 13
# Subtest: manual review accepts the exact Microsoft SNI terms and hash-pinned xUnit package
not ok 1 - manual review accepts the exact Microsoft SNI terms and hash-pinned xUnit package
  ---
  duration_ms: 123.5892
  location: 'C:\\WEBSITEDEVELOPMENT\\ZplStuff\\tests\\scripts\\verify-licenses.test.mjs:91:1'
  failureType: 'testCodeFailure'
  error: |-
    The input did not match the regular expression /Microsoft \.NET Library License/. Input:

    'PASS Microsoft.Data.SqlClient.SNI.runtime 8.0.0 [MIT]\n' +
      'REVIEWED xunit.abstractions 2.0.3 [Apache-2.0 AND MIT; version-and-hash-pinned third-party review]\n' +
      'Licence metadata and exact manual-review checks passed for 2 resolved package/version pairs.\n' +
      'Manual review of EULAs, notices, bundled assets, fonts, patents, trademarks and upstream usage restrictions remains required.\n'

  code: 'ERR_ASSERTION'
  name: 'AssertionError'
  expected:
  actual: |-
    PASS Microsoft.Data.SqlClient.SNI.runtime 8.0.0 [MIT]
    REVIEWED xunit.abstractions 2.0.3 [Apache-2.0 AND MIT; version-and-hash-pinned third-party review]
    Licence metadata and exact manual-review checks passed for 2 resolved package/version pairs.
    Manual review of EULAs, notices, bundled assets, fonts, patents, trademarks and upstream usage restrictions remains required.

  operator: 'match'
  stack: |-
    TestContext.<anonymous> ([LOCAL-FILE])
    Test.runInAsyncScope (node:async_hooks:211:14)
    Test.run (node:internal/test_runner/test:934:25)
    Test.start (node:internal/test_runner/test:833:17)
    startSubtestAfterBootstrap (node:internal/test_runner/harness:296:17)
  ...
# Subtest: third-party manual review rejects a different lock-file content hash
ok 2 - third-party manual review rejects a different lock-file content hash
  ---
  duration_ms: 106.173
  ...
# Subtest: third-party manual review rejects a mismatched NuGet cache hash
ok 3 - third-party manual review rejects a mismatched NuGet cache hash
  ---
  duration_ms: 97.1133
  ...
# Subtest: Microsoft NativeInterop is rejected because its package terms prohibit redistribution
ok 4 - Microsoft NativeInterop is rejected because its package terms prohibit redistribution
  ---
  duration_ms: 100.0402
  ...
# Subtest: unreviewed packages without SPDX metadata remain blocked
ok 5 - unreviewed packages without SPDX metadata remain blocked
  ---
  duration_ms: 98.6898
  ...
# Subtest: all resolved packages require the NuGet cache hash to match the lock file
ok 6 - all resolved packages require the NuGet cache hash to match the lock file
  ---
  duration_ms: 89.306
  ...
# Subtest: all resolved packages require a lock-file content hash
ok 7 - all resolved packages require a lock-file content hash
  ---
  duration_ms: 83.6511
  ...
1..7
# tests 7
# suites 0
# pass 6
# fail 1
# cancelled 0
# skipped 0
# todo 0
# duration_ms 825.5654


## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.

# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-134339-845
- Finished (UTC): 2026-12-05T13:43:44.3707964Z
- Commit tested: c5deb680c3999082815f85ea68f4ff5f4b735120
- Branch: main
- .NET SDK: 10.0.401
- Node.js: v22.11.0
- Test result files (.trx): 0
- Coverage reports (Cobertura): 0
- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)
- Full console output: verify-output.txt
- Raw test and coverage results: TestEvidence/

## Failure

Coverage result-directory regression tests failed. Node.js exit code: 1.
TAP version 13
# Subtest: coverage reporter merges source lines and branches across test projects without counting mirrored reports twice
not ok 1 - coverage reporter merges source lines and branches across test projects without counting mirrored reports twice
  ---
  duration_ms: 78.2179
  location: 'C:\\WEBSITEDEVELOPMENT\\ZplStuff\\tests\\scripts\\report-coverage.test.mjs:12:1'
  failureType: 'testCodeFailure'
  error: |-
    The input did not match the regular expression /Line coverage: 3\/3 \(100\.00%\)/. Input:

    'Coverage reports: 2\n' +
      'Line coverage: 2/2 (100.00%)\n' +
      'Branch coverage: 2/2 (100.00%)\n' +
      'Uncovered source lines: 0\n' +
      'Partially covered branch lines: 0\n' +
      'Coverage is reported without excluding uncovered application code; the engineering target remains 100% line and branch coverage.\n'

  code: 'ERR_ASSERTION'
  name: 'AssertionError'
  expected:
  actual: |-
    Coverage reports: 2
    Line coverage: 2/2 (100.00%)
    Branch coverage: 2/2 (100.00%)
    Uncovered source lines: 0
    Partially covered branch lines: 0
    Coverage is reported without excluding uncovered application code; the engineering target remains 100% line and branch coverage.

  operator: 'match'
  stack: |-
    TestContext.<anonymous> ([LOCAL-FILE])
    Test.runInAsyncScope (node:async_hooks:211:14)
    Test.run (node:internal/test_runner/test:934:25)
    Test.start (node:internal/test_runner/test:833:17)
    startSubtestAfterBootstrap (node:internal/test_runner/harness:296:17)
  ...
1..1
# tests 1
# suites 0
# pass 0
# fail 1
# cancelled 0
# skipped 0
# todo 0
# duration_ms 163.1451


## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.

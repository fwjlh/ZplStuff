# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-121252-986
- Finished (UTC): 2026-12-05T12:12:55.2149641Z
- Commit tested: 7ef6d1e2af231ae3328b8081bfbd7038508be9be
- Branch: main
- .NET SDK: 10.0.401
- Node.js: v22.11.0
- Test result files (.trx): 0
- Coverage reports (Cobertura): 0
- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)
- Full console output: verify-output.txt
- Raw test and coverage results: TestEvidence/

## Failure

NuGet package path security tests failed. Node.js exit code: 1.
TAP version 13
# Subtest: package paths accept ordinary NuGet IDs and normalized versions
ok 1 - package paths accept ordinary NuGet IDs and normalized versions
  ---
  duration_ms: 2.1646
  ...
# Subtest: package IDs cannot escape the package cache
ok 2 - package IDs cannot escape the package cache
  ---
  duration_ms: 0.306
  ...
# Subtest: package versions cannot introduce path segments
ok 3 - package versions cannot introduce path segments
  ---
  duration_ms: 0.248
  ...
# Subtest: package versions above the filesystem segment limit are rejected before path resolution
ok 4 - package versions above the filesystem segment limit are rejected before path resolution
  ---
  duration_ms: 0.2732
  ...
# Subtest: package cache symlink components are rejected
ok 5 - package cache symlink components are rejected
  ---
  duration_ms: 2.8865
  ...
# Subtest: licence traversal refuses a symbolic link instead of copying its target
ok 6 - licence traversal refuses a symbolic link instead of copying its target
  ---
  duration_ms: 2.5892
  ...
# Subtest: licence traversal returns regular upstream notice files
ok 7 - licence traversal returns regular upstream notice files
  ---
  duration_ms: 3.0405
  ...
# Subtest: publish-time licence collection refuses a symlinked lock file
ok 8 - publish-time licence collection refuses a symlinked lock file
  ---
  duration_ms: 89.059
  ...
# Subtest: publish-time licence collection rejects traversal in lock package IDs
ok 9 - publish-time licence collection rejects traversal in lock package IDs
  ---
  duration_ms: 85.9804
  ...
# Subtest: licence traversal rejects package trees deeper than the configured bound
ok 10 - licence traversal rejects package trees deeper than the configured bound
  ---
  duration_ms: 51.8444
  ...
# Subtest: licence traversal rejects an oversized individual notice file
ok 11 - licence traversal rejects an oversized individual notice file
  ---
  duration_ms: 2.264
  ...
# Subtest: licence traversal rejects aggregate notice data above its bound
ok 12 - licence traversal rejects aggregate notice data above its bound
  ---
  duration_ms: 12.4192
  ...
# Subtest: bounded file reads reject symbolic links
ok 13 - bounded file reads reject symbolic links
  ---
  duration_ms: 1.3337
  ...
# Subtest: bounded file reads reject oversized metadata before allocation
ok 14 - bounded file reads reject oversized metadata before allocation
  ---
  duration_ms: 1.3834
  ...
# Subtest: bounded file reads return the exact regular-file contents
ok 15 - bounded file reads return the exact regular-file contents
  ---
  duration_ms: 1.248
  ...
# Subtest: failed licence collection preserves the previous published notice bundle
ok 16 - failed licence collection preserves the previous published notice bundle
  ---
  duration_ms: 104.0328
  ...
# Subtest: licence manifest metadata cannot inject additional Markdown table rows
not ok 17 - licence manifest metadata cannot inject additional Markdown table rows
  ---
  duration_ms: 86.4193
  location: 'C:\\WEBSITEDEVELOPMENT\\ZplStuff\\tests\\scripts\\nuget-package-paths.test.mjs:208:1'
  failureType: 'testCodeFailure'
  error: |-
    Third-party licence collection blocked:
     - Safe.Package 1.2.3: packages.lock.json has no valid NuGet SHA-512 content hash.


    1 !== 0

  code: 'ERR_ASSERTION'
  name: 'AssertionError'
  expected: 0
  actual: 1
  operator: 'strictEqual'
  stack: |-
    TestContext.<anonymous> ([LOCAL-FILE])
    Test.runInAsyncScope (node:async_hooks:211:14)
    Test.run (node:internal/test_runner/test:934:25)
    Test.processPendingSubtests (node:internal/test_runner/test:633:18)
    Test.postRun (node:internal/test_runner/test:1045:19)
    Test.run (node:internal/test_runner/test:973:12)
    async Test.processPendingSubtests (node:internal/test_runner/test:633:7)
  ...
# Subtest: Node licence auditor rejects repository trees deeper than its traversal bound
ok 18 - Node licence auditor rejects repository trees deeper than its traversal bound
  ---
  duration_ms: 110.4073
  ...
# Subtest: Node licence auditor does not follow linked repository directories
ok 19 - Node licence auditor does not follow linked repository directories
  ---
  duration_ms: 76.3045
  ...
# Subtest: licence directory matching is scoped to the package, not its parent directories
ok 20 - licence directory matching is scoped to the package, not its parent directories
  ---
  duration_ms: 2.3232
  ...
# Subtest: package cache ancestors are checked for symbolic links
ok 21 - package cache ancestors are checked for symbolic links
  ---
  duration_ms: 1.2028
  ...
# Subtest: SPDX licence expressions accept only approved identifiers and valid operator grammar
ok 22 - SPDX licence expressions accept only approved identifiers and valid operator grammar
  ---
  duration_ms: 0.4847
  ...
# Subtest: direct NuGet references are detected regardless of attribute order and package ID casing
ok 23 - direct NuGet references are detected regardless of attribute order and package ID casing
  ---
  duration_ms: 0.4758
  ...
# Subtest: direct NuGet reference detection ignores package references without Include attributes
ok 24 - direct NuGet reference detection ignores package references without Include attributes
  ---
  duration_ms: 0.0817
  ...
# Subtest: licence audit scans imported MSBuild props and targets as well as project files
ok 25 - licence audit scans imported MSBuild props and targets as well as project files
  ---
  duration_ms: 0.1944
  ...
# Subtest: direct package references decode XML numeric entities before licence classification
ok 26 - direct package references decode XML numeric entities before licence classification
  ---
  duration_ms: 0.1749
  ...
# Subtest: unresolved MSBuild package properties disable transitive-only licence exceptions
ok 27 - unresolved MSBuild package properties disable transitive-only licence exceptions
  ---
  duration_ms: 0.1802
  ...
# Subtest: unknown or invalid XML entities fail closed during package reference inspection
ok 28 - unknown or invalid XML entities fail closed during package reference inspection
  ---
  duration_ms: 0.0867
  ...
# Subtest: direct package references are detected when earlier quoted conditions contain greater-than operators
ok 29 - direct package references are detected when earlier quoted conditions contain greater-than operators
  ---
  duration_ms: 0.0699
  ...
# Subtest: MSBuild percent-escaped package IDs and expressions are decoded before classification
ok 30 - MSBuild percent-escaped package IDs and expressions are decoded before classification
  ---
  duration_ms: 0.3173
  ...
1..30
# tests 30
# suites 0
# pass 29
# fail 1
# cancelled 0
# skipped 0
# todo 0
# duration_ms 757.9405


## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.

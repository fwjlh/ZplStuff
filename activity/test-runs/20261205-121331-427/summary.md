# ZplStuff verification run

- Result: **FAILED**
- Started (UTC): 20261205-121331-427
- Finished (UTC): 2026-12-05T12:13:33.1830839Z
- Commit tested: d5b7ff5c95faab3285fe6e1047663b58c079d9a5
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
  duration_ms: 2.0241
  ...
# Subtest: package IDs cannot escape the package cache
ok 2 - package IDs cannot escape the package cache
  ---
  duration_ms: 0.2587
  ...
# Subtest: package versions cannot introduce path segments
ok 3 - package versions cannot introduce path segments
  ---
  duration_ms: 0.2094
  ...
# Subtest: package versions above the filesystem segment limit are rejected before path resolution
ok 4 - package versions above the filesystem segment limit are rejected before path resolution
  ---
  duration_ms: 0.239
  ...
# Subtest: package cache symlink components are rejected
ok 5 - package cache symlink components are rejected
  ---
  duration_ms: 2.5945
  ...
# Subtest: licence traversal refuses a symbolic link instead of copying its target
ok 6 - licence traversal refuses a symbolic link instead of copying its target
  ---
  duration_ms: 2.1247
  ...
# Subtest: licence traversal returns regular upstream notice files
ok 7 - licence traversal returns regular upstream notice files
  ---
  duration_ms: 2.0894
  ...
# Subtest: publish-time licence collection refuses a symlinked lock file
ok 8 - publish-time licence collection refuses a symlinked lock file
  ---
  duration_ms: 76.4686
  ...
# Subtest: publish-time licence collection rejects traversal in lock package IDs
ok 9 - publish-time licence collection rejects traversal in lock package IDs
  ---
  duration_ms: 84.6857
  ...
# Subtest: licence traversal rejects package trees deeper than the configured bound
ok 10 - licence traversal rejects package trees deeper than the configured bound
  ---
  duration_ms: 42.9988
  ...
# Subtest: licence traversal rejects an oversized individual notice file
ok 11 - licence traversal rejects an oversized individual notice file
  ---
  duration_ms: 3.0749
  ...
# Subtest: licence traversal rejects aggregate notice data above its bound
ok 12 - licence traversal rejects aggregate notice data above its bound
  ---
  duration_ms: 8.6466
  ...
# Subtest: bounded file reads reject symbolic links
ok 13 - bounded file reads reject symbolic links
  ---
  duration_ms: 1.0343
  ...
# Subtest: bounded file reads reject oversized metadata before allocation
ok 14 - bounded file reads reject oversized metadata before allocation
  ---
  duration_ms: 1.1801
  ...
# Subtest: bounded file reads return the exact regular-file contents
ok 15 - bounded file reads return the exact regular-file contents
  ---
  duration_ms: 1.2489
  ...
# Subtest: failed licence collection preserves the previous published notice bundle
ok 16 - failed licence collection preserves the previous published notice bundle
  ---
  duration_ms: 88.4986
  ...
# Subtest: licence manifest metadata cannot inject additional Markdown table rows
not ok 17 - licence manifest metadata cannot inject additional Markdown table rows
  ---
  duration_ms: 89.377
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
  duration_ms: 111.8981
  ...
# Subtest: Node licence auditor does not follow linked repository directories
ok 19 - Node licence auditor does not follow linked repository directories
  ---
  duration_ms: 69.2056
  ...
# Subtest: licence directory matching is scoped to the package, not its parent directories
ok 20 - licence directory matching is scoped to the package, not its parent directories
  ---
  duration_ms: 2.5507
  ...
# Subtest: package cache ancestors are checked for symbolic links
ok 21 - package cache ancestors are checked for symbolic links
  ---
  duration_ms: 1.8095
  ...
# Subtest: SPDX licence expressions accept only approved identifiers and valid operator grammar
ok 22 - SPDX licence expressions accept only approved identifiers and valid operator grammar
  ---
  duration_ms: 0.5171
  ...
# Subtest: direct NuGet references are detected regardless of attribute order and package ID casing
ok 23 - direct NuGet references are detected regardless of attribute order and package ID casing
  ---
  duration_ms: 0.529
  ...
# Subtest: direct NuGet reference detection ignores package references without Include attributes
ok 24 - direct NuGet reference detection ignores package references without Include attributes
  ---
  duration_ms: 0.0876
  ...
# Subtest: licence audit scans imported MSBuild props and targets as well as project files
ok 25 - licence audit scans imported MSBuild props and targets as well as project files
  ---
  duration_ms: 0.1615
  ...
# Subtest: direct package references decode XML numeric entities before licence classification
ok 26 - direct package references decode XML numeric entities before licence classification
  ---
  duration_ms: 0.1406
  ...
# Subtest: unresolved MSBuild package properties disable transitive-only licence exceptions
ok 27 - unresolved MSBuild package properties disable transitive-only licence exceptions
  ---
  duration_ms: 0.1473
  ...
# Subtest: unknown or invalid XML entities fail closed during package reference inspection
ok 28 - unknown or invalid XML entities fail closed during package reference inspection
  ---
  duration_ms: 0.0791
  ...
# Subtest: direct package references are detected when earlier quoted conditions contain greater-than operators
ok 29 - direct package references are detected when earlier quoted conditions contain greater-than operators
  ---
  duration_ms: 0.0665
  ...
# Subtest: MSBuild percent-escaped package IDs and expressions are decoded before classification
ok 30 - MSBuild percent-escaped package IDs and expressions are decoded before classification
  ---
  duration_ms: 0.5673
  ...
1..30
# tests 30
# suites 0
# pass 29
# fail 1
# cancelled 0
# skipped 0
# todo 0
# duration_ms 692.4389


## Warning

No TRX result file was produced. Check the console output for the stage that stopped.

## Warning

No Cobertura coverage report was produced. Coverage was not verified.

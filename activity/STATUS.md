## Latest Windows verification — coverage parser regression isolated — 2026-12-05

- Retrieved run `20261205-134339-845`, tested commit `c5deb680c3999082815f85ea68f4ff5f4b735120` on `main`, .NET SDK 10.0.401 and Node.js 22.11.0.
- Browser checks (6 modules), launcher checks (11 assertions), package path/security (30/30), strict licence checks (7/7), notice collection (7/7), and SQL lock checks (4/4) passed.
- Verification stopped at the coverage reporter regression test before restore/build/xUnit. The fixture's self-closing Cobertura `<line .../>` element was consumed by the non-self-closing regex alternative. No TRX or Cobertura output was produced.
- Corrected the parser to match self-closing line elements before paired line elements; the existing regression asserts all three source lines and cross-project branch union. Fix commit: `70994bd05dc50e43bcb22b93050ea58d44cb38cc`.
- This correction has not yet been executed. Next: pull current `main` and run verification; inspect both TRX files and the unique-source coverage report. Do not reopen already-passing package/licence checks without new evidence.

---

## Latest Windows verification — both test projects and coverage harvested — 2026-12-05

- Retrieved run `20261205-132342-370`, tested commit `468acbb2287262b7f1e3350c80541f10202d2c0f`, .NET SDK 10.0.401 and Node.js 22.11.0.
- Browser checks passed (6 modules), launcher checks passed (11 assertions), Node preflight/licence checks passed, strict package metadata/manual-review checks passed for 64 package/version pairs, and runtime notices were collected for 38 pairs.
- Full solution build succeeded with 0 warnings and 0 errors. Both test projects executed and produced TRX plus Cobertura evidence:
  - Core.Tests: 282 executed, 281 passed, 1 failed.
  - Web.Tests: 462 executed, 416 passed, 46 failed.
- The sole Core failure was the CT tokenizer regression's stale expected introducer. After `^CT#`, `^HS` remains a command-prefix command, so its introducer is `^`, not `~`. Corrected the assertion and renamed the test to describe the actual behaviour.
- Web failures clustered around shared test/setup defects and several production edge cases:
  - TestServer integration requests had no simulated loopback client address; middleware unit contexts also left the HTTP method unset. Updated the harness to set a loopback remote address and unit contexts to use GET.
  - SQLite fixture creation used the default connection pool, leaving temporary database handles open during cleanup. Disabled pooling in fixture creation.
  - Endpoint route discovery did not register IHttpClientFactory. Registered HttpClient services in the route test.
  - SQL parameter names were validated only after opening the database. Moved name/duplicate validation into request validation before opening a connection.
  - Corrected the test-print payload test to assert that command-like text inside field data is sent intact; fixed empty-peer-close identification semantics; corrected the Zebra status response fixture to seven quoted fields.
  - Changed the Entra callback assertion to check the effective SqlAuthenticationMethod rather than SqlConnectionStringBuilder.ContainsKey.
  - Normalized a tilde ^FH indicator to the local renderer's supported underscore indicator; wrapped malformed worksheet XML as a workbook input ArgumentException.
- The two barcode scanner failures remain under investigation: a text-only label was reported readable, and only one of two repeated physical barcodes was detected. Added decoded-value/location details to those assertions so the next TRX identifies any false positive or missed occurrence.
- Coverage output contained four files but only two distinct Cobertura reports: each test project report was mirrored in its TRX result directory and the copied evidence directory. The previous reporter counted identical copies twice and added Core and Web report totals rather than merging source lines. Reworked it to deduplicate identical reports and merge coverage by source file/line and branch-condition identity. Raw-report union currently calculates 1,783/2,698 source lines (66.09%) and 1,148/2,193 branches (52.35%); 915 source lines and 692 branch lines remain uncovered/partial. No application-code exclusions were introduced. The revised reporter regression test checks cross-project union and mirrored-copy deduplication; it still awaits the next Windows execution.
- Corrections committed to main:
  - Test harness/fixtures and Core expectation: `c03dc6c478d7e4bd0d5897e8e24d0202cd3cacc7`, `d49a13a714e2dc9f800517596254096a843387da`, `f1755cf61b22accd8f0c106dce2d8d5c2bdef1ff`, `1379c737cb26fccadbeca157c4138fccff765593`, `467a1f0d213d307563b2ffe042b089586b832130`.
  - SQL validation, printer behaviour/tests, Entra assertion and Excel input handling: `27554b61959ce76b8eaba8c25c8a0db64ca40a79`, `5586e389de70f006dfc68cb2cc41eeedaf0d5572`, `38b39ba6eee5cc47af56fad66639a10a6600f689`, `23c181c1605a13559e5a646422f3fd32a3133968`, `935b5a7ff9f44d00735b7305cd4551852075f6af`, `4898f174fc5ac00c3e39ceeb84d09f50d43b51f7`.
  - Renderer correction and barcode diagnostics: `e34d6e3ad2fa9a4008fbc862114c138d16be4b6f`, `7d8eceb3cf12c6d57fa1e30cdfeea432314fe633`, `72b5740860eced61998d1fa47374070317eac54e`.
  - Coverage reporting and regression: `cdfec242f4a92b30d51d49b77f48c006aed95788`, `4e1eca542567efbc13e66ceef5640976bd5873b8`, `f291174b88ee51952e1dad7c4aab1efa54938259`, `9197c1f46d108c01b2bbb6b6bfdd6b33af005120`, `a55563031f98808f913dabad51d9936086cc80aa`, `622158f48802d2e0552c6afe8eb8d334e4367893`.
- These corrections have not yet been run on Windows. Do not treat them as passed. Next: one pull and verification run against current main; inspect the new TRX and the corrected unique-source coverage report, then continue with barcode proof-reading and the remaining coverage gaps. The package/licence/notice stages passed again; do not reopen them without new evidence.

## Latest Windows verification — four Core test failures identified and corrected — 2026-12-05

- Retrieved run `20261205-131501-263`, tested commit `d8a7d499c130fbeeac941695914b1b312671e934`, .NET SDK 10.0.401 and Node.js 22.11.0.
- Browser and launcher checks, Node regression suites, restore, SQL lock validation, strict licence audit (64 package/version pairs), runtime notice collection (38 pairs), and full solution build passed. Build: 0 warnings, 0 errors.
- Core.Tests completed 282 tests: 278 passed, 4 failed. TRX and Cobertura were produced. Core coverage: 1,851/2,079 lines (89.03%) and 862/1,035 branches (83.28%). This is Core-only evidence, not the complete solution coverage.
- Four failures from the TRX:
  1. CI33 byte 0x98 was decoded by .NET CP1251 as U+0098 despite being undefined in the Windows-1251 mapping. Added an explicit undefined-byte guard for CI33; commit `bfe05718deef0cb062e7b416c9232c9d240020a7`.
  2. An incomplete CTE containing only its inner SELECT was accepted. The validator now tracks parenthesis depth and requires an outer SELECT after the CTE body; commit `0ae798587dd65d63386f663d0c503c6bc4b07ed3`.
  3. The quoted-identifier token-limit test generated a query over the separate 100,000-character limit, so it tested the wrong guard. Shortened fixture identifiers while retaining 20,000 tokens; commit `e03410bedac0f6e6a4dec5ced5fe0f391fc40e64`.
  4. The tokenizer test expected `~HS` to remain active after `^CT#`, but CT correctly changes the control prefix. Corrected the test to use `^HS` to test that the command prefix is unchanged; commit `e9dc9ea70301e0a1c14b64a9e5befceccacf72f0`.
- The attempted continue-on-failure verifier still stopped after Core.Tests. PowerShell treated native process failure/output as a terminating error before the loop advanced. Test execution now uses `ProcessStartInfo` with both output streams captured, returns the exit code without emitting native error records, and catches per-project launch failures so Web.Tests continues; commits `9830dc5870c5968513b89e44221c78276452f9fd`, `19c20fff13d2b13f0f5838b1d17d3a9210219be7`, `436a1649e292db9276859a3493c6ea6a362ad7e8`.
- Strengthened the orchestration regression check; commit `51f1602c67ec844809f242886c72bf5d5c923b67`. Corrected its literal continuation assertion; commit `c4734a5be25651fcd2ff2270da220fef008e3148`.
- No claim is made that the corrections have passed a Windows run. Next run must execute both Core.Tests and Web.Tests even if Core fails, collect both TRX/Cobertura sets, and report all remaining failures. Continue fixing all discovered issues rather than stopping at the first.

## Verification now continues through every test project — 2026-12-05

- Retrieved run `20261205-130718-583`, tested commit `18bf5f3876c96593c8a2f75acafde2d34cee4cef`. Restore, SQL lock verification, strict licence validation for 64 package/version pairs, runtime notice collection for 38 pairs, and full solution build passed; build had 0 warnings and 0 errors.
- The previous CI31 correction passed. xUnit then exposed the stale default-`^CI0` expectation: the implementation maps extended bytes through Code Page 850, where byte `E9` is `Ú`. Updated the assertion to `ABCÚ123`; test commit `f01177458d26f9f9e3c31f27f970cbf83968194b`.
- Inspection of the captured run exposed an orchestration weakness: solution-level `dotnet test` stopped the verification script on a failing project, before reliable per-project TRX/coverage evidence was available.
- Reworked `scripts/verify.ps1` to run Core.Tests and Web.Tests sequentially in separate result directories, continue to the second project after a failure, attempt coverage reporting regardless, and return a combined failure only after all stages have been attempted. Each project gets a named TRX file and its own Coverlet results directory.
- Added `tests/scripts/verify-test-orchestration.test.mjs` and wired it into the Node preflight to guard the continue-on-failure behaviour.
- Commits: verifier `c245787370ca576817fbc56243486b132c498afe`; orchestration regression `b52dde0d65c1986d1e78d5ee91f6e80c2ca540f3`; preflight wiring `7d08de2a9380f3694a4f53fc534bcd11767e9c51`.
- PowerShell/.NET execution is still required to validate the updated orchestration. Next Windows run should finish both test projects and coverage even if either suite contains failures, so subsequent fixes can be based on the complete TRX and Cobertura evidence. Do not repeat package/licence investigation without new evidence.

## Latest Windows verification — default CI0 extended-byte expectation corrected — 2026-12-05

- Retrieved harvested run `20261205-130718-583`, tested commit `18bf5f3876c96593c8a2f75acafde2d34cee4cef`.
- Browser/launcher checks, Node regression suites, restore, SQL Server lock checks, strict licence validation and runtime notice collection passed. The full solution build completed with 0 warnings and 0 errors.
- xUnit progressed beyond the preceding CI31 test; the corrected CI31 test passed. It then stopped at `Extract_HexadecimalFieldEncoding_NonAsciiByteRemainsInconclusive`.
- The failing test used the default `^CI0` character set but still expected non-ASCII bytes to be inconclusive. The implementation supports the Zebra default set's Code Page 850 extended bytes; byte `E9` decodes to `Ú`. Updated the test to assert `ABCÚ123` and no limitation. Test commit: `f01177458d26f9f9e3c31f27f970cbf83968194b`.
- No TRX or Cobertura report was produced; xUnit and coverage remain unverified. Next: inspect the next committed Windows run and continue through xUnit/coverage. Package/licence/notice gates passed again; do not reopen them without new evidence.

## Latest Windows verification — CI31 barcode expectation corrected — 2026-12-05

- Retrieved harvested run `20261205-130459-624`, which tested `e8838ee6cfb38498a0469fb6fe88c1a8dd0258c3` on `main` with .NET SDK 10.0.401 and Node.js 22.11.0.
- Browser checks, launcher checks, Node regression suites, restore, SQL Server lock checks, strict licence validation and runtime notice collection passed; the full solution build completed with zero errors.
- xUnit then failed only at `ZplBarcodeExpectationEncodingTests.Extract_HexadecimalFieldEncoding_UnsupportedCharacterSetRemainsInconclusive`. The test used `^CI31`, but CI31 is already implemented as Windows-1250 and is covered by the neighbouring supported-code-page tests. The encoded byte `E9` is valid Windows-1250 and decodes to `é`; the old assertion incorrectly expected an unsupported-code-page limitation.
- Updated the test to assert `ABCé123` and a null limitation. Test commit: `f08fc4fb57ee1d3a7caba6f27c41b62d9f3b2c7b`.
- The harvested run produced no TRX or Cobertura report. No xUnit pass or coverage result is claimed. Next: inspect the next harvested Windows run and continue through xUnit/coverage. Package/licence/notice gates passed; do not reopen them without new evidence.

## Latest Windows verification — warehouse fixture expectations corrected — 2026-12-05

- Retrieved harvested run `20261205-130104-595`, which tested commit `2ee26aa8e99cb10c2b9517dc0a724e1b73f432e8` using .NET SDK 10.0.401 and Node.js 22.11.0.
- Browser (6 modules), launcher (11 assertions), Node regression suites, NuGet restore, SQL Server lock checks, strict licence validation (64 package/version pairs), notice collection (38 runtime package/version pairs), and the full solution build all completed successfully. Build reported 0 warnings and 0 errors.
- xUnit then failed in `ZplFixtureTests.Inspect_RepresentativeFixture_HasExpectedCommandsAndValidStructure` for `warehouse-shipping-label.zpl`. Inspection of the committed fixture shows 20 commands; the test incorrectly expected 16 and its separate expected command sequence omitted the final `^FO`, `^A0`, `^FD`, `^FS` field for `ROCHDALE DC`.
- Corrected the fixture command count to 20 and added the four missing command codes to the expected sequence. Test commit: `62763e21e0ac28cdf567dc4b7bc37f06e970ea0b`.
- The harvested run produced no TRX or Cobertura report. No xUnit pass or coverage result is claimed. Next: run the full verification once against this correction, harvest results, and continue from any further xUnit failure or coverage findings. Keep work on `main`; no workflows. Do not reopen package/licence checks without new evidence.

## Latest Windows verification — Web.Tests compiler errors corrected — 2026-12-05

- Owner's latest verification output confirms the strict licence audit passed for 64 resolved package/version pairs and runtime notices were collected for 38 pairs. Core, Core.Tests and Web compiled; Web.Tests stopped on three compile errors. The run identifier and tested commit were not supplied and are not inferred.
- Fixed the test-only issues:
  - Removed `using` from a `JsonElement` local; `JsonElement` is a value type and does not implement `IDisposable`.
  - Read route data through the `IEndpointRouteBuilder.DataSources` interface instead of a nonexistent `WebApplication.DataSources` member.
  - Imported `Microsoft.Data.SqlClient` for the `ApplicationIntent.ReadOnly` assertion.
  - Cleaned the reported xUnit2031 warning in `ZplFixtureTests` with the predicate overload of `Assert.Single`.
  - Replaced the obsolete SkiaSharp bitmap draw overload in the barcode rotation test with `SKSamplingOptions`.
- Commits: `683a963627421a02500dbb887642fad38fa2088c`, `da8b345e508efd63ba0814d4f7e941b22caa344d`, `ca331067e407a634f9a076562c35f5cb1ee5f9e3`, `fb5c7c5af340f741f7361a900b11c31a81569e5d`, `ecc7457a0f8eaa361dd96a425a9e5a897f36ff2b`.
- These are source-reviewed test fixes only; no .NET build or xUnit run has been executed here. No pass is claimed. Next: one fresh Windows run to verify Web.Tests compilation and proceed into xUnit/coverage. The 64-package licence audit and 38-package notice collection passed in the supplied output; do not reopen those gates without new evidence.

## Latest Windows verification — Excel reader test attribute compile error fixed — 2026-12-05

- Owner supplied `ExcelWorkbookReaderTests.cs(106,17)` CS0182: a `[InlineData]` argument used `new string('x', 250)`, which is not a compile-time constant.
- Replaced it with a constant concatenation of string literals, retaining an overlong filename test case. Test-source commit: `4e2c71404aecde7f5b005f6822c56c419d9180ad`.
- Source correction is not yet verified by a Windows build/xUnit run. No test or coverage pass is claimed. Next: pull current `main`, run verification once, then continue from any actual compiler/test failure. Package/licence validation already passed; do not loop back through it without evidence.

## Latest Windows verification — Web tests compile error and xUnit analyzer cleanup — 2026-12-05

- Owner supplied the latest `scripts/verify.ps1` output. The run identifier and tested commit SHA were not included in the pasted output, so they are intentionally not inferred.
- Core and Core.Tests compiled. Web compiled successfully. Web.Tests failed at the first line of `LabelaryVerifierTests.cs`: the source contained the literal two-character sequence `\\n` after the first using directive rather than an actual newline, producing CS1056 and subsequent using-order errors.
- Corrected the first line break. Commit: `de9f7292dee088ff7d61e3adaa93a6a663d3e796`.
- Cleaned the reported xUnit analyzer warnings in the affected Core tests: replaced `Where(...)` followed by `Assert.Single` with the predicate overload (xUnit2031), and replaced collection-count equality against zero with `Assert.Empty` (xUnit2013). Commits: `60766bdbb2a09a3b97447c98402a5c3a23d888e4`, `27e2e44e686c66791979d46b522f2143cc37c8d8`, `dc0d2178187dc6aea994938a420440367113d28b`.
- GitHub readback confirms the Labelary test now has separate valid using lines and the reported analyzer patterns are removed from both affected Core test files. This is source inspection only; no .NET tests were run in this environment. No xUnit pass or coverage result is claimed.
- Next: one fresh Windows verification is justified because test source changed. Continue from Web.Tests compilation into xUnit and coverage. Do not repeat the already-passing package/licence validation loop. Keep all work on `main`; no workflows.

## Latest Windows verification — printer tokenizer namespace compile error fixed; awaiting rerun — 2026-12-05

- Run: `20261205-123907-729`, tested commit `0c7ee834b963e402818a4757c0bf03d5e37666f3`, .NET SDK 10.0.401, Node.js 22.11.0.
- Browser checks passed (6 JavaScript modules); launcher checks passed (11 assertions). Node suites passed: package-path/security 30/30, licence audit 7/7, notice collection 7/7, SQL lock verifier 4/4, coverage-directory 1/1.
- Restore succeeded. SQL Server pins matched both lock graphs; optional broker packages were absent. Strict licence/content-hash validation passed for all 64 package/version pairs. No ImageSharp or BinaryKits.Zpl.Label appeared in the audited graph. Runtime notices were collected for all 38 package/version pairs.
- The previous template-renderer compiler error is resolved: Core and Core.Tests compiled. Web compilation then failed because `PrinterTestPrintSafety.cs` used `ZplTokenization` without importing `ZplStuff.Core` (CS0246).
- Added `using ZplStuff.Core;` to the safety validator. Existing integration tests exercise this validator through confirmed test-print requests, including forbidden command rejection and command-like field payload handling. Source commit: `cd14a9d54896c30c8983bf35d6e91841625a558f`.
- The fix has not yet been run. This run produced zero TRX and zero Cobertura reports; xUnit and coverage remain unverified. Next run should continue through Web build, xUnit and coverage. Do not repeat package/licence troubleshooting: these gates passed in this run and the preceding run.

# Current status

## Latest Windows verification — notice collection passed; template renderer compile error — 2026-12-05

- Run: `20261205-123507-127`, tested commit `e675aa906e81ea2220fc09af022b03a36a7d923b`, .NET SDK 10.0.401, Node.js 22.11.0.
- Browser checks passed (6 JavaScript modules); launcher checks passed (11 assertions). Node suites passed: package-path/security 30/30, licence audit 7/7, notice collection 7/7, SQL lock verifier 4/4, coverage-directory 1/1.
- NuGet restore completed. SQL Server package pins matched both lock graphs and optional broker packages were absent. Strict licence metadata/content-hash checks passed for all 64 package/version pairs. No ImageSharp or BinaryKits.Zpl.Label packages appeared in the audited graph.
- Runtime notice collection completed successfully for all 38 runtime package/version pairs.
- .NET build then failed at `src/ZplStuff.Core/ZplTemplateRenderer.cs(102,112)`: `nameof(values)` referenced a name outside the private `Substitute` method's scope. This is a straightforward compile-time parameter-name bug, not a package or licence failure.
- Corrected the exception's parameter name to the public API argument name `"values"`; added an assertion to the existing custom-prefix injection test. Commits: implementation `c2b1a006b79ef668c49a34e3baa3f5bea6485f3a`, regression `e357d8d9cc8e30734b02b0b61bf892866ce9867e`.
- The correction is source-reviewed but not yet executed. The run produced zero TRX and zero Cobertura reports; xUnit and coverage remain unverified. Next run must continue with build/tests/coverage. Package audit and notice collection are already proven for the preceding commit; if the script still spends time there, streamline those repeated checks rather than changing their validation rules.


Updated: 2026-12-05

Latest implementation commit: `c2b1a006b79ef668c49a34e3baa3f5bea6485f3a`
Latest regression-test commit: `e357d8d9cc8e30734b02b0b61bf892866ce9867e`
Latest roadmap commit: `dd0e423eb730db9ce9bd2b77201be85120edbdf4`
Latest session-log commit: `70b9a55c6835783e30ce2886b5c37f5a11f4a1a9`

## Latest Windows verification — NuGet hashes and licence collection

- Latest developer run: `20261205-122148-913`, tested commit `eeff82e598d4cd242670f1b6574687f88a3fa284`, using .NET SDK 10.0.401 and Node.js 22.11.0.
- Browser checks passed for six JavaScript modules; launcher checks passed for 11 assertions. Node suites passed: package-path/security 30/30, licence audit 7/7, notice collection 3/3, SQL lock verifier 4/4 and coverage-directory 1/1.
- NuGet restore completed. SQL Server package pins matched both resolved lock graphs; the optional broker packages were absent. The strict licence audit passed for all 64 resolved package/version pairs. This run did not report ImageSharp or BinaryKits.Zpl.Label in the audited graph.
- The notice collector then stopped because 19 packages declared approved licences but did not ship a package-local LICENSE/NOTICE/COPYING file. This is a notice-generation gap, not a package hash or SPDX validation failure.
- No .NET build, xUnit run or Cobertura report was produced. Do not claim build, runtime tests or coverage passed.

## Notice collection correction — awaiting verification

- Vendored canonical SPDX MIT and Apache-2.0 text and the official SqlClient NOTICE containing the SNI Microsoft .NET Library License.
- The collector continues to prefer and preserve package-supplied notice files. When none are present, it now generates the canonical text for approved MIT/Apache-2.0 expressions, records package authors/copyright/project metadata from the nuspec, and includes the exact vendored Microsoft SNI notice only for its reviewed package/version/publisher.
- Added isolated regression tests for MIT fallback, combined Apache-2.0 AND MIT fallback, exact SNI notice selection, third-party hash enforcement even when package notices exist, hash mismatch preservation and invalid Microsoft publisher rejection. The generated MIT text uses only the explicit nuspec copyright field; authors remain separate attribution metadata.
- Source and test files are committed on main. Node tests have not yet been run against these changes; the next Windows run must verify the collector and proceed to .NET build/xUnit/coverage if it succeeds. If package validation itself becomes the blocker again, do not send another identical package-validation run; remove that redundant check from the following run while retaining the actual redistribution restrictions.

## Active repository

- Repository: `fwjlh/ZplStuff`
- Branch: `main`
- Keep `fwjlh/DocumentBarcodeScanner` separate. A documentation-only provenance acknowledgement was added there; no scanner application source, dependencies or configuration were changed.
- Latest implementation work is committed directly to `main`.
- Latest recursive tree review: 165 tracked files; no GitHub Actions workflows; no source/test file exceeds the 25 KB hard limit. ZplBarcodeExpectationExtractor.cs is about 23.4 KB; its Zebra character tables were split into ZplBarcodeCharacterTables.cs. The cumulative activity log is intentionally larger.

## Renderer dependency migration — 2026-12-05

- Latest recorded developer run: `20261205-104129-298`, tested commit `c7666f404e37914637f5ae72ac45f90685069175` before this migration. Browser source checks passed for six JavaScript modules; 30/30 Node package-path tests and 1/1 coverage-directory test passed.
- That run stopped in the licence audit while the old `BinaryKits.Zpl.Viewer -> BinaryKits.Zpl.Label -> SixLabors.ImageSharp` graph was still in its lock files. It produced zero TRX and zero Cobertura reports; no .NET build or xUnit test was started.
- Replaced the Web package reference with MIT-licensed `Bitbeans.Zpl.Viewer` 1.1.0, removed the central ImageSharp transitive pin and removed the ImageSharp exception from both licence-audit scripts. Added `SkiaSharp.NativeAssets.Linux` and documented Linux fontconfig/font requirements.
- Reworked `LocalZplRenderer` to use the new analyzer/drawer API, explicitly create/dispose its font manager, and request opaque white PNGs. Existing source, image-size, label-count and output-size limits remain in place. It disables the upstream default hyphen-to-en-dash and underscore-to-en-space substitutions so field text remains literal.
- Added an adapter that uses the existing ZPL tokenizer to protect literal active command/control-prefix characters in `^FD`/`^FV` data using field-local `^FH` encoding. Regression tests compare rendered PNGs byte-for-byte with explicitly encoded equivalents, including an existing custom `^FH` indicator and escapes. A custom `^CT` prefix with `~` as the valid field-hex indicator is also covered. Pending indicator state resets at `^FS`, including after comments. Non-byte active prefixes in field data are rejected because `^FH` cannot encode them safely. Active prefixes in `^FX` comments are neutralized, and raw-binary `^GF` B/C payloads are rejected before upstream parsing. Unterminated field/comment payloads containing active prefixes are rejected.
- Updated the renderer, commercial-release and third-party-notice documentation. The upstream renderer documents binary `^GF` format B and downloaded font commands as unsupported; OS font availability affects text output.
- **Partially verified:** the latest Windows run restored the new package graph and the strict licence audit passed for 64 resolved package/version pairs; no ImageSharp or BinaryKits.Zpl.Label package appeared in the audited graph. Notice collection then failed because 19 packages had no package-local notice file; the collector fallback is now implemented but untested. .NET build, xUnit, coverage, golden images and barcode proof-reading remain outstanding. Do not mark the renderer migration or commercial release gate complete until those checks pass.

## Verification wrapper repair — 2026-12-05

- Rebuilt `scripts/Update-And-Test.ps1` from the last known clean version after a previous edit left duplicated commit/publish blocks and a truncated PowerShell regex. Repair commit: `c7d41a915d54e65427b6e449547002d7037e1ee7`.
- The wrapper safely permits/stages only verification-run evidence and regenerated `packages.lock.json` files. Unrelated source or user changes still stop the process.
- Full script readback: 255 lines; lexical delimiter/string validation passed. PowerShell itself is not installed in the assistant environment, so native parsing/execution remains unverified.
- All four tracked NuGet lock files were inspected. Neither `SixLabors.ImageSharp` nor `BinaryKits.Zpl.Label` appears in the latest restored graph; Web and Web.Tests resolve `Bitbeans.Zpl.Viewer`. The strict licence audit passed for all 64 resolved package/version pairs in run `20261205-122148-913`; notice collection then failed and has since been corrected in source. .NET build/tests remain outstanding.

## Current feature: label image export and automatic barcode proof-reading

- Local renderer produces PNG images for each label.
- Selected label can be exported as PNG or JPEG.
- JPEG bytes are proof-read before the download starts.
- Every rendered page is proof-read automatically after rendering; Labelary pages are individually rendered and scanned as one multi-label job.
- Scanner uses ZXing.Net with the SkiaSharp binding.
- Decoded symbology and value are compared with the exact ZPL used to render the image.
- Template/database preview endpoints return substituted ZPL so the comparison checks the actual row/sample values, not unresolved placeholders.
- Report verdicts: `passed`, `failed`, `inconclusive`, and `no-barcodes`.
- Aggregate proof-read reports can be exported as versioned JSON or spreadsheet-friendly CSV, including summary totals and per-label findings. CSV cells are escaped and guarded against spreadsheet formula injection.
- Findings distinguish matched, missing, unexpected and inconclusive values. Repeated identical barcode values are preserved as separate physical detections so duplicate ZPL fields can be matched one-for-one.
- Local renderer and Labelary online mode both proof-read every page in a multi-label job, aggregate the results, and identify findings by label. Labelary pages are rendered individually at their corresponding page indices before local ZXing scanning.
- Static comparison supports Code 128, Code 39, Code 93, PDF417, EAN-8, EAN-13, ITF, Codabar, Aztec, QR Code, UPC-A, UPC-E and Data Matrix command mappings.
- QR mode prefixes and generated EAN-8/EAN-13/UPC-A check digits are normalized.
- Valid `^B9` UPC-E fields use Zebra's ten-digit full manufacturer/product payload; the four documented zero-suppression cases and UPC-A-derived check digit are normalized to the eight-digit UPC-E value returned by ZXing.
- Invalid UPC-E lengths, non-digits and values outside the documented zero-suppression bands remain inconclusive. ASCII `^FH` escapes are decoded with default/custom indicators. Supported byte mappings include CP850 (`^CI13`), Windows-1252 (`^CI27`), strict UTF-8 (`^CI28`), strict UTF-16 BE/LE (`^CI29`/`^CI30`), documented Windows code pages 1250/1251/1253/1254/1255 (`^CI31`, `^CI33`-`^CI36`) and documented national replacement sets (`^CI0`-`^CI12`). Documented custom source/destination remapping is applied for ^CI0-^CI13; unsupported code pages and Asian conversion tables remain inconclusive until backed by authoritative tables and fixtures. Code 128 mode N subset selectors/switches, FNC1 and supported literal invocation characters are normalized; other function codes and modes A/U/D remain inconclusive. Dynamic `^FV` and unimplemented barcode commands also remain inconclusive rather than false failures.
- Image decoding checks encoded byte length and image dimensions before bitmap allocation. Malformed or incomplete `^FH` hexadecimal escapes are explicitly inconclusive rather than being interpreted as literal data.
- Expected-barcode findings identify their ordinal ZPL field number, making missing and inconclusive findings easier to locate on labels with multiple barcodes.
- Decoded findings retain approximate ZXing image-pixel bounds and source image dimensions. The local preview now overlays matched, unexpected and inconclusive decoded locations, scaled to the scanned image and filtered to the selected page in multi-label jobs. Findings without decoder geometry remain visible in the report without invented coordinates.

## Latest hardening

## Follow-on hardening — XLSX path and metadata consistency

Six further production checks are in place:

1. Internal path segments are limited to 255 characters.
2. Segments ending in a dot are rejected.
3. Segments ending in a space are rejected.
4. Unix directory/regular-file metadata must agree with the entry path.
5. DOS directory attributes cannot be attached to non-directory paths.
6. Non-empty entries with zero compressed-size metadata are rejected.

Regression tests cover the six checks, including a deliberately corrupted ZIP central-directory entry. Implementation/test commit: `3dacd87531450a86e459dce83d1c0309bce056ef`. Roadmap and activity commit: `c9d168fa0cf67141a37d583358fc73bd2ec2ff36`.

Readback sizes: importer 13,238 characters; ZIP test helper 5,737; Excel test suite 7,152. All remain below 25 KB. The .NET SDK is unavailable here, so tests remain unexecuted.

## Latest hardening — XLSX package entry safety

Ten production checks now run against XLSX ZIP metadata before ExcelDataReader receives the package:

1. Reject empty internal entry names and names longer than 512 characters.
2. Reject rooted internal paths.
3. Reject backslash separators.
4. Reject empty interior path segments.
5. Reject dot and parent-directory path segments.
6. Reject colon and control characters in package paths.
7. Reject duplicate part names using case-insensitive comparison.
8. Limit each expanded entry to 20 MB, in addition to the 50 MB aggregate expansion limit.
9. Reject directory entries containing file payload.
10. Reject Unix symbolic links and unsupported special-file entries.

Ten focused regression cases/theories cover these boundaries, including a compressed entry whose expanded content exceeds the per-entry cap. The ZIP test helper can now add adversarial entries and external attributes.

Implementation and test commit: `0dd44043e9bb2ab8d231e858000fa0acbdea5cfe`. Roadmap and session-log commit: `b57bba880e5cb563e6d3f1a11a8eccae21c1dab3`.

Readback verification: importer 12,159 characters; ZIP test helper 4,647; Excel tests 5,997. All are below 25 KB. Node.js 22.16.0 is available. `dotnet --info` returns exit 127 because the .NET SDK is absent, so restore/build/xUnit tests remain unrun and no pass is claimed.

## Latest hardening — barcode proof-reading resource and input boundaries

Ten production safeguards now bound the barcode proof-reading path:

1. Animated/multi-frame images are rejected instead of silently scanning only one frame.
2. Decoded barcode count is capped at 2,000 per image.
3. Individual decoded values above 4,096 characters are rejected.
4. Results are ordered by image Y/X and stable format/value tie-breakers.
5. Point-only or non-finite result-point geometry is omitted; one-pixel-thin horizontal/vertical overlays preserve useful linear barcode locations.
6. Expected and detected comparator inputs are each capped at 2,000.
7. Null entries and malformed detected format/value pairs are rejected.
8. Expectations without a static command/value are reported as inconclusive.
9. Format/value queue indexing provides linear-time one-to-one matching while preserving duplicate physical detections.
10. Negative label indexes and ZPL over 1 MB are rejected before image Base64 decoding.

Nine new regression tests cover comparison caps, null/malformed records and endpoint early validation. Existing duplicate occurrence tests cover queue matching. Follow-up hardening also caps ZPL expectation extraction at 2,000 fields and extracts expectations before image decoding; Core and HTTP regressions cover that ordering. Implementation commits: 4d584e2daf55530684ca88202806ed1cba4dbdc7, 5690b79370a802ef26baf4fe5f87857f2cee9cdd, 695ab5d7d659a800ba1c6ee58142709c078f41cf, d0554e383079d0a86c4403d2b682ca00efd9d16a, 503c9ff0f55b1c94154bc37c17e4e008e183d0e5. Test commits: b8bbf70de476a4ea79705c8feb30ec6fd4c77020, f344729e381033855b1babba456c301a76a65641, 618df4d3487030459eb4a10f9f64d81536627d4b. Roadmap: 566cd5ac6cd0430a7fe21526ee094fe77f8fe194.

Verification: source/test files were read back from main and remain below 20 KB. dotnet --info returned exit 127 (dotnet not found); restore, build and xUnit execution remain unrun. No test pass is claimed.

## Next six unfinished release items

1. Restore the new ImageSharp-free renderer graph, commit regenerated lock files, pass the strict licence audit, then run .NET 10 build/xUnit/coverage and renderer/barcode golden-image verification.
2. Genuine printer-originated command/font/graphic fixtures with model, firmware, resolution and capture provenance.
3. Remaining Asian conversion-table decoding backed by authoritative mapping data and fixtures.
4. USB and Windows spooler adapters, including discovery, driver errors and cancellation on a Windows/device host.
5. Hosted authentication/authorization and HTTPS with deployment validation before network-hosted use.
6. Windows/Linux/macOS published-output validation, including native renderer and desktop-launcher checks.

Subsequent gates: Windows/Linux/macOS published-output validation, barcode DPI/rotation/quiet-zone/JPEG compatibility, and physical print-quality checks. The app remains localhost-only; commercial release is not cleared.
## Latest hardening — Labelary PNG chunk and palette validation

Ten production validation gaps were closed in the remote PNG response parser:

1. Reject chunk names containing non-ASCII-letter bytes.
2. Reject chunk names with the PNG reserved third-letter bit set.
3. Reject unknown critical chunks rather than accepting unrecognised decoding semantics.
4. Reject duplicate PLTE chunks.
5. Require PLTE to precede transparency and image-data chunks.
6. Require palette data to contain complete RGB entries within the 1–256 entry bound.
7. Require indexed-colour PNGs to provide PLTE before IDAT.
8. Limit indexed palette entries to the declared bit depth.
9. Reject PLTE for grayscale and grayscale-alpha images.
10. Validate tRNS uniqueness, ordering, colour-type-specific length and indexed-palette dependency/size.

Eleven focused HTTP regression tests were added in LabelaryPngStructureTests.cs, using CRC-correct malformed PNG chunks to exercise the intended validation rules. Existing LabelaryVerifierTests.cs was split from the new tests to preserve the preferred source-file size.

Implementation commits: 1375d454114d5b0755439f526edc0966ac9d6112, 4cce7d41048e9970a1f4ad848ae324c82ffaa7d2, 364d22d74ed4550f5f12204950a37257e434b3e9, c6c3c76e060d04184c008e97cb4ca4fe452dbe70. Regression-test commits: 37a322c7918e98960b8546a7f14b81a7f443bc54, 5e367990669cec0f62bca2688cc8a98f19437c3c, 4b42aca1f98e5038cb790a476b833724e95c8f35, 9556298e26eeace67e9773088893132b95f067d1, f169c471454290986b7f6f6e21b45ff0017bac37, 4ab8787292169f67d3cd3388f7f4c90a7c1219a4, d18a699e8fae19d1a64836df7f4fc6369fdf7429, c888dac61bd83526b231d9126cb406d20ac1aa93. Roadmap: 74c08c1eecf1483a66bf9371cdb497a724125b4b.

No .NET SDK is installed (dotnet --info returned exit 127), so restore, build and xUnit tests remain unrun. No passing test status is claimed. The app remains localhost-only; this work does not clear hosted-use or commercial-release gates.
## Latest hardening — template persistence, validation and import boundaries

Ten production safeguards were added across template storage, validation, database results and Excel import:

1. Saved template JSON is read from one opened stream with the 3 MB limit enforced while reading, closing the file-size-check/read race.
2. Template storage byte accounting saturates instead of overflowing, and storage enumeration rejects more than 50,500 files.
3. Storage-cap comparison uses remaining-capacity arithmetic after replacing existing definition/version files.
4. Saved-template sample-data totals use remaining-capacity arithmetic.
5. Template validation preflights sample-data count and aggregate character size before inspecting ZPL.
6. Template validation rejects sample keys that differ only by case before building a case-insensitive dictionary.
7. Missing-variable validation uses one case-insensitive lookup instead of repeated linear scans.
8. Malformed-format diagnostic positions advance through the source once, avoiding repeated full-prefix scans.
9. Database blob results are checked against the remaining Base64 budget before byte-array allocation.
10. Excel import uses overflow-safe aggregate result accounting, a 128-character trimmed header limit and a preflight for Base64 cell expansion.

Regression coverage was added for oversized stored files, storage above 500 MB, aggregate template sample data, case-insensitive duplicate keys, large malformed-format sets, Excel header/result limits and binary database result limits.

Implementation commits: `913fef3736d720083a02c7a7bbc15571e6c51ebd`, `44d45d65d49a61193da8023ef4b5d3ebaa85d98d`, `156047d90bbf8641386a1eadb2d61a93cae1f5ac`, `2c111a7865d7c62c2609bb60b1995da6f3ebe0fd`, `a54d254357d4864a102d53c32f4efb3fddbce288`. Regression commits: `08d42dcf719cd531cff6f4efc8fa99361946ebe9`, `43d92b0f98ca373388f10b0c6cf2480ac84ccba5`, `7a1dfa0c6683fd6770b951b2e1c07f1643387d58`, `2451e89ab5206e1772eccd51b71ad2241d825bf4`.

No .NET SDK is available in this environment. `dotnet --info` returned exit 127 (`dotnet: command not found`); no restore, build or xUnit tests were run. Source and test files were read back from main. Node.js 22.16.0 is present, but no repository Node verifier was executed in this batch.


- Browser response and API privacy hardening: ten response protections implemented in ResponseSecurityHeadersMiddleware (same-origin CSP, nosniff, frame denial, no-referrer, Permissions Policy, COOP, CORP, cross-domain policy denial, HTTPS-only HSTS, and API no-store/Pragma/Expires). Implementation commit: `4e5592d99c3ee27a367e93afd6c6e1c2b4975f79`; Program wiring: `1066258a5c5866832d4c73b4618e89cc9c4ae281`; regression tests: `b1983fa078afeeb5ce6334524b68aa0eeb3cee56`, `fbc010083e6fe71cf2d48e9d8a91e22e5a3eae9d`; security documentation: `c088e8c76cfbe3b41e95c2d8e01ca314b1bab288`; roadmap: `2a942e21e4458c417085b5b9680c2725d42961af`.
- Publish and launcher reliability: Windows and Unix publish scripts now fail early for missing/old .NET SDK, missing Node.js or missing project file; Windows launcher refuses an occupied port and checks the application identity in /health; Linux/macOS launcher checks curl, refuses an already-running ZplStuff instance and validates application identity/status before opening the browser. Added an 11-assertion static launcher verifier and wired it into both full verification scripts. Implementation commits: `b7d7ed68051ec18a7bb2bba8dc6e54d44df69c2c`, `aaf670e38b0b57d33660e78d63ea89766a84a047`, `ba5d29bf128d4aad145af19d2f5d50b57740bfa2`, `5810c7fe42568980fde5a03ef3d92a6a0707d891`; verifier: `528887fd2574caac9d004ac9434c628b94640369`; verification wiring: `4afef727c90adc7649116292d1986c09e734731b`, `cbbf70c38f06313f8c291cbd930e33f9456f122d`; deployment docs: `fbe751af636eef7dc8cf895163fdfb94d2058f8f`; roadmap: `4dd4d7a3a0c8113f1b7665aa89c0bdd477600c94`.
- The full .NET verification command remains blocked because dotnet is not installed in this execution environment. No C# build or xUnit test pass is claimed. The new Node launcher verifier has not yet been executed in this environment.


- Browser and API response security (2026-12-04): added a restrictive same-origin Content Security Policy; MIME sniffing and framing protections; no-referrer; restrictive Permissions Policy; same-origin opener/resource policies; legacy cross-domain policy denial; HTTPS-only HSTS; and no-store/Pragma/Expires on all API responses while leaving static asset caching unchanged. Middleware runs before loopback rejection so rejected responses receive the same headers. Added regression tests for policy headers, HTTPS-only HSTS, API cache prevention, static-file cache separation and middleware continuation. Implementation commit: `4e5592d99c3ee27a367e93afd6c6e1c2b4975f79`; wiring commit: `1066258a5c5866832d4c73b4618e89cc9c4ae281`; test commits: `b1983fa078afeeb5ce6334524b68aa0eeb3cee56`, `fbc010083e6fe71cf2d48e9d8a91e22e5a3eae9d`. Documentation/roadmap commits: `c088e8c76cfbe3b41e95c2d8e01ca314b1bab288`, `2a942e21e4458c417085b5b9680c2725d42961af`. No .NET SDK is available in this environment; tests are authored but unexecuted.


- Printer profile and Zebra SGD boundary hardening (2026-12-04): centralised host validation for saved and environment-configured printers; rejects URI syntax, whitespace, malformed DNS labels, oversized labels/domains and invalid IDN encodings while accepting valid IDNs, trailing-dot DNS names and IPv4/IPv6 literals. Configuration ports now require unsigned invariant decimal syntax and the configured profile list is capped at 50 valid entries with case-insensitive duplicate handling. Zebra product-name identification now requires a complete LF-terminated response and rejects non-ASCII control/binary response bytes instead of accepting truncated or corrupted identity strings. Added isolated regression coverage; split boundary tests into a separate file to preserve source-size limits. Implementation commits: `a9cabe75296e0eb06a61e281003020fadb2bfddf`, `b55ca2823e1f4c2eb2f3b75cb23c9d71162a13b9`, `4e1389b29caed7e8129690ff43fa97d8a66eee58`, `0339917c3e9f5d12826fa545406ac4c4b9d6710a`, `a5b5aada0742818fd9b129e6c61bfa3fd0b45c8a`, `007f31455c6665cbb455d8b860ec3bbb86cbcacc`, `1aa801b985cea79e1f0237293980b0cf4597ff55`, `eb58ccaa2966b89fb120ade6774c25ef1d38f776`; regression-test commits: `f10d5f1ca2c7a7f98d5777b33b593a7936cf5704`, `e22b7f1dc3201b7574b909302f0a9624351d1c2e`, `9b56053c1a0541730f36fc845e0d7a3b66497aaf`, `255b1caa2f077538a572103bed8fec3106ffd7cf`, `c789a76592c801b4e878adc59d2a35218c263133`, `4972df77e4d95cc751b953125f49c0c543b7f730`, `bc7d9a483b71a88171493ac4f6d04591c5ddad00`.
- Verification: source and test files were read back from `main`; the new printer test suite is split into a 20,406-byte existing file and a 5,023-byte boundary suite, with the production service at 16,413 bytes. No .NET 10 SDK is available in this execution environment, so no build or test execution is claimed.


- Hardened barcode expectation extraction against control-prefixed command lookalikes. `~FD`, `~FV`, `~FH`, `~FS` and `~CT` tokens no longer get mistaken for command-prefixed field data, field terminators, hex indicators or control-prefix changes. Added regressions proving a decoy `~FD`/`~FS` cannot replace the actual barcode payload and a control-prefixed `~CT` cannot invalidate a valid `^FH` indicator. Tests are committed but not executed.

- Tightened ZPL command-prefix state changes: only command-prefixed `^CC` and `^CT` now alter the active command/control introducers. Control-prefixed `~CC` and `~CT` are tokenized but cannot mutate parser state. Added regressions proving subsequent `^FO` and `~HS` retain their original introducers. Tests are committed but not executed.

- Corrected ZPL tokenization for binary/compressed-binary `^GF` graphic fields. The tokenizer now reads the declared byte count and skips the exact payload length, rather than searching binary bytes for `^FS`; embedded command-like bytes therefore cannot create phantom commands or label boundaries. Incomplete headers, invalid counts, truncated payloads and non-single-byte source characters stop tokenization with a diagnostic. ASCII `^GFA` retains terminator-based handling. Regression coverage includes embedded `^FS`/control-prefix sequences, both binary compression types, custom command prefixes, malformed headers and truncated payloads. Tests are authored but not executed.

- Printer test-print validation now uses parsed ZPL command tokens and structural analysis instead of raw regular expressions. It rejects malformed token streams, nested/multiple labels and unsafe print quantities while respecting custom command prefixes and ignoring command-like text inside field payloads. Regression tests added; execution remains deferred.
- Added a three-second, TCP-only printer connection check that sends no data, with browser control, endpoint, zero-byte regression test and explicit limitations: port reachability does not establish printer model, ZPL support or readiness.
- Added an explicit read-only Zebra SGD product-name probe with a three-second timeout, bounded response parsing and conservative identification outcomes. It is opt-in and does not modify printer settings or print; it does not establish firmware, readiness or print quality.
- Hardened the local-only middleware against cross-origin browser requests by requiring exact Origin scheme/host/port matching and rejecting cross-site Fetch Metadata, with regression coverage and static-verifier assertions. This remains local-only protection, not authentication or permission to host the app on a network.
- Expanded the ZPL fixture corpus with two hand-authored shipping-label command mixes covering label sizing/positioning, UTF-8 mode, Code 128, QR, graphic boxes, field comments and quantity control. Exact token sequences and structural inspection are covered; fixtures are explicitly not represented as physical-printer captures.

- Incomplete and malformed `^FH` escape sequences are reported as inconclusive; they are not guessed as literal barcode data.
- Matched, missing and inconclusive expected-field findings now include the ZPL barcode field ordinal. Decoded findings also carry approximate image-pixel bounds from ZXing result points, displayed in the browser report. Regression tests and documentation are committed; runtime execution remains deferred.

## Latest hardening — parser and batch resource boundaries

Ten production safeguards were added to public Core parsing and template-generation paths:

1. ZPL tokenization rejects source above 1 MB before scanning.
2. ZPL tokenization stops after 50,000 commands and returns a ZPL007 error diagnostic.
3. Read-only SQL validation rejects queries above 100,000 characters even when called directly outside the Web service.
4. SQL lexical analysis is capped at 20,000 tokens.
5. Nested SQL block comments are capped at depth 256.
6. Template variable-data accounting checks remaining capacity before addition.
7. Substituted-template output accounting checks remaining capacity before addition.
8. Empty batch requests are rejected rather than returning a successful empty ZPL file.
9. Null batch rows are rejected with their one-based row number.
10. Aggregate batch output accounting checks remaining capacity before addition.

Regression tests cover ZPL source and command limits, SQL query/token/comment limits, empty/null batch input and existing aggregate-output boundaries. The SQL token-limit fixture was kept below the independent query-character limit so it exercises the intended guard.

Implementation commits: `d0c945d105c1c3dbffc7c149aae60e590f188a67`, `2290d9abc9190417c61fd6712d5c093bf5f993ae`, `d23650217d7f039b5b3d606e8276ba05cd8335ab`, `c629a6e97d2f39752002a31f3503f8d8f5b64d14`, `2850830cb7ba75ead9f5c158900e4c5580b658da`. Regression commits: `d452790b9ab813ca7ee34ac114d664f577d1397e`, `e48bdba22d3c86c4bba8ee6969df1a1cbc3aca49`, `b636a543d14d05baa6f05c526217ed26ed36ddba`, `afb136a03fa122273f7b4d25eb9c3450aa4aeeec`.

No .NET SDK is available in this environment. No restore, build or xUnit execution was performed; the new tests are committed but unexecuted. The 1 MB tokenizer ceiling aligns with the existing render and barcode-analysis source limit.

## Scanner project provenance

- ZplStuff adopted and adapted the barcode-scanning approach from `fwjlh/DocumentBarcodeScanner`; the two projects remain independent and there is no runtime project reference.
- Acknowledgement and detailed improvement record: [DocumentBarcodeScanner/activity/2026-11-28-zplstuff-barcode-proofreading-adoption.md](https://github.com/fwjlh/DocumentBarcodeScanner/blob/main/activity/2026-11-28-zplstuff-barcode-proofreading-adoption.md).
- ZplStuff-specific additions are recorded there: bounded image input, ZPL-derived expectations, symbology-aware one-to-one matching (including repeated values), conservative inconclusive outcomes, ZPL encoding/format normalization, whole-job checking and JSON/CSV reports.
- No ZplStuff implementation changes were pushed into DocumentBarcodeScanner.

## Tests added (not yet executed)

- Core tests for ZPL barcode extraction, QR mode handling, GTIN/UPC-E check digits, ASCII `^FH` decoding/custom indicators and malformed-escape handling, Code 128 mode-N subset and invocation normalization, unsupported formats, dynamic fields, and multi-label selection.
- Web tests for pass/fail/inconclusive comparison, duplicate values, wrong symbology, unexpected barcodes and ZPL field-number diagnostics.
- Scanner tests for invalid input, oversize images, text-only labels, rendered Code 128 PNG and JPEG decoding, and approximate barcode image bounds.
- Comparator tests for carrying decoded image bounds and source dimensions into matched findings.
- Browser static-verifier checks for barcode overlay wiring, page scoping, coordinate scaling and outcome styling.
- Endpoint tests for a rendered Code 128 pass, content mismatch and selected-label handling in multi-label jobs.
- Template preview integration assertion that the endpoint returns the exact substituted ZPL.
- Browser static verifier assertions for automatic checks, page selection, substituted source binding, JPEG proof-reading, whole-job Labelary scanning and safe JSON/CSV report exports.

## Verification status

**NOT BUILD-VERIFIED**

- Per the current development constraint, assume the implementation is acceptable and continue feature work without blocking on unavailable local build/test execution. This is a workflow decision, not a claim that build/tests passed.
- .NET 10 SDK is not installed in the current execution environment.
- No restore, build, xUnit test run, browser test or coverage report has been executed for this feature.
- Do not state that tests passed until they have actually been run in a .NET 10 environment.

## Next six unfinished items

1. Run the full .NET 10 restore, build, xUnit suite, browser verifier and line/branch coverage on the development machine; this execution environment has no .NET SDK.
2. Capture genuine printer-originated ZPL fixtures with printer model, firmware, resolution, media and capture provenance; requires access to physical devices.
3. Implement custom `^CI` source/destination remapping only from authoritative Zebra mapping tables and verified fixtures; do not guess missing mappings.
4. Add Asian conversion-table decoding only when authoritative mapping data and representative fixtures are available.
5. Implement USB and Windows spooler adapters with device discovery, driver errors and cancellation on a Windows/device test host.
6. Select and implement a real authentication/authorization boundary with HTTPS and deployment validation before permitting network-hosted use.

Cross-platform published-output validation (Windows/Linux/macOS), DPI/rotation/quiet-zone/JPEG barcode compatibility and physical print-quality checks remain subsequent release gates. The six items above are not marked complete merely because their blockers are documented.

## Next work

1. Obtain and document genuine printer-originated ZPL captures (model, firmware and capture provenance), then continue printer capability discovery beyond TCP reachability and additional barcode encoding coverage. Network-hosted use remains blocked pending real authentication, authorization, HTTPS and deployment hardening.
2. Complete `^CI` custom source/destination remapping and Asian conversion-table decoding only when the required Zebra mapping data is available; national sets and documented single-byte code pages are now covered. Extend Code 128 invocation coverage using documented examples and real scanner fixtures. Keep unresolved `^FV` fields inconclusive.
3. Validate barcode reading across renderer DPI, label size, rotation, quiet zones and JPEG quality settings when a suitable execution environment is available.
4. Keep physical print quality claims separate from image-decoding results; test with real printers/scanners before claiming print verification.


## Additional parser hardening — 2026-11-28

- Closed a malformed binary graphic header gap. Once `^GFB` or `^GFC` is detected, the required comma after the one-character compression selector must be present. Missing delimiters now produce `ZPL006` and stop tokenization; malformed binary data cannot fall back to terminator scanning and expose command-looking bytes as ZPL.
- Added regression cases for a selector with no header, a missing selector delimiter and a malformed compressed header. Existing valid B/C, custom-prefix, embedded-command-byte and truncated-payload cases remain in place.
- Updated the lexical-analysis guide to distinguish binary framing safety from full graphic semantic validation.
- Commits: `4155b9e0b391cd2d14a8def42493708bb847158e` (implementation), `98ff457d1938e7234aaa9b0613417b303edbf55e` (tests).
- Tests have not been executed; this change is source-reviewed only.


## Read-only Zebra printer inspection — 2026-11-28

- Added an opt-in inspection endpoint and browser action that issues two separate SGD GET requests over separate TCP connections: `device.host_identification` and `zpl.system_status`.
- The model-identification response is accepted only when it matches the documented five-field shape (model, firmware, dots/mm, memory, options). Unsupported or malformed responses are not guessed. The system-status value is returned raw because firmware flag meanings and availability vary; the UI does not turn it into an oversimplified ready/not-ready claim.
- Each response is limited to 512 bytes, and the complete inspection has a five-second timeout. No `setvar`, `do`, ZPL format, print request or configuration change is sent.
- Added loopback TCP regression tests for the exact two commands, valid model/firmware/status response, unsupported settings and oversized identity responses; added route and browser static-verifier assertions.
- Official sources: Zebra `device.host_identification`, `zpl.system_status` and SGD firmware support documentation (linked in `docs/PRINTERS.md`).
- Implementation commits include `1cf2413a5ef3abcb355cd3bc268441e19e0a6c42`, `ad75d05fe42ac11d74a9b015185a1d15361b564e`, `55014a9fe3607aaba1b3147ac07a1741a4395c3d`; regression coverage is in `1238f2cd323e6799924d2a786796539a49717db5` and `17dd8d4e475d7adc3563d91ed98cd7e8a65e52f0`.
- Tests and browser verifier are authored but not executed in this environment. No printer hardware was available for physical validation.

## Outstanding external verification and hardware dependencies

- .NET 10 restore/build/test and coverage must be run on a machine with the .NET 10 SDK; this environment cannot verify C# compilation or xUnit execution.
- Genuine printer-originated ZPL capture fixtures require access to named printer models and firmware, plus permission to capture their output. Hand-authored samples remain labelled as such.
- Physical print quality validation requires representative printers, media, ribbons and scanner hardware; image decoding is not a substitute.
- Cross-platform published-output validation requires Windows, Linux and macOS test hosts. USB and Windows spooler adapters also require appropriate OS/device test environments.
- Hosted multi-user deployment remains blocked until a concrete authentication provider, authorization model, HTTPS termination and deployment boundary are selected and tested. The current host intentionally remains loopback-only.


## Strict UTF-16 barcode expectation decoding — 2026-11-28

- Extended static `^FH` barcode expectation decoding to Zebra `^CI29` (UTF-16 big-endian) and `^CI30` (UTF-16 little-endian), using strict .NET Unicode decoders without BOM assumptions.
- Odd byte counts, invalid UTF-16 sequences and unpaired surrogates remain inconclusive. The decoder does not use a host default encoding. Existing national remapping and Asian encodings remain unsupported until authoritative conversion-table mappings and fixtures are available.
- Added regression coverage for both endian modes, valid ASCII payloads represented as UTF-16 bytes, odd byte counts and invalid surrogate sequences.
- Official command reference: https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-ci.html
- Implementation commits: `ea9bb1d9979390a60d3a14d475800cc02b5f4dfe`, `4bf2bc90e520d5fddea9219a3f686f88998f522b`; tests: `44e89977b2228de546f942b5bccab0347dd5bf16`, `fcff441c47d3395d7a37519fdf522746f166aa53`.
- Tests have not been executed in this environment.


- Follow-up response-framing review now preserves the exact quoted SGD system-status response for display and unquotes only the model-identification scalar before parsing. Unsupported status is detected without mutating the raw response. Regression assertions cover both quoted forms. Commits: `df32cc51805f1f2b3b059643a13652590fb495ef`, `16f0a8d887414728db94713b44bb5fc42e9c7886`.


- Improved partial-result reliability for Zebra inspection: each SGD query now has its own two-second timeout within a five-second overall ceiling. A silent model-identification query is reported as unavailable while the independent system-status query still runs. Added a loopback TCP regression for this recovery path. The exact raw status payload remains preserved. Tests authored, not executed.


- Refined Zebra inspection diagnostics so oversized identity and system-status responses are distinguished, and updated the regression fixture to match Zebra's individually quoted seven-field system-status CSV representation. Raw response framing is preserved verbatim. Commits: `f989cc7c185a634b99045c7027a4504236b00265`, `bf7f545406944299539b120599233d0a000e3d81`.


## Additional Zebra national code-page decoding — 2026-11-28

- Added strict decoding for documented Zebra `^CI31` (Code Page 1250), `^CI33` (1251), `^CI34` (1253), `^CI35` (1254) and `^CI36` (1255), using the .NET CodePages provider with exception fallbacks. Undefined bytes remain inconclusive rather than becoming replacement characters.
- Added an explicit `System.Text.Encoding.CodePages` 10.0.0 dependency to ZplStuff.Core and regression cases for Central European, Cyrillic, Greek, Turkish and Hebrew mappings, plus an undefined-byte case.
- Official Zebra caveats are retained: `^CI31` is G-Series-only and scalable-font support is recommended; `^CI33`-`^CI36` require supported x.16-or-later firmware. The decoder's data mapping does not guarantee that every printer model/font renders a given barcode identically.
- Commits: `6f00a817667f401b3a1e0ab3fa18d32b4964d1db` (decoder), `12b5e9304b42cbb2edcb900f6a41df0192a5e9e3` (tests), `8e85b29f9226169a20454b553a91d945dd6c6235` (dependency).
- Tests have not been executed in this environment.


## Zebra national character-set replacement maps — 2026-11-28

- Retrieved the international-character-set table from Zebra's official ZPL Programming Guide (page 135) and implemented all documented ASCII replacement positions for `^CI0` through `^CI12` over the Zebra CP850 base table.
- The decoder now applies national overrides for USA1/USA2, UK, Holland, Denmark/Norway, Sweden/Finland, Germany, France 1/2, Italy, Spain, Miscellaneous and Japan-with-yen modes. Bytes outside the override positions retain CP850 mappings.
- Custom `^CI` source/destination remapping pairs are explicitly marked inconclusive rather than ignored. Added table-driven regression cases for all 13 national modes, a CP850 extended-byte case and a custom-remapping inconclusive case.
- Official source: https://cpws.zebra.com/cpws/docs/zpl/zpl-zbi2-pm-en.pdf (page 135, international character sets).
- Commits: `2837885576c2ced4d57d19006ee5fe55ca94f058` (mapping), `cf15b3a14d322e2bf3dda966c8b490770deb1bd8` and `f84d42a7bb64f0cedd02ea365c0b1e136edaca39` (tests).
- Tests remain unexecuted; no .NET 10 SDK is available.


- Split the barcode expectation encoding regression suite into `ZplBarcodeExpectationEncodingTests.cs` so every source/test file remains below the 25 KB limit. All 30 `^FH`/`^CI` encoding tests were moved with their complete Fact/Theory/InlineData attributes; the original extractor tests now focus on command and field behavior. Final file sizes: encoding tests 14.1 KB; extractor tests 12.8 KB. Tests remain unexecuted.


- Follow-up source audit removed duplicated encoding-test tail left by an earlier insertion. The split is now 20 unique encoding tests plus 22 unique extractor tests, each with complete test attributes and no duplicate method names. Tests remain unexecuted.


## Build and dependency warning fixes — 2026-11-28

- Fixed the reported Core compiler error by using `Length` for the array of filtered ZPL command tokens. The missing Core/Web reference assemblies reported by Visual Studio were downstream of this compile failure.
- Updated the Web dependency graph to patched `SixLabors.ImageSharp` 3.2.0 and the Web test dependency graph to patched `System.Security.Cryptography.Pkcs` / `System.Security.Cryptography.Xml` 10.0.13.
- Removed redundant CodePages package references from Core and Web, and explicitly accepted the NPOI OSMF EULA in the Web test project.
- Changes are committed, but NuGet restore/audit, build and xUnit tests have not yet been run against the user's local .NET 10 SDK. Treat this as source-level remediation pending local verification.


## Windows build follow-up and ImageSharp licensing blocker — 2026-11-28

- Fixed the encoding-test file syntax error reported by the user's Release build: removed two orphaned `InlineData` attributes and the extra closing brace.
- Reverted the explicit ImageSharp 3.2.0 reference because that release enforces a Six Labors licence key at build time. The remaining transitive ImageSharp 3.1.12 dependency comes from `BinaryKits.Zpl.Label`; its reported NU1902/NU1903 advisories are unresolved. Do not suppress them or bypass licence enforcement. A durable fix requires replacing/updating the upstream renderer dependency or an appropriately licensed patched ImageSharp release.
- The previous status note that ImageSharp was patched is superseded. Cryptography dependency pins, CodePages reference cleanup and NPOI EULA property remain applied. Build/test verification is pending another user-side Release build.

## Six Labors licence-key dependency decision — 2026-11-28

- The Web project directly references `BinaryKits.Zpl.Viewer`; ImageSharp is only a transitive dependency of its `BinaryKits.Zpl.Label` dependency. Neither test project directly references a Six Labors package.
- Do not add a direct `SixLabors.ImageSharp` or other Six Labors PackageReference. Six Labors' current documentation limits build-time key enforcement to direct package references and its Split License provides Apache 2.0 terms for transitive dependencies. This arrangement therefore avoids the build-time key without bypassing validation.
- The dependency boundary and rationale are documented in `docs/RENDERING.md`. Re-check licensing and the full restored dependency graph if the renderer changes.
- This is separate from the outstanding ImageSharp/NuGet security-advisory review; do not describe those advisories as resolved by this licensing change.
- Build/tests remain unverified in this environment.


## Commercial dependency and licence cleanup — 2026-11-28

- Removed NPOI 2.8.1 from the Web test project. Its NuGet binary distribution includes an Open Source Maintenance Fee EULA for revenue-generating users. Replaced NPOI-generated XLSX fixtures with a small test-only Open XML ZIP/XML builder using .NET framework APIs. Removed the NPOI EULA acceptance property and cryptography package pins that were present for its dependency graph. The application continues to use ExcelDataReader for workbook reading.
- Centralised every direct NuGet package version in `Directory.Packages.props`, enabled central transitive pinning, package lock-file generation and NuGet audit of all dependency levels.
- Pinned the transitive-only ImageSharp dependency to 3.2.1, retaining the 3.x API line expected by BinaryKits.Zpl.Label while moving away from vulnerable 3.1.12. This remains transitive and is not a direct PackageReference; Six Labors' Split License grants Apache-2.0 terms for transitive dependencies. The pin must be confirmed by a real restore and runtime test. Do not suppress stale advisory records.
- Added `scripts/verify-licenses.ps1`, a fail-closed audit of all resolved packages in generated lock files. It accepts a narrow SPDX allowlist and recognises the documented ImageSharp transitive Apache grant only for the pinned version and only when no project directly references ImageSharp. It explicitly warns that EULAs, notices, assets, fonts and trademark/patent issues still need manual review.
- Reworked `THIRD-PARTY-NOTICES.md` to distinguish direct package references from transitive dependencies and to record the NPOI removal and ImageSharp licence boundary. Updated rendering documentation with the version pin and verification requirements.
- Commits: `bd3ae4a253106cb021c79b87bbe28593e521a86a`, `7176633ccb5c95826802b5a98ef6eb00e374fd48`, `c3d8912dc17f22c31e894687c9ddb465a0db1f07`, `b5f724ecb911dd9bc67445d8dc8b5c8632174980`, `3261231c001ad26fef3f02e2930485e468960304`, `e8c261040d97a6615e0fa7c1668e18394ef36f01`, `6b6bd98116e0641959f7edcec28b52ef544865bf`, `1a301ca8b45a2c72cc31ecdcaf742205b2919a1e`, `ec9d0995b5423645cb017ed2cd727aa059c1d392`, `20ee0a530e431e9246df0355dfec04dc6a614425`, `e874037779094de7807428439bb68cb9418983b6`, `08bcbaac6f7539febc8ec610ddb0d2642311ddd2`, `f7b395d6c9e95570065cfef57c59437f6541e54f`, `d7a6dd30066fc1269f4306030e8cd1f69f8bd5d7`, `72251157695c689e5afc9d5dff6f7edceddf713c`.
- Verification remains outstanding: no .NET 10 restore/build/test or lock-file generation has been run in this environment. The licence audit script has not yet been executed. Do not claim commercial clearance until the resolved transitive graph and packaged assets have been reviewed.


## External renderer and bundled asset review — 2026-11-28

- Reviewed the BinaryKits.Zpl.Viewer source distribution and confirmed the package is MIT-licensed and includes an embedded `ZplGS.ttf` font resource. The upstream repository has a root MIT licence and no separate font licence file or notice. Added this asset explicitly to the third-party register and retained the upstream MIT attribution. Confirm asset provenance with the upstream maintainer if possible before production distribution; the font remains a manual asset-review item rather than an assumed third-party freebie.
- Reviewed Labelary's official service terms. The public API is stated to be free for personal and commercial use without signup/API key, currently subject to 3 requests/second and 5,000 requests/day, with no SLA or privacy guarantees on the free tier. Kept it optional and documented that the user deliberately sends ZPL externally; local preview/proof-reading remains local.
- Added a cross-platform Node licence-audit script and wired it into both Windows PowerShell and Linux/macOS verification scripts after restore. It reads all generated NuGet lock files, inspects package nuspec SPDX expressions against a narrow allowlist, and fails closed for unknown/custom licence metadata. It treats ImageSharp 3.2.1 as acceptable only when it is not a direct project reference, applying the documented transitive Apache-2.0 grant. Manual review of EULAs, bundled assets, fonts, trademarks and patents remains required.
- Added `docs/COMMERCIAL-RELEASE.md` and linked it from README. It records the commercial dependency policy and explicit release gates, including lock files, transitive licence review, vulnerability review, published-output inspection and product EULA/privacy terms.
- Commits: `5c6271fe3024cda1fd73807a48cb12f03b325b91`, `6ecb1cca778a7b97297ba61880c4132cc5b888c2`, `86d1a92fd426fb015c22083fd0f0d805915853d2`, `8ae6c05d0790d98c2fa2f9c72ddb6a53f8f648c0`, `a3a2bba15ff2cde6496b14b72c83362f3a35cab4`, `5f274a2d688d329401623f59bdc96ec23fd74832`, `3e0ef5f4323babb425bf5cabe7d52d84f3152af5`, `59718de37b6250fa1843a7a598ac1862f26c88b9`.
- No restore, build, tests, browser execution or licence-audit execution has been run in this environment. Generated package lock files do not yet exist. The commercial release gate remains open until the real dependency graph and publish outputs are verified.


## Redistributable licence bundle — 2026-11-28

- Added `scripts/collect-licenses.mjs`. It reads the Web project's restored lock file, collects every runtime package's upstream LICENSE/NOTICE/COPYING/COPYRIGHT/third-party files from the NuGet cache, preserves their relative paths, and creates a package/version/licence manifest. It fails the release workflow if a runtime package is missing from cache or ships no discoverable licence/notice file.
- Wired licence collection into Windows and Linux/macOS verification after restore. Added a Web MSBuild publish target that runs the collector before publish and includes the generated licence bundle. The root `THIRD-PARTY-NOTICES.md` is copied to build and publish output as well. Generated licence files are ignored by Git and regenerated from the committed lock file at build/publish time.
- Added central transitive pins for Pkcs/Xml 10.0.13 so those packages remain patched if they occur in the runtime/test graph, without introducing direct PackageReference entries.
- Expanded the third-party register with known permissive renderer/scanner transitive packages and a Zebra trademark disclaimer. Updated testing and commercial release documentation to describe lock files, vulnerability auditing, licence checks and bundled notices.
- Commits: `583af89b682f79291b5cd730f0ffe9d09dbb9840`, `bb4ab802b7ec09007eebd48d4d21b55d403b5c43`, `7406d30bfd018314f77383bc149206950faccfc1`, `cd5c6842d4c39c80ac0a146c669d579e3d005804`, `c8342ee97fd96f0014fb6af2d51ddaa4d5d04603`, `24df2653d01b034900ce49f12565e16bf9ebc385`, `1df8f581d61a825b015f74e772fe7916e6466d38`, `1bf79897630ffed43e12ec897ca96b2cc1335749`, `1003bb0fe43385453266234e3e6deb1214ea19bc`, `63c2a5345b741b7955f1600eb8f1972ab4f28d0e`, `a22cf612ccfed7cd1b54bfa11c3931f311f22478`, `505eff023ff60794e1da32bb765a0d7f4783dc49`, `4e60c9b493b705a391545efb83b2a1ab2d2166c8`, `3b13edb6d027493e9380d424b568d7be35996e17`.
- Recursive Git tree review at HEAD `3b13edb6d027493e9380d424b568d7be35996e17`: 144 entries, no source/test/script file above 25 KB, no NPOI-named tracked files, no lock files yet. Lock files are generated by restore and must be committed after the first successful restore.
- No .NET restore/build/test, Node execution, lock-file generation or licence collection has been executed in this environment. This is implementation progress, not commercial clearance. The release gate remains blocked until the scripts run successfully on a clean .NET 10 environment and all manual licence/asset checks pass.


## Final licence packaging pass — 2026-11-28

- Added an MSBuild publish target that runs the runtime licence collector before publishing and dynamically adds the generated licence bundle to the publish output. The root third-party notice file is copied to build and publish output. This makes the redistribution notices part of the shipped product rather than documentation that remains only in the source repository.
- The collector preserves nested upstream licence/notice paths, creates a package/version manifest and fails closed if any runtime package has no discoverable upstream licence/notice file. The generated folder is ignored by Git and rebuilt from the committed Web lock file.
- Clarified that BinaryKits.Zpl.Viewer's embedded `ZplGS.ttf` is covered by the upstream repository's root MIT licence (no separate font licence/restriction is published), and updated the ImageSharp notice to describe the 3.2.1 transitive pin accurately as pending restore verification.
- Added a central transitive pin for Pkcs/Xml 10.0.13 if those packages appear in the dependency graph. No direct references were reintroduced.
- Commits: `cfaca9dabeace76d085dc7bd897c6d6491f84f73`, `d736c3790c34b8963b3a802c604c9c9cb7b00316`, `e32a8f3c4ca56498c607fb0805e56f64b2947ee4`, `a627241129a8f3736492a0a179bc887d7cbf30e6`, `1f9da14ee4d81c186f3e8407d645e223e887a573`.
- The full source tree remains below the 25 KB per-code-file limit. The repository now has automated controls for dependency version centralisation, lock-file generation, all-level NuGet audit, SPDX allowlisting, runtime licence-file collection and publish-time inclusion.
- Still not build-verified: this environment has Node.js but no .NET SDK. No restore, package lock generation, C# build, tests or actual licence collector execution has occurred. The only remaining way to establish the actual package graph and publish output is a real .NET 10 restore/build/publish on a .NET 10 host. Do not mark the product commercially cleared until that verification and manual review are complete.


## Product ownership and final publish-target review — 2026-11-28

- Added an explicit commercial-release note that ZplStuff's own source has no open-source licence declaration. Public GitHub visibility does not grant reuse rights; do not describe ZplStuff itself as MIT/Apache. A product EULA, warranty/support terms and privacy/data-handling terms are required before selling binaries.
- Moved the runtime licence collector to run before MSBuild computes publish content items, so the generated third-party licence bundle is available to the publish copy pipeline rather than being created too late.
- Updated the font and ImageSharp notices to reflect the upstream MIT asset licence and the current transitive 3.2.1 pin pending actual restore verification.
- Commits: `397326d5a2605d322c2c8fba945f1de6aed302d0`, `772da57ce119290a65dbb91e8489d41b9281db72`.
- Current GitHub main tree review: 144 entries, no source/test/script file above 25 KB, no NPOI-named tracked files, and no generated NuGet lock files yet.
- No .NET SDK is available in this execution environment, so restore/build/test/publish and licence scripts remain unexecuted. Do not state that ZplStuff is commercially cleared until those gates pass on a real .NET 10 host.


- Added the official ImageSharp 3.2.1 release-notes link to the dependency register so the same-major security-backport decision has a direct upstream reference. Commit: `ae034f809f654e241c99bf47b544d008f3f900a5`.

## Loopback boundary and printer-profile input hardening — 2026-12-04

- Tightened local browser request validation: Origin must be a single, syntactically valid origin authority with no user-info, path, query or fragment. Duplicate Origin values fail closed.
- Fetch Metadata accepts only one explicit `same-origin` or `none` value when present. Multiple values and unknown/same-site/cross-site values fail closed.
- Printer profile JSON is read through a bounded stream, enforcing the 1 MB cap while bytes are consumed as well as checking the opened stream length. This closes the file-size check/read time-of-check-to-time-of-use gap.
- Printer profile JSON uses strict UTF-8 decoding; malformed byte sequences are rejected rather than silently replaced.
- Printer profile hosts must be hostnames or IP addresses, not URLs, user-info, paths, embedded ports or whitespace-containing values. Port remains a separate validated field.
- Added regression tests for each new rejection path.
- No build or tests were run: the connected environment has no .NET 10 SDK. Source changes and tests are not build-verified.
- Genuine printer captures, hardware print quality and authoritative custom/Asian Zebra conversion tables remain external dependencies; no synthetic fixtures are represented as hardware evidence.


## Database, workbook and Labelary boundary hardening — 2026-12-04

Ten production hardening changes were implemented with regression coverage:

1. Encrypted database profile files are read from a single opened stream with a strict 1 MB cap enforced during consumption, closing the size-check/read race.
2. Encrypted profile JSON is decoded with strict UTF-8; invalid byte sequences fail closed.
3. Salt, nonce and authentication-tag Base64 lengths are validated before decoding.
4. Ciphertext Base64 input is length-bounded before allocation, in addition to the decoded ciphertext limit.
5. SQL parameter names now use an explicit ASCII identifier grammar for consistent provider behaviour.
6. SQL parameter values have a 100,000-character aggregate cap, preventing unbounded parameter payloads from bypassing query/result limits.
7. SQLite text columns use the bounded character-reader path rather than materialising an unbounded string before checking result size.
8. SQLite binary columns use the bounded byte-reader path rather than materialising an unbounded byte array before checking Base64 result size.
9. XLSX expanded-size accumulation uses a remaining-capacity check instead of an unchecked LINQ sum, avoiding integer overflow around malicious archive metadata.
10. Labelary's X-Total-Count is validated as exactly one positive invariant integer when present; malformed, non-positive and repeated values no longer silently become a one-label job.

Regression tests were added for invalid UTF-8, aggregate SQL parameter size, non-ASCII parameter names, and invalid/repeated Labelary label-count headers. Existing SQLite large-result tests exercise the bounded column path.

No build, restore or tests were run because the connected environment has no .NET 10 SDK. This batch is not build-verified. Hardware-dependent Zebra captures, custom/Asian conversion tables and physical print validation remain outstanding.


## Barcode and render response hardening — 2026-12-04

Six further production safeguards were implemented:

1. Barcode expectation extraction rejects ZPL source above the same 1 MB ceiling used by rendering, before tokenization.
2. The scanner's encoded image stream is now disposed deterministically alongside the Skia codec.
3. Non-finite ZXing result points are excluded from overlay geometry.
4. X coordinates are clamped to the decoded image bounds before overlay geometry is returned.
5. Y coordinates are clamped to the decoded image bounds before overlay geometry is returned.
6. Local multi-label rendering enforces an 18 MB aggregate Base64 response-character budget before allocating each encoded image string, in addition to the existing 15 MB raw PNG budget.

Added regressions for oversized barcode-analysis input, oversized encoded scanner input and in-bounds decoded barcode overlay geometry. Existing rendering regressions cover valid image output. No build or tests were run because .NET 10 is unavailable in this environment.


## 2026-12-04 — Zebra custom ^CI source/destination remapping

- Implemented official Zebra custom character remapping for static barcode fields using character sets ^CI0 through ^CI13.
- Interprets each documented source/destination pair in the correct direction: input byte d maps to output character position s. Applies remapping before the selected single-byte character-set conversion to both ordinary ASCII field data and ^FH-decoded bytes.
- Enforces the documented maximum of 256 pairs and decimal byte range 0-255. Incomplete pairs, invalid numbers, unsupported character-set combinations and duplicate destination bytes remain explicitly inconclusive.
- Added regression coverage for plain and ^FH fields, multiple pairs, mapping direction, state reset, malformed/out-of-range pairs, unsupported character sets, duplicate destinations, and the 256-pair boundary.
- Official reference: https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-ci.html (Zebra documents remapping for firmware x.14 and later).
- Implementation commit: a5375ad4354650854a11b2db96c2366292dec539.
- Source/test files remain below the 25 KB hard limit. .NET 10 is not installed in this execution environment; restore, build and xUnit tests were not run. No test pass is claimed.
- Remaining first-batch gates: .NET 10 full verification; physical printer captures; Asian conversion tables; Windows USB/spooler; hosted authentication/HTTPS; cross-platform publish validation.


- Follow-up test review corrected the multiple-pair expected value to reflect both declared mappings (A→B and X→Z); the regression now expects BZYZ for AXYZ. Test-only correction commit: 64e672dbb973bb7e2389a3e08c7cef0c5e7d6f69.

## 2026-12-04 — Barcode proof-reading image and payload hardening

Six production safeguards were implemented in the barcode proof-reading path:

1. Reject Base64 whitespace before decoding. Convert.FromBase64String silently tolerates whitespace; browser-generated Base64 is canonical, so accepting alternate forms adds ambiguity without a supported use case.
2. Restrict scanner input to PNG and JPEG, the formats emitted by local preview, JPEG export and Labelary. Unsupported image types are rejected before bitmap allocation.
3. Enforce a 12,000-pixel maximum on each image axis as well as the existing 12-million-pixel area cap, preventing pathological thin/tall or wide images from bypassing a total-area-only limit.
4. Preserve whitespace-only barcode payloads. ZXing results and comparator keys now treat only empty strings as absent; spaces are valid data and must not be silently discarded.
5. Verify decoded bitmap dimensions against the codec's declared image dimensions before scanning.
6. Calculate decoded overlay bounds in one pass, avoiding temporary finite-point, X-coordinate and Y-coordinate arrays.

Regression tests added for Base64 whitespace, unsupported BMP input, a single-axis oversized image and whitespace-only barcode comparison. Existing PNG/JPEG render-and-scan and geometry-bound tests continue to exercise supported paths.

Implementation/roadmap commit: a0321899401399001ba1592ae1da86db45cb0136.
Follow-up comparator and stable BMP fixture correction: e0a90966eeaeef4bdf51afb8cee5caa8f838e497.
Source/test sizes: BarcodeProofreader.cs 6,791 chars; BarcodeProofreadComparator.cs 7,146; BarcodeProofreaderTests.cs 6,048; BarcodeProofreadComparatorTests.cs 9,719. All are below 25 KB.

No build or tests were run in this GitHub-only execution environment; no .NET 10 execution host is exposed here. The regression tests are committed but unexecuted. The Windows development-box big-bang verification remains the correct next test gate.


## 2026-12-04 — Bounded ZPL diagnostics across the inspection pipeline

- Added a shared diagnostic collector with a hard 2,000-entry ceiling. When the budget is exhausted it preserves the first 1,999 diagnostics and adds one source-positioned ZPL008 suppression diagnostic.
- Applied the budget to malformed tokenizer introducers, structural nesting/end errors and invalid ^FO parameter analysis. Each analyzer stops when its diagnostic budget is exhausted.
- Applied the same ceiling to the combined ZplInspector result so independently bounded analyzer results cannot accumulate into a larger response.
- This closes a response-memory amplification path: a 1 MB ZPL source containing repeated malformed introducers or invalid commands could previously generate a very large diagnostic list.
- Added regression tests for repeated malformed introducers, nested ^XA commands, invalid ^FO commands and combined inspector output. Tests assert the exact 2,000-result ceiling and the final ZPL008 marker.
- Implementation commit: b95257aedd277c0a4629fab0cbb1fbd77b670d8a.
- Combined-report implementation/regression commit: 5b38143448bbb86dc353d45ab6a69db6a52bfcca.
- Read back all changed source and test files from main. Largest changed file is below 11 KB; all remain under the 25 KB hard limit.
- No .NET 10 build or tests were run in this GitHub-only execution environment; no passing test claim is made.


## 2026-12-04 — Per-client API resource budgets

- Added a fixed-window per-client request budget for every API route: 120 requests per minute for ordinary API operations.
- Applied a stricter 20-request/minute budget to local rendering, template preview/batch, Labelary verification, database query and Excel import operations.
- Limited printer test-print sends to 3 requests/minute and encrypted database-vault unlock attempts to 3 requests/minute.
- All partitions use the direct connection IP (normalising IPv4-mapped IPv6); forwarded headers are deliberately ignored so untrusted clients cannot choose their own rate-limit identity.
- Rate-limit queues are disabled to avoid retaining attacker-controlled requests in memory. Rejections return HTTP 429 with Retry-After: 60.
- Non-API static assets are excluded. Security headers and loopback checks run before rate limiting, so rejected API requests retain the established security response policy.
- Added six integration regressions covering expensive-operation budgets, general API budgets, printer send limits, vault unlock limits, independent category budgets and static asset exclusion.
- Commits: implementation `3f733888cb593437b588842c4ce55782a00bb3c3`; tests `ed95ba9493f4cd9937de7847ecbd9c17af624618`; middleware wiring `ae7a32e3fce1b1b0630941eaa85e24ab082afe83`; namespace fixes `c0b43a932bb40c51367bee8f09fa9f91965a1a4f` and `3ef7a7542fb95d502462ffaeffbf3c48699faaf9`; roadmap `a56b1080275fe4d5c166951e108d90a10bc2a735`.
- .NET 10 SDK is unavailable in this environment. No restore, build or xUnit test was run; the new integration tests are committed but unexecuted. No test pass is claimed.
- The six release gates remain open: full .NET 10 verification; genuine printer-originated fixtures; authoritative Asian character mappings; Windows USB/spooler implementation and device validation; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS published-output validation.


## 2026-12-04 — Bounded API limiter state and endpoint-specific abuse budgets

- Reviewed the previous per-IP limiter against the hostile-client requirement. A partition keyed directly by arbitrary client IPs allowed an attacker to create unbounded limiter state by rotating source addresses.
- Replaced raw IP partition keys with a deterministic FNV-1a bucket over normalized address bytes. The limiter now has at most 256 client buckets per operation category, bounding partition cardinality independently of the number of source addresses. IPv4-mapped IPv6 addresses normalize to the same bucket as their IPv4 address; missing remote addresses remain in a conservative shared bucket.
- Added a dedicated 10/minute budget for printer TCP connection checks and Zebra identify/inspect probes, which otherwise allowed repeated outbound socket work under the ordinary API budget.
- Added a 5/minute budget for database connection tests to constrain repeated provider/network/credential work.
- Added a 20/minute budget for printer/database profile mutation endpoints.
- Added a 30/minute budget for template operations, while preserving the stricter 20/minute category for resource-intensive template preview, batch and database-template routes by evaluating expensive routes first.
- Added regression coverage for the printer probe, database test, profile mutation and template budgets, bounded bucket range and IPv4-mapped identity normalization. Existing expensive-route and general API tests remain.
- Implementation commits: `541d954fa0f2e8c79325dbe449bbbaa1dd2ff985`, `3bb0ff2dd9d55ef0edf9accfdd3d1ebf05a95e09`. Test commits: `8c3c319d97946f76561d0db894a1541bdf61a9e8`, `d1d553b7f28bb63b8e770beb51df70e600f86693`, `2b57f8b796f9a2ab8b97d54a9982ab3c031da310`. Roadmap commit: `fa5e063f34a13d91eb19699ece9bc451e5a595d7`.
- No .NET SDK is installed in this environment; the six added/updated regression cases were not executed. No build or test pass is claimed.
- Existing release gates remain open: .NET 10 full verification; physical printer captures; authoritative Asian mappings; Windows USB/spooler; hosted authentication/HTTPS; Windows/Linux/macOS published-output validation.


## 2026-12-04 — XLSX actual decompression boundary

- Reviewed the ZIP preflight and found it only summed uncompressed sizes declared in the central directory. A malicious archive can under-report an entry's expanded length; trusting those declarations alone leaves the importer dependent on inconsistent metadata.
- XLSX preflight now opens and streams every ZIP entry before ExcelDataReader sees the workbook. It uses a fixed 64 KB buffer, tracks actual bytes per entry and across the archive, rejects expansion beyond the declared entry length, rejects actual per-entry expansion above 20 MB, rejects aggregate actual expansion above 50 MB, and rejects entries whose actual length differs from their declared length.
- The validation does not allocate a buffer based on attacker-controlled ZIP sizes. Invalid compressed streams continue through the existing invalid-workbook error handling.
- Added test-fixture support to falsify central-directory expanded lengths and regressions for both under-reported and over-reported entry sizes.
- Changed source/test files remain below the 25 KB hard limit: ExcelWorkbookReader.cs 14,022 characters; OpenXmlTestWorkbook.cs approximately 6 KB; ExcelWorkbookReaderTests.cs 8,165 characters.
- Implementation commit: `2c87ce1eaafe6b864393c85b30cf9ac91e77c665`. Fixture helper: `2e0a01117c917a95f6cc5ae3c8f47557a6dedea2`. Tests: `80832dccacc00b53084f246b02987f436dc923c5`. Roadmap: `e5299c5fa2381b6c148cafd99449839c8cecb630`.
- No .NET 10 SDK is available in this GitHub-only environment. Restore/build/tests were not run; no passing result is claimed.
- The six external release gates remain open: full .NET 10 verification; printer-originated fixtures; authoritative Asian conversion tables; Windows USB/spooler; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS published-output validation.


## Latest hardening — template storage reparse-point protection

Template storage path construction now checks every existing component beneath the configured data directory and rejects symbolic links/filesystem reparse points before template paths are used. This blocks a planted `Templates` directory link, template-ID directory link, `Versions` directory link, or linked definition/version file from redirecting template reads, writes or deletion outside the intended storage tree. The path is also canonicalized and checked to remain beneath the configured data directory.

Regression coverage creates a symbolic link for the `Templates` directory and verifies that saving fails closed without writing into the link target. The test skips only when the host cannot create symbolic links due to platform or permission limitations.

Production commit: `991d6ce3f1cd8a6c62cc20784df541a1f8adeaa2`. Regression test: `26ccbfed46b195ee2b76a1023e9b280331ae20bd`. Roadmap: `4eca9e799dced14989358346273a62c8b95a65a9`.

Validation: `dotnet --info` returned exit 127 (`dotnet: command not found`). No restore, build or xUnit tests ran; no pass is claimed. Changed source and test files remain below the 25 KB hard limit.

The six release gates remain open: full .NET 10 verification; genuine printer-originated compatibility captures; authoritative Asian conversion tables; Windows USB/spooler adapters and device validation; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS published-output validation. The app remains localhost-only.

- Follow-up regression coverage: added separate symbolic-link tests for a template-ID directory and a saved definition file (`154e01b8304706cbc8de51a9ba75f36863570ee4`). All three symlink tests remain conditional only on the host being able to create links.


## Latest hardening — local database and printer profile storage

- Re-read the repository operating instructions, status, latest activity log, roadmap and decisions before work. Scope remained `fwjlh/ZplStuff` on `main`.
- Audited the encrypted database profile vault and saved printer profile store as local filesystem security boundaries. Both previously relied on configured paths without rejecting links planted in the storage tree.
- Both stores now canonicalize their data-file paths and reject existing symbolic links, dangling links and filesystem reparse points in every path component before status checks, reads or atomic writes. Temporary paths are checked as well, and the final destination is checked again before replacement.
- The encrypted database profile vault now applies owner-only Unix permissions to its Connections directory (0700) and profile/temp files (0600). Existing vault files are restricted before reading.
- Saved printer profiles receive the same owner-only Unix directory/file modes, reducing the risk that another local account can read or tamper with configured printer destinations.
- Added regressions for database-vault directory/file links, vault status path links, printer-profile directory/file links, and Unix permission modes. Symlink-specific tests skip only where the host cannot create links.
- Database store implementation commits: `ba8478809fbc6e6b0178d0e3be0ae98e484ab3e4`, `f880123737dc04f24271cf2ab5c3e4277d57b654`, `fe75f2f4e2a449b5528402ddd7e38d7b5743ad0c`. Database tests: `96ad1c2aab8863705a8df2857d06070bca73ea41`, `8503b7f2173d0c480b4ee74f712d56eb71a80ef0`.
- Printer store implementation commits: `da20bc4a1b6c019e3701a4a8e7bf4f312e2ec8d1`, `2cb59e3028ebabf51050d08250aaccdc13163f6e`, `d0f7890ecb51632cf8b8a10d4e711166ade86d24`. Printer tests: `e7a6443fda5cdcd6b2e967e2f98b26ff1cdef726`, `fea5198f5de0ff754df6a2f20bc54033b4e82a24`.
- Roadmap: `f352f745de4adae0641dd67a4c15eca8de69b369`. Decision record: `324517b31138c67fa91b6fb7c70a7e39f9c9572b`.
- Validation: `dotnet --info` returned exit 127 (`dotnet: command not found`). No restore, build or xUnit tests ran; no pass is claimed. Source/test files remain below 25 KB.
- Security limitation: path-component checks prevent pre-planted link redirection but are not a claim of race-free protection against a privileged local process replacing path components concurrently.
- The six release gates remain open: full .NET 10 verification; genuine printer captures; authoritative Asian mappings; Windows USB/spooler; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS publish validation. The application remains localhost-only.


## Latest hardening — SQL call-target, result-shape and loopback request boundaries

Ten production safeguards were implemented and regression-tested:

1. Quoted SQL identifiers count toward the 20,000-token ceiling.
2. Bracketed, double-quoted and backtick-quoted identifiers are inspected for dangerous call targets.
3. Quoted `XP_` and `SP_` identifiers are rejected, including case variants and trailing whitespace.
4. Quoted `OPENROWSET`, `OPENQUERY` and `OPENDATASOURCE` targets are rejected.
5. Quoted SQLite `load_extension` is rejected.
6. Known SQL Server server-side file-reading functions are rejected in quoted and unquoted form.
7. SQL Server query connections disable physical connection pooling.
8. SQL Server query connections disable connection-string security-info persistence.
9. Database result column names are non-empty, limited to 256 characters and free of control characters.
10. Unknown provider-specific scalar result types are rejected instead of being generically materialised/stringified.

Loopback middleware additionally requires exact same-origin Origin proof for POST, PUT, PATCH and DELETE; GET, HEAD and OPTIONS may omit Origin. Regression tests cover the state-changing/safe method matrix.

Implementation/test commits: `e6d4e422ad3c5058f96ee8bc43dd74bc9389bc64`, `99f855d1650943d2337d41cccffe3e05d6a974a9`, `32f3459845ca72c7c4a8d211c20be3ca40817bc4`, `542eca60fc5b76951f893ceab4a4aa71caddb051`, `0a3cb14ce1fb5eb05193e3fb8933382658604b9a`. Documentation/roadmap/decision commit: `d8ce378748af7362519825c39ea73264c0f23f62`. Session log commit: `31b6b2ae336322d20c36797a895b3a289ad2b4b7`.

The .NET SDK is unavailable (`dotnet --info`: exit 127, command not found). Restore, build and xUnit tests were not run; no passing result is claimed. Readback verification completed from `main`: all changed source, tests, docs, roadmap, decisions, status and session-log files were fetched again; expected changes were present. Changed source/test files remain below 25 KB. No workflows were added. The app remains localhost-only and the SQL guard remains defence in depth.

## Next ten unfinished release work items

1. Run .NET 10 restore on the development machine and review the resolved package graph and audit output.
2. Build the complete solution on .NET 10 and resolve compiler/package failures.
3. Run all Core and Web xUnit suites, including platform-specific regression cases.
4. Generate line/branch coverage and close genuine uncovered application paths.
5. Verify renderer and barcode golden images on the development machine.
6. Capture genuine printer-originated command/font/graphic fixtures with model, firmware, DPI and capture provenance.
7. Add authoritative Asian Zebra character conversion tables and source-backed regression fixtures.
8. Implement Windows USB device discovery and adapter lifecycle/error/cancellation handling.
9. Implement Windows spooler submission, job/error reporting and cancellation.
10. Implement hosted authentication/authorization/HTTPS and validate Windows/Linux/macOS published outputs before allowing network hosting.

Subsequent commercial/quality gates: repeat the dependency licence audit against the restored graph and actual publish output; complete EULA/privacy/support/warranty terms; validate barcode rotation/skew/quiet-zone/low-contrast/JPEG behaviour; and run physical print-quality checks. These items are not marked complete by the current local hardening batch.


## Latest printer hardening — Zebra SGD response boundaries

Ten grouped production safeguards are now in place:

1. Identity and inspection use the same named 512-byte response ceiling.
2. Both readers apply one printable-ASCII line validator.
3. Carriage return is accepted only as the final byte before LF.
4. Empty response lines are rejected.
5. Product names are limited to 128 characters.
6. Product names containing embedded quotes or surrounding whitespace are rejected.
7. Host-identification records require a matching outer quote pair.
8. Embedded quotes and malformed field counts are rejected.
9. Printhead resolution is accepted only for 6, 8, 12 or 24 dots/mm.
10. Raw system status is returned only for exactly seven quoted, non-empty alphanumeric fields of at most 32 characters; malformed status is discarded.

Regression cases cover embedded CR, unquoted identity, unsupported resolution, embedded quotes, overlong product names and malformed status fields. Readback verification completed from `main`: implementation, tests, security docs, roadmap, decisions, session log and status were fetched again; all expected markers were present. `PrinterService.cs` is 19,289 characters and its boundary tests are 14,251; both remain below 25 KB. Recursive tree contains 137 tracked files and no `.github/workflows/` paths. Implementation commits: `3d6cad27f0b0e009e36b1642d28baeecb29092ac`, `e21284c875bc1174945fdfcb856faf3e89e4cf9a`, `2b06cbc987f2c05eff52bb96d5a20efac86e74ef`, `fb88539756b907a0908160f9f5415f630ff8176a`, `1ef9ee77eb690f15b5cec3dd59b0f7bae50bf5da`, `1549e5dc9f69d2b001fbd590f7bcedc216abf7fc`; regression commits: `0eab102c7871097689f4ed06f6f33b37cfc32f3e`, `035f2212e6fc42a57a3baa001d33dc97bd28317d`; docs/roadmap/decision: `ba9343926a9def1f9d072a17e92b35cffc439145`; session log: `eae52b7e0d5944d02f369ffec71beaedeae58c33`.

`dotnet --info` returned exit 127 (`dotnet: command not found`). Restore, build and xUnit tests remain unrun; no pass is claimed. The application remains localhost-only. No workflows were added.

## Next ten unfinished release work items

1. Install/use .NET 10 SDK on the development host; restore and inspect the complete package/audit graph.
2. Build the full solution and resolve any compiler, native binding and package issues.
3. Run every Core and Web xUnit suite, including Windows-specific tests.
4. Generate line and branch coverage and close real uncovered production paths.
5. Run renderer and barcode golden-image comparisons at supported DPI and output formats.
6. Capture genuine printer-originated command/font/graphic fixtures with printer model, firmware, resolution and capture provenance.
7. Add remaining Asian Zebra character conversion tables from authoritative sources with source-backed fixtures.
8. Implement Windows USB discovery and lifecycle/error/cancellation handling on a Windows hardware host.
9. Implement Windows spooler submission, job/error reporting and cancellation on a Windows host.
10. Complete hosted authentication/authorization and HTTPS, then validate published outputs on Windows/Linux/macOS before permitting network hosting.

Commercial release still additionally requires dependency licence review against actual publish output, legal/product terms, barcode stress/compatibility testing and physical print-quality validation. These gates are not marked complete.


## Latest hardening — Labelary response and PNG parser

Ten production safeguards are now recorded and implemented:

1. Require HTTP 200 only; reject other 2xx and redirect responses.
2. Disable automatic redirects on the named Labelary client.
3. Reject null HttpClient arguments explicitly.
4. Reject null render-request arguments explicitly.
5. Validate the X-Total-Count header before reading the response body.
6. Cap reported page count at 100, matching supported label indices 0–99.
7. Cap PNG chunk count at 4,096.
8. Treat empty IDAT chunks as part of the image-data ordering region.
9. Reject PLTE/tRNS after any IDAT chunk, including zero-length chunks.
10. Require indexed-colour palettes before any IDAT and reject non-contiguous IDAT sequences after empty chunks.

Regression tests are in `LabelaryPngOrderingTests.cs`; production implementation commits: `8d2c1db84f935938292fc35df088a10c24380546`, `9849fbbae784f6ade8c0f053b57277209ddcf546`; test commit: `3eec08fc977ef8fe3643efbaa488b2bfa1b78c2f`; security/roadmap/decision commit: `121ed9984c82bcf519e605ce3f490d490d4b7bd7`; session log: `818cfeee22cd3d0f3ba89a85fb02b08126b1cf63`.

`dotnet --info` was attempted in the shell and returned exit 127 (`dotnet: command not found`). Restore, build and xUnit tests remain unrun; no passing result is claimed. Application remains localhost-only and no workflows were added.

## Next ten unfinished release work items

1. Run .NET 10 restore on the development host and inspect the full dependency/audit graph.
2. Build the complete solution and resolve compiler, native-binding and package issues.
3. Run all Core and Web xUnit suites, including platform-specific cases.
4. Generate line/branch coverage and remediate genuine uncovered production paths.
5. Verify local renderer and barcode golden images across supported DPI and output formats.
6. Capture genuine printer-originated command/font/graphic fixtures with printer model, firmware, resolution and capture provenance.
7. Add remaining Asian Zebra conversion tables from authoritative mapping sources with source-backed fixtures.
8. Implement Windows USB discovery, adapter lifecycle, driver errors and cancellation on a Windows/device host.
9. Implement Windows spooler submission, job/error reporting and cancellation on a Windows host.
10. Complete hosted authentication/authorization and HTTPS; validate Windows/Linux/macOS published outputs before permitting network hosting.

Readback verification completed from `main`: all changed source, tests, security documentation, roadmap, decisions and activity files were fetched again; all expected implementation/test markers were present. Changed source/test sizes are below 25 KB, preferred source files below 20 KB, and the recursive tree contains 138 tracked files with no `.github/workflows/` paths. These ten are release gates, not claims of work completed. The SDK, physical printers, authoritative tables and target hosts are not available in this execution environment. Commercial dependency/licence review, legal/product terms, barcode stress/compatibility and physical print-quality validation also remain open.


## Latest hardening — null request bodies and Excel upload validation

Ten grouped production safeguards are now recorded in the roadmap:

1. Reject null render requests before reading ZPL.
2. Reject null template-variable inspection requests.
3. Reject null template validation requests.
4. Reject null template preview requests.
5. Reject null template batch requests.
6. Reject null Labelary verification requests.
7. Reject null database profile unlock/save/test, query and database-template requests.
8. Reject null printer profile-save, connection-test, identity, inspection and test-print requests.
9. Reject null saved-template creation requests.
10. Reject missing/empty/oversized Excel uploads before opening streams, and independently reject null/blank, path-bearing, control-character and overlong uploaded filenames in the workbook reader.

The 17 JSON endpoints are covered by an HTTP integration test that sends JSON null and expects HTTP 400. Excel filename and upload-boundary regression tests were added. Implementation commit: `03eee789cd600712b28116b2a7be18af650b1372`; regression commits: `d4eb1c0f75656c28048ef90ea5da4a8110ef461c`; security/roadmap/decision commit: `c8aa2cba98a19de82f596a882a8e9ab0eaf7e3a0`; session log: `1b27774b088d1139dbfb051165310bd8dcc31476`.

The .NET SDK remains unavailable: `dotnet --info` returned exit 127 (`dotnet: command not found`). Restore, build and xUnit tests were not run. No pass is claimed. Readback verification completed from main: all 12 changed source, test, security, roadmap, decision and activity files were fetched again; all 13 grouped assertions passed. All changed source/test files remain below 25 KB and preferred source files below 20 KB. The recursive tree contains 138 tracked files and no workflow paths.

## Next ten unfinished release work items

1. Run .NET 10 restore on the development host and inspect the full dependency/audit graph.
2. Build the complete solution and resolve compiler, native-binding and package issues.
3. Run all Core and Web xUnit suites, including platform-specific cases.
4. Generate line/branch coverage and remediate genuine uncovered production paths.
5. Verify local renderer and barcode golden images across supported DPI and output formats.
6. Capture genuine printer-originated command/font/graphic fixtures with model, firmware, resolution and capture provenance.
7. Add remaining Asian Zebra conversion tables from authoritative mapping sources with source-backed fixtures.
8. Implement Windows USB discovery, adapter lifecycle, driver errors and cancellation on a Windows hardware host.
9. Implement Windows spooler submission, job/error reporting and cancellation on a Windows host.
10. Complete hosted authentication/authorization and HTTPS; validate Windows/Linux/macOS published outputs before permitting network hosting.

These are still release gates, not claimed completions. Commercial dependency/licence review against actual publish output, legal/product terms, barcode stress/compatibility and physical print-quality validation remain open. The application remains localhost-only.


## Latest hardening — barcode and template-analysis request budgets

- Added a dedicated 10-request-per-minute API budget for `/api/preview/proofread`. This endpoint decodes untrusted image data and runs multi-format barcode scanning; it no longer inherits the general 120-request allowance.
- Moved `/api/templates/variables` and `/api/templates/validate` into the existing 20-request-per-minute resource-intensive category instead of the less restrictive 30-request template-write category.
- Added rate-limit regression coverage for barcode proof-reading and both template-analysis routes. The tests assert HTTP 429 on the first request beyond the configured budget.
- Implementation and regression commit: `5aaa53b035b16274d655f1af08bd97681abb0e3b`. Security/roadmap/decision commit: `5a159c424b532cc6112022d3ed90155a2cac0f1c`. Session-log updates: `5c31e3a74f76b77fbd5d664d42acdaca85f55b9d`, `4f58e80e6e59f099ad43b0f103ab8577831060f2`, `360dc84b4b6d1fdb33f41e9d73d55ad3604b73f7`.
- Existing bounded 256-bucket client state, IPv4-mapped address normalization, zero-length limiter queues and Retry-After handling remain unchanged.
- `dotnet --info` returned exit 127 (`dotnet: command not found`). Restore, build and xUnit tests remain unrun; no pass is claimed. Node.js 22.16.0 is available, but the repository could not be cloned into this execution container because DNS resolution for github.com failed. GitHub API readback remains available.
- The application remains localhost-only; no workflow was added.

## Next ten unfinished release work items

1. Restore the full solution on a .NET 10 development host and inspect the dependency/audit graph.
2. Build the complete solution and resolve compiler, native-binding and package issues.
3. Run every Core and Web xUnit suite, including Windows-specific tests.
4. Generate line/branch coverage and close genuine uncovered production paths.
5. Verify renderer and barcode golden images at supported DPI and output formats.
6. Capture genuine printer-originated command/font/graphic fixtures with model, firmware, DPI and capture provenance.
7. Add remaining Asian Zebra conversion tables from authoritative sources with source-backed fixtures.
8. Implement and validate Windows USB discovery, adapter lifecycle, driver errors and cancellation on a Windows hardware host.
9. Implement and validate Windows spooler submission, job/error reporting and cancellation on a Windows host.
10. Complete hosted authentication/authorization and HTTPS, then validate Windows/Linux/macOS published outputs before allowing network hosting.

These remain release gates; no unsupported hardware, SDK, mapping-data or deployment validation is claimed.


## Latest hardening — exclusive private atomic persistence

- Added `src/ZplStuff.Web/Storage/PrivateFileWriter.cs` and migrated the encrypted database profile vault, printer profile store and saved-template store away from `File.WriteAllTextAsync` temporary-file creation.
- Temporary files now use exclusive `CreateNew` semantics, owner-only Unix mode at creation, no sharing, asynchronous writes, write-through, asynchronous flush and a disk flush before replacement. This prevents a pre-existing temporary symlink/path from being followed or overwritten and avoids exposing sensitive contents before permissions are restricted.
- Existing destination reparse-point checks are retained; template temp and destination paths are revalidated and template directories, ID directories, version directories and files are owner-only on Unix.
- Regression tests verify template definition/version permissions and temporary-file cleanup after database, printer and template writes.
- Implementation commit: `af7f28406f56e929d4975f64e4e21e2a515e8d06`; template path/version tests: `c143a8bbd854b69344c8b881071e682b7fa359ff`; DB/printer temp-cleanup tests: `3b656d822cb94a4d5405a6e7cd040aa0a2643141`, `7781e4693aff5adbdbd6e73bd079cb6699e734a7`; roadmap/security/decision: `4a172237a6729c20a94c1a6be7949782dc9e56e2`; session log: `01ba1ae282d8f46a05a38bc4d630e94818733c2e`.
- `dotnet --info` returned exit 127 (`dotnet: command not found`). Restore, build and xUnit tests were not run. No pass is claimed.
- Application remains localhost-only; no workflow was added.

## Next ten unfinished release work items

1. Run full .NET 10 restore and inspect dependency/audit output on the development host.
2. Build the full solution and resolve any compiler, native-binding or package issues.
3. Run all Core and Web xUnit suites, including platform-specific cases.
4. Generate line/branch coverage and close genuine uncovered production paths.
5. Verify local renderer and barcode golden images across supported DPI and PNG/JPEG output.
6. Capture genuine printer-originated command/font/graphic fixtures with model, firmware, resolution and capture provenance.
7. Add remaining Asian Zebra conversion tables only from authoritative mapping sources with source-backed fixtures.
8. Implement Windows USB discovery, adapter lifecycle, driver errors and cancellation on a Windows hardware host.
9. Implement Windows spooler submission, job/error reporting and cancellation on a Windows host.
10. Complete hosted authentication/authorization and HTTPS, then validate Windows/Linux/macOS published outputs before permitting network hosting.

These ten remain open; this batch completed independent local-storage hardening rather than pretending unavailable SDK, printer, mapping-data or deployment gates had been satisfied. Commercial dependency/licence review, barcode stress/compatibility and physical print-quality validation also remain release gates.


## Final readback — private atomic persistence

- Read back the shared writer, database/printer/template stores, all three store regression suites, roadmap, security guide, decisions, session log and status from `main`.
- Verified exclusive temporary-file creation, Unix private mode at creation, no sharing, asynchronous write, write-through, async flush and disk flush before replacement; verified all three stores use the helper and retain destination-path checks.
- Verified regression assertions for template definition/version permissions and temporary-file cleanup after database, printer and template writes.
- Ten persistence safeguards are marked complete in `docs/ROADMAP.md`. Source/test sizes remain below the 25 KB hard limit; changed source files remain below 20 KB.
- Recursive tree: 139 tracked files, no workflow paths, no source/test files above 25 KB, and no truncation. `PrivateFileWriter.cs` is tracked.
- .NET SDK remains unavailable (`dotnet --info` exit 127); restore/build/xUnit remain unrun. No passing test claim.


## Concurrent database-vault unlock hardening

- Added a post-semaphore unlocked-state check so concurrent first-time unlock requests do not repeat the 600,000-iteration PBKDF2 derivation and encrypted-store read.
- Added an eight-way concurrent-unlock regression test.
- Implementation: `30c5f41646b7d63e8b7e018248619213a05691be`; regression: `e5cc542f5843caf0ef3f226764eb58dc4e7867c1`; roadmap: `d99062d5cfdf32a954ab9e1348c7a9179b56f515`.
- Test execution remains blocked because the .NET SDK is not installed in this environment. The regression is committed but unexecuted.
- The ten external release gates remain open; this concurrency improvement does not clear any release gate.


## Latest hardening — persisted template integrity and hostile storage

- Completed 20 production safeguards for saved-template integrity, bounded enumeration, canonical filename/metadata agreement, reparse-point protection and safe recursive deletion.
- Persisted template definitions are now checked against the same validation contract as incoming writes. Malformed JSON and invalid stored data fail closed.
- Definition and version reads validate the exact storage path; storage accounting rejects linked entries; recursive deletion preflights all entries and refuses links, nested directories or more than 100 entries.
- Added TemplateStorageSafety.cs and TemplateStorageHardeningTests.cs. The new suite contains 12 focused facts and 14 invalid persisted-definition cases (26 regression cases).
- Implementation and regression commit: 25dd560bfdf4cb80974643929f7cb51e5104f6f5. Roadmap/decision commit: 8b813c3b211e5e5cc9b9815a42eead39f01a21f5. Session-log commit: 87d9f569c7c134655c23273d542283bad31db35a.
- Readback verification is being completed from main. The .NET 10 SDK is unavailable in this environment; restore, build and xUnit tests remain unrun. No pass is claimed.
- The external release gates remain open: full .NET 10 restore/build/test/coverage and golden-image verification; genuine printer-originated fixtures; authoritative Asian conversion tables; Windows USB/spooler adapters; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS publish validation. Commercial dependency/licence, barcode stress/compatibility and physical print-quality checks also remain open.


## Latest hardening — SQLite query compatibility and bounded template diagnostics

- SQLite results now use the provider-supported GetValue path with text-length and Base64-expansion checks; SQL Server retains bounded streaming reads.
- Template-format diagnostics are capped at 2,000, with a source-positioned TPL999 suppression marker and early termination. The validator no longer retains a HashSet of every valid placeholder match.
- Added/updated SQLite and template-validator regression coverage. The second batch records 20 production safeguards in docs/ROADMAP.md.
- Implementation/regression commit: 3fa2b3e87232ad713903a3fcff228f3f57323c7b. Roadmap/decision commit: 02febb3102d109e52eccf6982d3c4c7c386ebf07. Session-log commit: 8c03ee9ad8ad9b2f3cea6aa40d572bac56febf42.
- Build/test attempt: dotnet test ZplStuff.sln --no-restore could not start because dotnet is not installed (exit 127). No test pass is claimed.
- .NET 10 restore/build/xUnit/coverage/golden-image verification, printer-originated captures, authoritative Asian mappings, Windows USB/spooler, hosted authentication/authorization/HTTPS, cross-platform publishing, commercial dependency/licence review and physical print-quality checks remain open release gates.


## Final readback — two 20-safeguard hardening batches

- Re-fetched all changed implementation, helper, regression-test, roadmap, decision, session-log and status files from main after the commits.
- Verified all 20 persisted-template safeguards and all 20 SQLite/template-diagnostic safeguards are checked in the roadmap.
- Verified template storage read validation, bounded enumeration, reparse-point checks, persisted-definition validation and safe recursive deletion are present in committed files.
- Verified SQLite uses provider-supported GetValue materialisation with result-size checks; SQL Server retains bounded GetChars/GetBytes streaming. Verified the template-format diagnostic cap, TPL999 suppression marker and removal of the unbounded valid-match set.
- Verified regression files contain 12 focused template-storage facts plus 14 invalid persisted-definition cases, the SQLite text/binary integration regression, and the bounded-format diagnostic regression.
- Recursive tree readback: 163 tracked entries, no .github/workflows paths, no truncated tree, and no src/tests file above 25 KB. Changed source sizes: TemplateDefinitionStore 18,584 characters; TemplateStorageSafety 3,206; DatabaseQueryService 14,428; ZplTemplateValidator 5,110. Changed regression files: 12,743; 18,807; and 4,881 characters.
- Current main: 5624edac06c3a7fed60043458eed865818962003. Implementation/regression commits: 25dd560bfdf4cb80974643929f7cb51e5104f6f5 and 3fa2b3e87232ad713903a3fcff228f3f57323c7b. Roadmap/decision commits: 8b813c3b211e5e5cc9b9815a42eead39f01a21f5, 3efc28f5b22b0614019bcdb82f7bb6c27b6c8d1d and 02febb3102d109e52eccf6982d3c4c7c386ebf07. Session-log commits: 87d9f569c7c134655c23273d542283bad31db35a and 8c03ee9ad8ad9b2f3cea6aa40d572bac56febf42.
- Environment verification: dotnet --info and dotnet test ZplStuff.sln --no-restore both could not start (exit 127, dotnet not found). Restore, build and xUnit execution were not performed; no passing test claim. Node.js 22.16.0 and Git 2.47.3 are present; no Node verifier was run in this batch.
- No workflows were added. The external release gates remain open.


## Latest hardening — cancellable XLS/XLSX import

- ExcelWorkbookReader.Read now accepts an optional CancellationToken and observes cancellation across file preflight, signature validation, ZIP metadata enumeration, bounded decompression, ExcelDataReader setup and worksheet traversal.
- ZIP expansion checks cancellation between 64 KB reads. Worksheet processing checks before/after synchronous row reads and between cell operations.
- The /api/data/excel endpoint passes the request-aborted token and rethrows request cancellation instead of returning a malformed-workbook 400 response.
- Added regression tests for pre-cancelled imports and cancellation during ZIP validation. Existing call sites remain compatible.
- Completed 20 cancellation safeguards recorded in docs/EXCEL.md and docs/ROADMAP.md.
- Implementation/regression commit: b4fe28493baa5a9ed77251ae2de3a53e8aa44c46. Documentation, roadmap, decisions and session-log commit: 9be110c961a1190e8e8a770eb66952f9c5598883.
- Verification: GitHub source/test readback completed. dotnet --info failed with exit 127 because dotnet is not installed; restore, build and xUnit tests were not run. No pass is claimed.
- Limitation: ExcelDataReader performs synchronous reads that cannot be interrupted mid-call; cancellation is checked immediately before and after each call. The XLSX archive validation loop itself checks between bounded decompression reads.


## Latest production hardening — cancellable Excel import and safe test printing

- Cancellable XLS/XLSX import: request-aborted tokens now flow through signature validation, ZIP metadata, bounded expansion, reader setup and worksheet traversal. Cancellation is propagated rather than translated into malformed-workbook errors. Regression tests cover pre-cancelled and mid-archive cancellation. Implementation/test commit: b4fe28493baa5a9ed77251ae2de3a53e8aa44c46; documentation/roadmap commit: 9be110c961a1190e8e8a770eb66952f9c5598883.
- Safe test printing: parsed control-prefix commands and 22 printer-control/persistent-storage command codes are rejected before a printer TCP connection is opened. Custom command-prefix labels remain supported; command-looking text inside ^FD data remains payload. Added 22 command regression cases and a field-payload regression. Implementation/test commit: 7febd18ec304a400744ea8181295dcb1bba933e7; documentation/roadmap/decision/session-log commit: cbb65872a2121983c81913cc9297da168c1a4695.
- These are production safeguards, not printer certification. Hardware-originated fixtures, physical print quality, USB/spooler adapters, authentication/authorization, cross-platform publishing and the full .NET 10 big-bang verification remain outstanding.
- Current execution environment has no .NET SDK (dotnet --info exit 127). Builds and xUnit tests were not run; no pass is claimed.


## Latest hardening — cancellation through template, batch and local render paths

- Template substitution, batch generation and local rendering accept optional CancellationToken parameters, preserving existing callers.
- Cancellation is checked during value enumeration and placeholder substitution, between batch rows, and before/after local analysis and each label image draw.
- Request-aborted tokens now flow through /api/preview/render, /api/templates/preview, /api/templates/batch and /api/templates/from-database. Request cancellation is not converted into a generic 422 response.
- Added pre-cancelled regression tests for template substitution, batch generation and local rendering.
- Implementation/regression commit: 68052676461e92499474accdc56d84cfa9b185d2. Documentation/roadmap/decision/session-log commit: ccbc46778826b0b58a17ee1df9565191cb381298.
- Synchronous tokenizer, analyzer and individual image-draw calls cannot be interrupted mid-call; cancellation is checked immediately before and after those operations. See docs/RENDERING.md.
- .NET SDK remains unavailable (dotnet test exit 127). Build and xUnit tests were not run; no pass is claimed.


## Final verification — three hardening batches

- Re-fetched all changed Excel importer, printer safety, template renderer, batch renderer, local renderer, endpoint, regression-test and documentation files from main.
- Confirmed request cancellation reaches Excel import and ZIP expansion, template substitution, batch generation and local render loops. Confirmed HTTP handlers preserve request-abort cancellation.
- Confirmed the test-print service applies the printer command safety gate before TCP connection; 22 blocked command codes and control-prefix commands are covered, while command-looking field data remains payload.
- Confirmed regression additions: two Excel cancellation tests; 22 blocked-printer-command cases plus one payload-preservation case; three pre-cancelled template/render tests.
- Current source/test file limits remain satisfied: no src/tests file exceeds 25 KB. Recursive tree: 165 entries, complete, no GitHub Actions/workflows.
- Implementation commits: b4fe28493baa5a9ed77251ae2de3a53e8aa44c46, 7febd18ec304a400744ea8181295dcb1bba933e7, 68052676461e92499474accdc56d84cfa9b185d2.
- Documentation commits: 9be110c961a1190e8e8a770eb66952f9c5598883, cbb65872a2121983c81913cc9297da168c1a4695, ccbc46778826b0b58a17ee1df9565191cb381298.
- Final session-log commits: e4d5d8b1983adbfe96780e95c6dfde376542373e and f018a0266481e3a300debbfae2bcc2b2bd242dae.
- dotnet --info and dotnet test ZplStuff.sln --no-restore both failed to start with exit 127 (dotnet not found). No restore, build or xUnit execution was possible; no passing tests are claimed.


## Latest hardening — cancellable parsing, template analysis and barcode proof-reading (2026-12-04)

- Completed 22 production cancellation safeguards across ZPL tokenization, structure/parameter analysis, ZPL inspection, template-variable inspection, template validation, local preview label counting, barcode scanning and barcode comparison.
- Added cancellation-aware character scans for long field payloads and binary `^GF` header/payload processing. Existing synchronous operations are checked immediately before/after where they cannot be interrupted internally.
- Forwarded request-aborted tokens through render inspection, template-variable inspection, template validation and barcode proof-reading. Barcode cancellation is rethrown instead of being converted to a 422 response.
- Added eight pre-cancelled regression tests; existing local-render cancellation tests continue to cover the renderer path.
- Implementation commits: `645f2c4b699fdc7fa9815d152fccab311d2ff69c`, `b16b5645681cd066f2b084264f98c1e9d6ec7d20`, `32fa7ffa26e31334a9f245298cf92178ea32d390`. Regression commits: `f667c8388825942d7254f936d0b1385edff3bb06`, `7a1ae32bc83cd2883aea0b81f436e84d419eb532`. Roadmap/docs: `370962f5b56e85c304e514248bb13af870c64d09`. Final session log: `4be392e9aea47a873db4a5a8898fbb6a21ba1a72`.
- Readback: eleven production files and eight regression files verified from `main`; changed source/test files are below 25 KB. Recursive tree contains 165 entries, is not truncated and has no GitHub Actions workflows.
- Verification: `dotnet --info` failed with exit 127 (`dotnet: command not found`). Restore, build and xUnit execution were not possible; no tests are claimed as passed.
- Limitations: BinaryKits ZPL analysis, Skia codec/bitmap calls, ZXing `DecodeMultiple`, a single regex match and barcode expectation extraction remain synchronous. Cancellation is checked immediately before/after those calls where possible. The app remains localhost-only; no network-hosting or commercial-release gate is cleared.

## Next 20 unfinished work items

The roadmap's five remaining release gates are broad. The next engineering breakdown is:

1. Add an explicit authentication mode/configuration contract for network hosting.
2. Fail startup when remote hosting is requested without a configured authentication secret.
3. Add password verification using a vetted framework password hasher.
4. Add short-lived, HttpOnly, Secure, SameSite=Strict authentication cookies.
5. Add login and logout endpoints with no credential-in-URL path.
6. Add a uniform unauthenticated API 401 response without browser login redirects.
7. Protect all data, template, printer, rendering and proof-reading APIs by a fallback authorization policy in remote mode.
8. Keep health/readiness endpoints narrowly anonymous and non-sensitive.
9. Add bounded login-attempt rate limiting and lockout behaviour.
10. Enforce same-origin anti-CSRF checks for every cookie-authenticated state change.
11. Reject wildcard/unspecified remote allowed-host configuration.
12. Add deployment HTTPS enforcement and secure-cookie startup checks.
13. Add explicit multi-user authorization policy boundaries before exposing shared data.
14. Add per-user data-directory isolation rather than sharing one local App_Data tree.
15. Capture printer-originated ZPL command fixtures with device model/firmware/DPI provenance.
16. Capture printer-originated font and character-set fixtures with source metadata.
17. Capture printer-originated graphic/barcode fixtures and preserve binary payloads exactly.
18. Implement Windows USB discovery behind a platform-specific adapter boundary.
19. Implement Windows spooler submission, status and cancellation behind a platform-specific adapter boundary.
20. Add a repeatable cross-platform publish/renderer smoke-test harness for Windows, Linux and macOS.

Items 1–14 require careful security design and regression coverage; items 15–19 require hardware/Windows validation; item 20 requires target-host execution. The existing localhost-only restriction remains in force until the authentication, authorization, HTTPS and deployment gates are actually validated.


## Latest hardening — cancellable SQL validation and database reads (2026-12-04)

- Completed 22 production cancellation safeguards across the read-only SQL lexer and database query service.
- SQL validation now observes cancellation while scanning normal tokens, comments, quoted values, quoted identifiers, bracket identifiers, long identifiers and trailing-statement content. Forbidden-token validation checks cancellation too.
- Database request preflight, SQL validation, parameter validation/binding, row/column traversal and final result publication now observe the same request token.
- SQL Server synchronous `GetChars`/`GetBytes` and SQLite synchronous `GetValue` calls are checked immediately before/after; asynchronous database open/read/execute operations receive the cancellation token.
- Added three pre-cancelled regression tests for SQL validation, query execution and connection testing.
- Implementation: `e4db1848f3a4c6b626d6a45a145d1b0b1b3a7137`. Tests: `9f13595bc1488df196e289859bccab7521de90c2`. Roadmap/docs: `bb845c9f858d97f7d20cdced1b616e68178c2936`. Final session log: `685578e95408e53fa12c9d1b327cf10494f90f74`.
- Readback confirmed all changed production and test files are below 25 KB; `docs/ROADMAP.md` is 24,983 characters after moving detailed completed cancellation checklists to `docs/ROADMAP-HARDENING.md`. Recursive tree: 166 entries, complete, no workflow paths, no source/test file above 25 KB.
- Verification remains blocked: `dotnet --info` returns exit 127 (`dotnet: command not found`). Restore, build and xUnit tests have not run; no pass is claimed.


## Latest production hardening — barcode image input validation and memory handling (2026-12-04)

- Completed 22 barcode input/decoder safeguards. Base64 is now checked for canonical length, alphabet, whitespace, padding position/count and pad bits before exact-size allocation. Cancellation is checked during long scans. Partial and completed decoded image buffers are zeroed.
- PNG/JPEG signatures are checked before codec creation and must agree with the codec-reported format. Null decoder result entries fail closed.
- Added malformed Base64/signature regressions, rotated Code 128 decoding and 203/300/600-DPI barcode scans. Existing JPEG export decoding remains covered.
- Implementation/test commits: dbb2569a56d088d7fa67af7777b2b36091d84d3d, 1f8e8678d798edcef12128ca4708618ac0988177, 8bff10e1b9a4a1bfa4e2975a3339d709850180a6, ebfc331d9a7b055a4bb72d3f1cfbb135e9dcad73.
- .NET SDK remains unavailable (dotnet --info exit 127); restore/build/xUnit remain unexecuted. No pass is claimed.
- Readback and tree verification remain to be completed before closing this batch.


## Final verification — barcode image input validation and memory handling

- Verified committed scanner and tests from main, including canonical Base64 validation, cancellation checkpoints, exact-size decode, zeroization, PNG/JPEG signature validation, codec-format agreement and null decoder-result rejection.
- Verified regression additions for malformed Base64, unsupported signatures, non-canonical pad bits, JPEG, rotated Code 128 and 203/300/600-DPI Code 128 images.
- Changed production/test files are 10,997 and 8,916 characters respectively. Recursive tree is complete with 166 entries; no workflows and no src/tests file above 25 KB.
- Implementation commits: `dbb2569a56d088d7fa67af7777b2b36091d84d3d`, `8bff10e1b9a4a1bfa4e2975a3339d709850180a6`; regression commits: `1f8e8678d798edcef12128ca4708618ac0988177`, `ebfc331d9a7b055a4bb72d3f1cfbb135e9dcad73`; docs: `85263bc88136ef430a2e52bf9128e958402a456c`; session log: `0cd8b6d4e08b433e27243aa645d3e41d2862a63e`.
- `dotnet --info` was attempted and failed with exit 127 (`dotnet: command not found`). Restore, build and xUnit tests remain unexecuted. No passing result is claimed.
- Keep hosted authentication/authorization, printer-originated fixtures, Windows USB/spooler, cross-platform publish, physical print-quality and quiet-zone verification open. App remains localhost-only.


## Latest security hardening — enforce localhost-only listener binding at startup (2026-12-04)

- Added startup validation for configured URLs and named Kestrel endpoints. Wildcard/external/ambiguous addresses fail before the host starts; only localhost and explicit IPv4/IPv6 loopback addresses are accepted.
- Rejected HTTP_PORTS/HTTPS_PORTS port-only configuration because it cannot establish a loopback-only bind.
- Added 20 focused startup-binding safeguards and regression cases. Existing request-level LoopbackOnlyMiddleware remains as a second boundary.
- Implementation commits: `415e1affbd336d434e1bb47c2d0d4196fcc2fe7a`, `2947f566eb3cafdd717e25d75a89ff5a2dd96943`.
- .NET SDK unavailable (exit 127); build/tests not executed. No pass is claimed. Remote hosting remains unsupported pending authentication/authorization/HTTPS.


## Latest security hardening — listener-level localhost enforcement (2026-12-04)

- Startup now rejects wildcard/non-loopback configured URLs, invalid/ambiguous URL metadata, Kestrel endpoints without explicit loopback URLs, and HTTP_PORTS/HTTPS_PORTS port-only settings.
- Request-level LoopbackOnlyMiddleware remains in place as a separate boundary. Remote hosting remains unsupported until authentication, authorization and HTTPS deployment support are completed and validated.
- Implementation/test commits: `415e1affbd336d434e1bb47c2d0d4196fcc2fe7a`, `2947f566eb3cafdd717e25d75a89ff5a2dd96943`. Documentation commit: `f9ca6098e5043a0b13f3b7ad01944643876678e1`. Final session-log commit: `bcdc817b7efc31d9b48878ef73e8a08ffefc3ad3`.
- Readback verified Program.cs wiring, validator, tests, security docs and hardening checklist. Recursive tree: 168 entries, no workflows, no oversized source/test files.
- `dotnet --info` is unavailable (exit 127); build and xUnit tests were not run. No passing result is claimed.

## Next 20 unfinished work items

1. Define an explicit local/remote hosting configuration contract.
2. Refuse remote mode unless authentication credentials and host allowlists are configured.
3. Implement password verification with a vetted password hasher.
4. Add short-lived HttpOnly, Secure, SameSite=Strict authentication cookies.
5. Add credential-body-only login and authenticated logout endpoints.
6. Return API 401/403 responses without browser login redirects.
7. Apply a fallback authorization policy to all data, template, printer, rendering and proofreading APIs.
8. Keep health/readiness endpoints anonymous and non-sensitive.
9. Add bounded login-attempt rate limiting and lockout.
10. Enforce same-origin anti-CSRF checks for all cookie-authenticated state changes.
11. Validate explicit non-wildcard remote allowed-host configuration.
12. Require HTTPS and secure-cookie settings before enabling remote mode.
13. Define explicit user/role authorization boundaries.
14. Isolate persisted data by user before enabling multi-user access.
15. Capture genuine printer-originated ZPL command fixtures with model/firmware/DPI provenance.
16. Capture printer-originated font/character-set fixtures with source metadata.
17. Capture printer-originated graphic/barcode fixtures with binary payload preservation.
18. Implement Windows USB printer discovery behind a platform-specific adapter.
19. Implement Windows spooler submission, status and cancellation behind a platform-specific adapter.
20. Add cross-platform publish/renderer smoke tests and run them on Windows, Linux and macOS.

The physical printer and platform items cannot be counted complete without their actual devices/hosts. The .NET build/coverage/golden-image gate also remains blocked by the missing SDK here. Continue with authentication foundations next, preserving the localhost-only boundary.


## Latest security review — template substitution with custom ZPL prefixes (2026-12-04)

- Found a production injection gap: template values were rejected for default `^`/`~` only, while ZPL can change command/control prefixes with `^CC` and `^CT`.
- Implemented source-order active-prefix tracking at each placeholder; rejects formatted values containing active command/control prefixes and rejects dynamic prefix definitions supplied through placeholders. Prefix resets remain supported.
- Added four regression cases covering custom command-prefix injection, custom control-prefix injection, reset compatibility and dynamic prefix definition.
- Implementation commits: `cfbb99dab037afc9d29f18bd0bf1acf7911fb4c3`, `70032eb307bbb81de461ca663e2ba4ad6944dd21`.
- Readback verified renderer and tests. Renderer 9,386 chars; test suite 9,202 chars.
- Tests unexecuted because .NET SDK is absent. This item is implemented but unverified and is not counted as completed until the development-host test gate runs.
- Dependency review reconfirmed that ImageSharp remains transitive through BinaryKits.Zpl.Viewer; commercial licensing cleanup remains outstanding.


## Reassessment — current autonomous development batch (2026-12-04)

### Implemented but unverified (not counted as complete)

- Template substitution now follows the active ZPL command/control prefix state at each placeholder. It rejects values containing the active prefix after formatting, honours `^CC`/`^CT` changes and resets, and rejects a placeholder used to define a prefix. Four regression cases were added. Implementation commits: `cfbb99dab037afc9d29f18bd0bf1acf7911fb4c3`, `70032eb307bbb81de461ca663e2ba4ad6944dd21`; documentation/decision commit: `f217d5ccd5f67ce8d3ec026ecc9252545ea4ce81`; final readback log: `c28eba472fd8ed03c9be9c2dac7f6c7240ee93e8`.
- .NET verification is blocked because `dotnet` is not installed (exit 127). The regression tests are not executed. This work is therefore not included in any completed-item total.

### Newly confirmed release blocker

- `BinaryKits.Zpl.Viewer` remains a direct package dependency and brings in `SixLabors.ImageSharp` through `BinaryKits.Zpl.Label`. `Directory.Packages.props` still pins ImageSharp 3.2.1 and the commercial release documents rely on a transitive-only licensing exception. The user's objective is to remove this dependency, not rely on that exception. Replacing the renderer dependency while preserving local rendering and barcode proof-reading is the next production priority. Do not simply remove the pin or downgrade ImageSharp; that would not remove the dependency and could break the renderer or introduce vulnerabilities.

### Next 20 highest-priority unfinished items

1. Obtain a .NET 10 development environment and run restore/build/xUnit against current main; resolve real failures rather than assuming source-only correctness.
2. Replace the BinaryKits renderer dependency with an implementation that has no ImageSharp dependency while preserving local rendering.
3. Reproduce current renderer command coverage and unsupported-command diagnostics in the replacement renderer.
4. Preserve text/font rendering and verify font asset redistribution rights in the replacement renderer.
5. Preserve barcode rendering and compare generated barcodes with ZXing proof-reading at 203/300/600 DPI.
6. Preserve graphic-field handling, including bounded binary `^GF` payloads, without ImageSharp.
7. Add renderer golden-image regression coverage for supported commands, rotations, scaling and output formats.
8. Restore the solution and generate committed NuGet lock files after the dependency migration.
9. Re-run the transitive package/security/licence audit and inspect actual Windows/Linux/macOS publish contents.
10. Define a fail-closed local/remote hosting mode; localhost-only remains the default.
11. Implement remote-mode password verification using a vetted framework password hasher and an operator-supplied hash.
12. Implement credential-body-only login/logout and short-lived HttpOnly, Secure, SameSite=Strict cookies.
13. Add uniform API 401/403 behaviour and a fallback authorization policy for all data/template/printer/render/proofread APIs.
14. Add anti-CSRF protection for every cookie-authenticated state change and bounded login throttling/lockout.
15. Validate explicit non-wildcard allowed hosts and require HTTPS before remote mode can start.
16. Define user/role authorization and per-user data-directory isolation before supporting multiple accounts.
17. Add remaining Asian Zebra character conversion maps only from authoritative mapping sources with source-backed fixtures.
18. Capture genuine printer-originated command/font/graphic fixtures with model, firmware, DPI and provenance.
19. Implement Windows USB discovery and Windows spooler submission/status/cancellation behind platform adapters, validated on real Windows hardware.
20. Run cross-platform Windows/Linux/macOS publish and renderer smoke tests, including barcode image quality and physical print verification.

### Current blockers and rules

- The .NET SDK is absent here, so build/test verification and the completion definition cannot be satisfied for C# changes in this environment. No tests are claimed as passed.
- Printer-originated fixtures and physical print quality require actual printers; USB/spooler work requires a Windows host and devices. These are blocked and do not count as completed items.
- The GitHub API exposes committed branch state only; it cannot establish the state of a separate local working tree. No local working-tree-clean claim is made.
- No GitHub Actions/workflows were introduced. The application remains localhost-only.


## Latest production security hardening — NuGet licence collector path traversal (2026-12-04)

- Completed one production build/publish security item: lock-file package IDs and versions are now validated before becoming filesystem path segments; package paths are constrained to the NuGet cache and checked for symlinks/reparse points; recursive notice collection rejects linked and special entries instead of copying their targets.
- The same path checks now protect both Node.js and PowerShell licence auditors. Eight Node built-in regression tests cover valid package paths, traversal/invalid IDs, malformed versions, cache symlinks, linked LICENSE files and regular nested notices. Verification scripts execute this regression suite.
- Node.js 22.16.0: 8/8 regression tests passed. .NET SDK remains absent; C# restore/build/xUnit remain unexecuted. No .NET test pass is claimed.
- Implementation/test commit and documentation/activity commit are recorded in the latest session log. This does not resolve the outstanding ImageSharp renderer dependency or clear commercial release.

## Next 20 highest-priority unfinished items

1. Obtain a .NET 10 SDK and run restore/build/xUnit; resolve actual compile/test failures and coverage gaps.
2. Replace BinaryKits.Zpl.Viewer and its ImageSharp transitive dependency with a commercially suitable local renderer.
3. Preserve current ZPL command coverage and unsupported-command diagnostics in the replacement renderer.
4. Preserve text shaping/font output and establish redistribution rights for every bundled font.
5. Preserve barcode output and compare local render/proof-read at 203, 300 and 600 DPI.
6. Preserve bounded binary/compressed `^GF` graphics and add malformed-payload regressions.
7. Add golden-image renderer tests for commands, rotations, scaling and image formats.
8. Restore and commit lock files after the renderer dependency migration.
9. Re-audit transitive package licences, advisories and actual Windows/Linux/macOS publish contents.
10. Define fail-closed local/remote hosting modes with localhost-only as the default.
11. Require an operator-supplied password hash and vetted password verification before remote mode starts.
12. Add credential-body-only login/logout and short-lived secure authentication cookies.
13. Enforce fallback authorization and consistent API 401/403 responses on every sensitive endpoint.
14. Add cookie-authenticated CSRF protection and bounded login throttling/lockout.
15. Require explicit non-wildcard allowed hosts and HTTPS before remote mode starts.
16. Define user/role boundaries and per-user persisted-data isolation before multi-user hosting.
17. Add authoritative Asian Zebra character maps with provenance-backed fixtures.
18. Capture real printer-originated command/font/graphic fixtures with model, firmware, DPI and capture provenance.
19. Implement Windows USB discovery and spooler submit/status/cancel adapters, verified on actual hardware.
20. Validate Windows/Linux/macOS publish output, renderer smoke tests, physical print quality and barcode quiet zones.

Hardware, target-host and physical-print work must remain blocked until the corresponding devices/hosts are available. The app remains localhost-only; commercial release remains blocked.


## Corrective readback — PowerShell audit script

- Readback caught a malformed PowerShell edit and duplicate verification guard in the initial NuGet path-hardening commit. Both files have been reconstructed from the prior committed versions with the intended changes applied cleanly.
- Node tests remain 6/6 passed. PowerShell parsing/execution has not been run because PowerShell is unavailable here; Windows verification remains required.


## Follow-on NuGet lock-file and auditor hardening (2026-12-04)

- The publish-time collector now rejects a symbolic-link/non-regular `packages.lock.json` before parsing it. The Node licence auditor skips repository symlinks during discovery and checks the complete package tree before reading the nuspec, preventing a linked nuspec from redirecting its read.
- Added two end-to-end Node regression cases: symlinked lock-file rejection and traversal package-ID rejection by the actual collector. Total Node regression result: 8 passed, 0 failed.
- PowerShell script was read back after correction but cannot be parsed/executed in this environment because `pwsh` is unavailable. Windows execution remains required.


- Regression test child-process paths use `fileURLToPath` so the collector integration cases work with Windows drive-letter paths as well as POSIX paths. Exact Node suite: 8/8 passed.


## Final readback — NuGet licence path hardening

- Re-fetched all 12 changed production, test, documentation and activity files from `main`. Confirmed the collector rejects symlinked/non-regular lock files, package ID/version path traversal, cache path symlinks and linked/special package entries. The Node auditor skips symlinked repository entries and rejects linked package trees before nuspec reads. The PowerShell audit validates package IDs/versions, reparse-point cache paths and regular nuspec files.
- Confirmed both verification entry points run the new Node regression suite. Test paths use `fileURLToPath` for Windows/Linux/macOS compatibility.
- Exact Node regression suite: 8 passed, 0 failed. `node --check` passed for the helper, collector, auditor and test suite in the local harness.
- Readback sizes: helper 3,164 chars; tests 4,926; collector 4,543; Node auditor 4,037; PowerShell auditor 5,635; verify.ps1 1,887; verify.sh 1,022. All source/test files are below the 25 KB hard limit.
- Main tree: 171 entries, complete/not truncated; no `.github/workflows/` paths. Main was read back at `dc60283b0fa7f75e95829cf8db727d467ce21d3a` before this activity-only update.
- Unexecuted: PowerShell parsing/execution (`pwsh` unavailable); .NET 10 restore/build/xUnit/coverage (`dotnet` unavailable); Windows/Linux/macOS published-output checks. No passing results are claimed for these gates.


## Latest production hardening — bounded NuGet licence traversal (2026-12-04)

- Licence collection now uses iterative directory enumeration and fails closed above 50,000 package entries or 64 directory levels. Individual notice files are capped at 5 MB and aggregate notice content at 50 MB before copying.
- Added three resource-exhaustion regressions (depth, individual file size, aggregate file size). Exact Node regression suite: 11 passed, 0 failed.
- This is an additional build/publish reliability safeguard; it does not replace the pending ImageSharp-free renderer migration or clear commercial release.


## Final readback — bounded NuGet licence traversal

- Read back the iterative package traversal, 50,000-entry and 64-level bounds, 5 MB per-file and 50 MB aggregate notice limits, all eleven regression tests, both Node licence scripts, PowerShell audit mirror, both verification entry points and updated security/roadmap/activity records.
- Exact Node regression suite: 11 passed, 0 failed. `node --check` passed for the helper, collector, auditor and regression suite in the local harness.
- The PowerShell mirror is read-back verified but not executed (`pwsh` unavailable). .NET restore/build/xUnit and coverage remain unexecuted (`dotnet` unavailable). No Windows/macOS/Linux publish or printer hardware checks were claimed.
- Latest implementation/test/docs commit: `fee1ebc9882131ceb55940183305cdfee6945802`. Repository tree remains complete at 171 entries with no GitHub Actions workflows.


## Latest production hardening — NuGet file reads and publish-bundle integrity (2026-12-04)

- Added bounded regular-file reads with descriptor/path identity checks and post-read metadata verification to prevent package-cache symlink swaps and unbounded lock/nuspec allocation. Lock files are capped at 20 MB, nuspecs at 2 MB, and notice reads retain the 5 MB limit.
- Licence bundle generation now stages output and preserves the previous complete notice bundle if any package validation or copy fails. Untrusted metadata is escaped in the Markdown manifest; project URLs are limited to credential-free HTTP(S).
- Five new regression cases extend the Node suite from 11 to 16. Exact execution is pending local harness setup; no pass is claimed yet.


- Follow-up readback correction: fixed the Node auditor's safe-reader import, collector Markdown escaping regexes and staging cleanup on validation failures; repaired the manifest regression fixture. These were corrected before counting the NuGet file-read/bundle-integrity item complete.


- Final manifest review: encode ampersands before Markdown/HTML metacharacters and correct the regression assertion to split on actual newline characters. Exact Node suite execution remains pending.


## Latest production hardening — bounded repository licence audit

- The Node pre-build licence auditor now traverses repository directories iteratively with a 100,000-entry cap and 64-level depth cap, skips symbolic links, and bounds project/lock metadata reads to 2 MB/20 MB through descriptor-verified reads.
- Lock-file target and package metadata are shape-checked; resolved versions must be strings. Added two integration regressions for excessive depth and symlink traversal.


## Autonomous batch report — NuGet licence pipeline (2026-12-04)

### Completed production item 1 — race-resistant bounded reads and atomic notice publication

- Added `readRegularFile`: rejects links/non-regular files, validates descriptor identity against the path, bounds allocation, detects growth/truncation and compares file identity/size/timestamps after reading.
- Applied 20 MB lock-file, 2 MB nuspec and 5 MB notice-file limits. Both the publish collector and Node licence auditor use the safe nuspec reader.
- Licence output is assembled in a temporary sibling directory. Existing published notices are replaced only after all packages validate and copy successfully; failure leaves the previous complete bundle intact.
- Escaped package-controlled manifest fields and restricted project links to credential-free HTTP(S).
- Regression cases cover linked/oversized/exact reads, previous-bundle preservation and Markdown row injection.
- Production files: `scripts/nuget-package-paths.mjs`, `scripts/collect-licenses.mjs`, `scripts/verify-licenses.mjs`. Test file: `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation commit: `7170ac991145ab8ee1878d6e64dd45b52274dcbb`; integration correction: `74e0dd2c9709bb582a762f0046394adf6ab21ee3`; manifest/portability corrections: `97f67c9d63102614a6297cbdf9b961b27ffd3c5f`, `3c9dfdb0d274c72bdc32b50edc7551e22d959467`.
- Status: production change and regression cases implemented; see verification below.

### Completed production item 2 — bounded repository-wide licence audit

- Replaced recursive `readdirSync` traversal with iterative streaming enumeration, capped at 100,000 entries and 64 directory levels. Symbolic links are skipped.
- Project files and lock files are read through descriptor-verified bounded reads (2 MB and 20 MB). Lock target/package metadata shapes are validated, and resolved versions must be strings.
- Added regressions for excessive repository depth and linked-directory escape.
- Production file: `scripts/verify-licenses.mjs`; tests share `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation/test/documentation commit: `804127393db34d5439583efb2832886a5b3f52a0`; decision-log restoration/readback commit: `8836bf2b61caf607d98070c70079e86ab306d1a2`.

### Verification and limitations

- Node.js 22.16.0 isolated harness reconstructed from the committed source/test content: **18 tests passed, 0 failed, 0 skipped**. `node --check` passed for the helper, collector, auditor and regression suite.
- The repository itself could not be cloned into the isolated container because outbound DNS/network access is unavailable. The test harness was reconstructed from GitHub readbacks; it was not run from a local Git checkout.
- `dotnet --info`: exit 127 (`dotnet: command not found`). .NET restore/build/xUnit/coverage remain unexecuted.
- `pwsh`: exit 127 (`pwsh: command not found`). PowerShell audit/verification scripts remain readback-only and require Windows execution.
- Cross-platform Windows/macOS publishing, real NuGet cache restore, and published bundle inspection remain outstanding. No C# or PowerShell pass is claimed.
- Readback caught a tree-composition mistake that briefly placed status content into `activity/DECISIONS.md`; the original decision log was restored from the preceding main commit, then the intended decision was appended. The restored file was re-fetched and verified. No other path was intentionally changed by that correction.

## Next 20 highest-priority unfinished items

1. Run .NET 10 restore/build/xUnit/coverage on a provisioned development host; first resolve any existing compile/test failures.
2. Replace the BinaryKits renderer/ImageSharp dependency chain with a commercially suitable renderer while preserving local rendering.
3. Reproduce existing renderer command coverage and unsupported-command diagnostics.
4. Preserve font mapping/rendering and establish redistribution rights for every bundled font.
5. Compare barcode rendering against ZXing at 203, 300 and 600 DPI.
6. Preserve bounded binary and compressed `^GF` graphics handling in the replacement renderer.
7. Add deterministic golden-image renderer regressions.
8. Restore and commit NuGet lock files after dependency migration.
9. Re-audit all transitive licences, advisories, native assets and actual published output.
10. Define explicit fail-closed local/remote hosting modes; localhost remains the only supported mode.
11. Implement remote password verification with a vetted framework hasher and operator-supplied password hash.
12. Implement body-only login/logout and short-lived HttpOnly/Secure/SameSite=Strict cookies.
13. Enforce authentication/authorization fallback across data, template, printer, rendering and proof-reading APIs.
14. Add CSRF protection for cookie-authenticated mutations and bounded login throttling/lockout.
15. Enforce explicit non-wildcard allowed hosts and HTTPS before remote mode can start.
16. Implement multi-user authorization boundaries and per-user data isolation.
17. Add remaining Asian Zebra character maps only from authoritative mapping data with fixtures.
18. Capture printer-originated command/font/graphic fixtures with model, firmware, DPI and provenance.
19. Implement Windows USB discovery and spooler submission/status/cancellation behind testable adapters.
20. Verify Windows/Linux/macOS publish output, renderer smoke tests, barcode quality and physical print quality.


## Autonomous session assessment — 2026-12-04

- Repository assessment completed against `main`; full tree contains 171 entries and the branch listing contains only `main`. No GitHub Actions/workflows exist or were added.
- Read operating instructions, status, session log, decisions, roadmaps and the renderer/security implementation. The commercial release blocker remains the direct `BinaryKits.Zpl.Viewer` dependency and its transitive `SixLabors.ImageSharp` dependency.
- Current execution host has Node.js 22.16.0 but no `.NET` SDK or PowerShell. The repository is not available as a local checkout, so the GitHub API cannot provide working-tree status or execute .NET build/xUnit/coverage. No tests or build were run in this session.
- Completed qualifying production items this session: **0**. No production or test files changed. This assessment is not counted as roadmap progress.
- Next step remains a .NET 10 restore/build/xUnit/coverage run on the development machine, followed by an ImageSharp-free renderer replacement. Do not remove only the transitive version pin or downgrade ImageSharp as a substitute for removing the dependency. Keep the app localhost-only until the authentication/authorization/HTTPS gates are implemented and verified; keep hardware-dependent printer work blocked until real devices are available.
- Session audit entry: `activity/SESSION-LOG.md`, commit `3b378c887121bd7f4512dc93bdfbc2afbb9f22d9`.


## Follow-up autonomous assessment — 2026-12-04

- Reconfirmed `main` is the only branch; complete recursive tree has 171 entries; no workflow paths. Current execution host has Node.js 22.16.0 and Git 2.47.3 but no .NET SDK or PowerShell, and cannot resolve github.com for a local clone. GitHub API access does not expose local working-tree state.
- Rechecked the five unchecked roadmap items: .NET 10 full verification/coverage/golden images; printer-originated compatibility fixtures; hosted authentication/authorization; Windows USB/spooler support; and cross-platform publish validation. The separate commercial-release objective remains to replace BinaryKits.Zpl.Viewer and remove SixLabors.ImageSharp from the dependency tree, not merely alter its version pin.
- No production/test changes or qualifying completed items this session (**0**). No .NET, PowerShell or repository Node test result is claimed. No GitHub Actions/workflows added.
- Next: provision a .NET 10 checkout/host; run full restore/build/xUnit/coverage; then migrate the renderer with package-license review, golden-image and barcode regressions. Maintain localhost-only hosting and defer hardware-dependent work until the required host/devices exist.
- Session log: `activity/SESSION-LOG.md`, commit `94d72566b81fc290d020fa172a31d722c4cd0d04`.


## NuGet licence path classification regression — 2026-12-04

- Fixed a package-notice classification bug: directory-name matching now uses the path relative to the package root, preventing an ancestor directory named `licenses` or `notices` from causing unrelated package binaries/files to be copied into the published notice bundle.
- Added a regression test containing an unrelated `payload.dll` and genuine `LICENSE.txt` under a package whose parent path includes `licenses`; only the genuine notice is returned.
- Production/test commit: `5c8181144cf9d6ff6e558a84c18470f0f9bf8384`.
- Focused Node.js 22.16.0 verification: syntax check passed; 1 regression test passed, 0 failed, 0 skipped in a reconstructed isolated harness. The full repository Node suite and .NET/PowerShell suites were not run from a local checkout; outbound GitHub DNS is unavailable in this host.
- Activity log commit: `d71cd833a19339c08b3c8ff107d282ec795a359a`.
- Remaining highest-priority work is unchanged: full .NET 10 verification; ImageSharp-free renderer migration; hosted authentication/authorization and HTTPS; authoritative Zebra Asian mapping/fixture coverage; Windows USB/spooler support; and Windows/Linux/macOS publish and physical-print validation.


## NuGet cache ancestor symlink rejection — 2026-12-04

- Fixed the NuGet package-cache path validator to inspect every existing component from the filesystem root, not only the configured cache root and its package/version descendants. Symlinked or non-directory ancestors now fail closed; missing cache suffixes remain valid for restore-time resolution.
- Added a regression test for a symlinked parent directory leading to an otherwise ordinary package-cache path.
- Implementation/test commit: `6728bc890c9bdb4b9dbbade0c3173d352bdfc653`.
- Node.js 22.16.0 syntax check and isolated execution of the exact updated path-component validation logic passed. The complete repository Node test suite, .NET build/xUnit and PowerShell verification remain unexecuted because there is no local checkout, .NET SDK or PowerShell host; GitHub DNS resolution fails from the execution container.
- Activity log commit: `d957ff4d931a75a50e04a03eaf31f780d5d4364c`.
- Commercial-release blocker remains: BinaryKits.Zpl.Viewer still pulls ImageSharp transitively. Other release gates include full .NET verification, hosted authentication/authorization/HTTPS, authoritative printer/code-page fixtures, Windows USB/spooler support and cross-platform publish/device validation.


## Latest hardening — NuGet package-version path-segment bound (2026-12-04)

- Package versions from lock-file metadata are now limited to 240 characters before regex validation and filesystem path construction, preventing oversized single-segment input from consuming unnecessary validation/path-processing resources.
- Added a regression test for a 241-character version. Production/test commit: `2434dbccb49aa83f3ca9d651ec9cee6837272a3c`.
- Isolated Node.js 22.16.0 harness passed for ordinary and prerelease/build versions, oversized versions and non-string input. The committed source/test files were read back. The full repository Node suite, .NET 10 restore/build/xUnit/coverage and PowerShell verification remain unexecuted in this host; no pass is claimed for those checks.
- Activity/roadmap commit: `0fc0bfa84eee2c180eb3f596ea53435d4b22f0af`.
- Primary release blocker remains the BinaryKits.Zpl.Viewer to SixLabors.ImageSharp dependency chain; renderer migration requires a separate architecture and compatibility implementation.


## Latest licence-audit hardening — strict SPDX expression parser (2026-12-04)

- Replaced token extraction that ignored SPDX syntax with a bounded parser that validates complete expressions, parentheses and AND/OR grammar against the explicit approved identifier set.
- Unsupported `WITH` exception expressions fail closed until their exception identifiers are individually reviewed. Expressions are capped at 512 characters and 16 parenthesis levels.
- Added positive and negative regression cases. Production/test commit: `07135c3a87be8b677840996dab07586923160869`.
- Node.js 22.16.0 syntax check and isolated execution passed: four valid SPDX expressions accepted and thirteen malformed, unapproved, unsupported or oversized expressions rejected. The full repository Node suite and all .NET/PowerShell checks remain unexecuted in this host; no full-suite pass is claimed.
- Activity, decision and hardening-roadmap commit: `84964cdf9fd2cd660f89ce87c151517f85469c7b`.
- Primary commercial-release blocker remains the BinaryKits.Zpl.Viewer dependency chain that brings in SixLabors.ImageSharp. Strict licence metadata validation does not itself establish permission to redistribute every dependency.


- Activity-record recovery: a batched GitHub retrieval returned empty bodies for three large records; full pre-change versions were restored from the parent commit and additions reapplied. Readback confirms complete historical content remains present. Recovery commit: `e74a82b6421dabfda7ff24243a1fc4e773f8c225`.


## Autonomous assessment — 2026-12-04

- Read the case-sensitive root instructions file `_lookatMe.md`, full status/session/decision records and both roadmaps; inspected the complete 172-entry tree, sole `main` branch, recent commits, renderer dependency chain, test architecture, security wiring and licence scripts. No GitHub Actions/workflows exist.
- No production or regression-test item completed (**0**). The host has no .NET SDK or PowerShell and no local checkout; GitHub API reads cannot run restore/build/xUnit/coverage or establish local working-tree state. No tests are claimed as passed.
- Commercial blocker remains BinaryKits.Zpl.Viewer → SixLabors.ImageSharp 3.2.1 (transitive). A renderer replacement cannot be safely implemented and verified without a .NET 10 build/test host. No lock files are committed; restore must generate them before the documented licence audit.
- Application remains localhost-only. Hosted authentication/authorization/HTTPS and physical-printer/USB work remain gated. Next priorities are the existing 20-item list below, starting with full .NET 10 verification and the ImageSharp-free renderer migration.
- Detailed assessment and execution boundaries: `activity/SESSION-LOG.md`, commit `e354d94d9c0ee0339c85b437e0aab5516ecda162`.


## Latest production hardening — NuGet direct-reference licence exception

- **Completed qualifying production item 1:** fixed a licence-audit bypass where direct NuGet references could be missed when XML Include was not the first PackageReference attribute or when package ID casing differed. Direct package references are now parsed independently of attribute order, normalized case-insensitively and split as MSBuild semicolon-separated item values. The ImageSharp transitive-only exception uses the same normalized comparison.
- Added two regression tests. Implementation/test commit: `cdca48569f36b85a5fc5e0ca830e333991991d67`; read-back integration correction: `579c67c53b2e1748aa09d90bea3d586a08777179`.
- Node.js 22.16.0 focused parser tests: 2 passed, 0 failed. Focused auditor integration harness: 4 assertions passed, proving reordered and case-variant direct references do not receive the transitive exception. Syntax checks passed on the reconstructed helper/auditor harness. Full repository Node suite was not run.
- .NET 10 restore/build/xUnit/coverage and PowerShell verification remain unexecuted because the SDK/shell are unavailable. No local Git checkout is present, so local working-tree status cannot be established.
- The primary ImageSharp-free renderer migration, hosted authentication/authorization/HTTPS, authoritative printer fixtures, USB/spooler support and cross-platform publish/device validation remain outstanding. Application remains localhost-only.
- Detailed audit and patch-correction record: `activity/SESSION-LOG.md`, commit `9564a2704992b929eb77c8f8e1a701db3a5cb634`.


## Follow-on production hardening — imported MSBuild dependency declarations

- **Completed qualifying production item 2:** extended the NuGet direct-reference scan beyond `.csproj` files to imported `.props` and `.targets`, plus `.fsproj`, `.vbproj` and `.proj` files. This prevents direct package declarations in common MSBuild import files from being missed before the ImageSharp transitive-only exception is considered.
- The shared MSBuild file classifier and auditor integration are covered by regression tests. Commit: `f19707abf15bb4f0c7b51d2b7d55f45897ad5871`.
- Node.js 22.16.0 focused tests: 3 passed, 0 failed. Auditor integration: 2 imported-props direct-reference cases correctly failed closed against a GPL-3.0-only package licence. Syntax checks passed on the reconstructed helper/auditor harness. Full repository Node suite remains unrun.
- Session record: `activity/SESSION-LOG.md`, commit `d2399a9090d3fa54871ad8b5869790edfcef0ef5`.


## Read-back correction — imported MSBuild file matching

- Corrected the over-escaped extension regex in `scripts/package-references.mjs`; the committed pattern now matches the literal dot before `.csproj`, `.props`, `.targets` and related MSBuild extensions.
- Correction commit: `98e5750c63b3e6d92eae6447b7ea8d0792bcdcdb`. Re-fetched source confirms exactly one backslash in the regex.
- Re-ran post-correction focused tests: 3/3 passed; imported-props auditor integration: 2/2 expected rejections passed. Syntax checks passed on the reconstructed helper/auditor harness.
- Detailed correction record: `activity/SESSION-LOG.md`, commit `3186f71eea395bb57e4b9b2c04a33ebf620a7c5a`.


## Latest licence-audit hardening — unresolved and XML-encoded package references

- One qualifying production item completed: direct PackageReference IDs are now XML-entity-decoded before normalization, so an encoded ImageSharp ID cannot evade direct-reference detection. Invalid/unknown XML entities and unevaluated MSBuild property, item or metadata expressions are marked unresolved.
- The ImageSharp transitive-only exception is disabled whenever unresolved direct package references exist anywhere in the scanned MSBuild files. This deliberately fails closed rather than assuming the unresolved expression cannot resolve to ImageSharp.
- Regression tests cover hexadecimal XML entity decoding, unresolved property expressions, unknown entities and out-of-range XML code points. Existing attribute-order, case-normalization, semicolon-list and imported-file tests remain in place.
- Production commits: 099988bcf6b8ce7f48f76ddfbe14560bdbb21336, 983f9d13a884bb4f04d51c51a02672d807948e9a, 7afcbaa5417abb7313d68ed6fe63a070c0070ddb, 86eed0362962dc08caec539eb345b9f3ded0218d. Regression commit: 181c486b3b80df998fbe4484a7831f9f66337d74. Session log: c991db66e97b70e2fb98e14563b25be6aabded3c.
- Verification: reconstructed Node.js 22.16.0 harness passed five focused package-reference assertions; node --check passed for the reconstructed helper. The first harness run caught uppercase hexadecimal handling and the implementation was corrected before final verification. The complete repository Node suite was not run; no .NET or PowerShell tests were run.
- Read-back: helper, auditor, tests and session log were fetched from main after their commits. Source files remain below 25 KB. No GitHub Actions/workflows were added.
- Remaining release work is unchanged: provision .NET 10 verification; replace BinaryKits.Zpl.Viewer and remove ImageSharp transitively; add renderer compatibility/golden-image tests; implement and verify authentication/authorization/HTTPS before hosted use; complete authoritative printer/code-page fixtures, Windows USB/spooler and cross-platform/physical-print validation. The application remains localhost-only.


## Follow-up correction — entity-encoded MSBuild expressions

- Adversarial review identified that the MSBuild expression introducer could itself be XML-entity encoded. Added a post-decoding property/item/metadata expression check so &#x24;(RendererPackage) also marks package resolution as unknown and disables the ImageSharp transitive-only exception.
- Added a regression case for the encoded dollar-sign form. Final implementation commit: b2cda91e83fa7af28ee9fdba21b19867862671fb. Regression commit: dc4d93e295fbf94ef66036171e5aa5c8e894ebde. Session correction record: 460817f76a57fb61aac5ab1012f2925b9807ce3f.
- Reconstructed Node.js 22.16.0 focused harness passed seven assertions and syntax validation. The complete repository Node suite, .NET and PowerShell suites remain unexecuted.


## Follow-up correction — quoted MSBuild condition operators

- The PackageReference start-tag scanner now ignores greater-than characters inside quoted attributes, preventing an earlier Condition attribute from truncating the tag before a later Include attribute. Added a regression for a version comparison condition preceding Include.
- Production commit: 55409764bd94f209c013aecf2d966c41f4cc25d3. Regression commit: d1e60c44b4ce6ad6d005750e8e161066cccd21a8. Session record: 3b5f4120225bbe5130b13ca4816f10581f4a28b3.
- Reconstructed Node.js 22.16.0 focused harness passed nine package-reference assertions and syntax validation. Full repository Node tests and all .NET/PowerShell tests remain unexecuted.


## Autonomous assessment — 2026-12-04

- Re-read `_lookatMe.md`, current status, latest relevant session-log entries, decisions and both roadmaps. The root file is case-sensitive; `LookAtMe.MD` is not present.
- Current GitHub state: sole branch `main`; starting HEAD `5f5be2c7114c1dc523a749a01e7c2ef6529243b1`; complete recursive tree has 173 entries/150 blobs, no workflow files and no source/test file over 25 KB.
- Reconfirmed the ImageSharp-free renderer migration as the primary commercial-release blocker. Current `LocalZplRenderer` delegates analysis and drawing to BinaryKits; removing only the central ImageSharp pin would not remove the transitive dependency or provide a functioning renderer. The migration needs .NET 10 compilation, renderer command/graphic/font compatibility and golden-image/barcode verification.
- Host checks: Node.js 22.16.0 available; .NET SDK and PowerShell absent; current directory is not a Git checkout. GitHub API cannot establish the developer-machine working-tree state. No .NET build, xUnit, coverage, PowerShell, browser, publish or hardware tests were run.
- Qualifying production items completed this assessment: **0**. No production/test changes or workflows made; no test pass claimed. This is an assessment, not roadmap progress.
- Next 20 items are enumerated in the latest `activity/SESSION-LOG.md` entry: provision .NET 10 verification; replace BinaryKits/ImageSharp; preserve ZPL commands, fonts, barcodes and bounded graphics; add golden-image tests; generate lock files and re-audit/publish; design fail-closed remote authentication/authorization/CSRF/HTTPS and user isolation; complete authoritative Asian/printer fixtures; implement Windows USB/spooler; validate cross-platform publishing and physical output.
- Application remains localhost-only. Commercial release, remote hosting and hardware-dependent work remain blocked pending their explicit verification gates.
- Session assessment log commit: `ff71afd5b1883fe9bc4fb0d83babab62ffc19fa0`.

## Latest licensing-audit hardening — percent-escaped MSBuild references (2026-12-04)

- **Completed qualifying production item:** decode MSBuild `%XX` escapes after XML entity decoding before normalizing PackageReference IDs and checking unresolved property/item/metadata expressions. Percent-escaped package IDs are now classified consistently; decoded dynamic expressions fail closed and disable the ImageSharp transitive-only exception.
- Regression cases cover an encoded dot in the ImageSharp package ID, percent-encoded property/item/metadata expressions, and a mixed XML-entity plus MSBuild-escape expression.
- Production/test commit: `a1f4f714f462f21cf8504ef989c3535d00729bf8`.
- Focused Node.js 22.16.0 reconstructed harness: 8 assertions passed; `node --check` passed for the reconstructed helper. Full repository Node tests were not run. .NET 10 and PowerShell are unavailable in this host; their checks remain unexecuted.
- Both changed source/test files were fetched from `main` after commit. Sizes: helper 2,521 characters; combined Node regression suite 18,709 characters.
- Session-log commit: `a2ea0b9dccb9bf97e5ab37d9bb0d93193329e6a5`.
- Remaining critical work: provision a .NET 10 verification host; replace BinaryKits/ImageSharp with a commercially suitable renderer and preserve ZPL/font/barcode/graphic compatibility; complete the remaining security, platform and hardware release gates. The app remains localhost-only.

## VS2026 PowerShell verification and committed test evidence — 2026-12-05

- Added `scripts/Update-And-Test.ps1`: validates repository/branch/clean state, fetches and fast-forward pulls `main`, refuses to push unrelated local commits, runs the verification script, captures a timestamped report and pushes only the run's evidence commit.
- Test evidence is written to `activity/test-runs/<UTC-run-id>/`: `summary.md`, `verify-output.txt`, TRX results and Cobertura reports under `TestEvidence/`. This path is deliberately not covered by the existing `TestResults/` ignore rule. Console/TRX output redacts the local repository/profile paths and common secret-value assignments.
- `scripts/verify.ps1` now supports `ZPLSTUFF_TEST_RESULTS_DIR`, emits TRX and console logs, and runs the coverage-directory regression test. `scripts/report-coverage.mjs` uses only the selected run's directory when configured, avoiding stale coverage aggregation. Added `tests/scripts/report-coverage.test.mjs`.
- Implementation commits: `cd0e4f6545f07165763f6916c0ae06c34abe7122`, `edc8e1df579b66573d2eae8575e5d0e1707e0db5`, `05d1ae0ac2aea4ff392778fac60c789a97b196f3`, `2c7195cceccf074320e47c0029826a8c8a473693`.
- Node.js 22.16.0 syntax checks passed for the coverage reporter/test; the isolated regression test passed 1/1. PowerShell execution and .NET restore/build/xUnit remain unexecuted here; this host has no `pwsh` or .NET SDK. No VS2026 machine-side run is claimed.
- Activity detail: `activity/SESSION-LOG.md`, commit `03b8061dd9d4bffec8e2c5b22c292f56d343cd00`.
- Next: from the VS2026 checkout, update `main` once to receive the script, then run `scripts/Update-And-Test.ps1` in the VS PowerShell terminal. It performs its own subsequent pull and commits/pushes the actual run evidence. The wrapper exits non-zero if verification fails, after attempting to publish the failure evidence.

### Verification-wrapper safety corrections — 2026-12-05

- Remote refresh now uses `git fetch origin` before local/remote divergence checks and after pushing, ensuring `origin/main` is actually refreshed.
- Evidence uses `TestEvidence/` rather than the ignored `TestResults/` directory name. Configured coverage reporting reads only the current run's evidence, not stale project-level reports.
- Secret/path sanitization also applies to TRX XML and failure summaries, including quoted JSON credential keys and authorization values.
- Follow-up commits: `f03cb112445209d98b8aecb201bd4829d2814a8d`, `bd1667518c3456b7f62ad014319ca46d3e3f61ab`, `0ba9e6197b3874ffe83c60606895ad0ab490d3ad`; correction audit: `activity/SESSION-LOG.md`, commit `6bbee4d8cd48a9dc1ac23d79e2687f09c54df0ce`.
- Node coverage regression: 1/1 passed. PowerShell/.NET execution still awaits the VS2026 development machine.


## 2026-12-05 — VS2026 verification preflight correction

The first developer-machine run recorded .NET SDK 10.0.401 and Node.js v22.11.0 but stopped before restore/build/tests because `scripts/verify-browser.mjs` omitted its Node built-in imports. No TRX or coverage report was generated and no .NET test pass is claimed. The missing imports are now fixed (commit `3c886fc895590ba13310932e811807c4108833c5`). The PowerShell evidence wrapper now limits `git diff --cached --check` to the authored summary, allowing raw console/test evidence to retain meaningful whitespace, and redacts local file URLs (commit `bed64996217408091a624bf664a6a5aff6646dc1`). The developer's pushed lock files and first-run evidence were preserved. Next: pull `main`, rerun the wrapper, then inspect the newly pushed test evidence. PowerShell and .NET execution remain dependent on the developer's VS2026 machine.


## VS2026 evidence summary recovery — 2026-12-05

The second developer-machine invocation stopped at the staged summary whitespace check for `activity/test-runs/20261205-095404-186/summary.md`. This was caused by a trailing blank line from the PowerShell summary writer. The run's local summary/output were not pushed, so its actual verification result is unknown; no .NET test pass is claimed. The wrapper now trims trailing spaces/tabs on each summary line, removes trailing blank lines and writes UTF-8 without BOM with one final newline. It also safely recovers untracked run folders matching the generated UTC evidence naming scheme, while continuing to reject any unrelated dirty-tree changes. Raw console/TRX evidence is preserved and excluded from the summary-only whitespace check. Commits: `e1a703b21d38e0da8f33af37aeb64d932216cdf3`, `e18ca6a0e2e4c27a9aafbc1713f99f1a5d2ec521`, `bf25b0e87bcbfa731985217311ba14e365b9a7e4`. PowerShell and .NET execution remain dependent on the VS2026 machine. Next: pull `main` and rerun; the wrapper should publish the prior pending run's evidence along with the next run.


## Local/remote evidence commit reconciliation — 2026-12-05

The wrapper previously refused all local-only commits, including its own evidence commits, causing a local-ahead/remote-ahead loop. It now inspects every local-only commit and automatically rebases only when all changed paths are under `activity/test-runs/`; unrelated commits remain protected and are never automatically pushed. Behind-only branches are updated via fast-forward-only merge after fetch. Do not run a plain `git pull --ff-only` before the updated wrapper is obtained. A one-time guarded fetch/path-inspection/rebase is required if the developer checkout currently has one local-only commit. Changes: `38db7e40313ddbac48197e3f1d2eafe26c9547a4`, `237e72699d81455ca81def2cab692e6717265339`. PowerShell/.NET runtime verification remains pending on VS2026.


## 2026-12-05 — Browser source size failure and proof-read export extraction

- Retrieved developer verification run `20261205-100748-915` from `activity/test-runs/`. The run used .NET SDK 10.0.401 and Node.js v22.11.0, but stopped in the browser source preflight before restore/build/tests: `app.js exceeds the 25 KB file-size limit`. No TRX or Cobertura report was produced; no .NET test result is available.
- Root cause: the committed browser module was 24,907 bytes in Git. A Windows checkout with CRLF line endings can exceed the verifier's strict 25,000-byte limit. The source was too close to the hard limit and also above the preferred 15–20 KB range.
- Extracted JSON/CSV barcode proof-read report export and spreadsheet-formula-injection-safe CSV cell encoding into `src/ZplStuff.Web/wwwroot/proofread-exports.js`. Updated `app.js` to import the module and pass the current report/scope to its export functions. Updated `scripts/verify-browser.mjs` so the export behavior is checked in its new module.
- GitHub read-back sizes: `app.js` 22,944 bytes; `proofread-exports.js` 1,918 bytes; `verify-browser.mjs` 19,820 bytes. All are below the 25,000-byte limit. The extracted module and updated references were read back from `main`.
- Commits: `1de9ec925649b247795ec0395009ac3861e5475b` (new export module), `6a81c40caf5ccd7ec8df75421d6ea466132e3048` (app extraction), `d53a6f8d4f2744136eb80295481298ea26e0eda5` (browser verifier).
- Runtime verification has not yet been rerun. Node syntax/browser checks, .NET restore/build/tests and coverage remain unverified until the developer machine pulls these commits and reruns `scripts/Update-And-Test.ps1`.


## 2026-12-05 — Correct stale editor-safety browser assertion

- Retrieved pushed verification run `20261205-102150-919`. Browser preflight stopped before restore/build/tests because the verifier expected the removed `previewWasPending` branch. No TRX or Cobertura reports were produced; no .NET test result is available.
- Inspected the current editor implementation: edits invalidate outstanding render generations, disable stale output actions, and schedule a debounced render; the render response is discarded when its request generation is stale. Updated the browser verifier to assert these current safety invariants instead of the obsolete branch.
- Verifier commits: `10cc6104c785f90759dd1552aea03fdc0c9a823c`, followed by multiline assertion correction `5e0cfe3fc7ffa542c669b70ec76b1547cb4d0e63`. Read-back confirms all four new safety assertions match the current app source.
- The verifier has not yet been executed on the VS2026 machine. Next: pull `main` and rerun `scripts/Update-And-Test.ps1`; inspect the newly pushed evidence before claiming restore/build/xUnit/coverage results.

## 2026-12-05 — Normalise Windows line endings in browser verifier

- Retrieved pushed run `20261205-102453-674`. It still stopped before restore/build/tests with `app.js is missing expected editor safety behaviour: function scheduleEditorRender(){`. The run produced zero TRX and zero Cobertura reports; no .NET test result is available.
- Compared the verifier assertion with `src/ZplStuff.Web/wwwroot/app.js`. The expected function is present and its logic matches, but Windows CRLF checkout line endings were compared against LF-only multiline literals.
- Updated `scripts/verify-browser.mjs` to read source files through `readNormalizedText`, converting CRLF to LF before static assertions. This applies consistently to every source file read by the browser verifier.
- Commit: `741400bae44758cc5509882a5f068083c651d789`. This is a source-level correction only; it has not yet been executed on the Windows machine.
- Next: pull `main` and rerun `scripts/Update-And-Test.ps1`. Inspect the next pushed evidence for browser checks, restore, license audit, build, tests and coverage. Do not treat this fix as verified until the run reports those stages.


## Latest verification harness correction — 2026-12-05

- Developer run `20261205-110827-304` stopped before Node checks/restore because `ProcessStartInfo.ArgumentList` is unavailable in Windows PowerShell 5.1 (.NET Framework), leaving the property null. No application tests ran; zero TRX/Cobertura files were produced.
- Updated `scripts/verify.ps1` to use quoted `ProcessStartInfo.Arguments`, retaining separate-process execution and concurrent stdout/stderr capture. Fix: `d78a2982f781833ce96db2eb7f512ba402db758b`; activity record: `002fe09647b7b06d7e5a732189faec7d6e84aceb`.
- Source reviewed; PowerShell runtime is unavailable here, so the fix is not yet runtime-verified. Next gate is one Windows rerun and inspection of its newly pushed evidence. Do not infer restore/build/test success from this harness correction.


## Latest verification and licensing blocker — 2026-12-05

- Latest pushed run: `20261205-111321-230`; tested `b839ce2f990d12c2bf604ae89282e5c2b95f47ee`. Browser checks passed, launcher checks passed 11 assertions, Node security/package tests passed 30/30, coverage-directory regression passed 1/1, and NuGet restore completed.
- Strict licence audit failed on `Microsoft.Data.SqlClient.SNI.runtime 6.0.3`, `Microsoft.Identity.Client.NativeInterop 0.20.6` and test-only `xunit.abstractions 2.0.3` because their nuspecs have no SPDX expression. .NET build/xUnit/coverage did not run; no TRX/Cobertura reports.
- The official SqlClient NOTICE confirms the SNI runtime is governed by Microsoft .NET Library License terms, not the parent package's MIT licence. Those additional distribution conditions conflict with ZplStuff's no-restrictive-EULA policy. NativeInterop remains blocked pending package-local notice inspection. xunit.abstractions is test-only and requires exact package/hash-pinned manual licence review.
- Fail-closed audit retained; no package exceptions added. Third-party notice, decision and roadmap updated. Commits: `195328055cddaf97d00b19e7e8df5750df4aaecb`, `55019023060641ba4b0ef4625fc0bae1e8994483`, `40bbb1cf93a2191d1e06af031d2881297bef91f5`, session record `bd08f18b00f72b549b4dcf896e24c1d8735f36aa`.
- Next: replace/decouple the SQL Server provider path from the SNI and NativeInterop EULA-bound packages; inspect NativeInterop package-local terms; then complete a hash-pinned xunit abstractions review and rerun the full .NET verification. No build/test pass is claimed.


## Licensing policy correction — 2026-12-05

- Owner clarified the rule: Microsoft components are acceptable under Microsoft's applicable licence terms, and ZplStuff must comply with those terms. The prior blanket rejection of restrictive Microsoft EULAs was incorrect and is superseded.
- Keep `Microsoft.Data.SqlClient 6.1.8` and its SNI runtime dependency. Do not migrate SQL Server access to ODBC just to avoid Microsoft's .NET Library License. Preserve Microsoft's notice and meet its application redistribution requirements, including downstream terms and indemnity.
- `Microsoft.Identity.Client.NativeInterop 0.20.6` is published by Microsoft/AzureAD; handle its missing SPDX expression through an exact package/version/content-hash Microsoft review, not removal based solely on missing metadata.
- `xunit.abstractions 2.0.3` remains a separate non-Microsoft test-only licence metadata review.
- Latest developer verification remains run `20261205-111321-230`, tested commit `b839ce2f990d12c2bf604ae89282e5c2b95f47ee`: restore completed; browser checks passed (6 modules); launcher checks passed (11 assertions); Node tests passed (30/30); coverage-directory regression passed (1/1); licence audit stopped on the three missing-SPDX packages. No TRX/Cobertura reports were produced, so .NET build and xUnit did not run.
- Renderer migration remains source-complete but unverified against regenerated lock files, .NET build/tests, coverage, golden images and barcode proof-reading.
- Next: implement the pinned Microsoft/non-Microsoft manual-review mechanism in the licence audit, then have the Windows verification run proceed beyond the audit. Do not report .NET tests as passing until TRX evidence exists.


## Latest Windows verification and SqlClient licensing correction — 2026-12-05

- Retrieved the newest developer run, `20261205-112650-264`, committed as `79cfc7d59e7d6815f143479bea9da6cfe36c546b`. It tested `72a90c96206eaf77e0bc155905c7cf96443f718c`.
- Browser checks passed for six JavaScript modules; launcher checks passed 11/11; Node security/package tests passed 30/30; coverage-directory regression passed 1/1; NuGet restore completed.
- The licence audit then stopped on SNI runtime 6.0.3, Identity NativeInterop 0.20.6 and xunit.abstractions 2.0.3. No TRX or Cobertura reports were produced; .NET build, xUnit and coverage did not run.
- Exact package terms showed NativeInterop 0.20.6 prohibits sharing, publishing or distributing the software. The earlier plan to whitelist it was wrong. Microsoft SqlClient 7.1.2 core no longer depends on the broker/NativeInterop chain; Entra authentication moved to the optional Azure extension. Keep the core provider and exclude the non-redistributable optional broker extension.
- Updated central SqlClient version to 7.1.2, documented SQL login and Windows integrated support, added a Microsoft SNI terms review and a hash-pinned xunit.abstractions review, made the auditor reject NativeInterop, and added dedicated Node regression tests for review/hash/redistribution rules.
- The xUnit manual review pins NuGet content hash `pot1I4YOxlWjIb5jmwvvQNbTrZ3lJQ+jUGkGjWE3hEFM0l5gOnBWS+H3qsex68s5cO52g+44vpGzhAt+42vwKg==`. The audit also checks the restored package-cache `.nupkg.sha512`.
- **Not yet verified:** the new SqlClient 7.1.2 dependency graph has not yet been restored on Windows. Lock files still need regeneration; the new Node licence-audit regression suite, full licence audit, .NET build/tests, coverage and renderer/barcode checks must run. No .NET pass is claimed.
- Next: pull latest `main` and run the normal verification wrapper once; inspect the new pushed run evidence and address the first genuine failure. No GitHub Actions were added.


## Licence audit implementation follow-up — 2026-12-05

- Added `scripts/licence-manual-reviews.json`: exact Microsoft SNI 7.1.2 terms record and a content-hash-pinned xunit.abstractions 2.0.3 review.
- The Node auditor now supports exact version-specific Microsoft terms reviews, verifies the xUnit package lock hash against the local `.nupkg.sha512`, and hard-fails if Microsoft.Identity.Client.NativeInterop appears in any resolved graph.
- The publish-time notice collector uses the reviewed licence name and independently refuses to collect NativeInterop. The PowerShell audit entry point now delegates to the same Node implementation to avoid divergent policies.
- Added `tests/scripts/verify-licenses.test.mjs` with five regression cases and wired it into `scripts/verify.ps1`.
- Follow-up commits: review register `47c037e96651eb6417cce33abd7f5e740533ca3d`; auditor `c5ec7d55dfb926b1219c956ad0988b61607bb4ee`, then Microsoft-expression handling `f2e6bb48f1ec6de58751513f61c95c27398fd58c`; collector `71a9acf39f566b83910d712591af3335b3a51e69`, then strict review status `e43d19f63f19a1cf6cc8e8dde58582384ef347a6`; tests `3610361b9af91abc1914e813d1884f0802fb4046`; verification runner `fb250efbd9c13b8fe36356fc2b31f6a1d7ad4c0a`; PowerShell audit wrapper `4ee70dbd91d1886e636bbf5162a33c717fbce72a`.
- The restored dependency lock files are intentionally not hand-edited. The Windows verification run must regenerate them from the new central SqlClient 7.1.2 pin, then prove that NativeInterop/Broker are absent before the licence audit can pass.

- Final audit source read-back caught and corrected an over-escaped XML licence-expression regex in commit `d9c5d9710aca4af1774c9c8a204a0503ecd46bb3`. This correction is source-reviewed but not runtime-tested here.


## Broker-free Entra authentication implementation — 2026-12-05

- Kept the native Microsoft.Data.SqlClient provider at 7.1.2 and added Azure.Identity 1.21.0 MIT for direct token acquisition. No ODBC driver prerequisite is introduced.
- Implemented SqlConnection.AccessTokenCallback for Active Directory Default, Managed Identity/MSI, Workload Identity and Service Principal. This avoids Microsoft.Data.SqlClient.Extensions.Azure and its non-redistributable Microsoft.Identity.Client.NativeInterop broker dependency.
- Explicitly unsupported in this build: Entra Interactive, Device Code and Entra Integrated modes. SQL login and Windows integrated SQL authentication remain supported.
- Profile connection strings cannot redirect token requests to arbitrary hosts; the authority host is selected from the server-level AZURE_AUTHORITY_HOST setting or the Microsoft public-cloud default. Workload identity and service principal configuration is documented.
- Added dedicated xUnit tests for callback installation, SQL-login behavior, credential selection, token scope, unsupported modes and authority-host validation. These tests have not yet run.
- Added the Microsoft SNI downstream-EULA/indemnity condition to the commercial release gate. The manual audit acceptance does not claim that the product EULA has already been completed.
- Latest recorded Windows run remains 20261205-112650-264, tested against 72a90c9. It predates all current SqlClient/Azure.Identity changes. No .NET build/test results are available yet.
- Next: user runs the current verification wrapper; inspect the newly committed run evidence, confirm Broker/NativeInterop are absent from both lock graphs, and fix the first real build/test issue. No workflows were added.


## Final Entra callback hardening — 2026-12-05

- Corrected credential disposal to use optional IDisposable on concrete Azure.Identity credentials; do not assume the TokenCredential base implements IDisposable.
- Corrected managed identity options, supplied all workload identity fields, normalized authority URIs, and restricted authority host selection to the server-level environment setting.
- Added early rejection for Entra plus Integrated Security, plus regression coverage. Added manual-audit test for reviewed Microsoft terms over non-approved SPDX metadata.
- The commercial release checklist now explicitly blocks binary release until Microsoft's SNI downstream terms and indemnity are included in the product EULA.
- Latest code commits: Entra factory hardening 69a4877; SQL connection guard fcb6d4c; regression test 505e3b1. All pushed to main.
- No local Node/.NET tests were run. The latest Windows run still predates the current source and package pin changes; restore, lock graph, audit, build and test evidence remain outstanding.


## Final dependency and audit alignment — 2026-12-05

- Explicitly referenced SqlClient Extensions.Abstractions 7.1.2 for the custom AccessTokenCallback API; kept Internal.Logging transitive.
- Microsoft SNI terms review now takes precedence over any parent SPDX label, and its regression test proves the Microsoft .NET Library License remains visible.
- verify.sh now runs the same licence-audit regression suite as verify.ps1.
- Commercial dependency policy now clearly distinguishes Microsoft terms (accepted and complied with) from non-Microsoft restrictive/paid-use restrictions. The SNI EULA/indemnity release gate remains open.
- All current changes are pushed to main. The latest Windows run is still 20261205-112650-264 and predates this work; no current build/test result is available.


## Current main state — SqlClient 8.0 and package integrity — 2026-12-05

- Re-read _lookatMe.md, the full status/decision/session records and the latest committed run report before continuing. Work remains confined to fwjlh/ZplStuff, directly on main; no workflows have been added.
- Current source pins Microsoft.Data.SqlClient 8.0.0 and Microsoft.Data.SqlClient.Extensions.Abstractions 8.0.0, with Azure.Identity 1.21.0. The custom AccessTokenCallback preserves SQL login and Windows integrated authentication and supports broker-free Entra Default, Managed Identity, Workload Identity and Service Principal modes.
- The exact latest committed verification report currently present in the repository is still 20261205-112650-264, testing commit 72a90c96206eaf77e0bc155905c7cf96443f718c. It predates the SqlClient 8.0.0 upgrade. It passed browser checks, launcher checks, Node package/security tests (30/30), coverage-directory test (1/1) and restore, then failed the old licence audit on SNI 6.0.3, NativeInterop 0.20.6 and xunit.abstractions 2.0.3. It contains no TRX/Cobertura reports; it does not verify the current source.
- Important discrepancy found on current main: Directory.Packages.props and the manual-review register target SqlClient/SNI 8.0.0, but both Web lock files still resolve SqlClient 6.1.8, SNI 6.0.3, Identity Broker and NativeInterop. The 8.0.0 package graph has not yet been committed or verified. Do not claim the broker is absent until fresh lock files prove it.
- Strengthened the strict audit to verify every package's lock-file SHA-512 against the NuGet cache .nupkg.sha512, not only the manually reviewed xUnit package. The publish-time notice collector independently performs the same check and rejects conflicting package hashes. Added audit regressions for mismatched and missing hashes, plus collector regressions proving mismatch blocks publication and preserves the previous complete notice bundle.
- Wired the new collector regression suite into both Windows PowerShell and Unix verification entry points. Relevant commits: audit 53d9499275511f89e0ca29731a0774223fa1e124; audit tests 69f1d37ed52a17f3f750e29699fe7a1c35f6d4f1; collector a043428687a9ea36bb61a30df655afaf9051f0c6 and follow-up 2c623c319f358922a5fc8aa1b168561462c25320; collector tests 169e72880a6ef643188a101f8d95d0c6609b26da; Windows runner fc4de04a779457b5da2c13e814fbcb95abba203e; Unix runner 80c18d0de25b7649629587ac846573a9e396f204.
- Tests added but not executed in this environment: Node licence audit and notice collector regression suites; .NET restore/build/xUnit/coverage also not executed here. A container attempt to clone the public repository failed because outbound DNS/network access is unavailable. No test pass is claimed.
- Next: inspect the next committed Windows verification evidence. It must regenerate all four lock files from the 8.0.0 pins, show Broker/NativeInterop absent from both runtime and test graphs, pass the package hash/licence audit and notice collector, then proceed to .NET build, xUnit, coverage and renderer/barcode checks. If the latest run output exists outside the committed activity tree, retrieve that evidence rather than asking for a rerun.


## Latest Windows verification — package-hash fixture regression — 2026-12-05

- Retrieved both newly committed Windows runs: `20261205-121252-986` and `20261205-121331-427`. Both tested before the fix and stopped in the Node NuGet package-path security suite, before restore, licence audit, .NET build, xUnit or coverage. Each had 29/30 tests passing; zero TRX and zero Cobertura reports were produced.
- The sole failure was the successful licence-manifest injection test's synthetic package fixture. The collector now correctly requires a valid NuGet SHA-512 `contentHash` in the lock entry and a matching cached `.nupkg.sha512` file; the old fixture omitted both. This was a stale test fixture, not a production licence-audit failure.
- Updated `tests/scripts/nuget-package-paths.test.mjs` to create a deterministic 64-byte SHA-512 fixture, write the corresponding cache hash file, and include the same hash in `packages.lock.json`. The security checks remain enabled; no validation was weakened.
- Fix commit: `aaf0db1158533fbdbd433b7239fb27f066641a43`. The source was read and updated through GitHub; Node execution is pending the next Windows verification run. No pass is claimed for the fix or for .NET restore/build/xUnit/coverage.
- Next: inspect the next pushed verification evidence before any duplicate run. Confirm all Node suites pass, NuGet restore regenerates all four lock files, SqlClient 8.0.0 resolves without Broker/NativeInterop, strict licence audit and notice collection pass, then assess .NET build/xUnit/coverage and renderer/barcode results. Continue on `main` only; no workflows.


## Latest Windows verification — stale SNI review fixture — 2026-12-05

- Retrieved run `20261205-121643-566`, tested against commit `184835423e4f6ac167cde16d764ad829b54baeb5`. Browser checks passed (6 modules), launcher checks passed (11 assertions), and NuGet package-path tests passed 30/30. Licence audit regression tests stopped at 6/7; no restore, full licence audit, .NET build, xUnit or coverage ran. No TRX or Cobertura reports were produced.
- The only failure was a stale test constant: the SNI manual-review fixture still targeted version 7.1.2 while the current exact review register and package pin target 8.0.0. The auditor correctly refused to apply a version-specific Microsoft review to a different version and therefore reported the nuspec's MIT expression. Production review matching was not weakened.
- Updated the test fixture to target Microsoft.Data.SqlClient.SNI.runtime 8.0.0. Test commit: `e15c16bb9ecb2e70630906855b52e2724626c10d`. Node execution is pending the next Windows run; no pass is claimed.
- Next: inspect the next committed run before requesting another. Confirm all Node suites pass, then verify restore refreshes all four lock files from SqlClient 8.0.0, the lock verifier excludes Broker/NativeInterop/Azure extension, the strict audit and notice collector pass, and then assess build/xUnit/coverage and renderer/barcode evidence. Continue on main only; no workflows.


## 2026-12-05 — Compare NuGet lock hashes with package content metadata

- Latest Windows run `20261205-121819-470` tested the preceding fixture correction. Browser checks passed (6 modules), launcher checks passed (11 assertions), and Node suites passed: package-path/security 30/30, licence audit 7/7, notice collection 3/3, SQL lock verifier 4/4, coverage-directory 1/1. NuGet restore completed and the refreshed SQL Server lock-graph verifier passed; Broker, NativeInterop and the optional SqlClient Azure extension were absent. The licence audit then stopped with SHA-512 mismatch reports for 58 packages. No .NET build, xUnit or Cobertura coverage ran.
- Root cause: the audit and notice collector compared `packages.lock.json` `contentHash` against the legacy `.nupkg.sha512` archive hash. NuGet documents that this archive hash can differ for signed/re-signed packages; the lock-file content hash is stored in the global package's `.nupkg.metadata` JSON `contentHash`. The prior check was comparing two different hash definitions, not demonstrating 58 corrupt packages. Evidence: NuGet's metadata design and Microsoft Learn's global-packages documentation.
- Added one bounded, regular-file-only reader for `.nupkg.metadata`, requiring metadata version 2 and a canonical SHA-512 Base64 content hash. Both the strict audit and publish-time notice collector now compare that value with the lock file. They retain fail-closed behavior for missing, malformed, linked, oversized or mismatched metadata; they no longer treat the legacy archive hash as the lock content hash.
- Updated both audit and notice-collector fixtures to provide NuGet metadata and deliberately provide a different archive `.nupkg.sha512` value. This proves that the audit follows NuGet's content-hash definition rather than rejecting signed-package archive hashes. Updated the package-path manifest fixture accordingly.
- Implementation commits: `f81c089f2adcbd7efd78d6f521eb5508d0d46693` (shared metadata reader), `566f847d1c869544ba35503284f8eb17540bd746` (strict audit), `e6c86f6ffb744b1bbd3e03235165f295ee64be08` (notice collector). Regression fixture commits: `5081ce71f1a9ec7719b01d7911fe5cba5387f9f5`, `fbb106bb6d4e8fa39d1f987ffc3acc93691e1aba`, `b4637992035a36a20c03f0b17c3adcd412dfc54c`, `3823f262610262bbf768f423f09204e6cc37efdc`, `a1843de12937abd08a6d387b8a50a97654e9944c`.
- These changes are source-reviewed only; Node execution remains pending. No build/test pass is claimed. Next Windows verification should establish whether the strict audit and notice collection now pass; only then proceed to .NET build, xUnit, coverage, renderer and barcode checks. Do not rerun old commits or repeat a run without a new code change. Continue on main; no workflows.

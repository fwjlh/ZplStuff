# Decisions

- Target .NET 10 with ASP.NET Core and a browser UI for portability.
- Local preview is the default; remote Labelary verification requires explicit user action.
- Start with Web, Core and Core.Tests; add projects only when justified.
- Database queries use parameters and are read-only by default.
- Excel support covers both legacy XLS and XLSX.
- Printing is never an implicit side effect of preview.
- No GitHub Actions/workflows, per owner instruction.
- Use BinaryKits.Zpl.Viewer 1.3.1 for the first local PNG rendering adapter; keep Labelary as a separate opt-in verification path. The local library is not a guarantee of identical output across printer firmware/fonts.
- Bound render requests to 1 MB source, 0.5–12 inch width, 0.5–24 inch height and 12 million output pixels.

- Labelary verification is a separate, explicit user action using the official POST API; do not invoke it from live preview. Limit request size, dimensions, timeout and response bytes; never log label contents; cap PNG output at 20 MB.

- Store template definitions and version snapshots as local JSON under App_Data by default; keep App_Data out of Git and cap storage at 500 MB.
- Configure database profiles server-side. Force SQLite read-only mode and SQL Server read-intent; require SELECT-only database permissions because lexical SQL checks are not a security boundary.
- Import only the first worksheet from XLS/XLSX, with file/ZIP/row/column/cell/result limits and template-compatible header identifiers.
- Send test labels only to server-configured network TCP printer profiles. Require explicit confirmation and exactly one label; do not infer that socket delivery proves a physical print.
- Keep all unauthenticated data and printer endpoints loopback-only until authentication and authorization are implemented.

- Store browser-managed database connection strings in a local AES-256-GCM vault. Derive the key with PBKDF2-HMAC-SHA256 (600,000 iterations); use random salt and nonce, bind the payload with versioned associated data, and never persist the master password.
- The vault is explicitly unlocked/locked by the user and locked on application restart. Connection strings are never included in profile-list responses.
- Provide a harmless `SELECT 1` connection test before query execution; keep database profiles server-side.

- Persist printer host/port profiles as local JSON (no credentials); saved profiles override same-named environment profiles. The test-print endpoint accepts a profile name only, preventing callers from supplying arbitrary destination hosts with each print request.
- Portable template imports always create a new template ID; explicit deletion removes the definition and its version history.

- Template values reject ZPL control introducers (`^` and `~`) so database, Excel and sample data cannot inject ZPL commands through placeholder substitution. Literal control characters require deliberate field-hex encoding in the template.

- Export the selected local preview as PNG or JPEG in the browser; JPEG conversion uses a white background and does not require an external service.
- Integrate barcode proof-reading inside ZplStuff using ZXing.Net with its SkiaSharp binding, matching the scanner repository's ZXing decoding approach while avoiding a runtime dependency on DocumentBarcodeScanner or platform-specific OpenCV native runtimes. Proof-reading is an explicit action against the selected rendered image and reports decoded values; it is not a print-quality guarantee.
- Compare decoded barcode values against the exact ZPL used to render the selected page. Return the substituted ZPL from template preview so template/database data is checked rather than unresolved placeholders. Use pass/fail/inconclusive states; dynamic `^FV`, hexadecimal `^FH`, Code 128 control sequences and unimplemented barcode commands must not be falsely reported as failures. Auto-check the displayed page after rendering and navigation; users visit each page to check a multi-label job.

- Validate XLSX ZIP package entry names and metadata before passing the archive to ExcelDataReader: reject rooted/backslash/dot-segment paths, ambiguous duplicate parts, control/drive syntax, oversized names or entries, directory payloads and Unix symlink/special-file entries. Keep the 50 MB aggregate expanded-size cap.
- For XLSX ZIP entries, also cap individual path segments at 255 characters, reject trailing dots/spaces and inconsistent directory metadata, and reject non-empty entries whose compressed length is zero.


- Treat local database-vault and printer-profile storage as security boundaries: canonicalize configured paths, reject existing symbolic links/dangling links/reparse points in every path component before access, and use owner-only Unix directory/file modes for persisted profile data and atomic-write temporary files. This reduces static path-redirection and cross-user disclosure/tampering risk; it does not claim race-free protection against a privileged local attacker who can replace path components concurrently.

- Treat SQL quoted identifiers as potential function call targets: reject quoted execution prefixes, external-rowset/extension-loading functions and known server-side file-reading functions. Count quoted identifiers against the same token budget as unquoted tokens. This lexical guard remains defence in depth; database permissions are authoritative.
- Disable SQL Server connection pooling and security-info persistence for profile-driven queries so disposed query connections do not retain pooled credential-bearing sessions after vault lock.
- Require an exact same-origin Origin header on state-changing HTTP methods; safe GET/HEAD/OPTIONS requests may omit Origin for local navigation and read-only clients.

- Treat Zebra SGD responses as hostile network input: enforce a 512-byte line cap, printable ASCII, CR only immediately before LF, and strict quoted field grammar. Accept host-identification records only with five bounded fields and known printhead resolutions (6/8/12/24 dots/mm); expose system-status strings only when their seven-field quoted structure validates. Malformed values are inconclusive, never interpreted as device identity or status.

- Treat Labelary as an untrusted external HTTP peer: accept only HTTP 200 and disable automatic redirects; validate the page-count header before reading the response body and cap it at the supported 100-label navigation range. Bound PNG chunk count to 4,096. Empty IDAT chunks still begin the PNG image-data ordering region, so palette/transparency ordering and contiguous-IDAT checks cannot be bypassed with zero-length chunks.

- Treat every HTTP request body as hostile, including JSON `null`: reject null request DTOs before property access on all rendering, template-processing, database and printer POST routes. For Excel, reject missing/empty/over-limit uploads before opening the stream and validate the client-supplied filename independently of the uploaded bytes; reject path separators, control characters and names above 255 characters. Keep lower-level workbook validation even when the HTTP endpoint has already checked the file.

- Apply a dedicated 10-per-minute per-client-bucket budget to image-based barcode proof-reading because it decodes untrusted image data and performs multi-format scanning. Classify template-variable inspection and template validation with other resource-intensive operations at 20 per minute rather than the less restrictive template-write budget.

- Use one private atomic-file writer for encrypted database profiles, printer profiles and saved templates. Create temporary files exclusively (never follow or overwrite an existing temporary path), apply owner-only Unix mode at creation, deny sharing, write asynchronously with write-through, flush to disk before replacement, and clean up after cancellation/failure. Restrict template directories and files to owner-only Unix permissions.


- Treat saved template JSON as untrusted input on every read, not only on writes. Require canonical filename/ID/version agreement, reapply the full write contract to persisted definitions, bound directory enumeration, reject malformed JSON and reject symbolic links/reparse points in definition, version, accounting and recursive-deletion paths.


- Use provider-specific database value access: SQLite values are materialised with GetValue because its reader does not support the SQL Server streaming GetChars/GetBytes path. Apply the result-character/Base64 budget immediately after materialisation; retain bounded streaming for SQL Server.
- Cap template-format diagnostics at 2,000, reserve the final slot for a source-positioned TPL999 suppression marker, and avoid retaining all valid placeholder match positions for adversarial templates.


- Excel import must observe the HTTP request-aborted token throughout its own validation and traversal loops. ZIP expansion checks cancellation at bounded 64 KB read intervals. ExcelDataReader's synchronous read call cannot be interrupted mid-call, so check immediately before and after each call and never translate request cancellation into an invalid-workbook response.


- The confirmed single-label test-print action is not a printer administration interface. Reject all control-prefix commands and explicitly deny persistent-storage, object deletion, memory initialisation, configuration update, reset/cancel/pause/start and diagnostic-label commands. Apply the check to parsed tokens so command-like field payload text remains harmless.


- Template substitution, batch generation and local rendering observe request cancellation between variable entries, placeholder matches, rows and labels. Pass the same token through nested render calls and rethrow request-abort cancellation at HTTP boundaries. Synchronous tokenizer/analyzer/image-draw operations are not interruptible mid-call; check immediately before and after them.


- Propagate request-aborted cancellation through ZPL parsing/inspection, template-variable analysis and validation, local preview label counting and barcode proof-reading. Add cancellation checks to long field-data and binary graphic scans, analyzer loops, comparison loops and result materialisation. Keep synchronous third-party parser/decoder calls bracketed by cancellation checks rather than claiming they are interruptible.


- Extend request cancellation through the read-only SQL lexer and database query pipeline: comments, quoted values/identifiers, parameter validation/binding, row/column traversal and provider-specific materialisation. Preserve async provider cancellation and bracket synchronous reader calls with checks.


- Validate barcode image Base64 canonically before allocation, check cancellation during long encoded scans, zero decoded image bytes after use, and preflight PNG/JPEG signatures before invoking the image codec. Keep rotation and supported-DPI compatibility tests as regression gates; do not infer physical print quality from a digital scan.


- Keep ZplStuff bound to loopback at the socket configuration layer as well as the request middleware. Reject wildcard, non-loopback, ambiguous URL and port-only Kestrel binding configuration during startup. Do not add a remote-hosting mode until authentication, authorization and HTTPS deployment requirements are implemented and validated.


- Template substitution must account for ZPL's mutable command and control prefixes. Reject active prefix characters in every formatted value at the placeholder's actual position; do not assume `^` and `~` remain active after `^CC`/`^CT`. Reject placeholders that attempt to supply the prefix parameter itself. Keep the printer test-print command denylist as independent defence in depth.


- Treat package IDs, resolved versions and package-cache entries from NuGet lock/cache state as untrusted during licence auditing and publish-time notice collection. Validate path segments, reject links/reparse points and fail closed on special filesystem entries; a malicious lock file or package-cache symlink must not redirect file reads into unrelated local data.


- Bound package-cache licence collection independently of NuGet archive limits: iterative traversal, 50,000 entries, 64 directory levels, 5 MB per licence/notice file and 50 MB aggregate licence/notice bytes. Reject oversized package metadata before copying it into publish output.


- Licence audit and publish tooling must not trust package cache path metadata between enumeration and file read. Use bounded descriptor-based reads with identity/snapshot verification. Generate licence notices into a staging directory and replace the published bundle only after every package succeeds, preserving the previous complete bundle on failure. Escape package-controlled values before writing Markdown.


- Repository-wide licence audit traversal is iterative and bounded (100,000 entries/64 levels), skips links, and bounds project/lock metadata reads. Validate lock JSON object shapes before processing package data.


- Treat NuGet nuspec SPDX expressions as untrusted compliance input: parse the complete expression with strict AND/OR precedence and balanced parentheses, allow only explicitly reviewed identifiers, and fail closed on unsupported WITH exceptions. Bound expression length and nesting to prevent parser abuse.

## 2026-12-05 — Replace ImageSharp-bearing local renderer

- Decision: replace the direct `BinaryKits.Zpl.Viewer` dependency with `Bitbeans.Zpl.Viewer` 1.1.0, an MIT-licensed SkiaSharp/HarfBuzz renderer whose published package dependency list contains no SixLabors.ImageSharp. Keep Labelary as a separate, explicitly selected remote-verification path.
- Remove the ImageSharp central transitive pin and remove the special-case ImageSharp licence grant from both licence-audit scripts. The audit must now fail closed if ImageSharp appears in any restored package graph.
- Adapt the local rendering boundary to the new `ZplAnalyzer`/`ZplElementDrawer` API. Preserve the existing request limits, PNG output contract, white background, and explicit native font-manager lifetime.
- Compatibility decision: the new upstream analyzer splits command streams before parsing field data. Before handing it ZPL, the adapter uses the existing tokenizer's field boundaries and active `^CC`/`^CT` prefixes to add a field-local `^FH` encoding for literal command/control-prefix characters in `^FD` and `^FV`. The indicator itself is escaped. This preserves the original field text and is covered by byte-for-byte comparison against explicit `^FH` input. Existing `^FH` indicators and valid escapes are reused rather than overwritten; raw literal indicator characters are escaped. If a non-byte command/control prefix appears in field data, or an active prefix collides with a required hexadecimal digit, the adapter rejects the render because `^FH` cannot represent that input safely. Unterminated field/comment payloads containing active prefixes are also rejected before upstream analysis.
- Known limitations are explicit: the upstream renderer documents binary `^GF` format B as unsupported and does not implement downloaded font commands; the adapter also rejects B/C raw-binary `^GF` payloads before the upstream parser can split them as commands. Font appearance depends on installed typefaces. Do not claim full ZPL II emulation or printer-identical output.
- Comment compatibility: active command/control-prefix characters in `^FX` comment payloads are replaced with spaces before upstream analysis. Comments are not rendered, and this prevents comment text from being misread as executable label/field commands.
- Linux native rendering requires `SkiaSharp.NativeAssets.Linux`, system fontconfig and usable fonts. Document these host prerequisites.
- Verification gate: the migration is source-complete but not runtime-verified. The next Windows run must regenerate and commit all package lock files, confirm ImageSharp and BinaryKits.Zpl.Label are absent from the full graph, pass the strict licence audit, compile, run all tests/coverage and exercise representative golden images and barcode proof-reading. Do not declare commercial clearance before these gates pass.

- Text fidelity: the upstream `DrawerOptions` defaults to replacing hyphens with en dashes. ZplStuff explicitly disables both hyphen-to-en-dash and underscore-to-en-space substitutions so literal field text is not rewritten during local preview.


## 2026-12-05 — Do not infer transitive SqlClient licences from the parent package

- The latest developer run `20261205-111321-230` reached restore and the strict package audit. Browser checks passed, Node security/package tests passed 30/30, and coverage-directory regression passed 1/1. Restore completed. The audit stopped before .NET build/xUnit and reported three packages with no SPDX expression.
- Reviewed the resolved lock graph. `Microsoft.Data.SqlClient 6.1.8` is MIT, but it brings `Microsoft.Data.SqlClient.SNI.runtime 6.0.3`. The official `dotnet/SqlClient/NOTICE.txt` explicitly supplies Microsoft .NET Library License terms for SNI runtime. These terms permit object-code redistribution only with additional requirements, including end-user terms at least as protective and an indemnity to Microsoft. This conflicts with ZplStuff's existing policy against restrictive EULAs; do not treat the parent SqlClient MIT licence as covering SNI.
- The same graph resolves `Microsoft.Identity.Client.NativeInterop 0.20.6` through `Microsoft.Identity.Client.Broker`. Its nuspec has no SPDX expression. Keep it blocked until the package-local licence/notice is inspected; do not infer its licence from Microsoft.Identity.Client.
- `xunit.abstractions 2.0.3` is test-only and has no SPDX expression. NuGet's License Info points to the xUnit upstream licence file, which states Apache-2.0 generally and identifies imported .NET Foundation code under MIT. A future manual-review entry must pin the exact package version and lock content hash; do not add a broad package-ID exception.
- Decision: retain the fail-closed audit. Do not whitelist the Microsoft packages or downgrade the EULA to MIT. Replace the SQL Server provider dependency path with a commercially acceptable implementation before release, while preserving parameterised read-only queries and bounded result handling. Evaluate the provider/driver distribution boundary before selecting ODBC or another implementation.
- Evidence: official SqlClient notice at https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt; official SqlClient MIT licence at https://github.com/dotnet/SqlClient/blob/main/LICENSE; NuGet xunit.abstractions 2.0.3 License Info at https://www.nuget.org/packages/xunit.abstractions/2.0.3.
- Documentation commit: `195328055cddaf97d00b19e7e8df5750df4aaecb`. No licence exception or .NET test pass is claimed.


## 2026-12-05 — Accept Microsoft's component licence terms

- Owner rule: Microsoft components are acceptable for ZplStuff under Microsoft's applicable licence terms. The project must comply with those terms; it must not reject a Microsoft component merely because its terms are not MIT/Apache or because NuGet omits an SPDX expression.
- Keep `Microsoft.Data.SqlClient` as the SQL Server provider. Its `Microsoft.Data.SqlClient.SNI.runtime 6.0.3` dependency is covered by the Microsoft .NET Library License in the official SqlClient NOTICE. Accept the object-code application redistribution route and satisfy the conditions, including downstream terms at least as protective, preservation of notices, and the stated indemnity. Do not switch to ODBC or reduce SQL Server availability to avoid these terms.
- Treat `Microsoft.Identity.Client.NativeInterop 0.20.6` as a Microsoft component (NuGet owners: Microsoft and AzureAD). Retain its own package licence/notice and terms. Record the exact package version and lock content hash in the licence audit's Microsoft manual-review mechanism; do not infer its terms from the parent package.
- Keep non-Microsoft dependencies subject to the existing commercial suitability rule. In particular, review `xunit.abstractions 2.0.3` separately using its exact upstream licence and lock content hash.
- The licence audit must distinguish accepted Microsoft terms from unresolved third-party licence metadata. A missing SPDX expression is a review trigger, not automatic evidence that a Microsoft component is unsuitable.
- Evidence: https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt ; https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop/0.20.6 ; https://www.nuget.org/packages/xunit.abstractions/2.0.3.


## 2026-12-05 — Keep native SQL Server connectivity without bundling non-redistributable broker assets

- Keep Microsoft's native ADO.NET provider; do not switch to ODBC or require users to install a separate SQL Server driver.
- Upgrade `Microsoft.Data.SqlClient` to 7.1.2. Microsoft documents 7.0+ as moving Entra authentication to the optional `Microsoft.Data.SqlClient.Extensions.Azure` package; the core package no longer depends on Azure.Identity/MSAL broker packages.
- Do not include `Microsoft.Data.SqlClient.Extensions.Azure` in the distributable build until its broker dependency can be redistributed lawfully. The package-specific Microsoft Software License Terms for `Microsoft.Identity.Client.NativeInterop 0.20.6` prohibit sharing, publishing or distributing that software. Comply by not bundling it; do not override or ignore the terms.
- At the time of this decision, SQL Server support remained available through SQL login and Windows integrated security, while Entra token authentication was not yet enabled. This Entra status was superseded by the later broker-free token callback decision below.
- Accept Microsoft's .NET Library License for the SqlClient SNI runtime and comply with its application object-code redistribution conditions, including downstream terms and indemnity. Preserve Microsoft's upstream notices in published output.
- Evidence: Microsoft SqlClient 7.1.2 release and migration notes (https://learn.microsoft.com/sql/connect/ado-net/microsoft-data-sql-client-release-notes); Microsoft SqlClient 7.1.2 package dependencies (https://www.nuget.org/packages/Microsoft.Data.SqlClient/7.1.2); NativeInterop package terms (https://www.nuget.org/packages/Microsoft.Identity.Client.NativeInterop/0.20.6/License).


## 2026-12-05 — Preserve non-interactive Entra authentication without the broker package

- Do not include `Microsoft.Data.SqlClient.Extensions.Azure` because its broker dependency includes `Microsoft.Identity.Client.NativeInterop`, whose Microsoft terms prohibit redistribution.
- Preserve non-interactive Microsoft Entra SQL authentication through the core SqlClient `AccessTokenCallback` API and direct `Azure.Identity 1.21.0` dependency. The callback acquires a token and expiration for the requested SQL resource, then disposes its credential after acquisition; SqlClient owns the token for the active connection. SQL connection pooling remains disabled.
- Support `Active Directory Default`, `Active Directory Managed Identity`, `Active Directory Workload Identity` and `Active Directory Service Principal`. The service-principal path reads client ID/secret from the encrypted connection profile and tenant from the authentication authority or `AZURE_TENANT_ID`.
- Do not claim support for interactive, device-code or Entra integrated modes; those need additional user-facing flows/provider behavior. Windows integrated SQL authentication remains distinct and supported.
- Microsoft documents that applications supplying their own `AccessTokenCallback` do not need the Azure extension, and provides the same Azure.Identity token callback pattern: https://learn.microsoft.com/en-us/sql/connect/ado-net/sql/azure-active-directory-authentication.


## 2026-12-05 — Complete broker-free Entra token callback and secure authority selection

- The core SqlClient 7.1.2 provider's `AccessTokenCallback` is now implemented with direct `Azure.Identity 1.21.0`; no `Microsoft.Data.SqlClient.Extensions.Azure`, `Azure.Identity.Broker`, `Microsoft.Identity.Client.Broker` or `Microsoft.Identity.Client.NativeInterop` package is referenced.
- Supported non-interactive modes: DefaultAzureCredential chain, system/user-assigned managed identity, workload identity, and service principal with client secret. Interactive, device-code, and Entra integrated modes remain unsupported; Windows integrated SQL authentication is separate and remains supported.
- The callback converts the requested SQL resource to the Azure `/.default` scope, passes the request cancellation token, returns the token expiry, and disposes the credential after token acquisition. SQL connection pooling remains disabled so the callback/credential does not outlive the query connection.
- Authority host is selected only from the server's `AZURE_AUTHORITY_HOST` setting (or public cloud default), never from a profile connection string. The configured value must be an HTTPS root without user info, nonstandard port, path, query or fragment. Tenant selection for service principal comes from the authority path or `AZURE_TENANT_ID`.
- Workload identity reads `AZURE_TENANT_ID`, `AZURE_CLIENT_ID` (or the profile's User ID override), and `AZURE_FEDERATED_TOKEN_FILE`.
- Tests cover callback installation, SQL login preservation, supported credential mappings, scope construction, unsupported modes, and authority-host validation. They are committed but await the Windows verification run.
- Microsoft documentation confirms the core provider supports a custom AccessTokenCallback without the Azure extension: https://learn.microsoft.com/en-us/sql/connect/ado-net/sql/azure-active-directory-authentication.


## 2026-12-05 — Verify package integrity in audit and publish paths

- Every resolved NuGet package must have a valid SHA-512 content hash in its lock file, and the global package cache's .nupkg.sha512 file must match it before the package's licence files are trusted.
- Apply the same check in both the strict licence audit and the publish-time notice collector. The collector remains independently safe when invoked without the audit.
- A third-party manual review's content hash must additionally match the lock file. Microsoft terms reviews remain exact package/version reviews, while package integrity is checked independently for all publishers.
- Conflicting lock-file hashes for the same package/version are rejected. Do not weaken this check to accommodate a stale or partially restored cache; run NuGet restore to regenerate the cache/lock graph.


## 2026-12-05 — Compare NuGet lock hashes with package content metadata

- Latest Windows run `20261205-121819-470` tested the preceding fixture correction. Browser checks passed (6 modules), launcher checks passed (11 assertions), and Node suites passed: package-path/security 30/30, licence audit 7/7, notice collection 3/3, SQL lock verifier 4/4, coverage-directory 1/1. NuGet restore completed and the refreshed SQL Server lock-graph verifier passed; Broker, NativeInterop and the optional SqlClient Azure extension were absent. The licence audit then stopped with SHA-512 mismatch reports for 58 packages. No .NET build, xUnit or Cobertura coverage ran.
- Root cause: the audit and notice collector compared `packages.lock.json` `contentHash` against the legacy `.nupkg.sha512` archive hash. NuGet documents that this archive hash can differ for signed/re-signed packages; the lock-file content hash is stored in the global package's `.nupkg.metadata` JSON `contentHash`. The prior check was comparing two different hash definitions, not demonstrating 58 corrupt packages. Evidence: NuGet's metadata design and Microsoft Learn's global-packages documentation.
- Added one bounded, regular-file-only reader for `.nupkg.metadata`, requiring metadata version 2 and a canonical SHA-512 Base64 content hash. Both the strict audit and publish-time notice collector now compare that value with the lock file. They retain fail-closed behavior for missing, malformed, linked, oversized or mismatched metadata; they no longer treat the legacy archive hash as the lock content hash.
- Updated both audit and notice-collector fixtures to provide NuGet metadata and deliberately provide a different archive `.nupkg.sha512` value. This proves that the audit follows NuGet's content-hash definition rather than rejecting signed-package archive hashes. Updated the package-path manifest fixture accordingly.
- Implementation commits: `f81c089f2adcbd7efd78d6f521eb5508d0d46693` (shared metadata reader), `566f847d1c869544ba35503284f8eb17540bd746` (strict audit), `e6c86f6ffb744b1bbd3e03235165f295ee64be08` (notice collector). Regression fixture commits: `5081ce71f1a9ec7719b01d7911fe5cba5387f9f5`, `fbb106bb6d4e8fa39d1f987ffc3acc93691e1aba`, `b4637992035a36a20c03f0b17c3adcd412dfc54c`, `3823f262610262bbf768f423f09204e6cc37efdc`, `a1843de12937abd08a6d387b8a50a97654e9944c`.
- These changes are source-reviewed only; Node execution remains pending. No build/test pass is claimed. Next Windows verification should establish whether the strict audit and notice collection now pass; only then proceed to .NET build, xUnit, coverage, renderer and barcode checks. Do not rerun old commits or repeat a run without a new code change. Continue on main; no workflows.


- NuGet lock-file `contentHash` must be compared with the `.nupkg.metadata` contentHash, not the legacy `.nupkg.sha512` archive hash. Signed/re-signed package archives can have a different archive hash while retaining the same package content hash.
- Runtime notice collection must preserve package-supplied licence/notice files where present. When a package declares an approved SPDX expression but omits a package-local licence file, generate the canonical SPDX text from the repository's vendored SPDX list copy and retain package attribution metadata from the nuspec. Preserve any package-provided NOTICE files.
- Microsoft SNI runtime terms are represented by the vendored upstream SqlClient NOTICE and may be applied only to the exact reviewed package/version/publisher. Do not bundle Microsoft.Identity.Client.NativeInterop; its package terms prohibit redistribution.
- A successful SPDX audit does not mean the notice bundle, .NET build, xUnit, coverage or renderer are verified. Keep each gate separately evidenced. If package validation itself fails again after the content-hash correction, remove the redundant package-validation stage from the next developer run rather than repeatedly stopping before .NET tests; do not relax actual licence restrictions.

- When generating an MIT licence text from a verified SPDX expression, replace the SPDX copyright placeholder only with the package's explicit nuspec `copyright` metadata. Do not infer copyright holders from the NuGet `authors` field; preserve authors separately as attribution metadata. If copyright metadata is absent, leave that fact visible for manual release review.


- In private template-rendering helpers, exception parameter names must still identify the corresponding public API argument where that is the actionable caller input. Use the public argument name explicitly when the private helper does not have that identifier in scope; do not use an out-of-scope `nameof` expression.

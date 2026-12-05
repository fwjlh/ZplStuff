# Session log

## 2026-11-27 — Initial repository implementation

- Verified GitHub account `fwjlh`, repository `fwjlh/ZplStuff`, push permission and `main` branch.
- Added .NET 10 solution with Web, Core and Core.Tests projects.
- Added split editor/preview UI, dimensions/DPI controls, local file open/save, sample ZPL and health endpoint.
- Added pure ZPL format inspector and xUnit tests for null input, valid format and missing boundaries.
- Browser preview supports a narrow subset of field origin, font, text and graphic boxes. It is not a full interpreter; barcode rendering is not implemented.
- Build/tests: NOT RUN here. Run `dotnet restore`, `dotnet build --no-restore`, and `dotnet test` with .NET 10 SDK.
- Next: verify build/tests, then integrate a real local renderer and golden fixtures.
## Follow-up — GitHub push and static review

- Pushed the initial 16-file implementation directly to `main` using a single tree/commit update.
- Follow-up fixes: explicit xUnit namespace import and corrected the test project's Debug solution mapping.
- Verified the `main` tree contains the solution, three projects, browser assets, sample, docs and activity records.
- Build/tests remain NOT RUN because this session has no .NET SDK/runtime. No CI workflow was added.
- Latest commit at log update: `d93555e7e189389a11b04162c2a8dc3c1c745446`.
- Next: obtain actual .NET build/test results, then implement a real renderer adapter; the current preview remains intentionally approximate.

## Local rendering integration — 2026-11-27

- Added BinaryKits.Zpl.Viewer 1.3.1 as the local ZPL rendering engine. Upstream documentation shows a ZPL analyzer and Skia-based drawer that produce PNG output locally, with barcode and QR command analyzers.
- Added a local-only render endpoint with source-size, physical-size and pixel-area limits, DPI-to-dots-per-millimetre conversion, and warnings/unsupported-command reporting.
- Updated the editor to request local PNG previews and cancel stale render requests. Multi-label input is counted; the first label is displayed for now.
- Build/tests remain NOT RUN because this execution environment has no .NET SDK. Restore and real rendering must be verified on .NET 10 before calling this milestone validated.

## Follow-up engineering — 2026-11-27

- Integrated BinaryKits.Zpl.Viewer 1.3.1 in the ASP.NET Core app and replaced the placeholder browser renderer with local PNG rendering.
- Added bounded render validation, DPI/unit conversion, warnings/unknown-command reporting and a multi-label count (first image shown in the current UI).
- Added renderer tests for empty/oversized source, invalid dimensions, unsupported DPI, pixel-area limits and a real PNG smoke test.
- Added Web.Tests to the solution, `.gitignore`, and `docs/RENDERING.md`; updated README and roadmap.
- Build/test commands are documented but have NOT been executed in this environment. The PNG smoke test is present but unverified until run with .NET 10 and the package's native graphics dependencies.
- Latest code commit before this log update: `a604ed758e39e01245bd078892566a5428e48834`.
- Next: run `dotnet restore`, `dotnet build`, `dotnet test`; fix all failures; then add golden image fixtures and improve multi-label navigation.

## Labelary verification — 2026-11-27

- Added an explicit **Verify with Labelary** button and separate `/api/verification/labelary` endpoint. Live preview never calls this endpoint.
- Implemented the documented Labelary POST flow using raw ZPL, PNG response and the correct 8/12/24 dots-per-millimetre mapping for 203/300/600 DPI.
- Added a 30-second timeout, input bounds, response MIME validation and a 20 MB streaming response cap. Remote response bodies are not written to logs.
- Added HTTP-client tests using a stub handler for request path, raw ZPL body, content type, returned PNG and multi-label count, plus invalid-height rejection. Tests are present but NOT RUN.
- Official API reference: https://labelary.com/service.html. Remote verification transmits the current label to Labelary only after the user presses the button.

## Verification hardening and dependency attribution — 2026-11-27

- Added explicit Labelary UI action and comparison image, with stale requests cancelled when the source or settings change.
- Added mock HTTP tests for the documented POST path/body, PNG response and label count, plus rejection of Labelary-out-of-range dimensions.
- Capped remote response streaming at 20 MB, validated PNG content type, applied a 30-second timeout, and avoided writing remote response bodies or exception details to logs.
- Tightened local rendering to 12 million pixels and documented the limit.
- Added `.gitignore`, renderer architecture documentation and third-party notices.
- Latest code/document commit before this log update: `47db3a752acc9557ad0f73bb427a562dbd1ec158`.
- Validation status remains unchanged: no .NET SDK in this environment, so restore/build/tests have NOT been run. This must be the next verification gate before adding further functionality.

## Template data and resource limits — 2026-11-27

- Added a pure Core template substitution service for `{{Variable}}` placeholders. Variable matching is case-insensitive; missing placeholders remain visible and are reported; unused supplied variables are reported; invalid placeholder syntax is left untouched.
- Added 8 focused template tests covering substitution, case-insensitivity, missing/duplicate placeholders, unused variables, null values, invalid syntax and input limits. Tests are written but NOT RUN.
- Added `POST /api/templates/preview`, which substitutes JSON string values and passes the result to the local renderer. The browser now has a collapsible JSON sample-data editor and a **Preview with data** action.
- Aligned width/height UI ranges with server-side limits.
- Hardened local preview to cap total image area across all labels and reject more than 20 labels per request. Added tests for both limits.
- Verified the BinaryKits.Zpl.Viewer API signature against its upstream source: `ZplElementDrawer.Draw(elements, widthMm, heightMm, dpmm)` matches the adapter; package targets net8.0 and is compatible with net10.0. The package README documents its supported element families and local rendering.
- Runtime build/tests remain NOT RUN because `dotnet` is unavailable in this environment. Node.js 22 is available, but browser interaction tests have not yet been run.
- Next: add multi-label navigation, then persisted template definitions and batch generation; still do not start SQL/Excel until the template contract is stable.

## Multi-label navigation and batch generation — 2026-11-27

- Added Previous/Next controls to browse every locally rendered label in multi-format ZPL input and template previews.
- Added bounded batch substitution in Core: up to 500 rows, 5 MB combined ZPL output, per-row missing/unused variable diagnostics.
- Added unit tests for multi-row output, row diagnostics, empty batches and both limits. Tests are written but NOT RUN.
- Added `POST /api/templates/batch` and a UI action that downloads `label-batch.zpl` from a JSON array of records.
- Fixed the browser action wiring for JSON template preview and added a separate batch action. Verified the committed JavaScript source by static inspection only; Node syntax check was not run because the container cannot access the GitHub source and no local checkout is mounted.
- Added a 20-label cap and 12-million-total-pixel cap for each local preview request; test coverage added for both.
- Next: database query integration with parameterized, read-only execution, followed by XLSX/XLS import. Do not store credentials in templates or logs.

## Database query integration — 2026-11-27

- Added SQL Server (Microsoft.Data.SqlClient 6.1.8 LTS) and SQLite (Microsoft.Data.Sqlite 10.0.15) provider support.
- Added server-side named connection profiles from configuration; profile listing exposes only profile name/provider, never connection strings.
- Added SQL Server read-intent connections and forced SQLite read-only mode. SQL Server must use a database identity with SELECT-only permissions; ApplicationIntent=ReadOnly is not an authorization boundary.
- Added a conservative SQL lexical guard for one SELECT or CTE SELECT statement, rejecting DML/DDL, multiple statements, admin commands, external-query functions and common side-effect functions. Documented that this is defence in depth, not a full SQL parser.
- Added parameterized SQL values, validated parameter names, 30-second command timeout, 500-row cap, 5 MB result cap, duplicate-column rejection, invariant value formatting and Base64 binary values.
- Added `GET /api/data/profiles`, `POST /api/data/query`, and `POST /api/templates/from-database`; added browser UI to select configured profiles, write SQL/JSON parameters and download the generated label batch.
- Added SQLite integration tests for parameterized reads, missing profiles, rejected writes, row/result limits, null/binary values and invalid parameter names. Tests are written but NOT RUN.
- Verified Microsoft.Data.Sqlite does not support streaming GetChars/GetBytes; the service uses provider-supported GetValue for SQLite and checks the aggregate size after cell materialization. This limitation is documented. SQL Server uses bounded GetChars/GetBytes reads.
- Database credentials must be supplied through server-side configuration/environment. Encrypted saved profiles are still outstanding; do not store secrets in Git or browser local storage.
- Build/tests still NOT RUN: the execution container has no .NET SDK. No GitHub Actions workflows were added.
- Next: implement XLSX/XLS import with bounded row/column reading and test fixtures, then make saved template definitions/versioning. Before any hosted deployment, add authentication/authorization around database endpoints.

## XLS and XLSX import — 2026-11-27

- Added ExcelDataReader 3.9.0 and CodePages support for legacy XLS encodings.
- Added first-worksheet import for both legacy `.xls` and modern `.xlsx`; the UI loads workbook rows into the template data editor, where users can generate a ZPL batch.
- Added limits: 10 MB upload, 50 MB expanded XLSX ZIP, 1,000 ZIP entries, 100 columns, 500 non-empty rows, 5,000 physical rows, 32,000 characters per cell, 5 MB aggregate data and 11 MB HTTP request body.
- Added duplicate/blank header rejection, unnamed-column data rejection, empty-row skipping, invariant date/time/number formatting and Base64 binary values. Workbook is not persisted on the server; formula cached values are read, not recalculated.
- Added NPOI 2.8.1 as a test-only dependency to create actual XLS and XLSX fixtures. Added tests for both formats, duplicate and blank headers, unnamed data columns, row and upload limits, and unsupported extensions. Tests are written but NOT RUN.
- Added `POST /api/data/excel`, browser file upload, Excel guide and dependency attribution.
- Added request body and multipart limits at Kestrel/FormOptions. No macros or password-protected workbooks are supported.
- Build/test still NOT RUN because no .NET SDK is installed in the execution container. No workflow was added.
- Next: persistent template definitions/version history, then printer profiles/test-print safety and packaging. Add authentication before exposing this web app outside localhost.

## Saved template definitions and version history — 2026-11-27

- Added local template persistence under `App_Data/Templates` by default; configurable with `ZplStuff__DataDirectory`.
- Saved definitions include name, ZPL, width, height, DPI and sample variables. Browser controls now create a new template, save a new version, load a definition and restore a historical version.
- Every save creates a version snapshot and atomically replaces the current JSON definition. IDs are GUIDs validated before they are used in file paths.
- Added limits for 500 templates, 1,000 versions per template, 1 MB ZPL, 500 sample values and 1 MB combined sample text. Variable identifiers match the supported placeholder syntax.
- Added `GET/POST /api/templates`, load/list-version endpoints and restore endpoint.
- Added tests for disk persistence across store instances, version snapshots, historical restore, invalid IDs, DPI, sample-count and variable-name validation. Tests are written but NOT RUN.
- Added `App_Data/` to `.gitignore` so runtime template data cannot be accidentally committed. Added template storage/version guide.
- Saved sample values are plain JSON on local disk, not encrypted. They must not contain passwords or sensitive customer data. The template API is local-only until authentication/authorization is added.
- .NET restore/build/tests remain NOT RUN because the execution container does not have the .NET SDK. Browser UI interactions are not runtime-verified.
- Next: review all project/package/API code for compile/runtime risks, then printer profiles and confirmed test printing. Authentication is required before network-hosted use.

## Follow-up audit and Excel parser hardening — 2026-11-27

- Reviewed the ExcelDataReader 3.9.0 source API at tag `v3.9.0`; confirmed `SinglePassMode`, `LeaveOpen` and `FallbackEncoding` are available. Enabled single-pass mode so the library does not pre-scan all worksheet rows before our 5,000 physical-row limit is applied.
- Added dynamic field-count checks to reject data outside named headers and columns beyond 100.
- Rechecked template persistence paths: GUID-only IDs, per-template version folders, atomic JSON file replacement, and runtime App_Data ignored by Git.
- Remaining validation caveat: no .NET SDK in the environment; compile and tests are still NOT RUN.

## Network printer test sending — 2026-11-27

- Added server-configured TCP printer profiles. Browser profile listing returns names only, not hostnames or IP addresses.
- Added raw UTF-8 ZPL TCP send with a five-second connection/write timeout.
- Test print requires explicit API confirmation, exactly one `^XA...` label and no `^PQ` or `^PQ1`; multi-label and higher print quantities are rejected.
- Added browser checkbox confirmation and a one-label send button. It refuses unresolved template placeholders.
- Added loopback TCP integration test to verify exact bytes sent, plus tests for confirmation, multi-label, print quantity and unknown profiles. Tests are written but NOT RUN.
- Documented that successful socket delivery does not prove the printer physically printed. USB and Windows spooler are not implemented.
- Build/tests remain NOT RUN; no .NET SDK available. Network printer test must be performed against an actual configured Zebra device before considering the feature hardware-validated.

## Rendering, upload and verification hardening — 2026-11-27

- Local renderer now rejects more than 20 `^XA` label starts before analysis and caps combined PNG bytes at 15 MB in addition to the 12-million-pixel limit.
- Labelary response validation now checks media type case-insensitively, PNG signature, content length and streaming response size; tests added for HTTP errors, invalid MIME/signature, oversized response and default label count.
- Excel upload now verifies the binary file signature matches the declared `.xls` or `.xlsx` extension, preventing renamed ZIP workbooks from bypassing XLSX archive limits.
- Excel parser uses the verified 3.9.0 `SinglePassMode` API; tests added for XLS/XLSX extension/signature mismatch.
- Database SQLite binary values were corrected to Base64 conversion; the existing integration test covers it.
- The Excel upload route explicitly disables antiforgery metadata because the endpoint is a read-only in-memory import and has no server-side state change; request and multipart limits remain 11 MB. Do not add state-changing behavior to this endpoint without enabling antiforgery.
- Build and tests remain NOT RUN; this container has no .NET SDK. No workflows are present in the repository.

## Browser module split and static checks — 2026-11-27

- Split the 24.6 KB browser script into four ES modules: editor/preview, templates/versioning, data sources (JSON/SQL/Excel), and printer test.
- Each module is below 9 KB, comfortably within the source-file size rule.
- Ran V8 syntax compilation against all four committed JavaScript modules after removing only their import/export declarations; all four parsed successfully.
- Checked every static `querySelector("#...")` reference against the HTML; no missing element IDs. Verified all four module script tags are present.
- Added Coverlet collector 10.1.1 to both test projects and documented line/branch coverage collection. Coverage has not been run.
- No .NET SDK is available, so C# build/tests and browser runtime tests remain NOT RUN.

## Portable launch and print/renderer safety follow-up — 2026-11-27

- Added a loopback-only launch profile at `http://127.0.0.1:5080` that opens the browser on `dotnet run`.
- Added cross-platform self-contained publish instructions for Windows x64, Linux x64 and macOS Apple Silicon. Actual publish output remains unverified.
- Refined printer quantity validation to reject missing, malformed, repeated and greater-than-one `^PQ` commands.
- Added printer tests for malformed/repeated quantity commands.
- Added Labelary tests for remote HTTP failures without body leakage, invalid MIME/signature, oversized responses and missing label-count headers.
- Updated test SDK to 18.12.0 and enabled Coverlet 10.1.1 in both test projects.
- Split JavaScript into four modules and checked syntax/imports/DOM selectors. All module syntax checks passed; no missing HTML IDs or exports were found.
- Build/test/coverage and real printer/hardware validation remain NOT RUN. No GitHub workflows were created.

## Template storage quota hardening — 2026-11-27

- Reduced template history to 100 versions per definition and added a 500 MB total storage quota across the template data directory.
- Save projects the JSON snapshot/current-file size before writing and rejects a save that would exceed the quota.
- Added a 100-version boundary test. Test is written but NOT RUN.

## Template substitution memory bounds — 2026-11-27

- Reworked placeholder substitution to append bounded spans rather than use an unbounded regex replacement result.
- Added identifier validation, case-insensitive duplicate detection, 1 MB combined variable data cap and 5 MB substituted output cap.
- Added tests for invalid/duplicate identifiers, variable-data cap and repeated-placeholder output expansion.
- Tests remain NOT RUN pending a .NET 10 SDK environment.

## Data result and template validation audit — 2026-11-27

- Added a 100-column limit to database query results and a corresponding test.
- Tightened Excel headers to require identifiers that can be used directly as ZPL placeholders; database queries should alias column names such as `Order ID` to `OrderId`.
- Fixed XLSX stream positioning after signature inspection so ZIP expansion checks start at byte zero.
- Corrected SQLite binary result formatting to Base64 and added coverage tests for duplicate SQL result columns, profile filtering and parameter/query/column limits.
- No build or tests run; all new tests remain unverified until executed with .NET 10.

## Encrypted database profile manager — 2026-11-27

- Added a local encrypted profile vault for SQL Server and SQLite connection strings. AES-256-GCM with a random nonce/tag; PBKDF2-HMAC-SHA256 (600,000 iterations) derives the key from a user master password and random salt.
- The master password is never persisted. The app must be unlocked after restart; Lock clears the in-memory profile list and zeroes the derived key.
- Encrypted store is under `App_Data/Connections/profiles.json`, shares the configurable data directory, is ignored by Git and capped at 1 MB/50 profiles.
- Added browser controls to create/unlock/lock the vault, confirm first-time password, save/update encrypted SQL Server/SQLite profiles, test a selected connection with `SELECT 1`, and delete encrypted profiles. Connection strings are never returned to the browser.
- Environment-based profiles remain supported for managed/development deployments; encrypted profiles override same-name environment profiles while unlocked.
- Added tests for encryption at rest, lock/reload, wrong passwords, invalid providers, locked writes, deletion and profile-count limits; added integration tests for encrypted-profile connection testing.
- Rewrote `Program.cs` to ensure all profile routes and the DI registration are present. Static review caught that earlier incremental edits had not persisted into the current file; this is now corrected in one complete update.
- Browser modules rechecked with V8 syntax compilation; import/export and DOM ID checks pass. C# build/tests remain NOT RUN because the environment has no .NET SDK.
- Security limitation: unauthenticated APIs remain loopback-only. Master password and connection strings travel over localhost HTTP; do not expose the app to a network until authentication/TLS are implemented.

## Endpoint modularization and final static review — 2026-11-27

- Split the 408-line application bootstrap into four endpoint modules: templates, database/Excel, printer, and rendering/Labelary. `Program.cs` is now a 32-line composition root with dependency registration and endpoint mapping.
- Added explicit ASP.NET Core imports to endpoint modules and ensured the encrypted profile store is factory-registered so dependency injection disposes it and zeroes its derived key on shutdown.
- Added profile-store tests for case-insensitive updates, invalid names, 4 KB connection-string limit, unknown deletion, encrypted payload tampering and the 50-profile cap.
- Added database query tests for encrypted profile precedence, connection testing, invalid profile names, 100-column/100-parameter/query-size limits and duplicate result columns.
- Refined Labelary's label-count header handling; invalid/non-positive counts default to one.
- Static JavaScript checks: all four ES modules compile in V8 after import/export stripping; all imported app exports resolve; all `querySelector` IDs exist in HTML; all four module script tags exist. CSS brace counts balance.
- Source file review: all inspected C# files remain below 25 KB; the largest core application source is below 15 KB. No GitHub workflows were added.
- .NET restore/build/test/coverage are still NOT RUN because this environment has no .NET SDK. Hardware printer testing and actual Windows/Linux/macOS publish validation also remain outstanding.

## Build configuration and endpoint boundaries — 2026-11-27

- Added `global.json` to require the .NET 10 SDK line (10.0.100 minimum, latest feature-band roll-forward).
- Extracted all HTTP routes from `Program.cs` into four focused endpoint modules. The application bootstrap is now a small composition root; database, template, printer and rendering routes are separately maintained.
- Explicit ASP.NET Core imports were added to endpoint modules to avoid relying on implicit namespace imports for route result types.
- All changes continue to commit directly to `main`; no CI/workflow files have been created.

## Security guide and portable template files — 2026-11-27

- Added `docs/SECURITY.md` covering loopback-only operation, encrypted database profiles, read-only SQL, external Labelary transfer, physical test printing, local file handling and logging restrictions.
- Linked security guidance from README and added it to the project working instructions.
- Added portable template JSON export and import. Export captures current editor content, label dimensions, DPI and sample values; import creates a new template rather than overwriting an existing ID.
- Added a 3 MB import file cap and documented the import/export workflow. Updated README feature summary.
- .NET restore/build/test/coverage remain unexecuted; static browser module checks will be rerun after this UI change.

## Browser-managed printer profiles — 2026-11-27

- Added persistent printer profile storage under `App_Data/Printers/profiles.json`, with atomic writes, a 50-profile limit, 1 MB file cap, validated names/hosts/ports and case-insensitive updates/deletes.
- Printer service now merges saved profiles with environment-configured profiles; saved profiles override matching environment names. Test-print requests still accept only a profile name, not an arbitrary host.
- Added UI to create/update/delete printer profiles, select a profile, and send the existing explicitly confirmed one-label TCP test.
- Added printer profile store tests and a service integration test proving saved profiles can be used for test printing.
- Updated printer/security documentation, README and roadmap. Printer host/port data is plain local JSON (not a credential store); the database connection vault remains encrypted.

## Printer profile manager validation — 2026-11-27

- Rechecked all four browser modules after template and printer profile UI changes: V8 syntax compilation passes; app.js imports resolve; every referenced DOM ID exists; module script tags are present; CSS braces balance.
- Printer profiles are now persisted locally, merged with environment configuration, and surfaced to the UI with host/port fields. Saved profiles override matching environment profiles.
- Added tests for profile persistence, case-insensitive updates, invalid host/name/port, deletion, profile-count limits, saved-profile precedence and actual TCP test-send selection.
- No build or tests executed; C# validation remains pending .NET 10 SDK execution.

## Continued security and template correctness pass — 2026-11-27

- Added runtime loopback-only middleware. Requests are rejected unless the Host is localhost/loopback and the remote client address is loopback; this protects the unauthenticated local app if it is accidentally bound to a LAN interface.
- Added middleware tests for IPv4 loopback, IPv6 loopback, localhost, non-loopback client addresses and hostile Host headers.
- Corrected the template placeholder regex: the previous pattern used literal `s*` instead of whitespace matching and did not support the documented optional whitespace around variable names. The parser now explicitly matches escaped braces and optional whitespace.
- Added a regression test for `{{  OrderId  }}`.
- Corrected the template history limit error message from 1,000 to 100 versions.
- Build/test/coverage still NOT RUN because the environment does not have the .NET SDK. These changes require execution in a .NET 10 environment before they can be considered verified.

## Template lifecycle and printer profile hardening — 2026-11-27

- Added template deletion through the API and UI. Deletion removes the current definition and all version snapshots; the editor retains the source as an unsaved copy.
- Added tests for deleting current/version history and missing-template behaviour.
- Added persistent printer profile management (host/port/name), merge precedence over environment configuration, and local browser controls. Printer test requests still select only a configured profile name.
- Added tests for saved printer profile persistence, validation, case-insensitive update, deletion, limits, malformed/oversized profile files, precedence and TCP send selection.
- Updated deployment, printer, security and template documentation. Runtime App_Data paths are now documented for templates, encrypted database profiles and plain printer network profiles.
- Browser modules were rechecked after the UI changes: syntax/import/DOM checks passed and CSS braces balance.
- .NET build, tests and coverage remain unverified pending a .NET 10 SDK environment.

## Template variable catalogue and loopback hardening — 2026-11-27

- Added a reusable Core inspector that discovers valid ZPL placeholders, returns unique names in first-seen order and reports occurrence counts case-insensitively.
- Added `POST /api/templates/variables` and a **Detect variables** action. It preserves current sample values and adds empty values for newly detected placeholders; duplicate case-insensitive JSON keys are reported.
- Added Core tests for repeat counts, case handling, invalid syntax, empty input and the 1 MB source bound.
- Updated template guide, README and roadmap.
- Added loopback request enforcement and its tests. The middleware checks both Host and remote IP before static files or API endpoints are served.
- Fixed optional whitespace in placeholder substitution and corrected the saved-template version-limit message.
- All changes are committed directly to `main`; no workflows have been added.
- .NET restore/build/test/coverage remain NOT RUN because this environment has no .NET SDK. Static review is not a substitute for running the suite.

## Local verification scripts — 2026-11-27

- Added `scripts/verify.ps1` for Windows PowerShell and `scripts/verify.sh` for Linux/macOS. Both require .NET 10, restore, build, run all tests and collect Coverlet coverage.
- Documented the scripts in `docs/TESTING.md`. No CI workflow was created.
- Ran `bash -n` against the shell script contents; shell syntax is valid. PowerShell and .NET execution remain untested in this environment.

## Static browser integration check — 2026-11-27

- Re-fetched the four browser ES modules and HTML from the current `main` branch after adding variable detection.
- Checked all literal `querySelector("#…")` references against the HTML: 65 IDs present, zero missing selectors.
- Checked relative JavaScript imports against the committed module set: zero unresolved imports.
- Browser source sizes: app.js 7.2 KB, templates.js 15.1 KB, data-sources.js 13.0 KB, printers.js 6.0 KB; all below the 25 KB hard limit.
- Confirmed the four expected module script tags remain in the HTML.
- Found and corrected an incomplete prior security change: the Program registration and tests had been committed, but the middleware implementation file was absent. Added `LoopbackOnlyMiddleware.cs` in its own commit and confirmed the path now exists in the repository tree.
- These are static consistency checks only. They do not replace browser execution or .NET compilation/tests.

## Portable publish and desktop-style launchers — 2026-11-27

- Added PowerShell and Bash publish scripts for Windows x64, Linux x64 and macOS Apple Silicon. They create self-contained output folders under `artifacts/publish/<RID>` and include the launch scripts.
- Added a Windows double-click CMD launcher and PowerShell startup script. It binds to loopback, waits for the health endpoint, opens the browser and keeps the server process supervised.
- Added a Linux/macOS Bash launcher that checks health, opens the browser when a desktop opener is available, and stops the server on Ctrl+C.
- Updated deployment instructions to use folder publishing rather than single-file publishing, because static web assets and native rendering dependencies must remain available beside the application.
- Added `artifacts/` to `.gitignore`.
- Publish scripts and launchers are committed but NOT EXECUTED. This container has Node 22 and Git but no .NET SDK, and cannot resolve GitHub for cloning. Runtime packaging and native renderer behaviour remain unverified.

## Saved-template read limits — 2026-11-27

- Added a 3 MB per-file bound before reading/deserializing saved template JSON. This complements the existing 500 MB aggregate storage quota and protects against manually corrupted or replaced files.
- Added a regression test that creates an oversized on-disk definition and verifies it is rejected before JSON deserialization.
- The test is committed but NOT RUN; .NET SDK remains unavailable.

## Loopback boundary hardening — 2026-11-27

- Confirmed the app's loopback middleware is wired before static files and API routes. It checks both the Host header and remote client address.
- Changed the middleware to fail closed when the remote client address is unavailable; only verified loopback clients are allowed.
- Added a test for the missing-client-address case. This is defence in depth, not authentication; the app remains intended for a single trusted local user.

## Additional edge-case audit — 2026-11-27

- Added support for IPv4-mapped IPv6 loopback addresses in the runtime Host/client checks, covering dual-stack Kestrel behaviour. Added corresponding tests for mapped loopback Host and client addresses.
- Corrected a pre-existing test defect: the missing-template deletion test used a non-GUID ID even though the store correctly rejects malformed IDs. It now uses a valid but absent GUID and tests the intended not-found behaviour.
- Added a pre-deserialization 3 MB bound for persisted template JSON and a test for an oversized file.
- Added portable publish scripts and launchers for the three documented runtimes. The launchers and publish outputs are still unexecuted.

## Portable launchers and host boundary review — 2026-11-27

- Reviewed the existing self-contained publish scripts and Windows/Linux/macOS launchers. They publish to per-runtime folders, bind to `127.0.0.1:5080`, wait for `/health`, open a browser where supported and stop the process on launcher exit.
- Replaced the macOS/Linux launcher dependency on `seq` with a Bash arithmetic loop.
- Ran `bash -n` against `publish.sh`, `Start-ZplStuff.sh` and `verify.sh`; all passed shell syntax checks.
- Reviewed loopback middleware and made missing remote IP fail closed. Middleware tests cover loopback, non-loopback host/client and missing client address.
- Cross-platform publish execution and Windows PowerShell syntax remain unverified here; .NET SDK is not installed in this environment.

## Launcher script syntax verification — 2026-11-27

- Ran `bash -n` against the committed verification, publishing and Unix launch script contents; all three parsed successfully.
- Corrected the Unix launcher's missing-binary guidance to point to `scripts/publish.sh`.
- PowerShell scripts could not be syntax-checked because neither `pwsh` nor Windows PowerShell is installed in this container.
- .NET restore/build/test/coverage remain NOT RUN.

## Shared template parser and dual-stack boundary audit — 2026-11-27

- Centralized placeholder recognition in one generated-regex helper shared by template substitution and variable discovery. This prevents the two paths from drifting apart again.
- Ensured loopback checks explicitly normalize IPv4-mapped IPv6 addresses and fail closed when the remote address is absent. Tests now cover mapped IPv4 loopback clients and Host values, non-loopback clients, hostile Host headers and missing client addresses.
- Verified Bash syntax with `bash -n` for the verification, publish and Unix launch scripts. PowerShell syntax and .NET execution remain unavailable in this container.

## Dependency attribution audit — 2026-11-27

- Expanded third-party notices from the renderer alone to all direct runtime and test dependencies, including versions, declared licences and upstream repositories.
- Linked the notice inventory from the README.
- Dependency licence inventory is a documentation aid; preserve each package's own licence and notices in redistributed publish output.

## Read-only SQL parser edge coverage — 2026-11-27

- Added regression cases for semicolons and forbidden words inside string literals, bracketed identifiers, and trailing line/block comments after a single statement terminator.
- These tests validate the SQL lexical guard's handling of content that must not be mistaken for executable commands. They are committed but NOT RUN.

## Database query preview workflow — 2026-11-27

- Added a separate **Preview query results** action to the database panel. It runs the same parameterized, read-only query endpoint as batch generation and displays up to 20 sample rows in a bounded, scrollable text panel.
- Kept query preview separate from generation: users can inspect the result shape and sample values before producing a ZPL batch.
- Extracted shared browser-side request validation so preview and generation use identical profile and parameter handling.
- Disabled the preview action when no database profile is available.
- Updated database documentation and roadmap.
- Static integration check: all browser JavaScript ID selectors exist in the HTML; all relative module imports resolve; source files remain below 25 KB.
- Browser execution and .NET build/tests have not been run in this environment.

## Browser source verification added to developer checks — 2026-11-27

- Added `scripts/verify-browser.mjs`, a dependency-free Node.js validation tool. It checks every browser module for ES-module syntax, literal DOM selectors against HTML IDs, relative imports against available modules, HTML script references, and the 25 KB source limit.
- Integrated the browser checks into both PowerShell and Bash verification scripts when Node.js is installed. Verification clearly reports when Node.js is absent and skips only the browser checks; the .NET build/test steps remain mandatory.
- Verified that Node 22 accepts the stdin ES-module syntax-check invocation used by the script. The complete repository validation script has not yet been executed against a local checkout.

## Editor keyboard workflow — 2026-11-27

- Added Ctrl/Command+S to download the current source as `label.zpl`, Ctrl/Command+O to open a local ZPL/text file, and Ctrl/Command+Enter to request a fresh local preview.
- Displayed the shortcuts in the editor footer.
- The shortcut handlers prevent the browser's default save/open actions only for the supported editor commands.

## Template variable bound consistency — 2026-11-27

- Found a mismatch during review: variable discovery accepted unbounded placeholder names and more than 500 unique names, while substitution rejected names over 128 characters and more than 500 supplied values.
- Tightened the shared placeholder regex to the same 1–128 character identifier limit and added a 500-unique-variable guard to discovery.
- Added regression tests for 129-character placeholders and 501 unique placeholders; documented the limits.

## Repository source-size and integration audit — 2026-11-27

- Checked the Git tree metadata for all 57 source/script files (`.cs`, `.js`, `.mjs`, `.css`, `.html`, `.ps1`, `.sh`, `.cmd`): none exceed the 25 KB source-file hard limit. The largest is `templates.js` at approximately 15 KB.
- Rechecked browser HTML selectors, relative imports and script references after the database preview and keyboard shortcut changes: zero missing selectors, imports or script files.
- Confirmed the repository still contains no `.github/workflows/` files.
- Added regression tests for the 128-character placeholder limit and 500-variable maximum. These tests remain unexecuted until a .NET 10 SDK is available.

## Database-driven label preview — 2026-11-27

- Extended the query-preview workflow with **Preview first label**. After a successful read-only query, the first row is substituted into the current ZPL template and sent through the existing local renderer; the main preview pane shows the resulting PNG.
- The action uses the same dimensions and DPI as the main editor, surfaces missing/unused variable and renderer warnings, and remains disabled until query rows are available.
- Reloading database profiles clears cached preview rows so a stale row from a previous profile cannot be previewed accidentally.
- Updated database guide and roadmap. Endpoint contract verified against `TemplatePreviewRequest` and `POST /api/templates/preview`.

## Template preview error handling — 2026-11-27

- Added a safe 422 response for unexpected local renderer failures in the template-preview endpoint, matching the main preview endpoint. Logs record only the exception type, not label content.

## Renderer compatibility documentation — 2026-11-27

- Expanded the rendering guide with the upstream viewer's documented element coverage and the explicit limitation that downloaded font commands are unsupported. Host-installed fonts can render differently across Windows, Linux and macOS; local rendering is an aid, not proof of printer-identical output.

## Local renderer regression fixture — 2026-11-27

- Added a renderer regression test that feeds two complete ZPL formats in one request and verifies that both PNG images are returned with valid PNG signatures.
- Kept the test focused on the stable multi-label contract rather than asserting warning text from the third-party analyzer for malformed input.
- Test is committed but not run because .NET 10 SDK is unavailable in this environment.

## ZPL template value injection protection — 2026-11-27

- Security review found that placeholder substitution inserted database, Excel and sample values verbatim into ZPL. A value containing `^FS^XZ` or a tilde command introducer could alter the label program rather than remain ordinary data.
- The shared core renderer now rejects either ZPL command introducer in substituted values. This protects manual sample data and both imported data paths consistently before rendering or batch output.
- Added tests for caret/tilde command injection attempts and for ordinary punctuation remaining supported.
- Documented the restriction in template and security guides and recorded it as an engineering decision.
- .NET tests have not been executed here; the change is committed for the next SDK-enabled verification run.

## Follow-up hardening and limit reconciliation — 2026-11-27

- Applied the ZPL control-character restriction at both shared substitution and saved-template validation boundaries. Invalid sample values are now rejected when saved rather than allowing a template that cannot subsequently be previewed.
- Added persistence-layer regression cases for caret and tilde values.
- Adjusted the main local-render endpoint to let `OutOfMemoryException` propagate rather than disguising a fatal process resource failure as an ordinary 422 rendering error.
- Corrected an engineering decision note that described a 15 MB Labelary image cap; the implemented and documented limit is 20 MB.
- No .NET build or tests have been run in this environment.


## ZPL command tokenisation foundation — 2026-11-28

- Added a small Core tokenizer for caret and tilde commands, normalizing command codes and recording zero-based source offsets plus one-based line/column positions.
- Invalid or truncated command introducers now produce source-position diagnostics instead of being silently ignored.
- Updated ZPL inspection to use tokenized commands, making format-start/end detection case-insensitive and including tokenizer diagnostics.
- Added focused tests for caret/tilde commands, multiline positions, lowercase codes, empty input and malformed introducers. Tests are committed but have not been run because this environment does not provide the .NET 10 SDK.


## ZPL tokenizer field-data correctness — 2026-11-28

- Corrected the tokenizer so command-looking sequences inside ^FD, ^FV and ^FX payloads are treated as data/comments rather than executable commands.
- The scanner now advances through multiline field payloads while preserving exact one-based line/column positions for the terminating ^FS token.
- Unterminated field payloads produce a diagnostic at the original field command location and stop token scanning rather than guessing where command parsing should resume.
- Added regression cases for embedded caret/tilde sequences, field variables, comments, unterminated payloads and multiline terminator positions.
- This remains a deliberately bounded first lexical layer: custom command delimiters, ^FH escape decoding and full command parameter grammar are not yet implemented. .NET build/tests remain NOT RUN in this environment.


## ZPL delimiter and graphic-field support — 2026-11-28

- Extended the tokenizer to track the configurable command and control prefixes changed by ^CC and ^CT, so subsequent commands are recognized under the new delimiters.
- Added graphic-field (^GF) payload handling alongside ^FD, ^FV and ^FX; command-looking bytes inside graphic data are no longer misclassified.
- Added regression tests for custom command prefixes, custom control prefixes and graphic payload boundaries.
- These additions improve lexical compatibility but do not claim complete ZPL II grammar coverage. Runtime compilation and xUnit execution are still pending a .NET 10 SDK.


## Delimiter parameter consumption fix — 2026-11-28

- A follow-up trace found that the character supplied to ^CC/^CT was being re-read as the start of another command. The tokenizer now consumes that parameter as part of the delimiter-setting command and advances source coordinates correctly.
- The custom-prefix tests assert an empty diagnostic list, guarding against this regression.


## ZPL lexical-analysis scope documented — 2026-11-28

- Added a dedicated parsing guide that distinguishes lexical recognition from full ZPL II validation and from renderer/printer compatibility.
- Documented current support for standard and configurable delimiters, opaque field payloads, source coordinates and malformed-input diagnostics.
- Recorded the next conformance stages: a versioned fixture corpus, command-specific grammar, structured diagnostics and golden-image comparison.
- Linked the guide from README to prevent the initial tokenizer from being mistaken for a complete ZPL parser.


## Structured ZPL diagnostics and active format delimiters — 2026-11-28

- Replaced free-form tokenizer diagnostic strings with structured diagnostics carrying stable codes (ZPL001/ZPL002), severity, zero-based UTF-16 source offsets and one-based line/column coordinates.
- Added an explicit token flag distinguishing format-command prefixes from control-command prefixes. The format inspector now recognizes ^XA/^XZ after a ^CC delimiter change rather than hard-coding the original caret.
- Updated tests to assert diagnostic codes, severity and exact source spans, and added custom-prefix format-boundary cases, including a check that a control command named XA is not mistaken for a format start.
- Updated the parsing guide to describe the structured diagnostic contract. The .NET SDK is unavailable here, so compilation and xUnit execution remain unverified.


## ZPL format-structure diagnostics — 2026-11-28

- Added a separate structure analyzer for format-boundary sequencing. It reports nested ^XA starts, ^XZ ends without an open format, and formats left open at end of input.
- Integrated structure diagnostics into ZPL inspection while preserving the existing warning strings used by the UI.
- Added regression tests for each invalid boundary case and for multiple valid labels in one source.
- The analyzer intentionally validates only format boundaries at this stage; command-specific parameter and field-state validation remain future work. .NET execution remains unavailable in this environment.


## ZPL fixture corpus foundation — 2026-11-28

- Added four checked-in ZPL fixtures covering ordinary text, custom command delimiters, graphic-field payloads and multiple complete labels.
- Configured the Core test project to copy fixtures to its output directory and added fixture-driven assertions for exact command sequences, command counts and format-structure diagnostics.
- Updated the parsing guide to distinguish this initial regression corpus from an exhaustive printer-conformance suite.
- The fixture tests are committed but NOT RUN: this environment has no .NET 10 SDK. They must be executed with the repository verification script on an SDK-enabled machine.


## ZPL fixture corpus roadmap update — 2026-11-28

- Marked the initial fixture-driven regression coverage complete and kept the broader printer-originated command/font/graphic compatibility corpus open as follow-up work.
- Repository audit after the fixture commits: 89 tracked files, 61 source/script files, no source file above 25 KB, and no GitHub Actions workflow files.


## ZPL source-coordinate regression coverage — 2026-11-28

- Added a focused tokenizer regression test covering Windows CRLF input and a supplementary Unicode character inside field data.
- Pinned the public coordinate contract: offsets count UTF-16 code units, while line and column positions remain one-based and the field terminator retains its exact position after the surrogate pair.
- Test is committed but NOT RUN because the .NET 10 SDK is unavailable in this environment.


## Editor preview request workflow — 2026-11-28

- Debounced source-editor preview requests by 180 ms so normal typing no longer starts a render for every keystroke.
- On each edit, immediately cancels any in-flight local render and external Labelary verification, updates the line count, and marks the preview as pending. This prevents a slower response for old source from replacing the current edit.
- Explicit sample loading and file opening continue to request an immediate preview. Browser integration checks and runtime behaviour still need execution in a browser.


## Editor responsiveness and accessibility — 2026-11-28

- Added a 180 ms debounce to editor-driven local previews, cancelling in-flight renders and Labelary verification immediately when source changes so stale responses cannot replace current work.
- Kept explicit sample and file-open actions immediate.
- Marked the preview inspection status as a polite, atomic live region so assistive technology can announce render and verification state changes.
- Updated the roadmap. Browser execution and accessibility testing remain outstanding.


## First command-specific ZPL validation — 2026-11-28

- Added a dedicated parameter analyzer for `^FO` field origins. It validates integer X/Y coordinates and the optional justification value (0, 1 or 2), and emits structured error ZPL006 at the command's source location.
- Integrated parameter diagnostics into normal ZPL inspection without changing the tokenizer's lexical responsibilities or hiding structure diagnostics.
- Added positive and negative tests for missing coordinates, non-numeric values, invalid justification, excess parameters, signed coordinates, and custom command prefixes.
- Updated the parsing guide and roadmap to identify exactly which command grammar is currently validated. Broader command grammars remain explicitly unsupported until implemented.
- Tests are committed but NOT RUN: .NET 10 SDK is unavailable in this environment.


## Editor-integrated ZPL diagnostics — 2026-11-28

- Extended the local preview response with structured diagnostics from the Core inspector while preserving existing image, warning and unsupported-command fields.
- Added an expandable diagnostics panel beneath the source editor. It displays severity, stable diagnostic code, line, column and message; selecting an item focuses and selects the corresponding source command.
- The panel clears stale source positions immediately during edits and reports that validation is pending until the next debounced preview completes.
- Added the initial `^FO` parameter validator to the normal preview/inspection path, so malformed field origins are now visible in the editor instead of being hidden in the Core library.
- Browser interaction and API integration tests still need to be run. .NET 10 SDK is unavailable in this environment, so no build or xUnit pass is claimed.


## Preview failure diagnostic retention — 2026-11-28

- Moved Core inspection ahead of local rendering so the API can retain diagnostics even when the renderer rejects malformed or unsupported input.
- Included diagnostics in both validation-related 400 responses and renderer 422 problem responses.
- Updated the editor error path to keep returned diagnostics visible and clickable instead of clearing them when preview generation fails.
- This closes the first-pass diagnostic workflow from source analysis through API response to editor navigation. Integration behaviour remains unverified until the app can be built and run.


## Field-origin grammar refinement — 2026-11-28

- Checked the `^FO` parameter rules against Zebra's current programming guide. Corrected the validator to honour documented defaults for omitted coordinates and to enforce the documented 0–32000 coordinate range instead of requiring both values and accepting signed negatives.
- Added regression cases for omitted X/Y values, each supported justification value, negative and out-of-range coordinates, non-numeric input and excess parameters.
- Linked the official Zebra command reference from the parsing guide. The `^FT` command is intentionally not treated as identical: its omitted-coordinate behavior has different stateful defaults and needs its own validator.
- Tests remain committed but NOT RUN because the .NET 10 SDK is unavailable here.


## Malformed ZPL fixture and coordinate assertions — 2026-11-28

- Added a malformed field-origin fixture to the checked-in corpus and a fixture test that asserts the stable ZPL006 diagnostic and exact command offset, line and column.
- Added a multiline regression test proving that the parameter analyzer reports the field-origin command's exact source location after a newline.
- The fixture copy rule already covers all `Fixtures/**/*.zpl` files, so the new sample is included automatically in test output.


## Field-data isolation regression — 2026-11-28

- Added a parameter-validation regression proving command-looking `^FO` text inside `^FD` payload is treated as field data and is not misdiagnosed as a real command.
- This exercises the integration boundary between lexical payload skipping and the new command-specific analyzer.

## Renderer label-count lexical correctness — 2026-11-28

- Replaced the renderer's raw substring count of `^XA` with the shared ZPL tokenizer's command tokens. Text inside `^FD` field payloads, comments and other opaque payloads can no longer be mistaken for additional labels when enforcing the 20-label preview limit.
- Added a renderer regression test with more than 20 literal `^XA` sequences inside one field-data payload; it must still render as one label.
- This is a correctness and denial-of-service boundary fix: the preview limit now counts actual format-start commands rather than arbitrary source text. Test execution remains pending an environment with the .NET 10 SDK.

## Preserve diagnostics when preview has no image — 2026-11-28

- Fixed an editor error-path regression: a successful API response containing diagnostics but no renderable images was immediately passed through the generic error handler with an empty diagnostic list, clearing the issues just displayed.
- The no-image path now forwards the response diagnostics into the error handler, keeping source errors visible and navigable even when the renderer returns no image.
- Browser interaction verification remains pending; the JavaScript source check is part of `scripts/verify-browser.mjs`.

## Prevent duplicate preview after manual render — 2026-11-28

- Updated the render entry point to cancel any queued typing debounce before starting an immediate preview. Pressing the preview shortcut, changing label dimensions, or loading a sample while a debounce is pending no longer causes a second redundant request 180 ms later.
- This keeps the editor's immediate actions immediate and avoids unnecessary local rendering work. Browser interaction checks remain pending.

## Reject stale template-variable detection results — 2026-11-28

- Variable detection now captures the exact editor source sent to the API and compares it with the current source before modifying the sample-data JSON.
- If the user edits the ZPL while detection is in flight, the response is discarded with a clear prompt to rerun detection. This prevents an old response from silently adding variables from a previous editor state.
- The request payload uses the captured source snapshot, ensuring the comparison corresponds exactly to what the server inspected.

## Null-source preview request hardening — 2026-11-28

- Made preview inspection tolerate a JSON request whose ZPL property is explicitly null. The local renderer's existing request validation now returns the normal client-facing validation response instead of the inspector throwing before the endpoint's error handling.

## Validate complete Labelary PNG structure — 2026-11-28

- Tightened remote verification image validation. A response with the eight-byte PNG signature alone is no longer accepted as an image; the verifier now requires a correctly positioned 13-byte IHDR chunk, bounded chunk lengths, and a zero-length IEND chunk at the exact end of the response.
- Updated successful verifier tests to use a complete 1×1 PNG fixture and added rejection tests for signature-only and truncated PNG responses.
- This is bounded structural and integrity validation, including chunk CRCs and non-zero image dimensions; full pixel decompression remains the responsibility of the image decoder used by the UI.
- .NET tests remain unexecuted in this environment because the .NET 10 SDK is not installed.

- Extended Labelary verifier regression coverage to reject a PNG chunk whose declared length exceeds the response and to prove caller cancellation propagates rather than being converted into a remote-service error.

## Validate PNG chunk checksums and dimensions — 2026-11-28

- Strengthened the Labelary response parser to verify the CRC-32 checksum on every PNG chunk and reject zero-sized IHDR dimensions, in addition to the existing chunk-boundary, IHDR ordering and terminal IEND checks.
- Replaced the earlier short PNG test bytes with a complete 1×1 RGBA PNG fixture whose chunk checksums were independently checked, then added a regression for a corrupted chunk checksum.
- The verifier still deliberately performs bounded structural/integrity validation rather than full pixel decompression. The browser image decoder remains responsible for decoding pixel data.

- Added a further PNG regression proving that a response containing valid IHDR and IEND chunks but no IDAT image data is rejected. The verifier now requires actual image data before accepting the terminal chunk.


## Bound Labelary verification image dimensions — 2026-11-28

- Applied the local renderer's 12-million-pixel area ceiling to Labelary requests before any network call, preventing oversized remote render jobs at high DPI.
- Validated the returned PNG IHDR width × height against the same pixel-area ceiling before the browser is asked to decode the image. The 20 MB compressed-response limit alone was not sufficient to bound decompression memory.
- Added regression tests for a valid-CRC PNG header declaring an oversized image and for an excessive request rejected before network access.
- Tests are committed but NOT RUN because the .NET 10 SDK is unavailable in this environment.


## PNG decoder input hardening — 2026-11-28

- Extended PNG validation to reject invalid IHDR bit-depth/color-type combinations and unsupported compression/filter/interlace method values.
- Rejected duplicate IHDR chunks and non-consecutive IDAT chunks, and required non-empty compressed image data rather than merely the presence of an empty IDAT chunk.
- Added regressions for invalid IHDR encoding and duplicate header chunks. The oversized-dimension regression uses a recomputed valid IHDR CRC, ensuring it tests the pixel-area guard rather than failing checksum validation first.
- Validation remains bounded to 20 MB compressed input and 12 million decoded pixels. Pixel decompression is still delegated to the browser's PNG decoder.
- Tests remain committed but NOT RUN: this environment has no .NET 10 SDK.


## Editor file-loading and verification race fixes — 2026-11-28

- Added a 4 MB file-size guard before reading ZPL files and a second 1-million-character guard after decoding, matching the server-side source limit without replacing the current editor content on rejection.
- Cancelled a previous FileReader when another file is selected and ignored stale reader completions, preventing a slower earlier read from overwriting a newer selection.
- Added explicit file-read failure feedback.
- Fixed the interaction where clicking Labelary verification during the 180 ms preview debounce allowed the later preview to abort the verification. A pending preview is now flushed immediately before verification starts.
- Extended the browser source verification script to check these safety behaviours are present.


## Saved-template navigation race protection — 2026-11-28

- Added independent request generations for saved-template list refreshes, version-list loads and saved-template definition loads.
- Older responses are now discarded before they can replace a newer selection or overwrite the active editor when users click between templates quickly.
- Version responses are additionally checked against the currently selected template ID.
- Added browser verification assertions for the generation guards.


## Database preview and batch concurrency safeguards — 2026-11-28

- Added request generations to database query previews, first-row label previews and database batch generation.
- Query preview results are accepted only when the selected profile, SQL and parameter JSON still match the request snapshot.
- Changing the profile or SQL/parameter inputs invalidates pending query/label-preview responses and clears cached rows, preventing a preview from using data from a previously selected profile or query.
- First-row label rendering checks the editor source, label dimensions/DPI and cached row-set identity before replacing the main preview.
- Database batch and local batch responses are discarded if the ZPL source changes while generation is in flight, so stale output is not downloaded.
- Added static browser-check assertions for the sequence guards.


## Database control recovery and stale batch suppression — 2026-11-28

- Invalidating a pending database operation now restores the affected controls immediately, rather than leaving a disabled button behind when an older response is intentionally ignored.
- Profile, SQL and parameter changes invalidate pending database query previews, first-row previews and database batch generation; cached rows are cleared.
- Editor changes invalidate first-row and database-batch responses and restore their controls.
- Local batch generation now suppresses stale errors and only resets its button when its own request remains current, avoiding an older request changing the state of a newer one.
- Extended static browser checks for control recovery and local batch generation sequencing.


## Profile-list refresh ordering — 2026-11-28

- Added request generations to database and printer profile loading so older overlapping responses cannot replace newer profile lists or vault status.
- Refreshing database profiles invalidates cached query rows and any in-flight query, first-label preview or database batch response.
- Added static browser checks for both profile-list generation guards.


## Template data editing and batch-control recovery — 2026-11-28

- Template-variable detection now snapshots both the ZPL and sample-data JSON and refuses to overwrite sample data changed while the request was running.
- Template data preview now snapshots source, sample data and label dimensions, and rejects responses if any of them change or a newer preview supersedes the request.
- Import completion is sequenced and ignored if a newer import, saved-template selection or New-template action supersedes it.
- Editing template data or ZPL invalidates pending local batch generation and restores the batch button so the user can immediately generate a fresh batch.
- Added browser verification assertions for these guards and control recovery.
- Executed an in-session JavaScript parse and HTML-selector audit against all four browser modules: all parsed successfully and all 71 queried HTML IDs resolved. This is a source-level check, not a browser integration run or .NET test run.


## Database vault and connection-test UI resilience — 2026-11-28

- Added a busy state and explicit error handling to the vault lock action, preventing unhandled fetch failures and repeated lock clicks.
- Database connection-test responses are now ignored if the user has selected a different profile while the test was running.
- Added static browser verification assertions for the vault lock and stale connection-test guards.
- Re-ran the in-session JavaScript parse and HTML-selector audit after these changes: all four browser modules parse and all 71 referenced HTML IDs resolve.


## ZPL command fixture expansion — 2026-11-28

- Corrected the graphic-field fixture header so its declared byte counts match the supplied ASCII-hex payload (three bytes).
- Added documented Zebra command examples for Code 128 (^BC), QR Code (^BQ) and graphic boxes (^GB).
- Extended fixture tests to assert exact command counts, sequences, balanced label structure and absence of diagnostics for each new valid example.
- Updated parser documentation to distinguish lexical fixture coverage from actual printer/renderer conformance. Printer-originated hardware samples and golden-image comparison remain outstanding.


## Template operation sequencing follow-up — 2026-11-28

- Extended stale-response protection to template restore and deletion so a slow operation cannot overwrite the editor or status for a newer selection.
- Corrected a misplaced import-sequence check in the save handler before it could cause a runtime ReferenceError after saving; the import completion guard now runs in the import handler where its sequence is defined.
- Re-ran source-level JavaScript parsing, all 71 HTML selector checks, and focused template-handler scope checks. All passed.
- These checks do not replace browser interaction tests or .NET build/test execution.


## Typed template variables and invariant formatting — 2026-11-28

- Extended placeholder syntax with upper, lower, number and date formatting rules while preserving the original {{Name}} syntax.
- Number and date formatting use invariant culture for consistent output across operating systems; number/date values that cannot be parsed produce actionable errors naming the variable.
- Variable detection now reports inferred Text, Number, Date or Mixed types, occurrence counts and the distinct formatting rules used by each variable.
- Updated the browser variable catalogue summary and template documentation, and added Core regression tests for formatting, mixed-type usage, missing formatted values and invalid typed data.
- The .NET SDK is unavailable in this environment; these C# changes are committed but have not been compiled or executed.


- Follow-up: normalized date/time values to UTC before formatting, making offset-bearing and zone-less date inputs deterministic across machine time zones; added an offset-normalization regression test.


- Updated the saved-template guide and README to describe the new placeholder formatting syntax, UTC date handling and type inference; added a regression test for an invalid numeric format string and a browser-source assertion for the typed catalogue display.


- Refinement: variables used both without a format and with a typed number/date format are now classified as Mixed, rather than hiding the unformatted use. Added a regression test for this case.


## Consolidated template validation — 2026-11-28

- Added a Core validation service that reports malformed/unsupported placeholder formatting rules with exact source offsets and line/column positions.
- Combined ZPL diagnostics and warnings with missing variables, unused sample values and invalid typed sample data in one validation result.
- Exposed POST /api/templates/validate and added a dedicated Validate template action and results panel to the browser UI.
- Validation is non-rendering and non-printing; stale responses are ignored when the ZPL or sample data changes.
- Added Core tests for malformed formatting rules, exact locations, missing/unused values, ZPL structure errors, invalid typed values and valid templates.
- Static browser syntax/selector checks remain required; .NET 10 compilation and xUnit execution are unavailable in this environment.


- Follow-up: added 1 MB template and 500-sample-value guards before validation analysis, made stale validation reports visibly invalidate on source/sample edits, restored the Validate button immediately when inputs change, and extended browser-source assertions for this recovery.


- Follow-up: validation is invalidated when the ZPL editor or sample-data JSON changes, including programmatic updates from variable detection and Excel import. The Validate button is restored immediately and outdated responses now explain why they were discarded.
- Re-ran the in-session JavaScript parse and HTML selector audit after the validation UI work: all four modules parse and all 74 referenced HTML IDs resolve.


## Studio interface redesign — 2026-11-28

- Reworked the workspace header, identity, label setup card, editor/preview panel hierarchy and footer while preserving all existing application control IDs and feature modules.
- Replaced the original compact dark styling with a cohesive design system: clearer typography, refined surfaces, restrained cyan/blue accents, stronger editor/preview contrast, consistent controls, focus-visible states, responsive tablet/mobile layouts and reduced-motion support.
- Kept all existing template, database, Excel, diagnostics, printer and verification workflows in place; no feature controls were removed.
- Extended the browser verification script to assert the redesigned shell and critical editor/preview controls.
- External Google Fonts are an optional enhancement; system fallbacks remain available offline.


- Accessibility/portability refinement: removed the external Google Fonts dependency so the interface remains self-contained/offline-friendly, added a keyboard skip link and named navigation/workspace landmarks, ensured mobile controls meet 44px touch sizing and 16px input text, and made the source pane scroll safely when its tool drawers expand.


## Main preview: Local and Labelary rendering modes — 2026-11-28

- Added a renderer selector directly above the main preview. Local rendering remains the default; Labelary online mode sends the current ZPL and label dimensions to the existing protected verification endpoint and displays the returned PNG in the primary canvas.
- Added Labelary page-index requests so Previous/Next navigation works across multi-label ZPL jobs instead of only showing the first remote label. The server validates page indexes (0–99) before making a network request.
- The existing Verify with Labelary action now switches the main preview to Labelary mode, rather than opening a second, detached image panel.
- Added verifier unit tests for page-index URL selection and invalid indexes, and browser-source checks for mode switching and remote page navigation.
- Local preview remains available offline; Labelary mode requires internet access and sends the ZPL to Labelary's public API.
- JavaScript source checks and .NET tests still need to be executed in a .NET 10 environment; no build or runtime test result is claimed here.


## Regression coverage expansion — 2026-11-28

- Added direct unit tests for the ZPL structure analyzer: balanced labels, nested starts, unexpected ends, missing ends, ignored control/payload text and null arguments.
- Added endpoint route-registration coverage for rendering, Labelary, templates, database, Excel and printer endpoint groups.
- Added Labelary page-index request tests and invalid-index rejection tests so the new remote multi-label navigation is covered independently of the UI.
- Strengthened the browser source verifier to reject duplicate HTML IDs, missing selectors/imports, invalid JavaScript syntax and oversized interface files; it also asserts the Local/Labelary mode and remote page navigation are present.
- In-session validation: all four browser modules and the verification script parse; all 76 HTML IDs are unique; every statically referenced querySelector ID resolves; Labelary page-index regression cases are present.
- The repository has existing service-level tests for template, database, Excel, printer, local-renderer, parser and PNG-verifier components. This is not yet a measured 100% line/branch coverage result: endpoint route registration is tested, but endpoint response branches and full browser interactions still need execution/coverage measurement.
- .NET 10 SDK is not installed in this execution environment, so restore, compilation and xUnit execution could not be performed here. Run scripts/verify.ps1 on the Windows development machine to execute restore, build, all tests and collect Coverlet coverage.


## HTTP integration coverage — 2026-11-28

- Added ASP.NET Core TestServer to the web test project and created an isolated loopback-hosted integration harness with temporary per-test data directories and a fake Labelary HTTP handler.
- Added real HTTP request/response tests for local PNG rendering and invalid dimensions; template save, update, list versions, read historical version, restore, get, delete, invalid IDs and missing records; template variable inspection, validation, preview, invalid preview dimensions and batch generation.
- Added Labelary HTTP tests for selected page success and returned image/count metadata, upstream failure mapped to 502, timeout mapped to 504 and invalid page index mapped to 400 without contacting the upstream service.
- Added database profile status, weak master-password rejection, locked-store conflict and profile-list endpoint checks.
- Added printer profile validation, save/list/delete and missing-delete checks, plus invalid test-print confirmation handling.
- Added invalid Excel upload handling through the multipart HTTP endpoint.
- Temporary profile/template data is isolated per test and removed during asynchronous host disposal. Labelary calls are intercepted; no external network calls or physical printer actions are made by these tests.
- These tests are committed but not executed here: this environment has no .NET 10 SDK. Build and runtime results must be confirmed by running scripts/verify.ps1 or scripts/verify.sh on a .NET 10 machine; coverage percentage remains unmeasured.


## Endpoint coverage and measurable coverage reporting — 2026-11-28

- Added a shared SystemEndpoints mapping for /health and changed Program.cs to use it, so the health route is exercised through the same production mapping in the TestServer integration suite.
- Expanded the TestServer suite to 13 HTTP integration tests. Added successful encrypted database-profile unlock/save/list/delete/lock, weak-password rejection, locked-store conflict, invalid connection-test/query/database-batch requests, health response, template collection/version edge cases and related endpoint status handling.
- The integration harness uses a fake Labelary HTTP handler and isolated temporary profile/template stores. It does not contact Labelary or send real printer jobs.
- Added scripts/report-coverage.mjs. The full PowerShell and Bash verification scripts now use a shared ignored TestResults directory, collect Coverlet Cobertura output, then report aggregate line and branch percentages and list uncovered lines/partial branches. The reporter does not hide uncovered code or claim a threshold has been met.
- Static recheck: browser module and script syntax parsing, 76 unique HTML IDs, all static querySelector references resolving, no tracked files above 25 KB except the cumulative activity log. No GitHub Actions workflows.
- The .NET 10 SDK remains unavailable in this execution environment. The newly added HTTP tests, package restore, build and actual line/branch coverage report remain unexecuted; the roadmap keeps this work explicitly open until run on a .NET 10 machine.


## Labelary preview navigation regression — 2026-11-28

- Fixed a remote-preview edge case: changing the ZPL source, opening a file, loading the sample or changing label dimensions/DPI now resets the Labelary page index to the first label. This prevents stale page indexes from causing errors when a multi-label job is replaced by a shorter job.
- Added browser-source assertions for page-index reset after editor and dimension changes.
- The change is committed with the rest of the direct-to-main work. JavaScript syntax and selector checks are re-run below; browser interaction and .NET integration tests still require execution in the user's .NET 10 environment.


## Local label publishing and barcode proof-reading — 2026-11-28

- Confirmed the active target is `fwjlh/ZplStuff`; reviewed its working instructions, recent session log, local renderer, UI, tests and rendering documentation. Reviewed `fwjlh/DocumentBarcodeScanner` to identify its ZXing-based decoding approach. No files were changed in DocumentBarcodeScanner.
- Added the ZXing.Net SkiaSharp binding to ZplStuff and implemented a local proof-reader for the selected rendered PNG. It supports UPC-A/E, EAN-8/13, Code 39/93/128, ITF, Codabar, QR Code, Data Matrix, PDF417 and Aztec, with image byte/pixel limits and no external image transfer.
- Added `POST /api/preview/proofread`; mapped the endpoint into the application and added route-registration coverage.
- Added PNG export and browser-side JPEG export controls for the currently selected preview label. Added a proof-read results panel showing each detected format and decoded value.
- Added stale-result protection so proof-read results are discarded when the preview changes.
- Added proof-reader tests for empty data, malformed Base64, non-image bytes, oversized input, text-only labels and a rendered Code 128 barcode. These tests are committed but not executed.
- Updated rendering documentation, README, roadmap and third-party notices; recorded the architecture decision to reuse ZXing through SkiaSharp without a runtime project dependency on DocumentBarcodeScanner or platform-specific OpenCV.
- Updated the browser static verification script to check the new controls and export/proof-read behaviour.
- Verification limitation: Node 22 is available in this environment, but the source files could not be materialised here for execution. The .NET 10 SDK is not installed (`dotnet --version` reports command not found). No JavaScript verifier, restore, build or xUnit tests were run. Do not treat the new implementation as build-verified yet.
- Commits on `main` (in order): `830f2a3`, `c70674c`, `0f80b1d`, `6bff7c8`, `346c9c2`, `04d36e6`, `e46d5f3`, `ef30c12`, `1579acea`, `39ff5d4`, `b5fc435`, `1962c7e`, `7822ff2`, `f425319`, `f400b4a`, `3bb2e4d`, `94a7f37`.
- Next: run `dotnet restore`, `dotnet build`, `dotnet test` and `node scripts/verify-browser.mjs` on a .NET 10 machine; fix any compile/test failures; then add expected-barcode comparison against ZPL field data if the first scan workflow is working correctly.


## Automatic ZPL barcode comparison and image proof-reading — 2026-11-28

- Continued only in `fwjlh/ZplStuff` on `main`. Kept `fwjlh/DocumentBarcodeScanner` untouched.
- Added a Core ZPL barcode expectation extractor based on the existing tokenizer. It selects the requested `^XA...` label, reads barcode `^FD` values and avoids parsing command-looking content inside field data.
- Added supported ZPL command-to-ZXing format mapping. Comparison requires both the decoded symbology and value to match, not merely the text.
- Added normalization for QR error-correction/input-mode prefixes and calculated check digits for EAN-8, EAN-13 and UPC-A when the ZPL field contains the data digits only.
- Deliberately marks `^FV` dynamic fields, `^FH` hex fields, Code 128 subset/function controls, UPC-E check-digit handling and unsupported ZPL barcode commands as inconclusive. Unmatched decoded values remain inconclusive when unresolved ZPL fields could account for them; this avoids false failures.
- Added report verdicts: passed, failed, inconclusive and no-barcodes. Findings show matched, missing, unexpected and inconclusive barcode fields. Duplicate values require the same number of decoded instances.
- Extended `POST /api/preview/proofread` to accept ZPL and selected label index. Multi-label comparison now uses the selected label only.
- Added exact substituted ZPL to template preview responses and passed it through template/database preview UI paths. This is essential: the scanner compares the image against the same substituted source that produced it, rather than the unresolved template placeholders.
- Made proof-reading automatic after local/Labelary render and when navigating label pages. The re-check button remains available. Every page in a multi-label job is checked as the user visits it.
- JPEG export now converts the actual selected PNG to JPEG, sends those exact JPEG bytes through the scanner/comparator, then starts the download. Added a JPEG decoding test.
- Hardened image processing by using SkiaSharp codec metadata to check dimensions before allocating the bitmap. Raised the bounded request body/form limits to 12 MB so a maximum-sized image and its ZPL source can be submitted together.
- Added Core extraction tests, comparator tests, end-to-end endpoint tests for a matching Code 128 image, mismatched content and selected multi-label page, and a template-preview assertion for exact substituted ZPL.
- Updated README, rendering docs, roadmap, decision log and browser static-verification assertions. Added `activity/STATUS.md` and updated `_lookatMe.md` so the next session reads the status handover first.
- Reviewed the Git tree after changes: no source/test/browser file exceeds 25 KB. `EndpointIntegrationTests.cs` is 20,089 bytes; the cumulative activity log is intentionally larger.
- Verification limitation: .NET 10 SDK is not installed (`dotnet --version` returns command not found). Node 22 is installed, but the container cannot resolve GitHub to materialise/clone the repository, so `node scripts/verify-browser.mjs` was not run. No restore, build, xUnit tests, browser tests or coverage report were executed. All tests remain written but unverified.
- Commits made on `main` during this phase (in order): `a004cfa`, `409fe9d`, `d68752f`, `848ec5c`, `d7a40e8`, `4d6b6fa`, `c06137c`, `08bf3a5`, `6b2570b`, `16bcfe2`, `1e75409`, `2ff862c`, `6dcab9c`, `97dc46b`, `ca59cf2`, `cca9b1f`, `5c419fc`, `1207e68`, `6779da6`, `27a0a63`, `935694c`, `ead47d2`, `154e702`, `a81608d`, `ee31a90`, `864d81f`, `3e742be`, `819403e`, `7b1bd74`, `6e6bbad`, `fdc14b7`, `1b526e9`, `8d6f9de`, `04fccd4`, `68c7e0f`, `04aa6fb`, `e4088e1`, `7153f84`, `d87bf03`, `dfd1764`, `6dde2c2`, `4263b0b`, `6a39212`, `1af6243`, `33313bd`, `dac3aa1`, `3a4d522`, `9b014f0`, `13ae0e0`, `07bc88b`, `34ff0b4`, `b56a2bb`, `11989e5`, `f39694c`, `c169255`.
- Next: run restore/build/tests/browser verification on .NET 10; fix failures; measure line/branch coverage; then implement UPC-E and additional dynamic/hex data interpretation, whole-job multi-label reporting, and renderer/DPI/quiet-zone test coverage.


## Whole-job automatic proof-read and JPEG conversion hardening — 2026-11-28

- Improved local multi-label behaviour: the browser now sends every locally rendered PNG to the proof-read endpoint sequentially after a render, aggregates counts and verdicts, and prefixes each finding with its label number. Users no longer need to visit every local page to check a job.
- Labelary mode remains explicit and checks the currently displayed remote page; navigating to another Labelary page checks that page.
- Re-check runs the whole local job or the current Labelary page as appropriate.
- JPEG export now waits for the preview image to finish loading before conversion, checks the exact JPEG bytes against the associated ZPL before downloading, and handles FileReader failures.
- Updated README, rendering documentation, roadmap, workspace note and browser verifier. Updated the status handover to distinguish local whole-job scanning from Labelary page-by-page scanning.
- Commits for this follow-up: `146c18d`, `8debb16`, `08423ab`, `502d2e5`, `dbee3df`, `cbb0cb3`, `907aeeb`, `0c35fd7`, `527e238`, `8d5ec54`.
- Verification remains unexecuted: .NET 10 SDK is unavailable, and the container cannot access GitHub to materialise the source for the Node verifier. No build, tests, browser run or coverage report has been performed.


## ZPL prefix and label-source selection regression fix — 2026-11-28

- Changed label selection to filter the original token stream by source offsets instead of re-tokenizing an isolated label substring. This preserves command-prefix declarations such as `^CC!` made before the first `^XA`, while keeping field-data offsets correct for later labels.
- Added a Core regression test for a custom command prefix declared before the label.
- Local multi-label proof-reading is now an aggregate pass over every rendered image; Labelary mode checks the displayed page as navigation occurs. JPEG export still checks its actual JPEG bytes before download.
- Commits: `a0eb286`, `124b81c`.
- No build, tests or browser verification were run; the .NET 10 SDK and container GitHub network access remain unavailable.


## UPC-E expectation discovery fix — 2026-11-28

- Static review found that the extractor's supported-command set included ZPL ^B9 (UPC-E), and the comparator already mapped it to ZXing UPC-E, but the initial barcode-command discovery set omitted B9. As a result, UPC-E fields were silently skipped instead of receiving the deliberately inconclusive result documented by the status handover.
- Added B9 to the recognized barcode-command set. The existing Extract_UpcECommand_ReportsInconclusiveUntilCheckDigitHandlingExists test now exercises the full extraction path and will fail if the command is skipped again.
- Kept UPC-E value comparison inconclusive until the ZPL-specific number-system/check-digit rules are implemented and covered by authoritative examples; no guessed normalization was added.
- Commit: cbdd41f7034b81132789f164dffe13ec9abc5749.
- Verification: not run. The current environment still lacks the .NET 10 SDK, so this is a source/test consistency fix, not a build-verified change.


- Follow-up review confirmed that recognizing B9 must not imply that UPC-E value normalization is implemented. Removed B9 from the static-comparison allow-list while retaining it in the recognized barcode-command set, so the extractor emits an explicit inconclusive expectation and the existing UPC-E regression test verifies that behaviour.
- Follow-up commit: 94814aa4be03f94ee8be806ab4b72180e25e0e8b. Build/test execution remains blocked by the missing .NET 10 SDK.


## Selected-page export naming fix — 2026-11-28

- Static UI review found that PNG exports in Labelary mode used the local-renderer page index, which remains zero, so exporting a later remote page downloaded correctly but named it as label 1. JPEG export already used the selected remote/local index.
- Added one selected-page index helper and used it for both PNG and JPEG export names and JPEG proof-reading. Updated the browser static verifier to guard the shared selection logic and PNG filename.
- Commits: 87340d46c5379effe7b4530245565f0e43aa7b62 (UI), 83768cc5e1664a6c04560645e71b613c63ba30cd (verifier).
- Verification remains unexecuted: Node verifier cannot be run without a materialized checkout in this environment; .NET 10 SDK is also unavailable.


## UPC-E zero-suppression support — 2026-11-28

- Consulted Zebra's official ZPL Programming Guide for ^B9. It specifies a ten-digit full manufacturer/product payload, zero-suppression eligibility rules and a UPC-A-derived check digit; the six-digit UPC-E representation is generated by the printer.
- Implemented the four documented zero-suppression cases in the Core expectation extractor. The expected ZXing UPC-E value now includes number system 0, the six compressed digits and the calculated check digit. Invalid lengths, non-digits and payloads outside the documented compression bands remain inconclusive.
- Added four extraction test cases covering each compression rule, a rejection test for six-digit compressed input, and a comparator test proving the normalized UPC-E value maps to ZXing UPC_E.
- Updated rendering documentation with the behaviour and official Zebra reference.
- Commits: 50dfe25288310130c74262f55d6bdade9877acad (normalizer), dc214cf617bf4e3ebc91b6dffe9967f5f7845ddd (Core tests), 541b3d480e9b20ecc9ee418e89e78ae87bc6d630 (enable comparison), 3386ddadf9d42dc79e78185db4a072c23876c506 (comparator test), fa08d663ba58282e85f9a9f51d3edb0051d328b2 and ed9e659697a68360010932500cad79b95844bef9 (documentation).
- Verification remains NOT RUN: .NET 10 SDK is not installed in this environment. The tests are written but unexecuted; do not treat UPC-E as runtime-verified until the solution is built and the full test suite is run.


- Cross-checked the four compression branches against the GS1 General Specifications UPC-E encoding algorithm and added its published UPC-A example as a regression fixture, plus an invalid-but-ten-digit payload test. Added the GS1 reference beside Zebra's ^B9 command documentation.


## ASCII ^FH barcode field decoding — 2026-11-28

- Checked Zebra's ^FH programming-guide definition: the command applies to the next field, defaults to underscore, accepts a one-character custom indicator, and encodes each byte with two hexadecimal digits.
- Replaced the blanket ^FH inconclusive result with ASCII-byte decoding for barcode ^FD fields. Supports default and custom indicators, including ^FH before the barcode command; honours the current command/control-prefix collision rules; leaves non-hex indicator text literal; and keeps bytes above 0x7F inconclusive until ^CI character-set mapping is implemented.
- Added tests for default indicator, explicit default indicator, custom backslash indicator, indicator before the barcode command, command/control-prefix collisions, high-byte inconclusive behaviour and fields without ^FH.
- Updated rendering documentation and linked the official Zebra ^FH reference.
- Implementation commit: ea45f0c9d83a9a92b20f1c21e707e28b1b871cdb. Test commits: 798c41070766a4b8c987cf43c2b178edcd02c684, 8fbcf9f0f3df70310fd7a372b3bd52f5824002e5 and b0672156867169d47877a2910a123cf563360d59; indicator validation: c45b481017cf943609ef1b0d90f9d7b4b392ccbe. Documentation commit: 961faa8439417fd46f9fec097a12cbd07c97104a.
- Verification remains NOT RUN: .NET 10 SDK is unavailable. All new tests are written but not executed; non-ASCII ^FH bytes remain deliberately inconclusive pending ^CI/code-page support.


## Code 128 subset normalization — 2026-11-28

- Checked Zebra's official ^BC command reference for subset start/switch invocation codes and the FNC1 mapping.
- Replaced the previous blanket Code 128 inconclusive rule with comparison support for mode N: start subsets A/B/C, switch to A/B/C, FNC1 as ASCII group separator, and the documented `>0`/`>=` literal characters where valid for the active subset.
- Other invocation/function codes and modes A/U/D remain inconclusive; the extractor does not guess at their runtime encoding or inserted check digits.
- Added tests for start codes, subset switches, FNC1, literal special characters, unsupported function codes, invalid selector placement, incomplete invocation codes and unsupported modes.
- Updated rendering documentation and linked the official Zebra ^BC reference.
- Implementation commit: 376c9130fcaf167e92baa4dd898a10825c9889f4. Test commits: 7a5bf1e3f98c86ec7a342789c28c4dc89ed0212f, f57310e75a9f3b785339de0f43cd4a50ce57fe84, aab56a9342799e66f2a17a8ccb2389c7c2ba6319 and f0860c0859dd8773b50b01c834c767aca14646b1. Documentation commit: a9fe9139cda779af01a50317ea23b8435dec48c8.
- Verification remains NOT RUN: .NET 10 SDK is unavailable. Tests are written but not executed; mode N selector handling needs comparison against actual rendered and scanned Code 128 fixtures before being treated as verified.


## Repository hygiene check — 2026-11-28

- Re-read the current recursive Git tree on main after the UPC-E, ^FH and Code 128 changes. Confirmed 112 tracked files, no GitHub Actions workflow files, and no source/test file above 25 KB. The largest source/test files remain `templates.js` (21,023 bytes), `data-sources.js` (20,622 bytes) and `EndpointIntegrationTests.cs` (20,089 bytes). The activity log is the only tracked file above 25 KB by design.
- Current verified tree head before this log entry: 0a0827a52466bee2e1328fc8501da87eb65f1de5.
- No build/test result is inferred from this tree inspection.


## Whole-job Labelary barcode proof-reading — 2026-11-28

- Extended automatic barcode proof-reading in Labelary mode from only the displayed page to every page in the multi-label job. Each page is rendered at its own Labelary page index, scanned by the existing local ZXing endpoint, and compared against the matching label's ZPL fields.
- Aggregated matched, missing, unexpected and inconclusive counts into one report, with each finding tagged by its label number. Per-page render/scan errors are surfaced as inconclusive findings rather than silently ignored.
- Manual proof-read now repeats the whole Labelary job, matching local-renderer behaviour. Removed the superseded selected-page-only helper.
- Added browser-verifier source guards for whole-job Labelary iteration, per-page Labelary requests and aggregate reporting.
- Commits: UI implementation `59919f7dc6af04a4815ec164efc73a019e520d11`; verifier `32b6895ee0175fc71a7d7ac198f969165a48eac9`; dead-code cleanup `4402cb1b8d7a360edf941aee8e1719d8d8a4d18c`.
- Verification: source changes and repository writes confirmed. Node browser verifier, .NET restore/build/xUnit and coverage have NOT been run; the current execution environment still has no repository checkout/.NET 10 SDK. Do not treat this as runtime-verified.


## Aggregate barcode proof-read report exports — 2026-11-28

- Added disabled-until-ready JSON and CSV export actions to the barcode proof-read panel. Exports use the latest completed report, include the aggregate verdict and matched/missing/unexpected/inconclusive totals, and retain per-label finding details.
- JSON includes a schema version and UTC generation timestamp. CSV includes a summary record followed by finding records, UTF-8 BOM for spreadsheet compatibility, correct quoted-cell escaping, and formula-injection protection for values beginning with formula characters (including whitespace-prefixed formulas).
- Export actions are disabled while a new proof-read is pending and whenever the displayed report is cleared, preventing stale report downloads.
- Updated the browser static verifier to check export controls, report formats, aggregate summary and CSV safety.
- Commits: UI/export `ce580d34d9f2ab072894079c7016ed92330e49b9`; markup `3e9957858236da6fcb966e2b70c5dd8ca5e785c2`; styles `459f3e85588063951a83ab00aa970488882dc4bb`; verifier `8269391bb6023e0bd981dfdbd5e5667b3b86be54`; stale-report and CSV safety fixes `5956894114984747cf30e804249b43c4a1a40562`, `63f0c433d95463faef25f1a888fecf88b72da049`, `e358d325f179b066e33b372389bd351089cb8d48`, `4168eb407c0c0efe9e0b17f085bd3860686e03f3`, `e7502f0e127d9b23a099e465eef1c4d399173682`, `a0ad36d6a4e19f78619e658aad1f94c88ef35c04`.
- Verification: GitHub file writes and source-level consistency checks only. Browser verifier, .NET build/tests and coverage have NOT been run in this environment.


## UTF-8 ^CI28 decoding for barcode ^FH fields — 2026-11-28

- Implemented active ^CI tracking across the full token stream, including a ^CI command before ^XA and character-set changes between fields/labels.
- Barcode ^FH escapes now collect their encoded bytes and decode strictly as UTF-8 when the active character set is ^CI28. ASCII escapes continue to work regardless of the selected character set. Invalid UTF-8 and non-ASCII bytes under unsupported/default character sets remain explicitly inconclusive; no CP850/CP1252 or Asian encoding guesses were introduced.
- Added tests for ^CI28 UTF-8 decoding (including a command before ^XA), malformed UTF-8, and conservative fallback under ^CI27. Existing no-^CI high-byte test continues to guard the default behaviour.
- Updated rendering documentation and linked Zebra's official ^CI reference, which defines value 28 as UTF-8.
- Implementation commit: `af9a2c75ff6ce422a5c5ec4ae99cb7ec0c19c627`; tests: `4f268ca46fa1e1258f0ec8e637694fc5cff1bf22`; docs: `6d29aff8dc4f1b991327215f5ec4363ea22d113e`.
- Verification: changes and GitHub writes inspected; .NET build/xUnit and browser verifier remain NOT RUN because this environment has no .NET 10 SDK or local checkout.


## Expanded ^CI byte decoding — CP850 and Windows-1252 — 2026-11-28

- Extended the ^FH byte decoder beyond UTF-8 to support Zebra code page 850 under ^CI13 and Windows-1252 under ^CI27, using explicit, reviewed lookup tables rather than runtime-dependent code-page providers.
- Undefined Windows-1252 control slots remain inconclusive. Unsupported/default character sets and national variants ^CI0–^CI12 remain inconclusive for non-ASCII bytes; malformed UTF-8 remains inconclusive. ASCII-only fields continue through a deliberately limited set of known-safe character sets.
- Added regression tests for CP850 byte 0x82 → é, Windows-1252 byte 0x80 → €, and undefined Windows-1252 byte 0x81; retained UTF-8 and unsupported-character-set cases.
- Implementation commits: `d19c2bc3f662599b9569803eb352d3dc32fc4fb8` (initial table/mapping), `aa05b549de5bb2a5ac39b59d35197faeb56ad0f2` (C# Unicode literal correction). Tests: `bcb127ce7acc6c40918b8579409e7ebfd3426284`, `5c3daa23fecc49a02085aa328cdecda357436ebb`. Documentation/roadmap: `58fcf7b7d68130a1ce50ccba74e09fa65336be88`, `0568f562b9a5e36cf8e4ffbf5ab60a84bb31cf55`, `283fbd4386efb22ee15916587f02e20b1260fc29`.
- Verification: source review and table-length checks only. No .NET compile/test execution has been possible in this environment.


## Preserve repeated barcode occurrences — 2026-11-28

- Removed value-based Distinct filtering from scanner results. Two physically separate barcodes with the same symbology and data must remain two detections so the comparator can verify duplicate fields accurately.
- Added a rendered-label scanner regression with two identical Code 128 symbols and a comparator regression proving two expected duplicate fields match two detections.
- The comparator already consumes each detection once; this change fixes the scanner layer that previously collapsed duplicates before comparison.
- Commits: scanner 3480f3b4c8eb862130c20dfe09582f59e3a5eb71; scanner regression a1dcce901c151db75f203deac70ec294e67fcd34; comparator regression 5273d0c81d22dd222404f6164715a9fc02d502ff.
- Verification: source-level review only; the rendered scanner test and full .NET suite have not been executed because .NET 10 is unavailable in this environment.


- Follow-up hardening: active ^CI resolution now ignores tokens introduced by the ZPL control prefix, so only real command-prefix ^CI directives can change the barcode field decoder. Commit: 96c5646325243b6822087820498dc157c3193f45.


## Barcode-scanner project attribution — 2026-11-28

- Recorded the ZplStuff adoption of the DocumentBarcodeScanner barcode-scanning approach in the source repository: [fwjlh/DocumentBarcodeScanner activity note](https://github.com/fwjlh/DocumentBarcodeScanner/blob/main/activity/2026-11-28-zplstuff-barcode-proofreading-adoption.md).
- The note acknowledges the scanner project's ZXing.Net decoding approach and relevant source files, then distinguishes what ZplStuff adapted from the additional ZPL-specific implementation.
- Documented ZplStuff additions: bounded image decoding; ZPL-derived expectations and symbology-aware comparison; one-to-one duplicate detection matching; conservative inconclusive results; QR/GTIN/UPC-E/Code 128/^FH character-set normalization; whole-job local and Labelary proof-reading; JSON/CSV reports with formula-injection protection; and authored regression tests.
- Explicitly recorded that the repositories remain independent, ZplStuff does not reference DocumentBarcodeScanner at runtime, and no code was merged back into the scanner project. The source repository received documentation-only changes (the provenance note and its status pointer); no scanner application source, dependencies or configuration were changed.
- The source note also preserves the verification boundary: ZplStuff's .NET build and tests remain unexecuted, and digital image read-back is not physical barcode verification.
- DocumentBarcodeScanner commits: provenance note `4f50e85edc3855200dd7a8f3b90f7d8fbc252c84`; source-project status update `a44f31a48a78ae567df8617397fc88fb2b548259`.
- No build or tests were run; this was a documentation and project-handover update only.


## Reject malformed ^FH hexadecimal escapes — 2026-11-28

- Hardened ZPL barcode expectation extraction so an active ^FH escape indicator must be followed by exactly two valid hexadecimal digits. A trailing/incomplete escape and a non-hexadecimal escape now produce an inconclusive expectation rather than being silently retained as literal text and potentially reported as a false barcode mismatch.
- Added focused regression cases for a malformed pair (`_GZ`) and an incomplete pair (`_2`).
- Updated rendering documentation to explain the conservative handling.
- Commits: extractor `29e29f107c1040784e2a2b6acea04ec75fd4f6fa`; tests `8adb36d0d5d1ab2b831f945b47f925c92d06322c`; docs `fdde22ed6c0a37a45f0a566d0b2010ed4a77c42f`.
- Verification: source changes and repository writes inspected. .NET build and automated tests were not run; this work is recorded as unverified rather than passing.


## More actionable proof-read findings — 2026-11-28

- Expected-barcode findings now identify the ordinal ZPL barcode field, e.g. `ZPL barcode field #2`, for matched, missing and inconclusive results. This gives users a direct starting point when a label contains several barcodes.
- Added comparator regression tests for field numbering on missing and inconclusive findings; updated rendering documentation.
- Commits: comparator `12f9918939a5b8bfee3715c995f9e5fadc86f86e`; tests `5b113432cc4a3111e91e7faa16b416360ff80b5b`; docs `3c7b4eb64e9c11de45198019e5dbbb06f68d792b`.
- Verification: source-level review and GitHub writes only. Build/tests remain unexecuted by current agreement; no passing result is claimed.


## Barcode image-location diagnostics — 2026-11-28

- Preserved ZXing result-point geometry for each decoded barcode as approximate image-pixel bounds.
- Carried the bounds through matched and unmatched proof-read findings and displayed them in the browser report, making it easier to locate a decoded symbol in a dense label.
- Added regression assertions for location propagation and non-zero decoded bounds; execution remains deferred under the agreed workflow constraint.
- Bounds are approximate decoder geometry, not print-quality, quiet-zone or physical-measurement verification.


## Visual barcode location overlays — 2026-11-28

- Extended decoded barcode geometry with the source image width and height so pixel coordinates can be scaled accurately to the displayed label.
- Added a dedicated browser module that overlays matched, unexpected and inconclusive decoded barcode locations on the local preview. Overlay coordinates are scaled against the exact scanned image dimensions and are filtered to the currently selected page in multi-label jobs.
- Labelary aggregate findings retain their page association but do not draw on the unrelated local preview. Findings from scans without decoder result points remain available in the report without a fabricated overlay.
- Added browser static-verifier assertions for overlay wiring, page association and outcome styling, plus regression assertions for source image dimensions in scanner/comparator tests.
- Runtime build and tests remain unexecuted under the agreed workflow constraint.


## Token-aware printer test-print validation — 2026-11-28

- Replaced raw-text `^XA`/`^XZ`/`^PQ` counting with `ZplCommandTokenizer` and `ZplStructureAnalyzer` for the physical test-print guard.
- Validation now counts actual parsed command-prefix tokens, rejects tokenizer/structure diagnostics, enforces exactly one balanced label, and accepts only one `^PQ1` quantity command (or no quantity command).
- This avoids rejecting harmless `^PQ`/`^XA` strings inside field payload data and correctly recognises labels using a custom `^CC` command prefix.
- Added loopback printer-send regression cases for command-like field text and a custom command prefix. These tests are authored but not executed in the current environment.


## Non-printing printer connectivity check — 2026-11-28

- Added a profile-based TCP connection check with a three-second timeout. It opens and closes the configured printer socket without sending ZPL or any payload.
- Added a browser action labelled `Test connection (no print)` and clear reporting that TCP reachability does not prove printer model, ZPL support, readiness or physical printing.
- Added a service regression test that accepts the TCP connection and verifies that the peer receives zero bytes, route registration coverage and browser static-verifier assertions.
- Documented the distinction between network reachability and printer capability. Runtime tests remain unexecuted.


## Expanded ZPL printer-compatibility fixture corpus — 2026-11-28

- Added two representative shipping-label fixtures covering `^CI28`, `^PW`, `^LL`, `^LH`, `^LS`, `^BY`, Code 128, QR, graphic boxes, field comments and `^PQ1`.
- Extended fixture inspection and exact-token-sequence regression coverage.
- Added fixture provenance documentation. These are deterministic hand-authored compatibility samples, not falsely labelled physical-printer captures. The roadmap keeps genuine printer-originated captures as a separate outstanding task pending model/firmware/source details.
- Tests are authored but have not been executed in this environment.


## Local API cross-origin request hardening — 2026-11-28

- Extended loopback-only middleware to validate browser `Origin` values and reject non-loopback origins, including opaque `null` origins.
- Rejects `Sec-Fetch-Site: cross-site` and other non-same-origin/non-`none` fetch contexts, reducing the risk of hostile websites triggering local actions such as printer test sends through a user's browser.
- Preserves requests without an Origin header for local command-line/non-browser clients, while still enforcing Host and remote-address loopback checks.
- Added middleware regression cases for hostile/opaque origins, loopback origins and cross-site Fetch Metadata, plus static-verifier assertions that guard the middleware checks. Tests/verifier are authored but not executed here.


## Exact same-origin local API enforcement — 2026-11-28

- Tightened the loopback browser-origin guard: merely sharing a loopback hostname is no longer sufficient. Origin scheme, host and effective port must exactly match the incoming request.
- This closes the remaining browser-origin gap where a different local service/port or loopback alias could otherwise be treated as trusted. Cross-site/same-site Fetch Metadata remains rejected.
- Added regression cases for a different port, scheme and loopback hostname, and static-verifier assertions for exact origin matching.
- Updated the security guide. This remains defence in depth for local use, not user authentication or hosted deployment readiness. Tests are authored but not executed.


## Opt-in Zebra Link-OS identity probe — 2026-11-28

- Researched Zebra's official SGD documentation and SDK examples. Added an explicit **Identify Zebra (read-only)** action that sends the standalone `! U1 getvar "device.product_name"` query to the selected printer profile; it does not issue `setvar`, `do` or ZPL print data.
- Added a three-second timeout, 512-byte response bound, strict quoted printable-ASCII product-name parsing, and conservative outcomes (`identified`, `unsupported`, `no-response`, `unexpected-response`). No response or an unsupported setting is not treated as proof the endpoint is not Zebra.
- Added API route, browser control, route/static-verifier checks and TCP-listener regression tests for the request bytes, a valid product-name reply, unsupported-setting reply and oversized response.
- Documented the opt-in network request and limits. A product name is not firmware identification, printer readiness, ZPL compatibility or print-quality verification.
- Tests remain authored but unexecuted because the current environment has no .NET 10 SDK.


## Length-aware binary graphic-field tokenization — 2026-11-28

- Reviewed Zebra's official `^GF` command reference and confirmed the `^GFB`/`^GFC` payloads are binary and framed by the declared byte count, unlike ASCII `^GFA` data.
- Updated `ZplCommandTokenizer` to parse the four-parameter header and skip exactly the declared binary payload length. Embedded `^FS`, `^XZ`, command prefixes and control-looking bytes are treated as graphic data, not commands.
- Malformed/incomplete headers, invalid counts, truncated payloads and characters outside the single-byte range now stop tokenization with `ZPL006` instead of guessing at the next command. ASCII `^GFA` behavior remains unchanged.
- Added regression cases for B/C payloads, embedded terminators and command-like bytes, custom command prefixes, incomplete headers and truncated data.
- Source: [Zebra ^GF Programming Guide](https://docs.zebra.com/us/en/printers/software/zpl-pg/c-zpl-zpl-commands/r-zpl-gf.html). Tests remain authored but unexecuted; no .NET 10 SDK is available in this environment.


## Introducer-aware command-prefix changes — 2026-11-28

- Corrected tokenizer state handling so `^CC` and `^CT` only change the command/control prefixes when the commands are introduced by the active command prefix.
- Control-prefixed `~CC` and `~CT` no longer mutate parser state merely because their two-character command codes match. Added regressions that verify subsequent `^FO` and `~HS` commands still use the correct introducers.
- Tests are authored and committed but not executed; .NET 10 build/test verification remains outstanding.


## Control-token-safe barcode expectation extraction — 2026-11-28

- Updated the barcode expectation extractor to distinguish command-prefixed field commands from control-prefixed tokens with the same two-character code.
- Control-prefixed `~FD`, `~FV`, `~FH` and `~FS` are ignored when locating barcode field data and its terminator. Control-prefixed `~CT` no longer changes the control-prefix collision checks for `^FH`.
- Added regression tests with decoy control tokens before the real `^FD` payload and with a control-prefixed `~CT` ahead of a valid hexadecimal field. These prevent false expected values and false inconclusive outcomes.
- Tests are authored and committed but unexecuted; .NET 10 verification remains outstanding.


## Barcode field-context boundary hardening — 2026-11-28

- Completed the control-token handling in barcode extraction: when searching backward for the start of a field context (including a preceding `^FH`), the extractor now treats `^FS`, `^XA` and `^XZ` as boundaries only when they use the active command prefix.
- Added a regression where a control-prefixed `~FS` appears between a valid `^FH` and barcode command. The hexadecimal indicator must remain in scope and decode the expected payload.
- Tests are committed but remain unexecuted pending a .NET 10 environment.


## Label-external ZPL prefix state in barcode decoding — 2026-11-28

- Fixed `^FH` indicator validation to evaluate the active control prefix from the complete token stream, not only commands inside the selected label. A `^CT` declared before `^XA` therefore correctly participates in indicator-collision checks.
- Removed unconditional rejection of the historical `^` and `~` characters as indicators. They are rejected when they are active command/control prefixes; after both prefixes are changed, they may be used as ordinary indicators. The active command prefix recorded on the `^FH` token and the resolved control prefix are used for the check.
- Added regression cases for `^CT` before the label and for both prefixes changed before a label that uses `~` as its hex indicator.
- Tests are committed but unexecuted; no .NET 10 runtime verification has been performed.


## Malformed binary graphic header fail-closed correction — 2026-11-28

- Follow-up review found that a `^GFB`/`^GFC` selector without its required comma could fall through to the generic graphic-field terminator scan. That was unsafe because malformed binary framing must never be recovered by searching for command-looking bytes.
- The tokenizer now recognizes the B/C selector immediately after `^GF`, requires its comma, and emits `ZPL006` while stopping at end-of-source when the header delimiter is absent.
- Added regression cases for bare `^GFB`, `^GFB5,...` and `^GFCpayload...`, asserting that later `^FS`/`^XZ` tokens are not exposed.
- Updated `docs/ZPL-PARSING.md` to document the fail-closed boundary and clarify that framing validation is not full graphic semantic validation.
- Implementation commit: `4155b9e0b391cd2d14a8def42493708bb847158e`. Regression commit: `98ff457d1938e7234aaa9b0613417b303edbf55e`.
- Tests are authored but not executed in the current environment.


## Read-only Zebra model and system-status discovery — 2026-11-28

- Researched Zebra's official SGD references for `device.host_identification` (model, firmware, printhead dots/mm, memory and detected options) and `zpl.system_status` (system error/warning flags).
- Added `/api/printers/inspect-zebra` and an opt-in browser action. It sends each GET as a separate command on its own TCP connection, with a 512-byte response bound and five-second overall timeout. No setting mutation, label data or print command is sent.
- The identity parser accepts only the documented five-field response. The system status is retained raw rather than applying an incomplete bit-flag interpretation. Unsupported, malformed, missing and oversized responses remain conservative and do not invent a printer identity.
- Added TCP listener tests for the exact commands and valid response parsing, unsupported settings and oversized identity response; registered the route and browser verifier assertions.
- Updated `docs/PRINTERS.md` and split the roadmap item: read-only identity/status discovery is complete; USB and Windows spooler adapters remain open.
- Source references: https://docs.zebra.com/us/en/printers/software/zpl-pg/c-sgd-printer-commands/r-sgd-device-host-identification.html ; https://docs.zebra.com/us/en/printers/software/zpl-pg/c-sgd-commands-from-a-to-d/r-sgd-zpl-system-status.html ; https://docs.zebra.com/us/en/printers/software/zpl-pg/r-sgd-sgd-printer-commands.html
- Tests and browser verifier remain unexecuted; no physical printer was available for hardware confirmation.


## Strict UTF-16 barcode field decoding — 2026-11-28

- Checked Zebra's official `^CI` reference and added strict `^CI29` UTF-16 big-endian and `^CI30` UTF-16 little-endian support for `^FH` byte sequences.
- UTF-16 byte sequences bypass the ASCII-byte fast path, are decoded without assuming a BOM, and reject odd byte counts and invalid/unpaired surrogate sequences as inconclusive. Existing `^CI13`, `^CI27` and `^CI28` behavior remains unchanged.
- Added regression cases for valid BE/LE payloads and malformed UTF-16. A follow-up test review corrected the little-endian invalid-surrogate fixture to encode an actual high-surrogate code unit.
- Updated the roadmap and lexical-analysis guide. Other national remapping sets and Asian conversion-table encodings remain deliberately unsupported; Zebra's tables are model/firmware/font dependent and are not guessed.
- Source commits: `ea9bb1d9979390a60d3a14d475800cc02b5f4dfe`, `4bf2bc90e520d5fddea9219a3f686f88998f522b`; tests: `44e89977b2228de546f942b5bccab0347dd5bf16`, `fcff441c47d3395d7a37519fdf522746f166aa53`.
- Tests remain unexecuted; the .NET 10 SDK is unavailable here.


## Preserve raw SGD status response — 2026-11-28

- A follow-up protocol review found that stripping one outer quote pair from every SGD result could alter the documented seven-field `zpl.system_status` CSV response when individual fields are quoted. The transport helper now preserves the exact trimmed response; only the model-identification parser unwraps its single quoted scalar. Unsupported status detection uses a separate normalized comparison while the UI receives the untouched response.
- Updated service tests to assert exact quoted status payloads for both supported and unsupported replies. Updated README and security guidance for the new inspection action.
- Commits: `df32cc51805f1f2b3b059643a13652590fb495ef` and `16f0a8d887414728db94713b44bb5fc42e9c7886`.


## Zebra inspection partial-result timeout handling — 2026-11-28

- Bounded each independent SGD query to two seconds while retaining a five-second overall inspection ceiling. A silent `device.host_identification` response now produces an unavailable identity field and does not prevent the separate `zpl.system_status` query from being attempted.
- Added a TCP regression where the identity query stays silent past its deadline and the status query subsequently succeeds. The test fixture was reviewed and corrected to emit a valid quoted status line.
- Documented partial-result behavior and preserved the exact raw response framing. Tests remain unexecuted.
- Commits: `435b92dbc63dfad1b90e91f9f9b9923dfc0e4620`, `467b42ff5e66f0b8ea4054aa7e4a13b0e8f27895`, `c260eb39767ac5eabdb19f3bdde5d7a0833d7868`.


## Zebra status response framing and diagnostics — 2026-11-28

- Refined the inspection detail to distinguish an oversized model-identification response from an oversized system-status response instead of reporting both as a generic missing status.
- Updated the valid system-status TCP fixture to use seven individually quoted fields as shown in Zebra's SGD documentation. The returned raw string is asserted unchanged, including quotes and commas.
- Commits: `f989cc7c185a634b99045c7027a4504236b00265`, `bf7f545406944299539b120599233d0a000e3d81`.


## Additional Zebra single-byte code pages — 2026-11-28

- Expanded strict `^FH` barcode-byte decoding to Zebra Code Page 1250 (`^CI31`), 1251 (`^CI33`), 1253 (`^CI34`), 1254 (`^CI35`) and 1255 (`^CI36`) using `System.Text.Encoding.CodePages` 10.0.0 and exception fallbacks. Undefined or invalid byte mappings return inconclusive findings.
- Added tests for representative Central European, Cyrillic, Greek, Turkish and Hebrew characters and an undefined CP1251 byte. The mappings were cross-checked against the corresponding standard code-page tables.
- Documented Zebra's firmware/font restrictions: CI31 is G-Series-only with scalable-font limitations; CI33-36 require supported x.16-or-later firmware. This is byte-decoding support, not a guarantee of model/font rendering compatibility.
- Updated the roadmap and parser guide. National remapping sets CI0-12 and Asian conversion-table encodings remain unsupported pending authoritative mapping tables and fixtures.
- Commits: `6f00a817667f401b3a1e0ab3fa18d32b4964d1db`, `12b5e9304b42cbb2edcb900f6a41df0192a5e9e3`, `8e85b29f9226169a20454b553a91d945dd6c6235`.
- Tests remain unexecuted because the .NET 10 SDK is unavailable in this environment.


## Zebra national character-set replacement mappings — 2026-11-28

- Consulted Zebra's official Programming Guide international-character-set table (page 135). Added the documented replacement characters at byte positions 23, 30, 40, 5B, 5C, 5D, 5E, 60, 7B, 7C, 7D and 7E for every `^CI0` through `^CI12` mode.
- Other bytes in those modes continue through the Zebra CP850 table. Custom `^CI` source/destination remapping pairs are detected and reported inconclusive instead of silently ignored.
- Added table-driven expected-value tests for all 13 national sets, a non-ASCII CP850 extended byte under a national set, and a custom-remap limitation.
- Updated the roadmap and parser guide with the exact support boundary and official PDF reference.
- Commits: `2837885576c2ced4d57d19006ee5fe55ca94f058`, `cf15b3a14d322e2bf3dda966c8b490770deb1bd8`, `f84d42a7bb64f0cedd02ea365c0b1e136edaca39`.
- Tests remain unexecuted in this environment.


## Keep barcode test files below the 25 KB limit — 2026-11-28

- The expanded `^FH`/`^CI` regression coverage pushed the combined extractor test file above the project's 25 KB source/test limit. Split all 30 encoding-focused tests into `tests/ZplStuff.Core.Tests/ZplBarcodeExpectationEncodingTests.cs`, preserving their full `[Fact]`, `[Theory]` and `[InlineData]` attributes. The original `ZplBarcodeExpectationExtractorTests.cs` now retains command/field extraction tests.
- Audited the resulting Git tree: encoding test file 14,117 bytes; extractor test file 12,796 bytes; barcode extractor source 24,637 bytes. No `src/` or `tests/` file exceeds 25,000 bytes.
- Refactor commits: `70c9cbb90fca9e64f86b99277fffd4de9a6073af`, `2ed45aeb465ed59ba9b6558f044cfa3c8ee8ccc9`.
- Tests remain unexecuted; this was a structural source refactor only.


## Finalize barcode test-suite split and remove duplicate cases — 2026-11-28

- Reviewed the split test files and found that an earlier test insertion had duplicated the tail of the extractor test source. Removed the duplicate tail and retained one authoritative copy of each regression.
- Rebuilt the encoding suite with complete `[Fact]`, `[Theory]` and `[InlineData]` attributes: 20 unique encoding tests in `ZplBarcodeExpectationEncodingTests.cs`; 22 unique extraction tests remain in `ZplBarcodeExpectationExtractorTests.cs`.
- Final sizes: encoding suite 9,551 bytes; extractor suite 8,589 bytes. Both files have one test attribute per test method and no duplicate method names.
- Cleanup commits: `73ed7e373200b678547a425c8d93a358e3b3140f`, `1fa9da12415c77e070d7a731789ef105a005bd58`.
- Tests are still authored but unexecuted; this cleanup was source inspection only.


## Repair reported build and NuGet audit warnings — 2026-11-28

- Fixed the Core compilation failure in `ZplBarcodeExpectationExtractor.Extract`: the filtered command collection is an array, so the loop now uses its `Length` property rather than resolving `Count` as a method group. The downstream missing-reference errors were consequences of this first compile failure.
- Pinned the transitive `SixLabors.ImageSharp` dependency to patched 3.2.0 in the Web project. This is the patched 3.x release for the reported 2026 TIFF/ICC/histogram advisories and avoids an unnecessary major-version jump.
- Pinned `System.Security.Cryptography.Pkcs` and `System.Security.Cryptography.Xml` to patched 10.0.13 in the Web test project, addressing the reported high/moderate October 2026 advisories.
- Removed redundant `System.Text.Encoding.CodePages` package references from Core and Web; the .NET 10 target provides the API and NuGet explicitly reported these references as unprunable.
- Added `AcceptNPOIOSMFLicense=true` to the Web test project to explicitly accept the NPOI OSMF EULA required by its build targets.
- Source changes are committed, but restore/build/test and the resulting NuGet audit graph still require verification on the user's .NET 10 machine. No test pass is claimed.
- Commits: `1acab1e7afdebbe2c90d1bf8d28fa1c48da31eca` (compile fix), `f306387ecc8f05b745b253ac64e352bbce60c840` (Core package cleanup), `5a0ef3493d208f24905d2ee1d46ba1f92631a35e` (ImageSharp pin/Web cleanup), `2c477cae08c81f8d8361ba9f0fb90d19d0fe8918` (cryptography/NPOI settings).


## Follow-up to Windows build report — 2026-11-28

- The user's Release build exposed an extra closing brace and two orphaned `InlineData` attributes at the end of `ZplBarcodeExpectationEncodingTests.cs`. Removed the stray attributes and corrected the class closure; all preceding complete regression methods were retained.
- The user's build also showed that ImageSharp 3.2.0 runs Six Labors' build-time licence-key check. Reverted the explicit direct package pin rather than requiring the user to obtain or configure a licence. This leaves the ImageSharp 3.1.12 transitive dependency (from BinaryKits.Zpl.Label) and its NU1902/NU1903 advisories unresolved. This is now a known dependency/security blocker: resolve upstream renderer dependency, replace that dependency, or obtain an appropriate Six Labors licence before moving to a patched ImageSharp release. Do not suppress the advisories or bypass the licence check.
- The earlier activity entry claiming the ImageSharp vulnerability was remediated by pinning 3.2.0 is superseded by this correction. Cryptography package updates, redundant CodePages removal and NPOI licence property remain in place.
- Commits: `91d55694c9d106ba532c393ccdd58064f7fe2048` (test syntax repair), `e981b1efbf6d6823b9795465abfdb4adeee05ca2` (remove direct ImageSharp pin).
- User must pull and rerun restore/build/test; no test pass is claimed.

## Six Labors build-key avoidance — 2026-11-28

- Confirmed the Web project references `BinaryKits.Zpl.Viewer` but does not directly reference `SixLabors.ImageSharp`; neither test project directly references a Six Labors package.
- Kept ImageSharp transitive through the renderer. Six Labors' current documentation says build-time key enforcement applies to direct package dependencies. Its Split License grants Apache 2.0 terms for transitive dependencies, so this arrangement does not require a Six Labors build key.
- Documented the dependency boundary in `docs/RENDERING.md`: do not add direct ImageSharp/Six Labors references; re-check the dependency graph and license if the renderer changes.
- Documentation commit: `640f5807ab872ad40362d0f9ba5f2e28e6b86ee3`.
- This resolves the build-time key requirement by dependency structure, not by bypassing validation. It does not establish that all outstanding NuGet security advisories are resolved, and the .NET build has not been run here.
- Reference: https://docs.sixlabors.com/articles/imagesharp/index.html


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


## 2026-12-04 — browser boundary and printer profile hardening

- Read `_lookatMe.md` in full, then `activity/STATUS.md`, the latest `activity/SESSION-LOG.md` entries and `activity/DECISIONS.md` before editing.
- Rechecked current `main` at `2304bfe4fa3b6ef08de6b4638396198b932a13f5`; all changes are scoped to `fwjlh/ZplStuff`.
- Hardened `LoopbackOnlyMiddleware` against malformed/repeated Origin and Fetch Metadata headers and non-origin URI components.
- Hardened `PrinterProfileStore` with bounded streaming reads, strict UTF-8 decoding and host-only validation.
- Added regression coverage for the new security and data-validation paths.
- No build/test execution was possible: no .NET 10 SDK is available. No pass is claimed.
- Next: continue implementable production hardening; hardware-dependent fixture and conversion-table work remains blocked pending real devices and authoritative data.


## 2026-12-04 — database, workbook and Labelary boundary hardening

- Read `_lookatMe.md` in full, followed by the current status, latest session history and engineering decisions. The requested mixed-case `_LookAtMe.MD` does not exist; the repository's canonical file is `_lookatMe.md`.
- Reviewed the database profile vault, database query service, Excel workbook reader and Labelary response parser.
- Implemented ten production hardening changes: bounded/strict encrypted profile input, early envelope size checks, ASCII SQL parameter identifiers, aggregate SQL parameter cap, bounded SQLite text/blob reads, overflow-safe XLSX expanded-size accounting, and strict Labelary label-count parsing.
- Added regression tests for malformed encrypted-store UTF-8, oversized aggregate SQL parameters, non-ASCII parameter names, and malformed/repeated Labelary count headers.
- Implementation commit: `31fd335b098f50d5978b8bf0c94b0e68522fd218`.
- No .NET 10 SDK is available here. Restore, build and xUnit tests were not run; no pass is claimed.
- Next: continue with source-backed barcode and printer improvements. Genuine printer captures, scanner fixtures and authoritative national/Asian conversion tables remain external blockers.


## 2026-12-04 — barcode and render response hardening

- Added a 1 MB source ceiling to barcode expectation extraction, matching the rendering boundary and preventing oversized direct API input from reaching the tokenizer.
- Disposed the in-memory image stream deterministically during barcode scanning.
- Sanitized ZXing overlay points: non-finite coordinates are excluded and remaining coordinates are clamped to image bounds.
- Added an aggregate 18 MB Base64-character response budget to local multi-label rendering, checked before allocating each encoded string; retained the existing raw PNG byte budget.
- Added regression tests for overlong barcode-analysis source and bounded decoded overlay coordinates; the existing oversize-image test exercises the scanner input guard.
- Implementation commit: `d5e45a285104740fe9c2a80d0ea52461818b5da2`.
- No .NET 10 SDK is installed in this environment; build and tests remain unrun.
- Next: resolve outstanding hardware and platform dependencies where available, and complete the .NET 10 big-bang verification on the development machine.


## 2026-12-04 — printer profile and SGD protocol hardening

- Read `_lookatMe.md`, current status, latest session log and decisions before editing; all work remained in `fwjlh/ZplStuff` on `main`.
- Added a shared printer-host validator used by both saved profiles and environment configuration. It rejects URI components, whitespace, malformed DNS labels, labels over 63 characters, encoded DNS names over 253 characters and malformed IDN input; it accepts valid IDNs, fully-qualified names with a trailing dot, IPv4 and IPv6 literals.
- Applied the same host validation to environment-configured profiles, preventing configuration-only profiles from bypassing saved-profile validation.
- Changed configured printer ports to unsigned invariant decimal parsing; signed or culture-dependent representations are not accepted.
- Bounded configured profiles to 50 valid entries and grouped duplicate names case-insensitively instead of allowing a dictionary construction exception.
- Hardened Zebra product-name parsing: the response must end with LF within the 512-byte cap; truncated/unterminated responses and non-ASCII control/binary bytes are rejected as unexpected rather than being treated as valid identity.
- Added regression cases for malformed DNS labels, overlong labels, valid IDN/trailing-dot/IP hosts, invalid configured URI hosts and signed ports, the 50-profile cap, unterminated SGD responses and binary response bytes.
- Split new boundary cases into `PrinterServiceBoundaryTests.cs` so the existing printer service test file remains close to but below the 20 KB preferred size; no source/test file exceeds 25 KB.
- Implementation commits: `a9cabe75296e0eb06a61e281003020fadb2bfddf`, `b55ca2823e1f4c2eb2f3b75cb23c9d71162a13b9`, `4e1389b29caed7e8129690ff43fa97d8a66eee58`, `0339917c3e9f5d12826fa545406ac4c4b9d6710a`, `a5b5aada0742818fd9b129e6c61bfa3fd0b45c8a`, `007f31455c6665cbb455d8b860ec3bbb86cbcacc`, `1aa801b985cea79e1f0237293980b0cf4597ff55`, `eb58ccaa2966b89fb120ade6774c25ef1d38f776`.
- Regression-test commits: `f10d5f1ca2c7a7f98d5777b33b593a7936cf5704`, `e22b7f1dc3201b7574b909302f0a9624351d1c2e`, `9b56053c1a0541730f36fc845e0d7a3b66497aaf`, `255b1caa2f077538a572103bed8fec3106ffd7cf`, `c789a76592c801b4e878adc59d2a35218c263133`, `4972df77e4d95cc751b953125f49c0c543b7f730`, `bc7d9a483b71a88171493ac4f6d04591c5ddad00`.
- No .NET 10 SDK is available here. Restore, build and xUnit tests were not run; no pass is claimed.
- Next: complete remaining protocol hardening for Zebra inspection response framing, then tackle source-backed ZPL compatibility and printer fixture work. Real printer captures and physical print validation still require hardware; hosted use still requires authentication/authorization, HTTPS and deployment hardening.


## 2026-12-04 — Zebra inspection response framing

- Continued directly into the next printer-protocol hardening batch after recording the printer-profile changes.
- Extended the bounded SGD line reader used by Zebra inspection to require an LF terminator, distinguish incomplete responses from timeouts/no-response, and reject non-ASCII control or binary bytes.
- Kept model identification separate from the optional system-status query: a malformed status response is reported in the detail without incorrectly erasing a valid model identity; malformed identity data remains inconclusive.
- Added regression cases for unterminated model identity, unterminated system status and binary system-status bytes. Existing oversized-response and timeout recovery tests remain applicable.
- Implementation commits: `1613bba7bf5c59ab9f0ecdb99a258aa99109e1b7`, `a004c12c1656989da531129ef075c58436ffebbb`; regression commits: `9e7fe5d1f59b0bac505c63e78e81f31b2d30fc6e`, `93c210ed9bc1e5bd61bf859e7962afdf06c85bfa`.
- Updated `docs/ROADMAP.md` to mark the three now-implemented printer profile/protocol safeguards complete (commit `99c2d2289c2efccff555298afbc162d2599135f1`).
- Updated `activity/STATUS.md` with the next six outstanding roadmap priorities (commit `c5242d1fc1ec3dd6b9282f8cb46b58ebd20bce88`).
- Verification remains source-read only: `dotnet --info` returned `dotnet: command not found`; no restore, build, xUnit tests, browser verifier or coverage run was possible. No test pass is claimed.
- Next six: full .NET 10 verification on the dev machine; genuine printer captures; authoritative custom `^CI` remapping; authoritative Asian conversion mappings; USB/Windows spooler; authentication/authorization plus HTTPS for hosted use. Cross-platform publish and physical print validation remain subsequent gates.


## 2026-12-04 — browser and API response security

- Read _lookatMe.md in full, followed by activity/STATUS.md, the latest activity/SESSION-LOG.md entries and activity/DECISIONS.md. Continued exclusively in fwjlh/ZplStuff on main.
- Re-read the current roadmap and inspected application middleware registration, endpoint surface, deployment/security guidance and browser resource usage before selecting work.
- Added ResponseSecurityHeadersMiddleware and registered it before loopback middleware so even rejected requests receive browser security headers.
- Added ten production protections: restrictive same-origin Content Security Policy; MIME sniffing denial; frame denial; no-referrer; restrictive Permissions Policy; same-origin opener isolation; same-origin resource isolation; legacy cross-domain policy denial; HSTS on HTTPS only; and private API no-store caching. API responses also receive Pragma/Expires compatibility headers. Static asset caching is not disabled.
- Kept style-src 'unsafe-inline' because the current interface positions/scales barcode overlays and preview elements with runtime style attributes; scripts remain same-origin only and inline scripts are not permitted. CSP permits data/blob images for generated label previews and restricts network connections to the app origin.
- Added ResponseSecurityHeadersMiddlewareTests covering security headers, CSP directives, HTTPS-only HSTS, API cache prevention, static asset cache separation and continuation to downstream middleware.
- Updated docs/SECURITY.md with the actual browser protections and their limits; updated docs/ROADMAP.md with ten explicit completed security tasks.
- Commits: middleware 4e5592d99c3ee27a367e93afd6c6e1c2b4975f79; Program wiring 1066258a5c5866832d4c73b4618e89cc9c4ae281; initial test suite b1983fa078afeeb5ce6334524b68aa0eeb3cee56; test header access correction fbc010083e6fe71cf2d48e9d8a91e22e5a3eae9d; security guide c088e8c76cfbe3b41e95c2d8e01ca314b1bab288; roadmap 2a942e21e4458c417085b5b9680c2725d42961af; status 7bc55a6baa1c86312f9822dd53a87b5229dfcdf8.
- Test command attempted: dotnet --info. Result: bash: dotnet: command not found (exit 127). No restore, build or xUnit run was possible; tests are not claimed to pass.
- Next: verify this middleware against the actual browser workflow when the .NET 10 dev environment is available; then address genuine printer fixture provenance, authoritative ^CI mappings, USB/spooler, authentication and cross-platform published output. Security headers do not change the localhost-only/no-auth deployment restriction.


## 2026-12-04 — publish and launcher reliability

- Continued with release-tooling improvements after identifying that the next six roadmap gates still require a .NET 10 host, physical printer captures, authoritative Zebra mappings, Windows printer hardware or a deliberate authentication/deployment design.
- Windows publish now checks the .NET CLI, .NET SDK major version, Node.js (required by the publish-time licence collector) and Web project path before invoking publish.
- Linux/macOS publish now performs the same prerequisite checks and emits actionable failures rather than relying on MSBuild to fail later.
- Windows launcher probes port 5080 before starting, refusing to silently attach to an existing local service; its readiness check now requires the ZplStuff application identity and healthy status.
- Linux/macOS launcher checks curl before starting, refuses a currently responding ZplStuff instance, and validates both application identity and health status before opening a browser.
- Added scripts/verify-launchers.mjs with 11 static assertions for the new prerequisites, duplicate-instance guards and identity-aware health checks; wired it into both Windows and Unix full verification scripts.
- Updated docs/DEPLOYMENT.md and docs/ROADMAP.md with the implemented preflight and launcher guarantees.
- Implementation commits: b7d7ed68051ec18a7bb2bba8dc6e54d44df69c2c, aaf670e38b0b57d33660e78d63ea89766a84a047, ba5d29bf128d4aad145af19d2f5d50b57740bfa2, 5810c7fe42568980fde5a03ef3d92a6a0707d891. Static verifier: 528887fd2574caac9d004ac9434c628b94640369. Verification wiring: 4afef727c90adc7649116292d1986c09e734731b, cbbf70c38f06313f8c291cbd930e33f9456f122d. Docs: fbe751af636eef7dc8cf895163fdfb94d2058f8f, 4dd4d7a3a0c8113f1b7665aa89c0bdd477600c94.
- Test command dotnet --info was attempted and returned bash: dotnet: command not found (exit 127). The Node static verifier, PowerShell syntax and shell scripts were not executed; no pass is claimed.
- Next six outstanding roadmap items remain: .NET 10 full restore/build/test/coverage; genuine printer-originated fixtures; custom ^CI source/destination mapping; authoritative Asian conversion tables; USB/Windows spooler support; authentication/authorization and HTTPS for hosted use. These are not marked complete. The app remains localhost-only.

## 2026-12-04 — Core parser and batch resource boundaries

- Read the repository working instructions, current status, latest session history and roadmap before selecting the next work.
- Continued only in fwjlh/ZplStuff on main.
- Added a 1 MB input ceiling to the public ZPL tokenizer so callers such as source inspection cannot tokenize a request before the renderer's own input validation runs.
- Added a 50,000-command tokenizer ceiling with a source-positioned ZPL007 error diagnostic.
- Added direct SQL validator limits independent of the Web service: 100,000 query characters, 20,000 lexical tokens and 256 nested block-comment levels.
- Changed template variable and substituted-output size accounting to compare against remaining capacity before addition.
- Changed batch generation to reject zero rows and null row entries, identifying the invalid one-based row.
- Changed aggregate batch output accounting to use remaining capacity before addition.
- Added regression coverage for each new parser/batch boundary. Corrected the SQL token-limit fixture so it stays below the separate query-character limit and reaches the token guard.
- Implementation commits: d0c945d105c1c3dbffc7c149aae60e590f188a67, 2290d9abc9190417c61fd6712d5c093bf5f993ae, d23650217d7f039b5b3d606e8276ba05cd8335ab, c629a6e97d2f39752002a31f3503f8d8f5b64d14, 2850830cb7ba75ead9f5c158900e4c5580b658da.
- Regression-test commits: d452790b9ab813ca7ee34ac114d664f577d1397e, e48bdba22d3c86c4bba8ee6969df1a1cbc3aca49, b636a543d14d05baa6f05c526217ed26ed36ddba, afb136a03fa122273f7b4d25eb9c3450aa4aeeec.
- Verification: source/test files were committed to main, but no .NET SDK is installed in this environment. Restore, build and xUnit tests were not run; no test pass is claimed.
- Next: continue with remaining roadmap work where authoritative source data and available execution hosts permit. Full .NET verification, genuine printer captures, Zebra custom/Asian conversion mappings, USB/spooler support and hosted authentication/HTTPS remain open.


## 2026-12-04 — Template persistence, validation and import boundaries

- Re-read the full working instructions, current status, latest session log and roadmap before selecting this batch; all work remained in fwjlh/ZplStuff on main.
- Saved template definitions now use a single opened asynchronous stream and enforce the 3 MB limit while reading, rather than relying on a separate FileInfo size check followed by an unbounded File.ReadAllTextAsync call.
- Template storage measurement now checks cancellation while enumerating, caps unexpected file counts at 50,500 and saturates byte accumulation rather than using LINQ Sum that can overflow. The final storage comparison uses remaining-capacity arithmetic.
- Saved-template sample-data totals now use remaining-capacity arithmetic rather than Enumerable.Sum.
- Template validation now checks sample-data count, case-insensitive duplicate names and the 1 MB aggregate data budget before ZPL/placeholder analysis. It creates one case-insensitive lookup for missing-variable checks instead of repeatedly searching the dictionary.
- Malformed-format diagnostics now calculate source line/column positions with one forward-moving cursor. Previously each diagnostic rescanned from the beginning, allowing many malformed placeholders in a 1 MB template to cause quadratic work.
- Database binary values now calculate the maximum permitted raw bytes from the remaining Base64 response budget before allocating the byte array. This avoids overflow in the previous `(length + 2) * 4` encoded-length calculation and prevents narrowing an oversized provider length to int.
- Excel imports now enforce the 5 MB aggregate result cap before adding cell lengths, reject trimmed column headers longer than 128 characters, and preflight byte-array Base64 expansion against the 32,000-character cell cap.
- Added regressions for oversized persisted definitions, storage above 500 MB, aggregate template sample data, duplicate case-insensitive validation keys, many malformed formatting positions, oversized Excel headers, aggregate Excel rows and oversized database binary results.
- Implementation commits: 913fef3736d720083a02c7a7bbc15571e6c51ebd (template persistence), 44d45d65d49a61193da8023ef4b5d3ebaa85d98d (template validation), 156047d90bbf8641386a1eadb2d61a93cae1f5ac (database binary results), 2c111a7865d7c62c2609bb60b1995da6f3ebe0fd and a54d254357d4864a102d53c32f4efb3fddbce288 (Excel import).
- Regression-test commits: 08d42dcf719cd531cff6f4efc8fa99361946ebe9, 43d92b0f98ca373388f10b0c6cf2480ac84ccba5, 7a1dfa0c6683fd6770b951b2e1c07f1643387d58 and 2451e89ab5206e1772eccd51b71ad2241d825bf4.
- Verification: committed files were read back from main. `dotnet --info` returned `bash: dotnet: command not found` (exit 127), so no restore, build or xUnit execution was possible. No tests are claimed to pass. Node.js 22.16.0 is present, but no repository Node verifier was executed in this batch.
- Next: full .NET 10 verification on the development machine; genuine printer-originated fixtures; source-backed custom ^CI remapping and remaining Asian tables; USB/Windows spooler; hosted authentication/authorization and HTTPS; then cross-platform published-output and physical print-quality validation. Hardware and authoritative mapping items remain open.


## 2026-12-04 — Labelary PNG chunk and palette validation

- Re-read the repository instructions, status, latest session log, decisions and roadmap before starting. Work remained exclusively in fwjlh/ZplStuff on main.
- Selected ten concrete PNG validation gaps inside the existing Labelary response boundary rather than fabricating printer captures or guessing Zebra character mappings that require external evidence.
- Hardened the PNG parser to reject non-letter chunk type bytes, a set reserved third-letter bit, and unknown critical chunks.
- Added palette invariants: no duplicate PLTE, PLTE must precede transparency and IDAT, RGB palette data must contain 1–256 complete entries, indexed images must have a palette, indexed palette entries cannot exceed the declared bit depth, and grayscale/grayscale-alpha images cannot carry PLTE.
- Added transparency invariants: tRNS must be unique, precede IDAT, use the colour-type-specific payload length, follow PLTE for indexed images and not exceed the palette entry count.
- Added eleven focused HTTP-level regression cases in a separate LabelaryPngStructureTests.cs file so the existing LabelaryVerifierTests.cs remains below the preferred source-file size. Tests construct CRC-correct malformed chunks so failures exercise structural validation rather than CRC rejection.
- Implementation commits: 1375d454114d5b0755439f526edc0966ac9d6112, 4cce7d41048e9970a1f4ad848ae324c82ffaa7d2, 364d22d74ed4550f5f12204950a37257e434b3e9, c6c3c76e060d04184c008e97cb4ca4fe452dbe70.
- Regression-test commits: 37a322c7918e98960b8546a7f14b81a7f443bc54, 5e367990669cec0f62bca2688cc8a98f19437c3c, 4b42aca1f98e5038cb790a476b833724e95c8f35, 9556298e26eeace67e9773088893132b95f067d1, f169c471454290986b7f6f6e21b45ff0017bac37, 4ab8787292169f67d3cd3388f7f4c90a7c1219a4, d18a699e8fae19d1a64836df7f4fc6369fdf7429, c888dac61bd83526b231d9126cb406d20ac1aa93.
- Roadmap commit: 74c08c1eecf1483a66bf9371cdb497a724125b4b; status commit: a133374c0c5062950e2bacf5c118f580bc9af316.
- Verification: changed source and test files were read back from main. dotnet --info returned bash: dotnet: command not found (exit 127); no restore, build or xUnit tests could run. Node 22.16.0 and npm 10.9.0 are available, but the browser verifier was not run because this batch changes C# only. No test pass is claimed.
- Next: continue with implementable work that does not invent hardware or authoritative mapping evidence. Genuine printer fixtures, Zebra custom/Asian mappings, Windows USB/spooler support, hosted authentication/HTTPS and the full .NET 10 verification remain release blockers.

## 2026-12-04 — Barcode proof-reading resource and input boundaries

- Re-read _lookatMe.md in full, activity/STATUS.md, the latest session log, activity/DECISIONS.md and docs/ROADMAP.md before work. Repository scope remained fwjlh/ZplStuff/main only.
- Selected ten production hardening items from the barcode proof-reading pipeline; hardware-originated fixtures, authoritative Zebra mappings, USB/spooler and hosted authentication remain evidence/platform/security-dependent and were not fabricated.
- Barcode scanner now rejects animated/multi-frame images rather than silently inspecting only one frame.
- Bounded decoded detections to 2,000 and individual decoded values to 4,096 characters; oversized values fail explicitly rather than disappearing from the report.
- Barcode detections are ordered by image Y/X with stable format/value tie-breakers. Degenerate or invalid decoder point geometry is omitted rather than generating zero-area overlays.
- Comparator now caps both expected and detected entries at 2,000, rejects null records and malformed detected values, and classifies missing static command/value expectations as inconclusive.
- Replaced repeated linear FindIndex/RemoveAt matching with a format/value dictionary of queues and a matched-index bitmap. Duplicate physical barcode occurrences remain one-to-one, while matching work is linear in expected plus detected count.
- Proof-read endpoint rejects negative label indexes and ZPL above 1 MB before image Base64 decoding, avoiding expensive image work for invalid requests.
- Added nine regression tests: comparison caps for expected/detected input, null entries, missing format, missing static command, and endpoint early rejection for negative page and oversized ZPL. Existing duplicate-value tests continue to cover one-to-one occurrence matching; tests remain unexecuted in this environment.
- Implementation commits: 4d584e2daf55530684ca88202806ed1cba4dbdc7, 5690b79370a802ef26baf4fe5f87857f2cee9cdd, 695ab5d7d659a800ba1c6ee58142709c078f41cf, d0554e383079d0a86c4403d2b682ca00efd9d16a, 503c9ff0f55b1c94154bc37c17e4e008e183d0e5.
- Regression-test commits: b8bbf70de476a4ea79705c8feb30ec6fd4c77020, f344729e381033855b1babba456c301a76a65641, 618df4d3487030459eb4a10f9f64d81536627d4b.
- Roadmap commit: 566cd5ac6cd0430a7fe21526ee094fe77f8fe194. Status commit: 909892530dcd66f760295ffd00a61d591d37cafc.
- Verification: changed implementation and test files were read back from main; source/test files remain below 20 KB. `dotnet --info` returned `bash: dotnet: command not found` (exit 127), so no restore, build or xUnit tests could run. No test pass is claimed.
- Next: continue with implementable production hardening. The full .NET 10 verification, physical-printer fixtures, authoritative ^CI remapping/Asian tables, Windows USB/spooler, hosted authentication/HTTPS, and cross-platform published-output/physical print validation remain release blockers.

- Follow-up geometry review found that linear barcode decoders commonly return a horizontal line (zero-height point span). Preserved that valid information as a one-pixel-thin overlay, while still omitting point-only geometry. Added an explicit height assertion to the existing rendered Code 128 regression. This avoids hiding ordinary linear barcode locations.
- Geometry follow-up implementation commit: f872e8ccb0dc531a9fa39f5faf2e857069e3764b; regression commit: 2c81cee4fc0a4c3a6aea530acaf09b1228b8cc86; roadmap clarification: 05a062d0288fee153eb2509ac680327322b87a05. Status pointer update: c1dffd9d63881ea032568115d5550456a4f621d0.

- Continued into the next implementable barcode-path issue: the ZPL extractor could previously accumulate up to the tokenizer's 50,000-command ceiling, only for the comparator to reject the result after image decoding. Added a 2,000 barcode-field extraction cap and reordered the endpoint to extract/validate ZPL expectations before decoding image bytes.
- Added a Core regression for 2,001 barcode fields and an HTTP regression proving the endpoint rejects that ZPL before attempting to decode intentionally invalid image Base64.
- Follow-on implementation commits: 20eb78940e9e167612ecac4bb193ab4d8517ca25, 8e101a5a994ec465e59e8780410e72d062edf38b. Regression commits: e8c4b368c91dd5602526fec3575e6de28104ab39, 5391c0f2ac6cefc086ca896003c19cd2dda29348. Roadmap commit: 28ffd4671fd3714652f8ff02baa6f0c3498556fa. Status commit: 5e5aba3ab9c83e3bb3154ab435a73ee9bc0c8d9e.
- These additional regressions are also authored but unexecuted because the .NET SDK is unavailable.

- File-size review caught the Core barcode expectation extractor crossing the repository's 25 KB hard ceiling after adding its new guard. Moved the existing immutable character mapping tables into ZplBarcodeCharacterTables.cs; the extractor is now about 23.4 KB and the table file about 1.8 KB. Both remain below the hard limit.
- Size refactor commits: b60a547b54479b5514529e28d0b188a9dd1bbcaa (extractor) and fd91daccc5719e15a760c53a9ab299536029ff80 (new table file). No behavior change; .NET verification remains unavailable. Final status pointer: 985453302f2c864ee4f82b7d5372cec6a8cd0b21.

- Final immutability review of the extracted mapping tables changed the mutable arrays to private backing storage with read-only span/list views; the read-only list wrapper is cached rather than allocated for each access. Existing national-set decoding continues to use the same table data.
- Immutable-table commits: ef2930854c1a17bc6125d07ff48dad6c9dabbf09, b892155e952a858b98762c004988bbd5a772de0a, a53383dbe992ba5501092f626f6e6fce65797b18. Status pointer: 5c3eadf28119b8ec592386c9910147f8afd0183f. Existing mapping regression tests are authored but remain unexecuted.


## 2026-12-04 — XLSX package entry safety

- Re-read `_lookatMe.md`, the current status, decisions, latest session history and roadmap before choosing this work. All changes are confined to `fwjlh/ZplStuff` on `main`; no workflows or unrelated repositories were touched.
- The roadmap's remaining hardware, authoritative Zebra mapping, hosted-authentication and full .NET verification gates cannot be honestly completed without their required evidence or hosts. Continued with a production input-boundary task that can be implemented and regression-tested in the existing Excel importer.
- Added ten XLSX ZIP package checks before ExcelDataReader opens the package:
  1. Internal entry names must be present and no longer than 512 characters.
  2. Rooted package paths are rejected.
  3. Backslash separators are rejected; Open XML part paths use forward slashes.
  4. Empty interior path segments are rejected.
  5. Dot and parent-directory segments are rejected.
  6. Colon and control characters are rejected in package paths.
  7. Duplicate part names are rejected case-insensitively to avoid ambiguous package lookup.
  8. Each expanded entry is capped at 20 MB, in addition to the existing 50 MB aggregate expanded-size cap.
  9. Directory entries cannot carry file content.
  10. Unix symbolic-link and unsupported special-file entries are rejected.
- Extended the Open XML test-workbook builder to add adversarial ZIP entries and metadata. Added ten regression test cases/theories covering every new rejection boundary, including a compressed entry whose expanded content exceeds the per-entry limit.
- Implementation and regression-test commit: `0dd44043e9bb2ab8d231e858000fa0acbdea5cfe`.
- Read back all three changed source/test files from `main`; verified the importer is 12,159 characters, test helper 4,647 characters and test suite 5,997 characters, all below the 25 KB hard limit.
- Environment check: Node.js `v22.16.0` is present. `dotnet --info` fails with `dotnet: command not found` (exit 127), so restore, build and xUnit execution are unavailable. The new tests are authored but unexecuted; no passing test claim is made.
- No physical-printer captures, authoritative Zebra custom/Asian mappings, USB/spooler adapter, hosted authentication/HTTPS, or cross-platform publish validation are claimed complete. The app remains localhost-only.
- Next: continue with another implementable production boundary while preserving those release gates and the user's later Windows big-bang verification plan.


## 2026-12-04 — XLSX path and metadata consistency

- Continued against the six next release blockers: full .NET verification, genuine printer captures, authoritative Zebra custom/Asian mappings, Windows USB/spooler and hosted authentication/HTTPS. Those still require the development machine, physical hardware, authoritative mapping data or deployment/security design; no synthetic evidence or guessed mappings were introduced.
- Added six more production checks to the XLSX package preflight:
  1. Limit each internal path segment to 255 characters.
  2. Reject segments ending in a dot.
  3. Reject segments ending in a space, avoiding cross-platform filename ambiguity.
  4. Require Unix directory/regular-file mode metadata to agree with whether the ZIP path is a directory.
  5. Reject DOS directory attributes on non-directory paths.
  6. Reject entries with non-zero expanded length but zero compressed length.
- Added regression coverage for each condition. The ZIP fixture helper can mutate a central-directory compressed-size field to create the malformed metadata case.
- Implementation/test commit: `3dacd87531450a86e459dce83d1c0309bce056ef`.
- Read back all three changed files from `main`: importer 13,238 characters; ZIP helper 5,737; Excel test suite 7,152. All remain below 25 KB.
- .NET execution remains unavailable (`dotnet --info`: command not found, exit 127). Tests are authored but not run; no build or test pass is claimed.
- Next: continue only with evidence-backed, host-independent production work until the external release gates can be completed on the user's development machine and hardware.


## 2026-12-04 — Zebra custom ^CI source/destination remapping

- Read the repository instructions, current status, latest session history and engineering decisions before changing source.
- Used Zebra's official ^CI command reference to confirm the x.14+ firmware boundary, supported character-set range (0-13), pair direction (input destination byte maps to output source character position), decimal byte range and 256-pair limit.
- Added a dedicated character-set state reader and applied validated custom mappings before the existing single-byte decoder. Both literal ASCII field data and ^FH byte sequences now use the same mapping semantics.
- Invalid/incomplete/out-of-range mappings, duplicate destination bytes and unsupported code-page combinations remain inconclusive rather than guessed.
- Added regression tests for mapping direction, literal and hexadecimal field data, multiple mappings, state reset, invalid values, duplicate destinations and the 256-pair boundary.
- Implementation commit: a5375ad4354650854a11b2db96c2366292dec539.
- No .NET 10 SDK is available in this environment. Restore, build and xUnit tests were not run; no pass is claimed.
- Next: preserve physical printer captures and Asian conversion tables as evidence-gated work; then implement Windows USB/spooler and hosted authentication/HTTPS only with the required Windows host and deployment identity-provider configuration. Full .NET 10 verification and cross-platform publish validation remain open.


- Follow-up review recalculated the multi-pair fixture output: the A→B and X→Z mappings transform AXYZ to BZYZ. Corrected the regression expectation before final verification. Test-only commit: 64e672dbb973bb7e2389a3e08c7cef0c5e7d6f69.


## 2026-12-04 — Barcode proof-reading image and payload hardening

- Re-read _lookatMe.md, activity/STATUS.md, activity/SESSION-LOG.md, activity/DECISIONS.md and docs/ROADMAP.md before making changes. Scope remained fwjlh/ZplStuff on main only.
- Reviewed the current barcode scanner, comparator, proof-read endpoint and regression suites. Chose six source-backed hardening improvements that can be implemented without physical printer evidence.
- The scanner now rejects Base64 whitespace before allocation/decoding, accepts only PNG/JPEG, caps each image axis at 12,000 pixels in addition to the 12-million-pixel area ceiling, and checks decoded bitmap dimensions against codec metadata.
- Whitespace-only barcode values are retained through scanner filtering, comparator validation and detection indexing; previously they were incorrectly treated as absent even though spaces can be valid barcode payload data.
- Barcode overlay bounds are now calculated in one pass without temporary LINQ arrays.
- Added regression tests for whitespace Base64 rejection, unsupported BMP format, overlong single-axis images and whitespace-only barcode matching. Existing PNG/JPEG scan and overlay geometry tests remain in place.
- Implementation/roadmap commit: a0321899401399001ba1592ae1da86db45cb0136. Comparator/BMP-fixture correction commit: e0a90966eeaeef4bdf51afb8cee5caa8f838e497.
- Read back implementation, comparator, tests and roadmap from main. Changed source/test files remain below 10 KB and therefore below the 25 KB hard limit.
- No .NET build or test command was run: this GitHub-only execution environment does not expose a .NET 10 execution host. Tests are authored but unexecuted; no pass is claimed.
- Next: work on evidence-independent production hardening while keeping full .NET verification, printer-originated fixtures, hosted authentication, USB/spooler adapters and cross-platform publish validation as explicit release gates.


## 2026-12-04 — Bounded ZPL diagnostics across the inspection pipeline

- Re-read the canonical repository instructions, current status, session log, engineering decisions and roadmap before beginning this follow-on batch. Stayed within fwjlh/ZplStuff on main.
- Reviewed the tokenizer, structure analyzer, parameter analyzer, inspector and their regression suites.
- Added ZplDiagnosticCollector with a shared 2,000-diagnostic limit and one terminal ZPL008 suppression diagnostic carrying the source position where the budget was exceeded.
- Tokenizer now bounds invalid-introducer and malformed-input diagnostics; structure and parameter analyzers stop at the same bound; ZplInspector caps the combined result so the three independent sources cannot multiply the response size.
- Added regressions for 3,000 malformed introducers, 3,000 nested format starts, 3,000 invalid field origins and a combined inspection that produces errors from multiple analyzers.
- Implementation commit: b95257aedd277c0a4629fab0cbb1fbd77b670d8a. Combined inspector and regression commit: 5b38143448bbb86dc353d45ab6a69db6a52bfcca.
- Roadmap updated to record the aggregate cap and early-stop behaviour. Changed source/test files were read back from main and remain well below 25 KB.
- No .NET SDK execution host is exposed in this GitHub-only environment. Build and tests were not run; no passing result is claimed.
- Next six release gates: (1) full .NET 10 restore/build/test/coverage; (2) physical printer-originated compatibility captures; (3) authoritative Asian conversion tables; (4) Windows USB/spooler adapter and device validation; (5) hosted authentication/authorization/HTTPS; (6) Windows/Linux/macOS published-output and native-renderer validation. Commercial dependency/licence and product-terms review also remains a release prerequisite.


## 2026-12-04 — Per-client API resource budgets

- Re-read `_lookatMe.md`, `activity/STATUS.md`, the current session log, decisions and roadmap before starting. Repository scope remained `fwjlh/ZplStuff` on `main` only.
- The roadmap still has six external release gates: full .NET 10 verification, printer-originated compatibility captures, authoritative Asian conversion tables, Windows USB/spooler, hosted authentication/HTTPS and cross-platform publish validation. These cannot be truthfully closed without the development SDK, real printer evidence, authoritative tables, Windows hardware/deployment configuration and target operating systems.
- Added production request throttling rather than fabricating completion of those external gates:
  - 120 requests/minute per direct client address for ordinary API operations.
  - 20 requests/minute for local rendering, template preview/batch, Labelary verification, database query and Excel import.
  - 3 requests/minute for printer test-print and encrypted database-vault unlock.
  - No queue, to avoid holding excess attacker-controlled work in memory.
  - HTTP 429 with a 60-second Retry-After response.
  - Non-API static assets bypass API quotas; direct connection addresses are used and forwarded headers are not trusted.
- Added six TestServer integration tests for each budget class, independent budgets and static asset exclusion.
- Implementation commit: `3f733888cb593437b588842c4ce55782a00bb3c3`. Test commit: `ed95ba9493f4cd9937de7847ecbd9c17af624618`. Program wiring: `ae7a32e3fce1b1b0630941eaa85e24ab082afe83`. Namespace fixes: `c0b43a932bb40c51367bee8f09fa9f91965a1a4f`, `3ef7a7542fb95d502462ffaeffbf3c48699faaf9`. Roadmap commit: `a56b1080275fe4d5c166951e108d90a10bc2a735`. Status commit: `22df3bc10337fcb991c4a7b9f0ea0c9b4aa79c75`.
- No .NET SDK is available; restore/build/xUnit tests were not run. No passing result is claimed.
- Next: continue evidence-independent production hardening, but keep all six external release gates visible and do not enable network hosting before real authentication/authorization is implemented.

- Environment verification command: `dotnet --info` returned `bash: dotnet: command not found` (exit 127). Restore, build and xUnit execution were therefore not possible.


## 2026-12-04 — Bounded API limiter state and endpoint-specific abuse budgets

- Re-read `_lookatMe.md` in full, `activity/STATUS.md`, the latest session log, `activity/DECISIONS.md` and `docs/ROADMAP.md` before changes. Repository scope: `fwjlh/ZplStuff` only, branch `main`.
- Identified an unbounded-state weakness in the previous per-client limiter: attacker-controlled source-address rotation could create an unbounded number of fixed-window limiter partitions.
- Replaced direct address strings with deterministic hashes into 256 client buckets per category. IPv4-mapped IPv6 normalizes before hashing. This bounds limiter state even when clients rotate addresses; the trade-off is that unrelated clients can share a bucket and receive a stricter combined quota.
- Added dedicated operation budgets: printer TCP/SGD probes 10/minute; database connection tests 5/minute; profile mutations 20/minute; template operations 30/minute. Existing test-print and vault unlock remain 3/minute; rendering/database query/Excel and expensive template operations remain 20/minute; ordinary API remains 120/minute.
- Ordered route classification so expensive template routes retain their stricter budget instead of being caught by the broader template-write category.
- Added regressions for the four new route budgets and the bucket-range/IPv4-mapped identity properties; corrected the general API test to exercise a general route rather than the newly throttled template route.
- Implementation: `541d954fa0f2e8c79325dbe449bbbaa1dd2ff985`, `3bb0ff2dd9d55ef0edf9accfdd3d1ebf05a95e09`. Test updates: `8c3c319d97946f76561d0db894a1541bdf61a9e8`, `d1d553b7f28bb63b8e770beb51df70e600f86693`, `2b57f8b796f9a2ab8b97d54a9982ab3c031da310`. Roadmap: `fa5e063f34a13d91eb19699ece9bc451e5a595d7`. Status: `8a8b80b6411f9b1d97d958849d128ce3c179ea61`.
- GitHub readback and source inspection completed after the commits. .NET SDK unavailable; `dotnet --info` is not executable here, so no restore/build/tests ran. No test pass is claimed.
- Next six external gates remain open: full .NET 10 verification, genuine printer captures, authoritative Asian conversion tables, Windows USB/spooler, hosted authentication/HTTPS, and cross-platform published-output validation.


## 2026-12-04 — XLSX actual decompression boundary

- Re-read `_lookatMe.md`, `activity/STATUS.md`, the latest relevant activity log, `activity/DECISIONS.md` and `docs/ROADMAP.md` before changes. Repository scope: `fwjlh/ZplStuff` only, branch `main`.
- The six unfinished release gates are still .NET 10 full verification, genuine printer captures, authoritative Asian mappings, Windows USB/spooler, hosted authentication/HTTPS and cross-platform publish validation. Hardware, authoritative references and target systems are unavailable here; no evidence was fabricated.
- Reviewed `ExcelWorkbookReader.ValidateExpandedWorkbook`. It previously trusted ZIP central-directory uncompressed lengths and only summed metadata; it did not actually decompress entries before ExcelDataReader processed them.
- Replaced metadata-only summing with bounded streaming decompression of every XLSX entry before workbook parsing. The preflight uses one fixed 64 KB buffer, checks actual per-entry bytes against the declared length and 20 MB cap, checks aggregate actual bytes against 50 MB, and rejects shorter-than-declared streams. It does not allocate based on untrusted entry lengths.
- Added a fixture helper to mutate central-directory expanded-length metadata, plus regressions for both under-reported and over-reported expanded sizes.
- Production: `2c87ce1eaafe6b864393c85b30cf9ac91e77c665`. Fixture: `2e0a01117c917a95f6cc5ae3c8f47557a6dedea2`. Tests: `80832dccacc00b53084f246b02987f436dc923c5`. Roadmap: `e5299c5fa2381b6c148cafd99449839c8cecb630`. Status: `4cc125e29a795f4f72e8177c2bbca7763f5b26e6`.
- Readback of the changed source, fixture helper, tests and roadmap is required after this log update. No .NET SDK is installed; no restore/build/test ran. No test pass is claimed.
- Next: continue safe, evidence-independent production work; preserve all six external release gates until their required evidence and target environments exist.


## 2026-12-04 — Template storage reparse-point protection

- Re-read the repository's full operating instructions, current status, latest activity history, roadmap and engineering decisions before beginning. Scope remained `fwjlh/ZplStuff` on `main` only.
- Reviewed template persistence and its regression suite. The store previously combined validated GUID identifiers with filesystem paths but did not reject a symbolic link/reparse point planted beneath the configured data directory.
- Added canonical path containment checks and rejection of existing symbolic-link/reparse-point components beneath the trusted data root. The checks cover the Templates directory, template-ID/version directories and definition/version file paths before the store uses those paths.
- Added a regression that links the Templates directory to an external target and asserts the save fails closed without writing into that target. Hosts that cannot create symbolic links due to OS permissions or platform support skip the symlink-specific assertion; the production guard remains active.
- Production commit: `991d6ce3f1cd8a6c62cc20784df541a1f8adeaa2`. Regression test commit: `26ccbfed46b195ee2b76a1023e9b280331ae20bd`. Roadmap commit: `4eca9e799dced14989358346273a62c8b95a65a9`. Status commit: `7196d7f96cb35cd76d9f530a44c94a09a2f18943`.
- Readback verification is required after this activity entry and status pointer refresh.
- Environment check: `dotnet --info` returned exit 127 (`dotnet: command not found`). Restore, build and xUnit tests could not run; no passing result is claimed.
- The six release gates remain open: full .NET 10 verification; genuine printer captures; authoritative Asian mappings; Windows USB/spooler; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS publish validation. The application remains localhost-only.

- Follow-up: expanded the symlink regression suite beyond the Templates root to cover a linked template-ID directory and a linked saved-definition file. Commit: `154e01b8304706cbc8de51a9ba75f36863570ee4`. Tests are authored but unexecuted because the .NET SDK is unavailable.


## 2026-12-04 — Local database and printer profile storage hardening

- Re-read `_lookatMe.md` in full, `activity/STATUS.md`, the latest relevant session log, `docs/ROADMAP.md` and `activity/DECISIONS.md` before changing code. Repository scope stayed `fwjlh/ZplStuff`, branch `main`.
- The six unfinished release gates remain .NET 10 full verification; physical printer-originated fixtures; authoritative Asian conversion tables; Windows USB/spooler support; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS publish validation. These require unavailable SDK, hardware, authoritative data or target environments. No evidence was fabricated.
- Audited both local profile stores. The encrypted database vault and saved printer profiles trusted their configured filesystem paths and could follow pre-planted symlinks/reparse points.
- Canonicalized both store file paths and added path-component checks before status, read and atomic-write operations. Checks reject symbolic links, dangling links and reparse points; temp paths and replacement destinations are checked too.
- Added owner-only Unix permissions: storage directories 0700 and profile/temp files 0600. The encrypted vault applies restrictive permissions before reading existing profile data and after atomic writes; printer profile persistence applies the same permissions to its local configuration.
- Database production commits: `ba8478809fbc6e6b0178d0e3be0ae98e484ab3e4`, `f880123737dc04f24271cf2ab5c3e4277d57b654`, `fe75f2f4e2a449b5528402ddd7e38d7b5743ad0c`. Database test commits: `96ad1c2aab8863705a8df2857d06070bca73ea41`, `8503b7f2173d0c480b4ee74f712d56eb71a80ef0`.
- Printer production commits: `da20bc4a1b6c019e3701a4a8e7bf4f312e2ec8d1`, `2cb59e3028ebabf51050d08250aaccdc13163f6e`, `d0f7890ecb51632cf8b8a10d4e711166ade86d24`. Printer test commits: `e7a6443fda5cdcd6b2e967e2f98b26ff1cdef726`, `fea5198f5de0ff754df6a2f20bc54033b4e82a24`.
- Roadmap commit: `f352f745de4adae0641dd67a4c15eca8de69b369`. Decision commit: `324517b31138c67fa91b6fb7c70a7e39f9c9572b`. Status commit: `bf17e5e62dca821d01a340cfc6c52fa373a06e99`.
- Validation command `dotnet --info` returned `bash: dotnet: command not found` (exit 127). Restore/build/xUnit tests were not run. No pass is claimed.
- The path checks reduce pre-planted link attacks but are not a guarantee against a privileged local process racing path replacement. No remote hosting was enabled.
- Next: verify committed source/test/docs by reading them back, then continue with evidence-independent production hardening while keeping all six external release gates open.


## 2026-12-04 — Quoted SQL, database-session and loopback request hardening

- Re-read `_lookatMe.md` in full, `activity/STATUS.md`, the latest session history, `docs/ROADMAP.md` and `activity/DECISIONS.md` before work. Repository scope remained `fwjlh/ZplStuff` on `main`.
- Reviewed the SQL lexical guard, database query result conversion, SQL Server connection construction and loopback request middleware against the hostile-input requirement.
- Implemented ten production safeguards:
  1. Quoted SQL identifiers now count toward the 20,000-token ceiling, closing a token-budget accounting gap.
  2. Bracketed, double-quoted and backtick-quoted identifiers are inspected rather than skipped blindly.
  3. Quoted `XP_` and `SP_` call targets are rejected, including case variants and trailing whitespace.
  4. Quoted `OPENROWSET`, `OPENQUERY` and `OPENDATASOURCE` call targets are rejected.
  5. Quoted SQLite `load_extension` call targets are rejected.
  6. Known SQL Server server-side file-reading functions (`fn_xe_file_target_read_file`, `fn_get_audit_file`, `fn_trace_gettable`, `fn_dblog`, `fn_dump_dblog`) are rejected in quoted and unquoted form.
  7. SQL Server query connections now disable physical connection pooling.
  8. SQL Server query connections explicitly disable connection-string security-info persistence.
  9. Database result column names must be non-empty, at most 256 characters and free of control characters.
  10. Provider-specific scalar result types outside the explicit bounded conversion allowlist are rejected instead of being materialised/stringified through a generic fallback.
- Loopback request protection now requires an exact same-origin `Origin` header for POST, PUT, PATCH and DELETE. GET, HEAD and OPTIONS remain usable without Origin for local navigation and read-only clients. Added method-matrix regression coverage.
- Regression coverage includes dangerous quoted function targets, quoted-identifier token exhaustion, benign quoted reserved words, SQL Server connection-builder security settings, blank/control/oversized result-column names, and state-changing versus safe HTTP methods.
- Implementation/test commits: `e6d4e422ad3c5058f96ee8bc43dd74bc9389bc64`, `99f855d1650943d2337d41cccffe3e05d6a974a9`, `32f3459845ca72c7c4a8d211c20be3ca40817bc4`, `542eca60fc5b76951f893ceab4a4aa71caddb051`, `0a3cb14ce1fb5eb05193e3fb8933382658604b9a`.
- Documentation, decision and roadmap commit: `d8ce378748af7362519825c39ea73264c0f23f62`.
- Verification: GitHub source/test readback is required after this entry. `dotnet --info` returned `dotnet: command not found` (exit 127), so restore, build and xUnit tests were not run. No passing test result is claimed.
- The application remains loopback-only. The SQL lexical guard is still defence in depth, not a substitute for SELECT-only database permissions. The six external release gates and commercial dependency/licence review remain open.


- Follow-up verification: fetched the committed SQL guard, Core regression suite, database query service and Web tests, loopback middleware and tests, security/database docs, roadmap, decisions, status and session log back from `main`. All expected implementation and regression markers were present.
- Readback sizes: `ReadOnlySqlValidator.cs` 8,536 chars; `ReadOnlySqlValidatorTests.cs` 5,196; `DatabaseQueryService.cs` 13,343; `DatabaseQueryServiceTests.cs` 17,939; `LoopbackOnlyMiddleware.cs` 3,176; `LoopbackOnlyMiddlewareTests.cs` 9,525. All changed code/test files are below the 25 KB hard limit and preferred source files are below 20 KB.
- Recursive tree readback: 137 tracked files; no `.github/workflows/` entries. Main points to the status commit `5e2f0b0c9594580212978d0c486337aed23023dd` before this readback note.
- Environment test: `dotnet --info` returned `bash: dotnet: command not found` (exit 127). Build/test execution remains blocked, not passed.


## 2026-12-04 — Zebra SGD response validation hardening

- Re-read the complete repository instructions, status, latest relevant session log, roadmap and decisions before starting. Worked only in `fwjlh/ZplStuff` on `main`.
- The next release gates remain .NET 10 restore/build/test/coverage and golden-image verification; genuine printer captures; authoritative Asian conversion tables; Windows USB and spooler adapters; hosted authentication/authorization/HTTPS; and Windows/Linux/macOS publish validation. Hardware, authoritative source material, SDK and deployment hosts are not available in this execution environment.
- Reviewed `PrinterService` and its TCP/SGD regression suite. The printer endpoint is an untrusted network peer even when the profile is locally configured. Existing bounds were retained and parsing was tightened.
- Implemented ten grouped production safeguards:
  1. Both Zebra response paths use one named 512-byte response limit.
  2. Both paths validate the entire line as printable ASCII rather than applying inconsistent checks.
  3. CR is accepted only as the final byte before LF; embedded CR is rejected.
  4. Empty SGD response lines are rejected.
  5. Product names are limited to 128 characters.
  6. Product names with embedded quotes or surrounding whitespace are rejected.
  7. Host-identification values must be enclosed in one matching quote pair.
  8. Embedded quotes and malformed field counts are rejected in host-identification records.
  9. Printhead resolution is accepted only for 6, 8, 12 or 24 dots/mm; other values do not produce a claimed device identity.
  10. Raw system status is exposed only for exactly seven quoted, non-empty alphanumeric fields, each no longer than 32 characters; malformed status is discarded.
- Added TCP fixture regressions for embedded carriage returns in identity/status, unquoted identity, unsupported resolution, embedded product-name quotes, overlong product names and malformed status field counts. Existing tests cover valid identity/status, incomplete lines, binary responses and oversized replies.
- Implementation commits: `3d6cad27f0b0e009e36b1642d28baeecb29092ac`, `e21284c875bc1174945fdfcb856faf3e89e4cf9a`, `2b06cbc987f2c05eff52bb96d5a20efac86e74ef`, `fb88539756b907a0908160f9f5415f630ff8176a`, `1ef9ee77eb690f15b5cec3dd59b0f7bae50bf5da`, `1549e5dc9f69d2b001fbd590f7bcedc216abf7fc`. Test commits: `0eab102c7871097689f4ed06f6f33b37cfc32f3e`, `035f2212e6fc42a57a3baa001d33dc97bd28317d`. Documentation/roadmap/decision commit: `ba9343926a9def1f9d072a17e92b35cffc439145`.
- Source file size: `PrinterService.cs` 19,289 characters; boundary tests 14,251 characters. Both are below the 25 KB hard limit and the source is below the preferred 20 KB threshold.
- `dotnet --info` was attempted in the execution environment and returned exit 127 (`dotnet: command not found`). Restore, build and xUnit tests were not run. No pass is claimed.
- Next action: read back all changed source, tests, documentation and activity files from `main`; refresh status pointers; continue with evidence-independent hardening. No workflows were added and the application remains localhost-only.


- Readback verification completed from `main`: printer service, boundary tests, security documentation, roadmap, decisions, session log and status were all fetched after the commits. Every expected source/test/documentation marker was present.
- Final changed-file sizes: `PrinterService.cs` 19,289 characters; `PrinterServiceBoundaryTests.cs` 14,251; `SECURITY.md` 6,911; `ROADMAP.md` 17,254; `DECISIONS.md` 6,235. All code/test files are below 25 KB; source remains below the preferred 20 KB threshold.
- Recursive Git tree verification: 137 tracked files and no `.github/workflows/` paths. Current main before this final readback log commit: `551a4e0b3bb84d8de59d4beb260a81239cbf2e4e`.
- Build/test availability check repeated: `dotnet --info` exits 127 because dotnet is not installed. No restore, build or xUnit tests were run. This remains a development-host blocker, not a successful test result.


## 2026-12-04 — Labelary response and PNG parser hardening

- Re-read `_lookatMe.md` in full, `activity/STATUS.md`, the latest relevant session log, `docs/ROADMAP.md` and `activity/DECISIONS.md` before work. Scope remained `fwjlh/ZplStuff` on `main` only.
- Reviewed the Labelary HTTP integration and PNG parser. The external service response and all PNG metadata are treated as untrusted input.
- Implemented ten production safeguards:
  1. Require HTTP 200 rather than accepting arbitrary successful 2xx responses.
  2. Disable automatic redirects on the named Labelary HTTP client, preventing external redirect destinations from being followed implicitly.
  3. Reject null HttpClient arguments explicitly.
  4. Reject null render-request arguments explicitly.
  5. Validate the X-Total-Count header before reading the response body.
  6. Reject remote page counts above 100, matching the supported label-index range and preventing attacker-controlled multi-page work amplification.
  7. Cap PNG chunk count at 4,096 to bound CPU work on tiny ancillary chunks within the 20 MB response limit.
  8. Count zero-length IDAT chunks as the beginning of the image-data ordering region.
  9. Reject PLTE and tRNS chunks after any IDAT chunk, including an empty one.
  10. Require indexed-colour PLTE before any IDAT and reject non-contiguous IDAT sequences even when the first IDAT is empty.
- Added `LabelaryPngOrderingTests.cs` covering empty-IDAT ordering bypasses, late palette/transparency chunks, indexed-colour palette ordering, excessive chunk counts, non-200 statuses/redirects, page-count overflow and null arguments.
- Production commits: `8d2c1db84f935938292fc35df088a10c24380546`, `9849fbbae784f6ade8c0f053b57277209ddcf546`. Regression commit: `3eec08fc977ef8fe3643efbaa488b2bfa1b78c2f`. Security/roadmap/decision documentation: `121ed9984c82bcf519e605ce3f490d490d4b7bd7`.
- Source size: `LabelaryVerifier.cs` 11,128 characters; new test file 6,749 characters; `Program.cs` 1,837 characters. All remain below the preferred 20 KB source threshold and 25 KB hard limit.
- Attempted `dotnet --info` using the execution shell; result was `dotnet: command not found`, exit 127. Restore, build and xUnit tests could not run; no pass is claimed.
- Next: refresh status pointers, read back every changed file from `main`, verify file sizes and ensure no workflows were added. Preserve the six external release gates: .NET 10 full verification; genuine printer captures; authoritative Asian mappings; Windows USB/spooler; hosted authentication/authorization/HTTPS; and cross-platform published-output validation. Application remains localhost-only.


- Final readback completed from `main`: `LabelaryVerifier.cs`, `Program.cs`, `LabelaryPngOrderingTests.cs`, `SECURITY.md`, `ROADMAP.md`, `DECISIONS.md`, `SESSION-LOG.md` and `STATUS.md` were fetched after commits. All 18 source/test/docs/status assertions passed.
- Readback sizes: Labelary verifier 11,128 characters; Program 1,837; new PNG ordering test file 6,749; security documentation 7,270; roadmap 18,227; decisions 6,665. Changed source/test files remain below 25 KB and the source files remain below 20 KB.
- Recursive tree: 138 tracked files and zero `.github/workflows/` entries. Current main before this verification note: `5e871738902cbb97465eeafd0c07a74631730d6c`.
- .NET environment was checked directly with `dotnet --info`; shell returned exit 127 (`dotnet: command not found`). No restore, build or xUnit tests were run. This is recorded as blocked, not passed.


## 2026-12-04 — API null-body and Excel upload boundary hardening

- Re-read _lookatMe.md in full, activity/STATUS.md, the complete session log, docs/ROADMAP.md and activity/DECISIONS.md before starting. Worked only in fwjlh/ZplStuff on main.
- Reconciled the five unchecked roadmap gates and the ten-item release-gate list. .NET 10 restore/build/xUnit/coverage and golden-image verification, genuine printer captures, authoritative Asian mapping data, Windows USB/spooler and hosted/cross-platform validation remain environment- or evidence-dependent; no unsupported completion claims were made.
- Audited all HTTP POST endpoint groups for JSON null request bodies. Added early HTTP 400 responses before request property access on 17 routes:
  1. Local render.
  2. Template-variable inspection.
  3. Template validation.
  4. Template preview.
  5. Template batch.
  6. Explicit Labelary verification.
  7. Database profile unlock.
  8. Database profile save.
  9. Database profile connection test.
  10. Database query.
  11. Database-to-template batch.
  12. Printer profile save.
  13. Printer TCP connection test.
  14. Zebra identity query.
  15. Zebra inspection query.
  16. Confirmed printer test-print.
  17. Saved-template creation.
- Hardened Excel upload handling: reject missing, empty or over-10-MB multipart files before opening their streams; independently reject null/blank, over-255-character, path-bearing or control-character filenames in ExcelWorkbookReader.
- Added HTTP integration coverage that submits JSON null to all 17 routes and expects HTTP 400. Added Excel reader tests for null, traversal, backslash, control-character and overlong filenames, plus endpoint tests for empty and over-limit uploads.
- Implementation commit: 03eee789cd600712b28116b2a7be18af650b1372. Regression commits: d4eb1c0f75656c28048ef90ea5da4a8110ef461c. Security/roadmap/decision commit: c8aa2cba98a19de82f596a882a8e9ab0eaf7e3a0.
- Readback is pending; source/test limits checked before commit: RenderingEndpoints 5,922 chars; DatabaseEndpoints 7,523; PrinterEndpoints 6,937; TemplateEndpoints 4,730; ExcelWorkbookReader 14,322; EndpointIntegrationTests 22,125; ExcelWorkbookReaderTests 8,885. All changed source files remain below the 20 KB preferred threshold and all files below the 25 KB hard limit.
- dotnet --info was attempted in the execution shell and returned exit 127 (dotnet: command not found). Restore, build and xUnit tests could not run. No test pass is claimed.
- Next: fetch all changed source/tests/docs/activity files from main, verify route guards and test markers, refresh status pointers, and preserve the ten external release gates. No workflows were added; the application remains localhost-only.


- Final readback completed from main after implementation and documentation commits. Re-fetched all 12 changed files: four endpoint groups, Excel reader, both regression suites, SECURITY.md, ROADMAP.md, DECISIONS.md, SESSION-LOG.md and STATUS.md.
- Readback assertions all passed: 17 route guards (6 rendering, 5 database, 5 printer, 1 saved-template); null-body integration coverage; Excel filename and upload bounds; filename regressions; roadmap/security/decision/session/status markers; file-size limits; and no workflow paths.
- Readback sizes: RenderingEndpoints 5,922; DatabaseEndpoints 7,523; PrinterEndpoints 6,937; TemplateEndpoints 4,730; ExcelWorkbookReader 14,322; EndpointIntegrationTests 22,125; ExcelWorkbookReaderTests 8,885 characters. Changed source remains below 20 KB and every changed code/test file below 25 KB.
- Recursive tree: 138 tracked files; zero .github/workflows entries. Main before this verification-log update: f2a3ba561940e75c8aab23ff8c8bba4d6a7a9158.
- Build availability reconfirmed with dotnet --info: command not found, exit 127. Restore/build/xUnit remain unrun; no pass claimed.


## 2026-12-04 — Proof-reading and template-analysis abuse budgets

- Re-read the repository instructions, status, roadmap, decisions and latest activity history before work. Scope remained `fwjlh/ZplStuff`, branch `main` only.
- Audited the API rate-limit route classifier against CPU-heavy endpoint groups. Found that image-based barcode proof-reading was falling through to the general 120-request-per-minute budget, despite decoding attacker-controlled image bytes and invoking multi-format ZXing scanning. Template-variable inspection and template validation were also receiving the 30-request template-write budget rather than the stricter resource-intensive budget.
- Added a dedicated 10-request-per-minute bounded client-bucket for `/api/preview/proofread`.
- Classified `/api/templates/variables` and `/api/templates/validate` under the existing 20-request-per-minute resource-intensive budget.
- Added regression coverage for the proof-reading threshold and both template-analysis routes. The tests assert HTTP 429 on the first request beyond each allowance.
- Production and regression implementation commit: `5aaa53b035b16274d655f1af08bd97681abb0e3b`.
- Security, decision and roadmap documentation commit: `5a159c424b532cc6112022d3ed90155a2cac0f1c`.
- Updated the security description to explain why image decoding receives a tighter budget and why analysis routes are not treated as ordinary template writes. Existing 256-bucket state bound, IPv4-mapped address normalization, zero-length queues and Retry-After response remain unchanged.
- Environment checks: `dotnet --info` returned `dotnet: command not found` (exit 127), so restore/build/xUnit tests could not run. Node.js reported `v22.16.0`. A Git clone attempt failed because this execution environment could not resolve `github.com`; GitHub API operations remained available. No test pass is claimed.
- Readback and tree verification are required after the activity/status updates. No workflows were added. The app remains localhost-only.

- Git tree preservation check caught an activity-log tree construction that omitted the base tree; immediately restored the complete prior tree with a follow-up commit before continuing. No source or documentation paths were lost from the branch tip. Follow-up commit: `4f58e80e6e59f099ad43b0f103ab8577831060f2`.


- Follow-up regression tests also prove the two template-analysis routes consume one shared 20-request budget and that the barcode proof-reading budget is independent from rendering's resource-intensive budget. Test commit: `17dfa2717c9fb03b07056ca9606d724f5465b787`.
- GitHub readback verification fetched the production limiter, rate-limit tests, roadmap, security guidance, decisions, session log and status from `main`. Assertions confirmed the dedicated proof-read budget, both template route classifications, all four threshold/sharing/isolation test cases and documentation/activity markers. Readback sizes: limiter 4,615 characters; rate-limit tests 8,729; roadmap 19,658; security guide 7,940; decisions 7,529. All remain below the 25 KB hard limit; source remains below the preferred 20 KB target.
- Recursive tree readback: 138 tracked files, zero `.github/workflows/` entries, and no source/test file above 25 KB. Tree is not truncated.
- Final environment check remains: .NET SDK unavailable (`dotnet --info` exit 127); Node.js v22.16.0 present. C# restore/build/xUnit were not run. No test pass is claimed.


## 2026-12-04 — Exclusive private atomic writes for local stores

- Re-read `_lookatMe.md` in full, current status, the complete session log, roadmap and decisions before work. Scope remained `fwjlh/ZplStuff` only, on `main`.
- Reviewed the five unchecked roadmap gates and the ten-item release list. .NET restore/build/tests/coverage, printer-originated fixtures, authoritative Asian mapping data, Windows USB/spooler, hosted auth/HTTPS and cross-platform publishing remain gated by SDK, hardware, source-data or deployment access. Continued with independently actionable local persistence hardening rather than claiming those gates complete.
- Identified a hostile-local-path weakness shared by the database vault, printer profile store and template store: their random temporary files were created using `File.WriteAllTextAsync` (Create/overwrite semantics), and Unix permissions were applied only after content had been written. An attacker who could predict or race a temporary path could attempt to redirect a write through a pre-existing link.
- Added `PrivateFileWriter` and migrated all three stores to it. The helper provides ten safeguards:
  1. `FileMode.CreateNew` exclusively creates a new temporary file and refuses a pre-existing path.
  2. Owner-read/write Unix mode is applied by the operating system during file creation.
  3. `FileShare.None` denies concurrent access while the temporary file is populated.
  4. Writes use asynchronous I/O with a fixed 8 KB buffer.
  5. `FileOptions.WriteThrough` requests write-through behaviour.
  6. The full payload is written before the helper returns.
  7. `FlushAsync` completes the asynchronous flush before replacement.
  8. `Flush(flushToDisk: true)` requests a durable file flush before replacement.
  9. Existing destination paths are revalidated before replacement in the database and printer stores; template destinations and temporary paths are revalidated too.
  10. Existing caller cleanup removes temporary files after success, cancellation or write failure; template directories, ID directories, version directories and JSON files are owner-only on Unix.
- Added/extended regression coverage: template definition and version directory/file permissions; temporary-file cleanup after database, printer and template writes. Existing database/printer store tests continue to exercise their write/read/encryption/profile flows.
- Production implementation commit: `af7f28406f56e929d4975f64e4e21e2a515e8d06`. Template path revalidation and version-permission test commit: `c143a8bbd854b69344c8b881071e682b7fa359ff`. Database/printer temporary-cleanup test commits: `3b656d822cb94a4d5405a6e7cd040aa0a2643141`, `7781e4693aff5adbdbd6e73bd079cb6699e734a7`. Security/roadmap/decision commit: `4a172237a6729c20a94c1a6be7949782dc9e56e2`.
- Build availability check: `dotnet --info` returned `bash: dotnet: command not found`, exit 127. Restore, build and xUnit tests could not run; no passing result is claimed.
- Readback of changed code, tests and docs plus final tree verification is the next step. No workflows are added. The application remains localhost-only.


- Final GitHub readback completed from `main` for the shared writer, all three stores, all three store regression suites, roadmap, security guide, decisions, session log and status. Assertions confirmed exclusive creation, private Unix mode at creation, no sharing, write-through, async/durable flush, use by all three stores, destination revalidation, template/version permissions and temp-file cleanup coverage. The roadmap contains exactly ten completed persistence safeguards.
- Readback sizes: PrivateFileWriter 1,054; DatabaseProfileStore 17,603; PrinterProfileStore 10,167; TemplateDefinitionStore 17,393; TemplateDefinitionStoreTests 16,427; PrinterProfileStoreTests 12,356; DatabaseProfileStoreTests 16,817; ROADMAP 20,819; SECURITY 8,418; DECISIONS 7,971 characters. All source/test files remain below 25 KB; changed source files remain below 20 KB.
- Recursive `main` tree readback: 139 tracked files, zero workflow paths, zero source/test files above 25 KB, and no truncation. The new `PrivateFileWriter.cs` is present.
- Final build check: `dotnet --info` unavailable (exit 127). No restore, build or xUnit test was run; regression tests are committed but unexecuted. No pass is claimed.


## 2026-12-04 — Concurrent database-vault unlock hardening

- Re-read `_lookatMe.md`, the complete current status, session log and roadmap before starting this batch. Scope remained `fwjlh/ZplStuff` on `main` only.
- Reviewed the ten release gates. Full .NET 10 restore/build/xUnit/coverage, golden-image validation, physical-printer fixtures, authoritative Asian mapping tables, Windows USB/spooler validation, hosted authentication/HTTPS and cross-platform publish validation still require external development-host, device, data or deployment access.
- Found that simultaneous first-time calls to `DatabaseProfileStore.UnlockAsync` could all pass the initial locked-state check before serializing on the operation semaphore. Each waiter would then repeat the 600,000-iteration PBKDF2 derivation and encrypted-store read even though the first caller had already unlocked the vault.
- Added a second locked-state check after acquiring the operation gate. Only the first waiter performs key derivation and disk work; later waiters observe the unlocked state and return.
- Added a concurrent-unlock regression test that launches eight unlock requests against the same store and verifies the store remains unlocked with a valid empty profile list.
- Implementation commit: `30c5f41646b7d63e8b7e018248619213a05691be`.
- Regression-test commit: `e5cc542f5843caf0ef3f226764eb58dc4e7867c1`.
- Roadmap commit: `d99062d5cfdf32a954ab9e1348c7a9179b56f515`.
- .NET SDK availability was not improved by this environment; restore/build/xUnit execution remains unavailable. The new test is committed but unexecuted. No passing test result is claimed.
- Next: continue with independent production hardening where source review and regression coverage can be completed safely; keep the ten external release gates open until validated on their required hosts/devices.


## 2026-12-04 — Persisted template integrity and hostile-storage hardening

- Re-read the repository working instructions, current status, latest relevant session-log entries, roadmap and decisions. Worked only in fwjlh/ZplStuff on main.
- Audited saved-template reads and enumeration as hostile filesystem/data boundaries. The write path already validated incoming templates, but persisted JSON could be malformed or violate current limits; directory listing and recursive deletion also needed fail-closed handling for planted entries.
- Completed 20 production safeguards:
  1. Template listing is capped at 500 definitions and rejects overflow.
  2. Version listing is capped at 100 snapshots and rejects overflow.
  3. Save-time template counting stops at 501 entries.
  4. Definition filenames must be canonical GUIDs.
  5. Version filenames must be numeric and within 1–100.
  6. Persisted IDs must match their definition filenames.
  7. Persisted versions must match their version filenames.
  8. Persisted version numbers must be within the supported range.
  9. Persisted update timestamps cannot be unset.
  10. Loaded definitions are checked against the same contract as new writes.
  11. Persisted names must be non-empty and at most 100 characters.
  12. Persisted ZPL must be non-empty and at most 1 MB.
  13. Persisted dimensions must be finite and within supported bounds.
  14. Persisted DPI must be 203, 300 or 600.
  15. Persisted sample dictionaries must exist and contain at most 500 values.
  16. Persisted sample keys must be valid and case-insensitively unique.
  17. Persisted sample values cannot inject ^ or ~ ZPL commands.
  18. Persisted sample data must remain within the aggregate 1 MB character budget.
  19. Malformed persisted JSON is surfaced as InvalidDataException.
  20. Definition/version reads, storage accounting and recursive deletion reject linked/dangling/reparse-point paths; deletion also rejects nested directories and more than 100 entries.
- Corrected WriteAtomicallyAsync to be an instance method because it uses the primary-constructor dataDirectory value for path revalidation.
- Added TemplateStorageSafety.cs to keep the main store below the 20 KB preferred source limit. Added TemplateStorageHardeningTests.cs: 12 focused facts plus 14 invalid persisted-definition cases (26 cases total), including symlink, deletion, enumeration, filename/path mismatch, malformed JSON and persisted-contract coverage.
- Implementation and regression tests were committed together: 25dd560bfdf4cb80974643929f7cb51e5104f6f5.
- Roadmap and decision record: 8b813c3b211e5e5cc9b9815a42eead39f01a21f5.
- .NET 10 SDK is not installed in this execution environment. Restore, build and xUnit tests were not run; no pass is claimed. Source/test readback is being performed from main.
- Next: complete readback and status pointers; continue with independent production hardening. Keep the external release gates open until the .NET 10 development host, printer hardware, authoritative mapping sources and deployment targets are available. No workflows were added.


## 2026-12-04 — SQLite materialisation and bounded template-format diagnostics

- Continued after the persisted-template batch and audited the SQLite result path plus template validation resource bounds.
- Corrected SQLite query reads to use SqliteDataReader.GetValue rather than GetChars/GetBytes, which are unsupported by the SQLite provider. SQLite text and binary values now receive explicit remaining-result-budget checks; binary values are checked against Base64 expansion before encoding. SQL Server retains its bounded streaming GetChars/GetBytes path and all providers retain the scalar-type allowlist.
- Added a SQLite integration regression for text and binary result values. Existing result-limit regressions cover oversized SQLite text and binary values.
- Capped template-format diagnostics at 2,000. The final slot is reserved for a source-positioned TPL999 suppression marker; processing stops immediately after that marker.
- Removed the unbounded HashSet of every valid placeholder match. Formatting candidates are checked locally, avoiding retention of a potentially very large set of match positions. Source positions remain forward-only.
- Updated the 5,000-malformed-format regression to assert the 2,000-result cap and exact suppression line/column.
- Completed 20 production safeguards across provider-specific value access, result-size accounting, retained SQL Server streaming, diagnostic capping, suppression and allocation bounds.
- Implementation and regression commit: 3fa2b3e87232ad713903a3fcff228f3f57323c7b.
- Roadmap/decision commit: 02febb3102d109e52eccf6982d3c4c7c386ebf07.
- Attempted dotnet test ZplStuff.sln --no-restore; execution failed with exit 127 because dotnet is not installed. No build or test pass is claimed.
- Next: update status pointers and perform final readback. Continue to keep physical-printer, authoritative mapping, .NET 10 host and deployment-only release gates open until the required external resources are available. No workflows were added.


## 2026-12-04 — Cancellable hostile Excel import

- Re-read the repository instructions, complete current status, latest session history, roadmap and decisions. Scope remained fwjlh/ZplStuff and main only.
- Audited XLS/XLSX import resource handling. The importer already bounded upload size, ZIP entry count, declared and actual expansion, rows, columns and result characters, but the synchronous validation/traversal path did not observe HTTP request cancellation. The endpoint also converted most exceptions to a 400 response, risking cancellation being misreported as malformed input.
- Added optional CancellationToken support to ExcelWorkbookReader.Read without breaking existing callers.
- Added cancellation checks before input inspection, size/name validation, signature reads, ZIP archive parsing, ExcelDataReader construction and result publication.
- Added cancellation checks while enumerating ZIP metadata, before opening each expanded entry, before and after each 64 KB decompression read, and after archive validation.
- Added cancellation checks for first-row/header processing, each header cell, before and after worksheet row reads, and for every named/unnamed cell processed.
- Passed the HTTP request-aborted token from /api/data/excel into the importer and rethrew request cancellation rather than reporting it as an invalid workbook.
- Added regression tests for pre-cancelled imports and cancellation triggered while ZIP data is being inspected. Existing importer callers remain source-compatible because the token is optional.
- Completed 20 bounded cancellation safeguards across the importer and HTTP boundary. Exact checkpoints and the synchronous ExcelDataReader limitation are documented in docs/EXCEL.md.
- Production/test commit: b4fe28493baa5a9ed77251ae2de3a53e8aa44c46.
- Documentation/roadmap/decision/session-log commit: 9be110c961a1190e8e8a770eb66952f9c5598883.
- dotnet --info was attempted in the current environment and failed with exit 127 (dotnet: command not found). Restore, build and xUnit tests remain unrun; no pass is claimed. The two new regression tests are committed but unexecuted.
- Next: finish documentation/status pointers, read back the committed source and tests, and continue with the next independent production hardening batch. Do not close the external .NET, printer fixture, Asian mapping, authentication, USB/spooler or cross-platform publishing gates without the required host/data/hardware evidence. No workflows were added.


## 2026-12-04 — Test-print printer-administration command boundary

- Continued the repository-only security audit after cancellable Excel import. Scope remained fwjlh/ZplStuff and main only.
- Audited the confirmed test-print path. It already required explicit confirmation, a configured profile, one structurally valid label and at most one print quantity, but it still accepted parsed printer-control and persistent-storage commands. A hostile local caller could therefore use the test-print feature to alter printer state, erase/download objects, reset/cancel jobs or print diagnostic labels.
- Added PrinterTestPrintSafety and invoked it on the ZPL tokenizer output before connecting to the configured printer.
- Blocked 22 command codes covering format/graphic/font downloads, object deletion, image save, optional-memory initialization, configuration update, reset, cancellation, pause/start, diagnostic labels, darkness and status commands. All control-prefix commands are rejected, including commands after custom control-prefix changes.
- Preserved the existing custom command-prefix label workflow. Because the check uses parsed tokens, command-looking text inside ^FD payload remains harmless and is not treated as executable ZPL.
- Added 22 integration theory cases proving each blocked command is rejected before a TCP connection is opened, plus a regression proving command-like field text is not mistaken for a command.
- Production/test commit: 7febd18ec304a400744ea8181295dcb1bba933e7.
- Documentation/roadmap/decision/session-log commit: ccbc46778826b0b58a17ee1df9565191cb381298.
- dotnet is not installed (exit 127); the C# build and xUnit suite could not run. The regression tests are committed but unexecuted; no pass is claimed.
- Next: update status pointers, read back all changed files and continue the next security audit. The app remains localhost-only; this change does not authorise network-hosted printer access. No workflows were added.


## 2026-12-04 — Cancellable template and local render jobs

- Continued production hardening after Excel import cancellation and printer test-print command restrictions. Scope remained fwjlh/ZplStuff and main only.
- Audited the CPU-heavy render path. The HTTP endpoints were synchronous and did not pass the request-aborted token into template substitution, 500-row batch generation or multi-label local rendering. A disconnected caller could therefore leave avoidable work running between rows/labels.
- Added optional CancellationToken support to ZplTemplateRenderer.Render, ZplTemplateBatchRenderer.Render and LocalZplRenderer.Render. Existing callers remain compatible through optional default tokens.
- Template substitution now checks cancellation before input validation, during variable enumeration, before substitution, during placeholder matching and before final output work.
- Batch generation checks before validation, before each row, after row substitution, before output append and before returning the batch; it passes the token into each row's substitution.
- Local rendering checks before validation, before tokenization, before/after ZPL analysis, before/after every image draw and before returning images.
- Passed the HTTP request-aborted token through local preview, template preview, template batch and database-to-template batch endpoints. Broad error handlers rethrow request cancellation rather than converting it to HTTP 422.
- Added pre-cancelled regression tests for template substitution, batch rendering and local rendering. Existing tests cover the normal rendering and batch flows.
- Completed 20 cancellation safeguards across nested render services and HTTP routes. The synchronous tokenizer, analyzer and individual draw calls cannot be interrupted mid-call; this limitation and the before/after checkpoints are documented in docs/RENDERING.md.
- Implementation/test commit: 68052676461e92499474accdc56d84cfa9b185d2.
- Documentation/roadmap/decision/session-log commit: cbb65872a2121983c81913cc9297da168c1a4695.
- dotnet test could not start because the .NET SDK is not installed (exit 127). No build or xUnit test was run; the new regressions are committed but unexecuted.
- Next: update status pointers, read back the committed files and continue the next actionable security/resource-boundary audit. No workflows were added.


## 2026-12-04 — Final readback for three production-hardening batches

- Re-fetched all changed source, regression-test, documentation, roadmap, decision, session-log and status files from main.
- Verified Excel cancellation: optional request token in ExcelWorkbookReader, checkpoints during bounded ZIP decompression and worksheet traversal, endpoint token propagation and cancellation rethrow, plus pre-cancel and mid-archive regression cases.
- Verified printer test-print safety: the service calls PrinterTestPrintSafety before connecting; the helper rejects all control-prefix commands and 22 blocked command codes; 22 command cases plus a field-payload preservation regression are present.
- Verified render cancellation: template substitution and batch rendering accept optional tokens; local rendering checks before/after analysis and each label draw; local preview, template preview, batch and database-to-template endpoints propagate request cancellation; pre-cancel regressions are present.
- Verified docs/EXCEL.md, docs/PRINTERS.md, docs/RENDERING.md, docs/ROADMAP.md and activity/DECISIONS.md reflect the implemented behaviour. All three batch summaries are recorded in this session log and activity/STATUS.md.
- Current main before this readback record: b400177a55cd2a6377a4321987d0a3e648612821. Production commits: b4fe28493baa5a9ed77251ae2de3a53e8aa44c46 (Excel cancellation), 7febd18ec304a400744ea8181295dcb1bba933e7 (printer command safety), 68052676461e92499474accdc56d84cfa9b185d2 (template/render cancellation). Documentation commits: 9be110c961a1190e8e8a770eb66952f9c5598883, cbb65872a2121983c81913cc9297da168c1a4695, ccbc46778826b0b58a17ee1df9565191cb381298. Status commit before final readback: b400177a55cd2a6377a4321987d0a3e648612821.
- Recursive main tree readback: 165 entries, complete/not truncated, no .github/workflows paths and no src/tests file above 25 KB.
- dotnet --info and dotnet test ZplStuff.sln --no-restore were attempted. Both failed to start with exit 127 because dotnet is not installed. No restore, build or xUnit execution was possible; no test pass is claimed.
- No workflows were added. External gates for full .NET verification, printer-originated fixtures, Asian mapping data, hosted authentication/authorization, USB/spooler and cross-platform published-output validation remain open.


## 2026-12-04 — Cancellable ZPL analysis and barcode proof-reading

- Re-read `_lookatMe.md`, `activity/STATUS.md`, the latest session-log entries, decisions and roadmap. Scope remained `fwjlh/ZplStuff` on `main` only.
- The previous cancellation batch covered Excel import, template substitution, batch generation and local image drawing, but a disconnected request could still spend time in ZPL tokenization/inspection, template validation, variable cataloguing and barcode comparison/decoding.
- Added optional `CancellationToken` parameters to ZPL tokenization, structure analysis, parameter analysis, inspection, template-variable inspection, template validation, barcode scanning and barcode comparison. Existing call sites remain source-compatible through optional default tokens.
- Replaced the tokenizer's long field-payload terminator search and binary `^GF` comma searches with cancellation-aware character scans. Added checks while validating/skipping binary graphic payloads and while advancing over malformed source tails.
- Added per-command cancellation checkpoints to structure/parameter analysis, and propagated tokens through ZPL inspection, template validation, sample-data preflight, formatting diagnostics, variable inspection and substitution.
- Added cancellation checkpoints around image-byte/codec/bitmap work, immediately before/after ZXing's synchronous `DecodeMultiple` call, and while materialising barcode results. Barcode comparison now checks cancellation while validating inputs, indexing detections, matching expected fields and adding unmatched findings.
- Passed request-aborted tokens from the render, template-variable, template-validation and barcode-proofread HTTP endpoints. Request cancellation is rethrown by barcode proof-reading instead of being converted into a generic 422 response.
- Added eight pre-cancelled regression tests covering tokenization, structure analysis, parameter analysis, ZPL inspection, variable inspection, template validation, barcode scanning and barcode comparison. Existing local-render cancellation coverage also exercises the cancellable label-count path.
- Completed 22 cancellation-hardening safeguards, recorded individually in `docs/ROADMAP.md`.
- Implementation commits: `645f2c4b699fdc7fa9815d152fccab311d2ff69c`, `b16b5645681cd066f2b084264f98c1e9d6ec7d20`, `32fa7ffa26e31334a9f245298cf92178ea32d390`. Regression-test commits: `f667c8388825942d7254f936d0b1385edff3bb06`, `7a1ae32bc83cd2883aea0b81f436e84d419eb532`.
- Readback confirmed the changed production/test files are below the 25 KB hard limit. .NET 10 build/test execution remains blocked because `dotnet` is not installed in this environment (exit 127); the new tests are committed but unexecuted. No passing test claim is made.
- Limitation: BinaryKits ZPL analysis, individual image draws, Skia codec/bitmap calls, ZXing `DecodeMultiple`, a single regex match and the barcode-expectation extractor are synchronous third-party/internal calls that cannot be interrupted mid-call. Cancellation is checked immediately before/after those operations where possible. No workflows were added.
- Next: retain the external release gates for full .NET 10 restore/build/xUnit/coverage and golden images, printer-originated fixtures, authoritative Asian mappings, hosted authentication/authorization, Windows USB/spooler and cross-platform published-output validation. Do not claim any of those gates passed without their required hosts, data or devices.


## Final readback — cancellable parser and barcode jobs

- Re-fetched all eleven changed production files and eight changed regression-test files from `main`.
- Verified cancellation-token APIs/checkpoints in tokenization, structure/parameter analysis, ZPL inspection, template variable inspection, template validation, local-render label counting, barcode scanning and barcode comparison.
- Verified request-aborted tokens reach render inspection, template-variable inspection, template validation and barcode proof-reading. Verified barcode cancellation is rethrown rather than translated into HTTP 422.
- Verified all eight pre-cancelled regression tests are present. The pre-existing local-render cancellation regression remains in place.
- Read back `docs/ROADMAP.md`, `docs/RENDERING.md`, `activity/DECISIONS.md` and this session log. The roadmap records 22 completed cancellation safeguards; the five external release gates remain open.
- Changed production and test files are all below the 25 KB hard limit. The recursive Git tree contains 165 entries, is not truncated, and contains no `.github/workflows/` paths.
- Implementation commits: `645f2c4b699fdc7fa9815d152fccab311d2ff69c`, `b16b5645681cd066f2b084264f98c1e9d6ec7d20`, `32fa7ffa26e31334a9f245298cf92178ea32d390`. Regression commits: `f667c8388825942d7254f936d0b1385edff3bb06`, `7a1ae32bc83cd2883aea0b81f436e84d419eb532`. Roadmap/documentation commit: `370962f5b56e85c304e514248bb13af870c64d09`.
- `dotnet --info` was attempted in the container and failed with exit 127 (`dotnet: command not found`). Restore, build and xUnit execution were not possible. No passing test claim is made.
- No workflows were added. The .NET 10, printer-fixture, Asian-mapping, hosted-authentication, USB/spooler and cross-platform-publish gates remain open until their required hosts, devices, data and deployment validation are available.


## 2026-12-04 — Cancellable SQL validation and database query processing

- Continued hostile-input resource auditing after parser/template/barcode cancellation. SQL validation could scan up to 100,000 characters across comments, quoted values and identifiers without observing request cancellation. Database result processing also lacked explicit checkpoints between columns and around synchronous provider materialisation.
- Added optional cancellation support to `ReadOnlySqlValidator.Validate`, preserving existing callers. The SQL lexer now checks cancellation while scanning normal SQL, comments, nested block comments, quoted values, quoted identifiers, bracket identifiers, long unquoted identifiers and trailing-statement content. Forbidden-token validation also observes cancellation.
- Propagated the request token through database request preflight, SQL validation, parameter binding, row/column processing and result publication. Added checks before/after synchronous SQL Server `GetChars`/`GetBytes` reads and SQLite `GetValue` materialisation. The database connection test now observes cancellation before opening and after executing `SELECT 1`.
- Added three pre-cancelled regression tests for SQL validation, database query and database connection test.
- Completed 22 production cancellation safeguards, recorded individually in `docs/ROADMAP.md`.
- Implementation commit: `e4db1848f3a4c6b626d6a45a145d1b0b1b3a7137`. Regression-test commit: `9f13595bc1488df196e289859bccab7521de90c2`.
- .NET 10 SDK remains unavailable; no restore, build or xUnit test execution is claimed. New tests are committed but unexecuted.
- Limitation: SQL Server synchronous field reads and SQLite synchronous value materialisation cannot be interrupted mid-call; cancellation is checked immediately before/after. Database provider async open/read/execute calls receive the cancellation token.
- Next: complete readback and status pointers; then continue with the remaining release gates without treating missing SDK, physical printer captures, authoritative mapping sources or target deployment hosts as completed work.


## Final readback — cancellable SQL and database processing

- Re-fetched `ReadOnlySqlValidator.cs`, `DatabaseQueryService.cs`, both changed regression suites, `docs/DATABASES.md`, `docs/ROADMAP.md`, the extracted `docs/ROADMAP-HARDENING.md` and activity records from `main`.
- Verified cancellation checks across SQL tokenization, line/block comments, quoted strings/identifiers, bracket identifiers, long identifiers, trailing-statement inspection, forbidden-token validation, parameter preflight/binding, database row/column traversal and provider-specific value reads.
- Verified SQL Server `GetChars`/`GetBytes` and SQLite `GetValue` calls are bracketed by cancellation checks; async connection/reader/command calls receive the request token.
- Verified three pre-cancelled regression tests are committed: SQL validation, query execution and database connection test.
- Split completed cancellation checklists into `docs/ROADMAP-HARDENING.md` to keep `docs/ROADMAP.md` within the 25 KB file-size discipline. Roadmap readback: 24,983 characters; hardening history: 3,914 characters.
- Recursive main tree: 166 entries, complete/not truncated, no `.github/workflows/` paths and no `src/` or `tests/` file above 25 KB.
- SQL/database implementation commit: `e4db1848f3a4c6b626d6a45a145d1b0b1b3a7137`; regression commit: `9f13595bc1488df196e289859bccab7521de90c2`; documentation/roadmap split commit: `bb845c9f858d97f7d20cdced1b616e68178c2936`.
- .NET 10 SDK remains unavailable (`dotnet --info` exit 127). Restore/build/xUnit tests remain unexecuted; no pass is claimed.


## 2026-12-04 — Barcode image input validation and buffer zeroization

- Continued the hostile-input review on the built-in barcode proof-reader. The endpoint accepts a bounded Base64 image containing potentially sensitive customer label content. The previous path used Convert.FromBase64String, created an additional intermediate allocation, retained decoded bytes until garbage collection, and relied on codec detection before establishing that the payload was a supported PNG/JPEG image.
- Replaced permissive Base64 decoding with a bounded canonical validator. It rejects non-multiple-of-four lengths, whitespace, non-alphabet characters, misplaced/excess padding and non-zero padding bits. It computes decoded length before allocation, uses Convert.TryFromBase64String, verifies the exact byte count and zeroes partial buffers on failure.
- Added cancellation checks every 4,096 encoded characters, plus a check immediately after decoding. The decoded image byte buffer is now zeroed in a finally block after all codec/bitmap use, including exception paths.
- Added PNG/JPEG signature preflight before Skia codec creation and require the codec's format to match the preflight signature. Invalid image types are rejected before codec work. Null decoder result entries now fail closed with a controlled argument error.
- Added regression coverage for malformed Base64 lengths, interior/excess padding, data-URI input, non-canonical pad bits and unsupported signatures. Added rotated Code 128 and 203/300/600-DPI barcode scans; retained the existing JPEG export regression and automatic-rotation setting.
- Completed 22 barcode input and decoder safeguards, recorded in docs/ROADMAP-HARDENING.md.
- Implementation/test commits: dbb2569a56d088d7fa67af7777b2b36091d84d3d, 1f8e8678d798edcef12128ca4708618ac0988177, 8bff10e1b9a4a1bfa4e2975a3339d709850180a6, ebfc331d9a7b055a4bb72d3f1cfbb135e9dcad73.
- .NET 10 SDK check: dotnet --info failed with exit 127 (dotnet: command not found). Restore/build/xUnit tests could not run; the new regressions are committed but unexecuted. No test pass is claimed.
- The decoder still uses synchronous Skia/ZXing calls; request cancellation is checked before/after those calls, not inside them. This work does not establish quiet-zone tolerance or physical print quality; those need dedicated generated-image and physical-printer verification.
- Next: update status pointers, re-read committed files and continue with the next independently actionable production work. Printer-originated fixtures, Asian source mappings, remote authentication, Windows USB/spooler and cross-platform publish gates remain open.


## Final readback — barcode image input validation and memory handling

- Re-fetched the production scanner, scanner regression suite, rendering guide, hardening checklist, decisions, session log and status from main.
- Verified strict Base64 length/alphabet/whitespace/padding/pad-bit validation, exact-size allocation, TryFromBase64String byte-count validation and zeroization on failure and after scanning.
- Verified cancellation checkpoints during encoded-input scanning and after decoding; PNG/JPEG signature preflight and codec-format agreement; null decoder-result rejection; existing animation, image-dimension, pixel-area and bitmap-dimension limits.
- Verified regressions for malformed Base64, unsupported signatures, canonical pad bits, JPEG export, 90-degree rotated Code 128 and 203/300/600-DPI Code 128 scans. The existing automatic-rotation setting remains enabled.
- Source/test readback sizes: BarcodeProofreader.cs 10,997 characters; BarcodeProofreaderTests.cs 8,916. Both below the preferred 20 KB source target and 25 KB hard limit. Documentation files are below 25 KB; the cumulative activity files are intentionally exempt from source-file size limits.
- Recursive main tree: 166 entries, complete/not truncated, no .github/workflows paths and no src/tests file above 25 KB.
- Implementation commits: dbb2569a56d088d7fa67af7777b2b36091d84d3d and 8bff10e1b9a4a1bfa4e2975a3339d709850180a6. Regression/diagnostic commits: 1f8e8678d798edcef12128ca4708618ac0988177 and ebfc331d9a7b055a4bb72d3f1cfbb135e9dcad73. Documentation/decision/status commit: 85263bc88136ef430a2e52bf9128e958402a456c.
- .NET SDK check: dotnet --info failed with exit 127 (dotnet: command not found). Restore, build and xUnit tests were not run; new tests remain unexecuted and no passing result is claimed.
- Limitation: Skia and ZXing decoding remain synchronous. Cancellation is observed before and after those calls, not during them. Rotation/DPI regressions are authored but require execution on the .NET 10 development host. Physical print-quality and quiet-zone certification remain open.
- Next: proceed with the authentication/authorization release work while preserving localhost-only access; printer-originated fixtures, Windows USB/spooler and cross-platform publish validation still require their actual hardware/host environments.


## 2026-12-04 — Startup validation for localhost-only listener binding

- Reviewed the existing localhost middleware and found that it rejected non-loopback requests after Kestrel had already opened its configured listener. Wildcard URLs or port-only ASP.NET Core HTTP_PORTS/HTTPS_PORTS settings could therefore expose a listening socket even though ordinary remote requests were rejected by middleware.
- Added LoopbackBindingValidator and invoked it immediately after WebApplication.CreateBuilder. It validates every configured URL, every named Kestrel endpoint, and rejects port-only HTTP_PORTS/HTTPS_PORTS settings. Only localhost and explicit loopback IP addresses are accepted. Malformed, wildcard, external, credential-bearing, path/query/fragment-bearing and ambiguous configurations fail startup.
- Added 20 focused startup-binding safeguards and regression cases for valid localhost/IPv4/IPv6, wildcard/external hosts, localhost lookalikes, unsupported schemes, URL metadata, empty URL entries, Kestrel endpoint omissions and port-only bindings.
- Implementation commit: 415e1affbd336d434e1bb47c2d0d4196fcc2fe7a. Follow-up port-only binding implementation/tests: 2947f566eb3cafdd717e25d75a89ff5a2dd96943.
- .NET SDK remains unavailable (`dotnet --info` exit 127); build and xUnit execution are not possible here. Regression tests are committed but unexecuted; no pass is claimed.
- This hardens the local-only deployment boundary; it does not implement authentication or authorise remote hosting. Keep the application localhost-only until the full authentication, authorization and HTTPS work is completed and validated.
- Next: continue the authentication/authorization release work. Physical printer captures and Windows USB/spooler/cross-platform host validation remain dependent on real hardware and target hosts.


## Final readback — localhost-only listener startup boundary

- Re-fetched Program.cs, LoopbackBindingValidator.cs, LoopbackBindingValidatorTests.cs, SECURITY.md, ROADMAP-HARDENING.md, decisions, session log and status from main.
- Verified the validator runs immediately after WebApplication.CreateBuilder and checks configured URL lists, HTTP_PORTS/HTTPS_PORTS, and every named Kestrel endpoint.
- Verified the accepted cases cover localhost, IPv4 loopback and IPv6 loopback; rejection cases cover wildcard/external addresses, wildcard tokens, localhost lookalikes/trailing dot, unsupported schemes, user info, paths, query/fragment, empty URL entries, missing Kestrel endpoint URLs and port-only binding settings.
- Source/test readback sizes: Program.cs 1,895; LoopbackBindingValidator.cs 2,562; LoopbackBindingValidatorTests.cs 3,219 characters. All are below the 25 KB hard limit; all docs are below 25 KB.
- Recursive main tree: 168 entries, complete/not truncated, no workflow paths, and no src/tests file above 25 KB.
- Implementation/test commits: 415e1affbd336d434e1bb47c2d0d4196fcc2fe7a and 2947f566eb3cafdd717e25d75a89ff5a2dd96943. Documentation/activity commit: f9ca6098e5043a0b13f3b7ad01944643876678e1.
- .NET SDK remains unavailable (`dotnet --info` exit 127); build and xUnit execution could not run. No passing result is claimed.
- This is a listener-level localhost safeguard only. It does not provide user authentication, authorization or remote-hosting support. Continue to deny remote access until those features are completed and tested.


## 2026-12-04 — Template variable injection through custom ZPL prefixes

- Security review found that `ZplTemplateRenderer` rejected only the default `^` and `~` characters in variable values. ZPL permits a template to change its command prefix with `^CC` and its control prefix with `^CT`. A malicious database/workbook value containing the active custom field terminator and a printer command could therefore escape field data even though the default-prefix check passed.
- Updated substitution to tokenize the template once and track the active command/control prefixes in source order at every placeholder. It rejects the formatted output if it contains either active prefix. It honours command-prefix changes/resets and control-prefix changes, and fails closed when a placeholder is used as the prefix parameter itself.
- Added four regression cases: custom command-prefix field-terminator injection, custom control-prefix command injection, compatibility after restoring the original command prefix, and dynamic command-prefix definition through a placeholder.
- Production implementation commit: `cfbb99dab037afc9d29f18bd0bf1acf7911fb4c3`; parameter-count refactor commit: `70032eb307bbb81de461ca663e2ba4ad6944dd21`. Regression tests are in the implementation commit.
- Readback: fetched the production renderer and test suite from main. Verified both active-prefix updates, post-formatting validation, dynamic-prefix rejection and all four regression test methods. File sizes: renderer 9,386 characters; tests 9,202 characters, both under 20 KB.
- Verification limitation: no .NET SDK is installed (`dotnet` is not present in this environment). Restore, build and xUnit execution could not run. Tests are authored but unexecuted; this item is marked implemented/unverified and does not count toward the completed-20 total.
- Separate commercial blocker found during dependency review: `BinaryKits.Zpl.Viewer` still brings in `SixLabors.ImageSharp` transitively. `Directory.Packages.props`, `docs/COMMERCIAL-RELEASE.md` and `THIRD-PARTY-NOTICES.md` retain a transitive licensing exception. This does not satisfy the earlier objective to remove ImageSharp dependence. Do not remove the package pin until the renderer dependency is actually replaced and restored/tested.


## Final readback — template custom-prefix injection hardening

- Read back the committed `ZplTemplateRenderer.cs`, `ZplTemplateRendererTests.cs`, `SECURITY.md`, `ROADMAP-HARDENING.md`, `DECISIONS.md`, `SESSION-LOG.md` and `STATUS.md` from main.
- Verified the renderer tokenizes once, tracks command/control prefix state at each placeholder, applies `^CC` and `^CT` transitions in source order, rejects placeholder-defined prefixes, and validates the formatted value against both active prefixes. Existing default `^`/`~` validation remains.
- Verified four regression cases for custom command-prefix injection, custom control-prefix injection, restored-prefix compatibility and dynamic prefix definition.
- Readback file sizes: `ZplTemplateRenderer.cs` 9,386 characters; `ZplTemplateRendererTests.cs` 9,202; `SECURITY.md` 9,678; `ROADMAP-HARDENING.md` 7,644. All below the 20 KB preferred source/test target and 25 KB hard limit.
- Implementation commits: `cfbb99dab037afc9d29f18bd0bf1acf7911fb4c3`, `70032eb307bbb81de461ca663e2ba4ad6944dd21`. Documentation/decision/activity commit: `f217d5ccd5f67ce8d3ec026ecc9252545ea4ce81`.
- Test/build attempt: `dotnet --info && dotnet test ZplStuff.sln --no-restore` failed immediately with exit 127 (`dotnet: command not found`). No restore, build or xUnit tests ran. The regression tests are authored but unexecuted; the change is implemented/unverified and is not counted as a completed roadmap item.
- Security finding: the previous default-prefix-only value check could be bypassed by templates changing ZPL command/control prefixes with `^CC`/`^CT`. The new check addresses this path; full execution is pending on a .NET 10 development host.
- Commercial dependency finding: `BinaryKits.Zpl.Viewer` 1.3.1 remains a direct dependency and pulls `SixLabors.ImageSharp` transitively through `BinaryKits.Zpl.Label`. The central 3.2.1 pin and documented transitive licensing exception remain. This does not meet the product objective of removing ImageSharp; replacement of the renderer dependency is still open and must not be claimed complete.
- Repository verification: main tree has 168 entries, complete/not truncated; no `.github/workflows/` entries; no `src/` or `tests/` file above 25 KB. The GitHub API exposes the committed branch state but not a local working tree, so no claim about local uncommitted changes is made.
- Next: resolve the renderer/ImageSharp dependency without losing local rendering, then proceed with the complete authentication/authorization design while keeping the app localhost-only. Hardware fixtures, Windows adapters and cross-platform runtime checks remain host/device dependent.


## 2026-12-04 — NuGet licence collector path traversal hardening

- Security review found that package IDs and resolved versions from `packages.lock.json` were joined directly into NuGet cache and publish-output paths. The recursive licence collector also followed a symbolic link named `LICENSE` when copying notice files. A crafted lock file or planted package-cache link could therefore redirect local reads into unrelated files and copy their contents into publish output.
- Added strict NuGet package ID and normalized-version validation, path containment checks, real-directory checks for cache path components, and refusal of symlink/special-file entries during recursive licence traversal.
- Applied the same package path/reparse-point checks to the Node.js and PowerShell licence auditors. Added six Node built-in regression tests for valid paths, malicious package IDs, malformed versions, cache symlinks, licence-file symlinks and regular nested licence files. Wired the tests into both repository verification scripts.
- Node.js 22.16.0 regression execution: 6 tests passed, 0 failed. .NET verification remains unavailable because the .NET 10 SDK is not installed; no C# build or xUnit result is claimed.
- Changed files: `scripts/nuget-package-paths.mjs`, `scripts/collect-licenses.mjs`, `scripts/verify-licenses.mjs`, `scripts/verify-licenses.ps1`, `scripts/verify.ps1`, `scripts/verify.sh`, `tests/scripts/nuget-package-paths.test.mjs`, `docs/SECURITY.md`, `docs/ROADMAP-HARDENING.md`, `activity/DECISIONS.md`, `activity/SESSION-LOG.md`, `activity/STATUS.md`.
- Status: implemented and Node-regression-tested; committed readback and integration checks pending.


## Readback correction — PowerShell licence audit integration

- The first committed readback exposed malformed PowerShell replacement text and a duplicated launcher-verification guard. The malformed script was not treated as complete.
- Reconstructed the PowerShell licence audit from its prior committed version, then added strict package ID/version validation, package-cache reparse-point checks, and regular-file nuspec validation. Reconstructed the PowerShell verification entry point with one guard per step.
- Node regression suite remains 6/6 passed. PowerShell execution is unavailable in this Linux environment and is explicitly deferred to the Windows development host. Final committed readback is required before closing this work item.


## Follow-on verification — lock-file and nuspec symlink rejection

- Extended the publish-time collector to require a regular lock file before parsing. Extended the Node licence auditor to ignore symlinked repository entries and validate the complete package tree before opening the nuspec.
- Added end-to-end child-process regressions for a symlinked lock file and a traversal package ID in a crafted lock file. Exact committed test suite was executed with Node.js 22.16.0: 8 passed, 0 failed.
- `node --check` passed for the package-path helper, collector, auditor and regression suite in the local test harness. PowerShell parsing/execution remains unrun (`pwsh` is not installed); .NET restore/build/xUnit remain unrun (`dotnet` is not installed).


## Cross-platform regression harness path correction

- Replaced URL `.pathname` with Node's `fileURLToPath` when launching the publish collector from regression tests. This avoids Windows drive-letter path corruption while retaining Linux/macOS support.
- Re-ran the exact test suite under Node.js 22.16.0: 8 passed, 0 failed. The .NET SDK and PowerShell remain unavailable here.


## Final readback — NuGet licence path hardening

- Re-fetched all changed production scripts, the new regression suite, security/roadmap documentation, decisions, status and session log from `main`. Verified Node and PowerShell path checks, cross-platform test invocation, and activity records. All changed source/test files remain below 25 KB.
- Confirmed complete recursive tree (171 entries), no workflow paths, and latest main head `dc60283b0fa7f75e95829cf8db727d467ce21d3a` before this readback record.
- Exact Node tests: 8 passed, 0 failed; Node syntax checks passed for the new helper, collector, auditor and tests. `pwsh` and `dotnet` are not installed, so PowerShell and .NET verification remain unexecuted.


## Follow-on NuGet package traversal resource limits

- Further hostile-package review found that recursive directory walking and unbounded notice-file copies could exhaust stack, memory or publish-disk resources even after path traversal was closed.
- Replaced recursive traversal with iterative `opendirSync` enumeration. Enforced 50,000 total package entries, 64 directory levels, 5 MB per licence/notice file and 50 MB aggregate licence/notice content before copying.
- Added three regressions for excessive depth, oversized individual files and aggregate notice size. Exact Node suite run in the local harness: 11 passed, 0 failed. Node syntax checks passed for helper, collector, auditor and test suite. .NET and PowerShell remain unavailable and unexecuted.


## Final readback — bounded NuGet licence traversal

- Re-fetched the iterative traversal helper, 11-case regression suite, collector/auditor integrations, PowerShell mirror, both verification scripts, security/roadmap documentation and activity records from `main`.
- Confirmed limits: 50,000 package entries, 64 directory levels, 5 MB per licence/notice file and 50 MB aggregate. Exact Node suite: 11 passed, 0 failed. Node syntax checks passed for helper, collector, auditor and tests.
- PowerShell execution, .NET restore/build/xUnit/coverage and cross-platform publish/hardware verification remain unexecuted because `pwsh`, `dotnet`, target OS hosts and printers are unavailable in this environment.
- Main tree is complete (171 entries), with no workflow paths. No local working-tree state is inferred from GitHub API.


## 2026-12-04 — NuGet metadata TOCTOU and notice-bundle integrity

- Security review found that the package cache was checked with `lstat` during traversal but nuspec/notice files were opened later by path. A local concurrent cache mutation could replace a checked regular file with a symlink before it was read/copied. The collector also deleted the previous notice bundle before package validation completed, so a failing package could leave an incomplete output tree. Package-controlled metadata was inserted into Markdown table cells without escaping.
- Added bounded descriptor-based regular-file reads with path/descriptor identity checks, post-read size/timestamp checks and bounded allocation. Applied 20 MB lock-file and 2 MB nuspec limits, and reused 5 MB notice-file bounds during copying. The Node licence auditor uses the same safe nuspec reader.
- Licence collection now builds a complete staging bundle, preserving the previous complete bundle on validation/copy failures. Generated Markdown table cells escape package-controlled content; project URLs must be credential-free HTTP(S).
- Added five regression tests for symlink reads, oversized reads, exact file contents, previous-bundle preservation and Markdown table injection. Regression suite count: 16. Node execution and syntax checks remain pending until the exact updated files are available to the local harness.


## Readback correction — bounded NuGet collector integration

- Post-commit source review caught three integration issues before declaring the change verified: the Node auditor needed the new safe-reader import; the collector's Markdown sanitization regexes had over-escaped character classes; and the staging directory needed cleanup when package validation returns failures without throwing. Corrected these and fixed the manifest integration fixture's directory setup/newline assertion.
- This correction is committed separately. Tests are still pending execution in the isolated harness; no pass is claimed until run.


## Manifest escaping fixture correction

- Final fixture review corrected the line-splitting assertion to use actual newline characters and made ampersand escaping explicit before Markdown/HTML metacharacter escaping. The manifest remains generated from escaped package-controlled text.


## 2026-12-04 — Bounded repository traversal in the Node licence auditor

- The Node licence audit recursively enumerated repository files and materialised each directory's full contents. An adversarially deep or very large checkout could exhaust the JavaScript stack or memory before the dependency audit completed.
- Replaced recursive traversal with iterative streaming directory enumeration, a 100,000-entry cap and a 64-directory depth cap. Symbolic links are skipped. Project files and lock files now use bounded descriptor-verified regular-file reads (2 MB and 20 MB respectively); lock metadata shapes and resolved-version types are validated.
- Added regression tests for excessive repository depth and linked-directory escape. Existing path, package, file-read, atomic bundle and manifest tests remain in the same suite.


## 2026-12-04 — NuGet licence pipeline hardening batch closeout

- Completed two production improvements: descriptor-verified bounded file reads and atomic licence-bundle publication; iterative bounded repository traversal and metadata validation in the Node licence auditor.
- Added five tests for safe reads, bundle preservation and Markdown injection, plus two auditor traversal tests. Together with the existing eleven path/resource regressions, the suite now contains 18 cases.
- Local Node.js 22.16.0 isolated harness (reconstructed from committed GitHub readbacks because the container cannot resolve github.com): 18 passed, 0 failed, 0 skipped. `node --check` passed for helper, collector, auditor and test suite.
- `dotnet` and `pwsh` are unavailable (both exit 127). No .NET or PowerShell verification is claimed. No workflow/Actions files were added.
- Readback caught and corrected a temporary `activity/DECISIONS.md` tree-composition mistake; restored the preceding file content and appended only the intended decision. Re-fetched and checked the restored file.
- Implementation/test commits: `7170ac991145ab8ee1878d6e64dd45b52274dcbb`, `74e0dd2c9709bb582a762f0046394adf6ab21ee3`, `97f67c9d63102614a6297cbdf9b961b27ffd3c5f`, `3c9dfdb0d274c72bdc32b50edc7551e22d959467`, `804127393db34d5439583efb2832886a5b3f52a0`, `8836bf2b61caf607d98070c70079e86ab306d1a2`.
- Next: provision .NET 10/Windows verification, then tackle the ImageSharp-free renderer migration. Keep localhost-only mode until the full authentication/authorization and HTTPS gates are implemented.


## 2026-12-04 — Autonomous session assessment (GitHub-connected environment)

- Confirmed repository identity, write permissions, default branch and branch head. Repository: `fwjlh/ZplStuff`; default branch: `main`; starting head: `47a83277353a5b1e27a7bf1e9bfb1cd178309651`. The only branch returned by the repository branch listing is `main`.
- Read `_lookatMe.md`, `activity/STATUS.md`, `activity/SESSION-LOG.md` and `activity/DECISIONS.md`; inspected the complete 171-entry recursive repository tree, recent commits, roadmap, hardening roadmap, central package versions, renderer adapter, renderer tests, barcode proof-reader and application startup/security configuration.
- Confirmed there are no `.github/workflows/` paths in the complete repository tree. No workflows or Actions were created.
- Confirmed the outstanding commercial-release blocker remains: `BinaryKits.Zpl.Viewer` is a direct web dependency and the central package file still pins `SixLabors.ImageSharp` transitively. Removing only the pin or downgrading the package would not remove the dependency. Renderer replacement remains the next production priority after a .NET 10 build/test gate.
- Environment check: Node.js `v22.16.0` is available; `dotnet` and `pwsh` are not installed. The repository is not mounted as a local checkout in this execution environment. GitHub API access exposes committed files but cannot establish local working-tree state or run the .NET solution. No build, xUnit, coverage, PowerShell, publish or hardware verification was run or claimed.
- The latest committed barcode expectation test file was read back and does not contain the previously reported stray closing-brace syntax error; this is a source inspection only, not a compiler result.
- No production item met the user's completion definition in this session. Completed production items: **0**. No source or test files were changed. This is an assessment/blocker record only, not a completed roadmap item.
- Next action: run the current `.NET 10` restore/build/xUnit/coverage on the development machine; resolve any actual failures. Then replace the BinaryKits/ImageSharp renderer chain with a commercially suitable ImageSharp-free renderer while preserving local preview, barcode rendering and proof-reading. Keep localhost-only hosting and physical-printer work blocked until their required security gates/hardware are available.


## 2026-12-04 — Follow-up autonomous assessment

- Reconnected to and restricted all repository operations to `fwjlh/ZplStuff`. Re-read `_lookatMe.md`, the authoritative status, session log and decisions; rechecked the roadmap, hardening checklist, project package references, branch list, recent commits and complete recursive tree.
- Current `main` before this entry: `e0ccb4f4697f972857fe6befe6b2fd66447dcf2e`. Only branch: `main`. Recursive tree: 171 entries, not truncated. No `.github/workflows/` entries. The only files over 25 KB are the cumulative activity records; production/test source files are below the hard limit.
- Roadmap re-evaluation identifies five unchecked release items: full .NET 10 restore/build/xUnit/coverage and golden-image verification; printer-originated compatibility fixtures; authentication/authorization before hosted use; Windows USB/spooler adapters; and Windows/Linux/macOS publish validation. Separate release objective still outstanding: replace `BinaryKits.Zpl.Viewer` and remove transitive `SixLabors.ImageSharp` entirely. Asian code-page coverage and hardware-dependent print validation remain additional documented limitations.
- Reconfirmed the renderer dependency is direct in `src/ZplStuff.Web/ZplStuff.Web.csproj`; `Directory.Packages.props` centrally pins ImageSharp 3.2.1 only as a transitive dependency. The current decision record still selects BinaryKits as the initial renderer, so replacement requires an explicit architecture/compatibility decision and regression coverage, not just deleting the pin.
- Execution host rechecked: Node.js 22.16.0 and Git 2.47.3 are present; `.NET` SDK and PowerShell are absent. A Git clone was attempted but DNS resolution for github.com failed. The working directory is not a Git checkout. GitHub connector reads/writes are available, but this host cannot run repository Node tests against an exact checkout, .NET builds/xUnit/coverage, PowerShell verification or publish checks. Do not infer a clean/dirty local working tree from API state.
- No production or regression-test changes were made because they could not be safely compiled/tested or executed from this host. Qualifying production items completed this session: **0**. No test results are claimed. No workflow was added.
- Next safe step: provision a .NET 10 development host with the repository checkout and run the documented verification suite. Then perform the renderer migration as a separately reviewed production change with exact package/license audit, golden-image and barcode regressions. Keep hosted use blocked until authentication/authorization/HTTPS are designed and verified; keep USB/spooler and physical-print work gated on Windows and real-device access.


## 2026-12-04 — NuGet licence path classification regression

- Re-reviewed the committed NuGet licence collector and auditor after the previous bounded-traversal work. Found that `isLicenceDirectoryPath` was passed the absolute package-cache path. If any ancestor directory of the NuGet package cache was named `licenses`, `license`, `notices` or `notice`, every regular file below that package could be incorrectly classified as a redistributable notice.
- Fixed traversal to carry each entry's package-relative path alongside its absolute path. Filesystem operations and copied source paths continue to use the absolute path; licence-directory classification now uses only the package-relative path.
- Added a regression case with the package stored beneath a parent directory named `licenses`, containing both an unrelated `payload.dll` and a genuine `LICENSE.txt`. The expected result contains only the licence file.
- Production file: `scripts/nuget-package-paths.mjs`. Regression file: `tests/scripts/nuget-package-paths.test.mjs`.
- Commit: `5c8181144cf9d6ff6e558a84c18470f0f9bf8384` (`fix(licensing): scope notice directories to package paths`).
- Verification: GitHub read-back confirmed both committed files and the exact diff. Node.js 22.16.0 `node --check` passed on the reconstructed changed helper; the focused regression test passed (1 passed, 0 failed, 0 skipped) in a local isolated harness reconstructed from the committed source logic. The exact repository-wide Node suite was not run from a Git checkout; the container cannot resolve github.com. .NET build/xUnit, PowerShell and cross-platform publish checks remain unexecuted.
- No unrelated files or workflows changed. No claim is made that this resolves the ImageSharp renderer licensing blocker.


## 2026-12-04 — NuGet cache ancestor symlink rejection

- Security review of the NuGet package-path resolver found that it checked the configured cache root and package subdirectories with `lstat`, but did not inspect every ancestor component leading to the configured cache root. A cache path beneath a symlinked parent could therefore bypass the documented all-components path policy.
- Extended the path validator to walk each existing path component from the filesystem root, reject symlinks and non-directory components, and stop safely at the first missing suffix. A set avoids repeating metadata checks for shared ancestors.
- Added a regression test creating a real parent and a symlinked alias, then resolving a package beneath the alias. The alias must be rejected; ordinary missing package-cache suffixes remain accepted.
- Production/test files: `scripts/nuget-package-paths.mjs`, `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation/test commit: `6728bc890c9bdb4b9dbbade0c3173d352bdfc653`.
- Verification: committed changes were subsequently read back from GitHub. Node.js 22.16.0 syntax check and an isolated execution of the exact updated path-component validation logic passed: symlinked ancestor rejected and ordinary missing suffix accepted. The complete repository Node suite was not run because no local checkout is available and outbound DNS for github.com fails. .NET 10 and PowerShell remain unavailable.
- No workflow or unrelated repository content changed. The ImageSharp renderer dependency remains unresolved.


## 2026-12-04 — NuGet package-version path-segment bound

- Security review found that normalized package versions from the lock file were regex-validated but had no maximum length. A hostile or corrupted lock file could supply a very large version string, forcing unnecessary regex and path-processing work before package resolution failed.
- Added a 240-character maximum before semantic-version regex validation and filesystem path construction. This stays below common filesystem single-component limits while preserving ordinary release, prerelease and build-metadata versions.
- Added a regression test proving a 241-character version is rejected with the path-segment diagnostic.
- Production/test files: `scripts/nuget-package-paths.mjs`, `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation/test commit: `2434dbccb49aa83f3ca9d651ec9cee6837272a3c`.
- Verification: Node.js 22.16.0 isolated harness passed for ordinary and prerelease/build versions, oversized versions and non-string input. The committed production and test files were read back from GitHub. The complete repository Node test suite was not run because this environment has no local checkout and GitHub DNS resolution fails; .NET 10 and PowerShell are also unavailable. No full-suite or .NET pass is claimed.
- No workflows or unrelated repository files changed. The ImageSharp-free renderer migration remains the primary commercial-release blocker.


## 2026-12-04 — Strict SPDX expression validation

- Security/compliance review found that the licence auditor extracted identifier-like tokens from a nuspec expression and ignored the surrounding grammar. Malformed expressions such as `MIT OR`, adjacent identifiers, invalid punctuation or unbalanced parentheses could therefore be accepted when all extracted identifiers were allowlisted.
- Added a bounded SPDX expression tokenizer/parser. It accepts only the approved licence identifiers, valid parenthesised AND/OR grammar, expressions up to 512 characters and nesting up to 16 levels. Unsupported `WITH` exception expressions fail closed until exception identifiers are explicitly reviewed and allowlisted.
- Integrated strict parsing into `scripts/verify-licenses.mjs` and added positive/negative regression cases to the Node licence tooling tests.
- Production/test files: `scripts/spdx-license-expression.mjs`, `scripts/verify-licenses.mjs`, `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation/test commit: `07135c3a87be8b677840996dab07586923160869`.
- Verification: Node.js 22.16.0 syntax check and isolated execution passed: four valid expressions accepted; thirteen malformed, unapproved, unsupported or oversized expressions rejected. Committed source/test readback was verified. Full repository Node suite, .NET build/xUnit and PowerShell verification remain unexecuted because this host has no local checkout, .NET SDK or PowerShell; no full-suite pass is claimed.
- No workflows or unrelated repository content changed. Renderer migration away from the ImageSharp transitive dependency remains the primary commercial-release blocker.


- Audit correction: a batched GitHub content retrieval returned empty bodies for three large activity/decision/roadmap files. The first write briefly replaced those records with only the appended text. The complete original files were recovered from the pre-change commit, the new entries were reapplied, and the full historical contents were confirmed present (session log 268,375 characters; decisions 13,368; hardening roadmap 10,139) before finalisation. No production source or test files were affected by this documentation recovery. Recovery commit: `e74a82b6421dabfda7ff24243a1fc4e773f8c225`.


## 2026-12-04 — Autonomous repository assessment and safe-work boundary

- Connected only to `fwjlh/ZplStuff`. Confirmed repository default branch and sole branch are `main`; starting head was `19c6f8e5d0396dcfd9bf08e0305956b31845d114`. The root operating-instructions file is `_lookatMe.md` (case-sensitive); it was read in full along with the complete current `activity/STATUS.md`, `activity/SESSION-LOG.md`, `activity/DECISIONS.md`, `docs/ROADMAP.md` and `docs/ROADMAP-HARDENING.md`.
- Inspected the complete, non-truncated 172-entry tree, recent commits, project files, package-version policy, renderer adapter/tests, application startup/security wiring, commercial-release requirements and licence tooling. No `.github/workflows/` paths exist. The only files above 25 KB are the cumulative activity records; production and test source files remain below the hard limit.
- Confirmed the main commercial blocker is unchanged: `src/ZplStuff.Web/ZplStuff.Web.csproj` directly references `BinaryKits.Zpl.Viewer`; `Directory.Packages.props` pins `SixLabors.ImageSharp` 3.2.1 transitively. Removing only the pin or downgrading ImageSharp would not remove the dependency. The renderer migration affects parsing, drawing, fonts, barcodes and image output and requires build/golden-image regression verification.
- Confirmed the committed tree has no `packages.lock.json`; the documented verification flow must restore dependencies and generate lock files before the licence audit can pass. This has not been run here.
- Execution boundary: this host has no `.NET` SDK or PowerShell, and the repository is not mounted as a local Git checkout. GitHub API access cannot establish local working-tree state or run the solution, PowerShell scripts, browser suite or complete Node test suite. No restore, build, xUnit, coverage, publish, hardware or full Node-suite tests were run. No test pass is claimed.
- No production or regression-test item could be safely completed to the user's definition in this session (**0 completed**). In particular, an unbuildable renderer rewrite would risk breaking the product and cannot be counted as progress. No source/test changes were made; no workflows were added. The current release priorities remain the 20 items recorded in the final section of `activity/STATUS.md`, beginning with a .NET 10 verification host and the ImageSharp-free renderer migration.
- Read-only GitHub inspection cannot report the state of a separate developer-machine working tree. The application remains localhost-only; hosted authentication/authorization/HTTPS, hardware-dependent printer work and commercial release remain blocked.


## 2026-12-04 — NuGet direct-reference licence exception hardening

- **Completed production item 1:** the repository-wide NuGet licence auditor extracted direct PackageReference IDs using a regex that required Include to be the first XML attribute and compared IDs case-sensitively. XML attribute order is insignificant and NuGet package IDs are case-insensitive. A direct `SixLabors.ImageSharp` reference could therefore be mistaken for the specially reviewed transitive-only 3.2.1 exception, bypassing the normal SPDX allowlist check.
- Added `scripts/package-references.mjs` to extract Include attributes regardless of attribute order, normalize package IDs case-insensitively and expand semicolon-separated MSBuild item values. The auditor now uses normalized IDs for both the direct-reference set and the ImageSharp exception check.
- Added two regression tests for reordered attributes, case normalization, semicolon-separated Include values and PackageReference elements without Include.
- Production files: `scripts/package-references.mjs`, `scripts/verify-licenses.mjs`. Regression file: `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation/test commit: `cdca48569f36b85a5fc5e0ca830e333991991d67`. Read-back caught an integration patch error where a broad text anchor matched the new import instead of the original scan loop; the import and call site were corrected immediately in `579c67c53b2e1748aa09d90bea3d586a08777179`. The corrected committed auditor was re-fetched and confirmed to contain the import at line 7 and the replacement call at line 67. No broken version remains at the branch head.
- Verification: Node.js 22.16.0 focused tests passed 2/2; a focused auditor integration harness exercised both reordered-attribute and case-variant direct references against a GPL-3.0-only nuspec and confirmed the transitive exception was not applied (4 assertions passed). `node --check` passed for the reconstructed helper and auditor harness. This is not the complete repository Node test suite; the exact full suite was not run from a local checkout.
- Environment limitations remain: no .NET SDK or PowerShell; .NET restore/build/xUnit/coverage and PowerShell verification remain unexecuted. No Windows/macOS/Linux publish or hardware tests were run. No workflow files were added.
- Next: provision .NET 10 verification and proceed with the ImageSharp-free renderer migration; keep localhost-only hosting until authentication/authorization/HTTPS gates are met.


## 2026-12-04 — Imported MSBuild package-reference audit coverage

- **Completed production item 2:** the NuGet auditor previously searched only `.csproj` files for direct PackageReference declarations. MSBuild commonly imports dependency declarations from `Directory.Build.props`, custom `.props` and `.targets` files; a direct ImageSharp reference there could therefore be omitted from the direct/transitive classification and incorrectly receive the transitive-only exception.
- Extended the shared MSBuild file classifier to include `.csproj`, `.fsproj`, `.vbproj`, `.proj`, `.props` and `.targets`. The licence auditor now scans all those files before applying the ImageSharp exception. This is intentionally conservative: unimported props/targets can cause a false direct classification, which fails closed rather than granting the exception.
- Added regression coverage for all supported MSBuild file types and rejection of unrelated XML files.
- Production files: `scripts/package-references.mjs`, `scripts/verify-licenses.mjs`. Regression file: `tests/scripts/nuget-package-paths.test.mjs`.
- Commit: `f19707abf15bb4f0c7b51d2b7d55f45897ad5871`.
- Verification: Node.js 22.16.0 focused suite passed 3/3. Focused auditor integration exercised two direct ImageSharp declarations inside `Directory.Build.props` (attribute order and casing variants); both correctly bypassed the transitive exception and failed on the deliberately unapproved GPL-3.0-only nuspec. Both cases passed their expected-failure assertions. `node --check` passed for the reconstructed helper/auditor harness. Full repository Node suite not run.
- .NET SDK and PowerShell remain unavailable; no .NET restore/build/xUnit/coverage or PowerShell result is claimed.


## Read-back correction — MSBuild extension matcher

- Post-commit read-back found the MSBuild extension regex had been over-escaped in the generated source, so the intended imported-file classifier would not match normal project/props/targets suffixes. Corrected the regex to a single escaped dot in `scripts/package-references.mjs`.
- Correction commit: `98e5750c63b3e6d92eae6447b7ea8d0792bcdcdb`. Re-fetched the committed module and verified the pattern contains exactly one backslash before the dot.
- Re-ran the focused Node 22.16.0 tests after correction: 3 passed, 0 failed. Re-ran the imported-`Directory.Build.props` auditor integration: 2/2 expected rejections passed. `node --check` passed for the reconstructed helper and auditor harness.
- This correction is included in the second production item; it is not counted as a separate item. Full repository Node suite, .NET and PowerShell checks remain unexecuted.


## 2026-12-04 — Fail-closed NuGet reference inspection

- **Completed production item 1:** the direct-reference scanner previously compared the raw Include attribute text. XML numeric character references such as SixLabors&#x2E;ImageSharp are decoded by MSBuild, but the licence auditor would not recognize the encoded spelling and could incorrectly apply the ImageSharp transitive-only exception.
- Added XML predefined/numeric entity decoding for package IDs, including uppercase hexadecimal digits, while rejecting invalid XML scalar values and unknown entities. Package references containing unevaluated MSBuild property/item/metadata expressions ($(…​), @(…​), %(…​)) are now reported as unresolved. The auditor disables the transitive-only ImageSharp exception whenever any scanned package reference is unresolved; this intentionally fails closed rather than guessing which package MSBuild will resolve.
- Updated the existing regression suite with cases for encoded ImageSharp IDs, unresolved MSBuild properties, unknown entities and out-of-range XML character references. Existing direct-reference extraction remains case-insensitive and supports semicolon-separated Include values.
- Production files: scripts/package-references.mjs, scripts/verify-licenses.mjs. Regression file: tests/scripts/nuget-package-paths.test.mjs.
- Implementation commits: 099988bcf6b8ce7f48f76ddfbe14560bdbb21336, 983f9d13a884bb4f04d51c51a02672d807948e9a, 7afcbaa5417abb7313d68ed6fe63a070c0070ddb, 86eed0362962dc08caec539eb345b9f3ded0218d. Regression commit: 181c486b3b80df998fbe4484a7831f9f66337d74.
- Verification: the first focused harness exposed that uppercase hexadecimal digits were not accepted by the initial numeric-entity matcher. The matcher was corrected and read back from main. Node.js 22.16.0 node --check passed for the reconstructed helper; five focused package-reference assertions passed, covering encoded IDs, ordinary IDs, unresolved properties and invalid/unknown entities. This harness was reconstructed from the committed source; the complete repository Node suite was not run from a checkout.
- Environment limits: no .NET SDK or PowerShell; .NET restore/build/xUnit/coverage, PowerShell verification, cross-platform publish and printer checks remain unexecuted. GitHub API access cannot establish a separate local working-tree state. No workflow files were added.
- Remaining: full .NET 10 verification; ImageSharp-free renderer replacement and compatibility suite; remote-mode authentication/authorization/HTTPS; authoritative Zebra Asian mapping and printer fixtures; Windows USB/spooler adapters; cross-platform publish and physical-print validation. Application remains localhost-only.


## Read-back and adversarial-test correction — encoded MSBuild expressions

- A second adversarial review found that an MSBuild property introducer itself could be XML-entity encoded (for example, &#x24;(RendererPackage)). The first implementation checked for property/item expressions before XML entity decoding only, so that spelling could remain an unresolved-looking package ID instead of disabling the transitive exception.
- Added a second property/item/metadata-expression check after XML decoding and a regression case for an encoded dollar sign. The final helper was re-fetched from main and the corrected line confirmed.
- Correction commits: b2cda91e83fa7af28ee9fdba21b19867862671fb (production), dc4d93e295fbf94ef66036171e5aa5c8e894ebde (regression test).
- Reconstructed Node.js 22.16.0 harness: syntax check passed and seven focused assertions passed, including encoded package IDs, ordinary IDs, literal and entity-encoded MSBuild properties, unknown entities and invalid XML code points. Full repository Node tests remain unrun.


## Follow-up correction — quoted MSBuild condition operators

- Further adversarial review found the PackageReference start-tag matcher stopped at the first greater-than character even when it occurred inside a quoted Condition attribute. MSBuild conditions commonly use comparison operators; when Condition preceded Include, a direct dependency could be missed.
- Replaced the start-tag capture with a quote-aware matcher that permits greater-than characters inside either single- or double-quoted attributes while still ending the tag at an unquoted delimiter. Added a regression case with a quoted MSBuild version comparison before Include.
- Production commit: 55409764bd94f209c013aecf2d966c41f4cc25d3. Regression commit: d1e60c44b4ce6ad6d005750e8e161066cccd21a8.
- Reconstructed Node.js 22.16.0 harness: syntax check passed and nine focused assertions passed, including quoted comparison operators. Full repository Node tests remain unrun.


## 2026-12-04 — Autonomous assessment and release-work triage

- Connected exclusively to `fwjlh/ZplStuff`. Re-read the root operating instructions (`_lookatMe.md`; the differently cased `LookAtMe.MD` does not exist), current status, latest session-log entries and decision record. Rechecked `docs/ROADMAP.md`, `docs/ROADMAP-HARDENING.md`, renderer architecture, local renderer implementation/tests, central package references and commercial-release checklist.
- Repository state: default branch `main`; sole branch returned is `main`; starting HEAD `5f5be2c7114c1dc523a749a01e7c2ef6529243b1`. Recursive Git tree is complete (173 entries, 150 blobs, not truncated); no `.github/workflows/` paths; no tracked `src/` or `tests/` file exceeds 25 KB. Recent commits are the NuGet reference-audit hardening and its activity/status updates.
- Reconfirmed the highest-priority release work: (1) provision .NET 10 and run restore/build/xUnit/coverage; (2) replace `BinaryKits.Zpl.Viewer` and remove the transitive `SixLabors.ImageSharp` dependency; (3) preserve parser/unsupported-command behaviour; (4) preserve text/font output and establish font redistribution rights; (5) preserve barcode rendering and verify at 203/300/600 DPI; (6) preserve bounded binary/compressed `^GF`; (7) add renderer golden-image regressions; (8) restore and commit NuGet lock files; (9) re-audit transitive licences, advisories, native assets and publish output; (10) define fail-closed local/remote hosting modes; (11) vetted password hashing; (12) credential-body login/logout and secure short-lived cookies; (13) fallback API authorization; (14) CSRF and login throttling/lockout; (15) allowed-host and HTTPS enforcement; (16) user/role isolation; (17) authoritative Asian Zebra character maps; (18) provenance-backed physical-printer fixtures; (19) Windows USB/spooler adapters; (20) Windows/Linux/macOS publishing and physical-print validation.
- Renderer review confirms `LocalZplRenderer` delegates parsing/drawing to BinaryKits, uses synchronous third-party analyzer/drawer calls and currently has no replacement adapter. The renderer migration is architectural, not a package-pin deletion. `docs/RENDERING.md` documents known font/resource/command limitations; `docs/COMMERCIAL-RELEASE.md` explicitly blocks release pending dependency, asset, build, publish and product-term review.
- Host verification: Node.js 22.16.0 is present; `dotnet --info` cannot start (exit 127, SDK absent); `pwsh` cannot start (exit 127, PowerShell absent). The current directory is not a Git checkout (`git status` reports not a repository). GitHub API state cannot establish a separate developer-machine working tree. No .NET build, xUnit, coverage, PowerShell, browser, publish or physical-printer tests were run.
- No production change could meet the user's completion definition safely in this environment. Completed qualifying production items: **0**. No test pass is claimed. No source/test files or workflows were changed. The renderer migration, remote authentication work, and hardware/platform work remain unverified or blocked rather than being replaced with speculative code.
- Next safe action is to run the existing .NET 10 verification suite on the development machine and resolve any real failures, then implement the ImageSharp-free renderer with golden-image/barcode regression gates. Keep the listener loopback-only until authentication, authorization and HTTPS are complete and verified.

## 2026-12-04 — MSBuild percent-escaped package-reference audit hardening

- Adversarial review found the direct PackageReference scanner decoded XML entities and rejected literal unresolved MSBuild property/item/metadata expressions, but did not interpret MSBuild's percent-escaped character notation. A package ID such as `SixLabors%2EImageSharp` could be missed during direct-reference classification; escaped expression introducers also needed conservative handling.
- Added bounded `%XX` character decoding after XML entity decoding. The scanner now normalizes percent-escaped package IDs before comparison and marks decoded property/item/metadata expressions unresolved, which disables the ImageSharp transitive-only exception.
- Added regression coverage for percent-escaped package IDs, property/item/metadata expressions and mixed XML-entity/MSBuild escaping.
- Production and regression test files: `scripts/package-references.mjs`, `tests/scripts/nuget-package-paths.test.mjs`.
- Implementation/test commit: `a1f4f714f462f21cf8504ef989c3535d00729bf8`.
- Verification: Node.js 22.16.0 `node --check` passed for a reconstructed copy of the committed helper. Focused reconstructed harness passed 8 assertions covering percent-escaped package IDs, encoded property/item/metadata expressions, mixed XML/MSBuild encoding and the earlier literal/XML-encoded cases. The complete repository Node test suite was not run from a local checkout. .NET 10 and PowerShell remain unavailable; no .NET, PowerShell, publish or hardware test pass is claimed.
- Read-back: both committed source and test files were fetched from `main`; helper is 2,521 characters and the combined regression file is 18,709 characters, below the preferred 20 KB source/test target.
- No workflows or unrelated repository files were changed. The ImageSharp-free renderer migration remains the main commercial-release blocker; the application remains localhost-only.

## 2026-12-05 — Visual Studio PowerShell pull, verify and publish test evidence

- Added `scripts/Update-And-Test.ps1` for the developer's VS2026 PowerShell session. It verifies the origin is exactly `fwjlh/ZplStuff`, requires `main` and a clean starting tree, fetches `origin/main`, rejects local unpushed commits, and only fast-forward pulls. It never force-pushes or stages unrelated files.
- The wrapper runs `scripts/verify.ps1`, captures console output, sanitizes repository/user paths and common secret assignments, and writes a timestamped run under `activity/test-runs/<UTC-run-id>/`. It commits only that run's summary, console output, TRX test results and Cobertura coverage files, then pushes the resulting commit to `origin/main` and verifies the remote head.
- Updated `scripts/verify.ps1` to accept `ZPLSTUFF_TEST_RESULTS_DIR`, emit TRX results as well as console output, and run the new coverage-path regression test. Updated `scripts/report-coverage.mjs` to read only the selected run's report directory when that environment variable is set, avoiding stale coverage from older runs.
- Added `tests/scripts/report-coverage.test.mjs` to verify the reporter reads the configured evidence directory and reports line/branch coverage and uncovered lines.
- Files changed: `scripts/Update-And-Test.ps1`, `scripts/verify.ps1`, `scripts/report-coverage.mjs`, `tests/scripts/report-coverage.test.mjs`.
- Commits: `cd0e4f6545f07165763f6916c0ae06c34abe7122` (initial workflow), `edc8e1df579b66573d2eae8575e5d0e1707e0db5` (track evidence and include regression test), `05d1ae0ac2aea4ff392778fac60c789a97b196f3` (TRX redaction and push verification), `2c7195cceccf074320e47c0029826a8c8a473693` (isolate active-run coverage).
- Verification: Node.js 22.16.0 `node --check` passed for the coverage reporter and its regression test; the new regression test passed 1/1 in an isolated reconstruction from committed source. PowerShell execution/syntax validation, .NET restore/build/xUnit and the complete repository verification script were not run here because PowerShell and the .NET SDK are unavailable. No developer-machine test outcome is claimed.
- Read-back: all four modified files were fetched from `main`; sizes are below 20 KB. The evidence folder is named `TestEvidence` so the existing `TestResults/` ignore rule cannot silently exclude committed results. No workflows were added.
- Next action for the developer: pull this commit in the existing VS2026 checkout and run `scripts/Update-And-Test.ps1` from its PowerShell terminal. The wrapper itself then pulls the latest `main`, runs the full verification sequence and pushes a timestamped evidence commit even when tests fail (provided Git commit/push succeeds).

### Verification-wrapper review corrections — 2026-12-05

- Corrected both remote refreshes to use `git fetch origin`, ensuring the configured `origin/main` tracking ref is refreshed before divergence checks and after push verification. An explicit branch-only fetch may update FETCH_HEAD without refreshing the remote-tracking ref.
- The evidence directory is `TestEvidence/`, not `TestResults/`, because the repository's existing ignore rule matches directories named `TestResults` at any depth. The committed evidence directory therefore cannot be silently omitted by that rule.
- Coverage reporting now uses only the configured run-specific evidence directory when `ZPLSTUFF_TEST_RESULTS_DIR` is set; it no longer combines stale project-level reports with the current run.
- Redaction covers quoted JSON keys, connection-string assignments, authorization values, TRX content and the failure summary, while preserving XML/JSON delimiters.
- Follow-up implementation commits: `f03cb112445209d98b8aecb201bd4829d2814a8d` (tracking-ref refresh), `bd1667518c3456b7f62ad014319ca46d3e3f61ab` (JSON/authorization redaction), `0ba9e6197b3874ffe83c60606895ad0ab490d3ad` (failure-summary redaction).
- Re-read-back confirmed the runner contains both full remote fetches, remote-head verification and scoped staging. PowerShell remains unavailable on this host, so these defensive PowerShell branches are source-reviewed but not executed.


## 2026-12-05 — Repair VS2026 verification run

- Reviewed the developer's pushed commits and the first evidence run under `activity/test-runs/20261205-094835-223/`. The developer machine reports .NET SDK 10.0.401 and Node.js v22.11.0.
- The run stopped in the browser-source preflight before restore/build/xUnit: `scripts/verify-browser.mjs` referenced Node built-ins (`resolve`, `dirname`, `fileURLToPath`, `join`, `readFileSync`, `readdirSync`, `statSync`, `spawnSync`) without importing them. No TRX or Cobertura files were produced; no .NET test result is claimed.
- Corrected the browser verifier with explicit `node:fs`, `node:path`, `node:url` and `node:child_process` imports. Commit: `3c886fc895590ba13310932e811807c4108833c5`.
- Hardened the VS PowerShell wrapper: the whitespace check now validates the authored Markdown summary only, not captured console/TRX evidence where trailing whitespace may be legitimate; local `file:///` paths are redacted from published failure evidence. Commit: `bed64996217408091a624bf664a6a5aff6646dc1`.
- The developer also pushed the four generated NuGet lock files in `9aa7493a26d86b873fa26f90fe68a91cb8d01c45` and the first failed-run summary/output in `4b5c1e5427512cb28f5bbf8fb2334e289c093c42`. These commits were preserved; no reset or force-push was used.
- Read-back confirmed both fixes are present on `main`. The corrected PowerShell and browser checks have not yet been executed on the developer machine. Next action: pull `main` and rerun `scripts/Update-And-Test.ps1`; inspect the newly pushed evidence before addressing any .NET failures.


## 2026-12-05 — Recover second VS2026 evidence-publication failure

- The developer's second run stopped at `git diff --cached --check -- activity/test-runs/20261205-095404-186/summary.md`. This is an evidence-summary formatting failure, not proof that restore/build/xUnit passed or failed; the local summary and console output were not pushed, so the test outcome cannot yet be read remotely.
- Root cause: the summary writer emitted a trailing empty array element, allowing a blank line at end-of-file. The earlier whitespace check therefore rejected the generated Markdown summary.
- Updated `scripts/Update-And-Test.ps1` to strip trailing spaces/tabs from every summary line, remove trailing blank lines, and write UTF-8 without BOM with exactly one final newline. The raw console and TRX evidence remain unchanged and are not subjected to the summary whitespace check.
- Added safe recovery for untracked evidence folders matching the generated UTC run-ID format under `activity/test-runs/`. On the next invocation, the wrapper permits only those pending evidence files (all other dirty-tree changes still stop execution), normalises their summaries, stages them alongside the new run, and validates that every staged path remains inside `activity/test-runs/`. This prevents the failed run folder from blocking the next attempt and preserves its diagnostic output.
- Implementation commits: `e1a703b21d38e0da8f33af37aeb64d932216cdf3` (normalise/recover evidence), `e18ca6a0e2e4c27a9aafbc1713f99f1a5d2ec521` (keep raw evidence outside summary check), `bf25b0e87bcbfa731985217311ba14e365b9a7e4` (correct summary whitespace normalisation expression).
- Read-back: the runner was fetched again from `main`; both summary normalisation expressions, pending-run detection and scoped staging are present. PowerShell/.NET are unavailable in this environment, so the updated script has not been executed here.
- Next: pull `main` and run the same VS2026 command. The wrapper should recover `20261205-095404-186` and publish its summary/output together with the next run's evidence. Inspect the pushed summary before interpreting any test status.


## 2026-12-05 — Stop local/remote evidence-commit loop

- The developer's local `main` is now one commit ahead of its tracking remote while the remote also contains newer maintenance commits. The previous wrapper rejected every ahead commit, even though this workflow itself creates local verification-evidence commits before pushing. A preceding manual `git pull --ff-only` therefore failed and prevented the updated wrapper from being downloaded.
- Changed the wrapper to inspect every local-only commit with `git diff-tree`. It will automatically rebase and publish local commits only when every changed path is under `activity/test-runs/`. If any local-only commit touches application/source/configuration or any other path, it stops without rewriting or pushing it. When the local branch is only behind, it uses a fast-forward-only merge from the freshly fetched `origin/main`.
- PowerShell parsing was tightened by assigning Git output before splitting lines. Commits: `38db7e40313ddbac48197e3f1d2eafe26c9547a4`, `237e72699d81455ca81def2cab692e6717265339`.
- Next invocation must not run a plain `git pull --ff-only` first. One-time recovery: fetch, inspect the local-only commit's changed paths, and rebase only if all are beneath `activity/test-runs/`; then the updated wrapper is available and handles the same case automatically on future runs. The previously untracked evidence run remains preserved by the pending-run recovery logic.
- PowerShell/.NET execution cannot be run in this environment. No claim is made that the local commit is evidence-only until the developer-side path inspection confirms it.


## 2026-12-05 — Update-And-Test PowerShell script repair

- Removed the accidentally duplicated trailing fragments after the script's first complete `finally` block. Those fragments caused the parser errors reported at lines 245, 290, 294, 297, 299 and 330.
- Corrected the local-only commit and changed-path line splitting expressions to use PowerShell regex newline patterns (`\r?\n`) rather than escaped literal backslashes. This ensures each local-only commit and changed path is inspected individually before any rebase decision.
- The repair is committed to `main`. PowerShell parser/runtime validation and .NET verification have not been run in this environment; run the updated script on the VS2026 machine to confirm.


## 2026-12-05 — Fix browser preflight 25 KB failure

- Retrieved and inspected the pushed run `20261205-100748-915`. The report showed the run stopped before restore/build/tests because `scripts/verify-browser.mjs` rejected `app.js` for exceeding 25,000 bytes. The run had .NET SDK 10.0.401 and Node.js v22.11.0, but produced zero TRX and coverage reports.
- Git stored `app.js` at 24,907 bytes; Windows CRLF conversion can push the checked-out file over the strict 25,000-byte limit. The file was too close to the hard limit and exceeded the preferred size range.
- Extracted JSON and CSV barcode report export into `proofread-exports.js`, preserving schema-version metadata, aggregate summary rows, CSV escaping and spreadsheet formula-injection protection. Updated the app event handlers to pass the latest report and description, and moved the corresponding static assertions in `verify-browser.mjs` to the extracted module.
- Commits pushed to `main`: `1de9ec925649b247795ec0395009ac3861e5475b`, `6a81c40caf5ccd7ec8df75421d6ea466132e3048`, `d53a6f8d4f2744136eb80295481298ea26e0eda5`.
- Read-back sizes from the main tree: `app.js` 22,944 bytes, `proofread-exports.js` 1,918 bytes, `verify-browser.mjs` 19,820 bytes. All under the 25,000-byte limit. No Node or .NET execution was available here; the fix is not claimed as runtime-tested.
- Next: pull the updated `main` and rerun `scripts/Update-And-Test.ps1`. Inspect the newly published evidence to see whether browser checks now pass and allow restore/build/tests to proceed.


## 2026-12-05 — Correct stale editor-safety browser assertion

- Retrieved pushed verification run `20261205-102150-919`. Browser preflight stopped before restore/build/tests because the verifier expected the removed `previewWasPending` branch. No TRX or Cobertura reports were produced; no .NET test result is available.
- Inspected the current editor implementation: edits invalidate outstanding render generations, disable stale output actions, and schedule a debounced render; the render response is discarded when its request generation is stale. Updated the browser verifier to assert these current safety invariants instead of the obsolete branch.
- Verifier commits: `10cc6104c785f90759dd1552aea03fdc0c9a823c`, followed by multiline assertion correction `5e0cfe3fc7ffa542c669b70ec76b1547cb4d0e63`. Read-back confirms all four new safety assertions match the current app source.
- The verifier has not yet been executed on the VS2026 machine. Next: pull `main` and rerun `scripts/Update-And-Test.ps1`; inspect the newly pushed evidence before claiming restore/build/xUnit/coverage results.

## 2026-12-05 — Normalise Windows line endings in browser verifier

- Retrieved run `20261205-102453-674`: browser preflight failed on a multiline `scheduleEditorRender` assertion; no TRX or Cobertura reports were generated and .NET stages did not start.
- The function exists in `app.js`; the failure came from comparing CRLF source text from a Windows checkout against LF literals in `verify-browser.mjs`.
- Added `readNormalizedText(path, encoding)` to the browser verifier and changed its source reads to normalise CRLF to LF before all checks. Commit pushed to `main`: `741400bae44758cc5509882a5f068083c651d789`.
- No runtime pass is claimed. Next: update the Windows checkout and rerun `scripts/Update-And-Test.ps1`; read the pushed evidence before deciding the next fix.

## 2026-12-05 — ImageSharp-free renderer migration and verification pipeline repair

- Retrieved the user's pushed run `20261205-104129-298` (tested commit `c7666f404e37914637f5ae72ac45f90685069175`). Browser source checks passed for six JavaScript modules; the Node package-path suite passed 30/30 and the coverage-directory regression test passed 1/1. The run stopped at the old renderer dependency licence audit before .NET build/test, producing zero TRX and zero Cobertura files.
- Traced the obsolete dependency chain: `BinaryKits.Zpl.Viewer 1.3.1 -> BinaryKits.Zpl.Label 3.3.1 -> SixLabors.ImageSharp 3.2.1`. The existing central transitive pin and special licence exception did not meet the user's explicit requirement to remove ImageSharp completely.
- Replaced the Web package reference with `Bitbeans.Zpl.Viewer 1.1.0`, whose NuGet dependency list and upstream documentation describe a SkiaSharp/HarfBuzz renderer without ImageSharp. The package and its Bitbeans.Zpl/Bitbeans.Zpl.SkiaSharp dependency family are MIT; its repository acknowledges BinaryKits.Zpl and the SkiaSharp port by ivanjx. Updated the third-party register and preserved the origin/licence attribution.
- Removed the central SixLabors.ImageSharp version pin and removed the ImageSharp-specific transitive exception from both licence-audit implementations. The Node audit now treats ImageSharp like any other package and fails closed if it appears in the restored graph.
- Adapted `LocalZplRenderer` to `Bitbeans.Zpl.Viewer`'s `ZplAnalyzer`/`ZplElementDrawer` API. Preserved the source, pixel-area, multi-label and response-size limits; selected opaque white PNG output; and explicitly dispose the caller-owned FontManager after the drawer.
- The upstream analyzer splits command streams before interpreting field data. Added a compatibility layer driven by the existing `ZplCommandTokenizer`: it tracks active `^CC`/`^CT` prefixes and inserts field-local `^FH` hex escapes for active command/control-prefix characters in `^FD`/`^FV` payloads. The indicator is escaped too. Added a regression test that compares the rendered PNG byte-for-byte with the explicit `^FH` equivalent.
- Added `SkiaSharp.NativeAssets.Linux` and documented the Linux fontconfig/system-font prerequisite. Recorded upstream limitations: binary `^GF` format B and downloaded font commands are not supported by the selected renderer; installed fonts can change text output.
- Reworked `scripts/verify.ps1` Node invocation to capture stdout/stderr through `ProcessStartInfo`, so all licence-audit failure details survive PowerShell's error-stream handling. Updated `scripts/Update-And-Test.ps1` to stage only run evidence plus tracked regenerated `packages.lock.json` files; it continues to reject any other dirty source changes. Its unpushed-evidence recovery check also permits those lock files to be rebased/published after a transient push failure, while still rejecting unrelated commits. This is required so the new resolved dependency graph is committed with the run that verified it.
- Updated README, rendering/deployment/commercial-release docs, third-party notices, decisions, roadmap and current status. The migration is source-implemented but **not runtime-verified**: the lock files still require a new restore; the complete graph must prove ImageSharp and BinaryKits.Zpl.Label absent; .NET build, xUnit, coverage, golden-image and barcode proof-reading checks remain outstanding.
- Implementation commits: `6f1141782a15db4fa6861379c2271c81967f2c2c`, `9119a964b53d3157358934819c0d320e6dd3a9dc`, `b9797a5bea6bb1fe71553ac410e86a5f1678b0bd`, `3effd807516af4e2bb94bc1c4fe3ede40a7ef8bd`, `22b68c6fd067123682c8ebf91d39c4d4c39e7853`, `a1b1a9dfd06f720a56ea388dfd3d0f6a2c47bb81`, `366850fbf1428625711262a6942cf3974a9773d5`, `f98a91a1b1c11343f09df569369b4dc5ba579141`, `6c3e9d658bb23e3ea06828b28e2213ffe24e0106`.
- Regression commit: `2fecbb8cd62737c36d0770a1773a04569644e206`.
- Documentation/decision/roadmap/status commits: `89d741a9db545d1e91cca15b76343d51f69ba336`, `bf84e6a4657cb20447c07f5832b164a4887e148a`, `5fb9c2a4517a3b9b934e8c82754932cd9a9986de`, `552216ad5b8bc7cf2a3c53ea14d77caf030f49dc`, `b3f8d1d920d50ad69715496fc1032aaef1f110e4`, `3c43975f940ad67645b84751463642f08781375e`, `56aaea6c87a14dcb07ae16f18ef4e43f4fdf23fe`, `ce58ca85651c6ddb91a7dd9724c38ca859a4b4cb`, `8127c05f850b2c5abf7ebf2d5f39716782641b13`, `5262bfb43cafbe1c65f38858e012a8d902a7cccc`.
- No .NET restore/build/xUnit/coverage or PowerShell execution was available in this environment. No runtime pass or commercial clearance is claimed.

## 2026-12-05 — Renderer field-prefix encoding boundary

- Adversarial review of the new `^FH` compatibility adapter identified that its hex representation is byte-based. Added a fail-closed guard: if a non-byte active command/control prefix appears literally inside `^FD`/`^FV` data, rendering is rejected instead of emitting an invalid multi-digit escape.
- Added a regression test using a non-ASCII command prefix and literal prefix character in field data. The expected outcome is an explicit argument error, not a corrupted image.
- Updated rendering documentation and the architecture decision record to make this boundary explicit.
- Implementation commit: `246d80262e0b6f918c59d02c0234d4cb152d1794`. Regression commit: `03b7f0fbb885792782a13058ee8b3f95265fee78`. Documentation/decision commits: `1e9a28dc8a79965cb0adfdde3a3f8fe929aa0bd0`, `8f2b64645aa6f7d2a49a80ef6aabdd2de3e55407`. Renderer reference cleanup: `0c4a252082213c38b64eeda7d0369d91b036bdeb`.
- No .NET runtime verification was available; the new test is committed but not yet executed.

## 2026-12-05 — Renderer comment and graphic-payload safety

- Further parser-boundary review found that the upstream analyzer also splits commands inside `^FX` comments. The adapter now neutralizes active command/control-prefix characters in comment payloads before analysis; comments are not rendered, so their visual output is unchanged.
- The new viewer explicitly rejects binary `^GF` format B. The ZplStuff tokenizer also treats B/C payloads as length-delimited binary, while the renderer's documented decoder expects ASCII/ACS data. The adapter now rejects B/C raw-binary variants before passing them to the upstream parser, rather than risking command splitting or corrupted output.
- Added regressions comparing a comment containing a literal `^XA` with an ordinary comment, and asserting explicit rejection of B/C graphic payloads.
- Implementation commit: `641bf26a626e692ef18f6cd50d620c82a4938557`. Regression commit: `9e285cc6c0c833cff5c42c8b73e7cffb1791429b`. Documentation/decision commits: `9e7bbbfd170762a9004426c0ab6474229f97fa41`, `e0577b28eaf9b18ca51d234c98f437bc3927cb74`.
- No .NET execution was available; these regressions are committed but unexecuted.

## 2026-12-05 — Verification lock-file recovery follow-up

- The first lock-file staging update needed its unpushed-commit recovery predicate to recognise the new allowed `packages.lock.json` paths as well as `activity/test-runs/**`. Updated the predicate and re-read the complete PowerShell block to confirm the foreach/if braces and both path filters are closed correctly.
- The wrapper still refuses to rebase/publish any unpushed commit containing source or other unrelated paths. Only verification evidence and tracked NuGet lock files are accepted.
- Script commits: `cc4a9d95c1746d2e916a484bd14344ba6de8fcbb`, `af50753c763f4f038580e3465f1707ffd32f478e`, `47651f5c5a7aa587b7d94fd700115daa8dff72fa`.
- PowerShell execution is not available here; the script has been read back, but the next Windows run remains the runtime syntax/behavior check.

## 2026-12-05 — Preserve existing ZPL field-hex encoding

- Adversarial review found that unconditionally inserting a new `^FH` would override an existing custom field-hex indicator and corrupt pre-encoded data. The adapter now tracks the active `^FH` indicator, reuses it when present, preserves valid existing escape sequences, and escapes only literal indicator/prefix characters.
- The adapter rejects an active command/control prefix that collides with a required hex digit in an escape sequence. This fails closed rather than allowing the upstream parser to split the escape into commands.
- Added a regression comparing a field containing both an existing custom `^FH` escape and a raw literal command prefix with the explicitly encoded equivalent.
- Implementation commit: `374d7f60e01779c9366df390d570aa5851cc38e1`. Regression commit: `fc5bc91a92ed90047f362508e657c27ad2991aef`. Documentation/decision commits: `5b37b1f6e1397687413bb6414683017fb8205e12`, `364896b54b6d39e6a5035d4284db64a01be544e0`.
- No .NET tests were run in this environment; these changes remain unverified until the user's Windows verification run.

## 2026-12-05 — Reject unterminated command-like field/comment payloads

- Added a final boundary for malformed `^FD`/`^FV` and `^FX` payloads: if no terminating `^FS` exists and the remaining payload contains an active command/control prefix, local rendering is rejected before the upstream analyzer can reinterpret it as a command.
- Added a regression for an unterminated field containing `^XA` text; documented the fail-closed behavior.
- Implementation commit: `26d73cd5144d9e926678118cd644d2489b92fcb5`. Regression commit: `445e26659f9ea919f5b4b8f225113bdeaac4c342`. Documentation/decision commits: `4836b2f19aa7a8ad122974647bf8ffcda0e5f756`, `b6f1157419b38ae616c719f51b6a19db5a825ff5`.
- No .NET execution was available; the new regression remains unexecuted.

## 2026-12-05 — Reset pending field-hex state at field separator

- Confirmed the upstream analyzer clears its pending `^FH` indicator when it processes `^FS`. Updated the adapter's state tracking to reset at the same boundary, including when a comment or graphic command consumes the pending field context.
- Added a regression where `^FH!` precedes a comment and its `^FS`; a later field containing literal command text must receive a fresh safe indicator rather than incorrectly reusing `!`.
- Implementation commit: `9c439efb3fa423f74cbe83c954ea257c5eee2ba5`. Regression commit: `6d0017bfd530c9430990708bae8a8c7d559e96d7`.
- No .NET tests were run in this environment; this regression is committed but unexecuted.

## 2026-12-05 — Preserve literal hyphen and underscore text

- Inspected the new renderer's `DrawerOptions` defaults and found that it replaces hyphens with en dashes by default. That is not acceptable for a ZPL authoring tool because it silently changes field content.
- Explicitly disabled hyphen-to-en-dash and underscore-to-en-space transformations; added a regression comparing the rendered output of a hyphen and an en dash.
- Implementation commit: `d0b72d3422fe967ce72d7b99db6dc137b9c979e5`. Regression commit: `7d0978b9c4c353854f8385f9b6de5fba3efa88b8`. Documentation/decision commits: `ea43e39a48ac620509e4f946e501343f66d00ed3`, `2da3b57661763239ebb71ee6a997dfba677c67ce`.
- No .NET tests were executed; the new regression is committed but unverified.

## 2026-12-05 — Respect custom control-prefix field-hex indicators

- Aligned the adapter's `^FH` indicator parsing with the upstream analyzer: `~` remains a valid indicator when `^CT` has changed the active control prefix away from tilde; it is treated as the control prefix only while tilde is active.
- Added a regression with `^CT!` and `^FH~`, comparing raw literal command text with the explicitly hex-encoded equivalent.
- Implementation commit: `0c8552692eea32ffbf258510c3fe24098afe94e5`. Regression commit: `28450782259d77768d5b7599821879a2e5158074`.
- No .NET tests were run in this environment; the regression is committed but unexecuted.

## 2026-12-05 — Repair verification wrapper after PowerShell parser failure

- User reported parser errors in `scripts/Update-And-Test.ps1` at lines 252, 280, 285, 289, 291, 415 and 477. Inspection confirmed the file contained duplicated publish/finally sections and a truncated single-quoted lock-file regular expression; this was a real script corruption, not an application test failure.
- Rebuilt the wrapper from the last known structurally clean version (`63110489addb2ee4de587c7b7231d09bdc86283f`) instead of trying to patch the duplicated fragments.
- Reapplied the intended lock-file support in four bounded places: permit only verification evidence and `packages.lock.json` in the initial dirty-tree check; allow local unpublished commits only when every changed path is verification evidence or a NuGet lock file; stage regenerated lock files explicitly; and validate the staged path list against those same two allowed categories. All other source/user changes still block the script.
- Current script commit: `c7d41a915d54e65427b6e449547002d7037e1ee7`.
- Read the complete 255-line script back from `main`. A lexical delimiter/string scan found no unmatched braces, parentheses, brackets or unterminated quotes; there is one outer try/finally, one push operation, one result commit operation and one lock-file staging operation. No PowerShell runtime is installed in this environment, so a native PowerShell parser run has not been possible and is not claimed.
- Also inspected every tracked NuGet lock file on `main`: the Web and Web.Tests graphs now resolve `Bitbeans.Zpl.Viewer`; none of the four lock files contains `SixLabors.ImageSharp` or `BinaryKits.Zpl.Label`. This is lock-file evidence only; the strict licence audit and .NET build/tests still need to run.
- Next step: run the repaired wrapper on Windows after pulling the latest `main`; inspect the newly published verification evidence before any further renderer changes.


## 2026-12-05 — Windows PowerShell compatibility in verification runner

- Retrieved the developer's latest pushed verification run `20261205-110827-304`. It tested commit `113f01725b2fb93d4d0f1135cf4d9ab904633196`, detected .NET SDK 10.0.401 and Node.js v22.11.0, then stopped immediately after printing the SDK version. No TRX or Cobertura files were produced; restore, licence audit, build and xUnit did not start.
- Traced the null-valued method call to `scripts/verify.ps1`: `ProcessStartInfo.ArgumentList` is not available in Windows PowerShell 5.1 on .NET Framework, so `$startInfo.ArgumentList` is null and calling `.Add()` fails. The prior implementation only worked on PowerShell runtimes exposing ArgumentList.
- Replaced ArgumentList usage with quoted `ProcessStartInfo.Arguments`, which is available in both Windows PowerShell 5.1 and PowerShell 7. The verifier still launches Node as a separate process and captures stdout/stderr concurrently, preserving full failure output without shell interpolation.
- Fix commit: `d78a2982f781833ce96db2eb7f512ba402db758b`.
- Runtime PowerShell execution is not available in this environment, so this compatibility fix is source-reviewed but not claimed runtime-verified. Next: user pulls the fix and runs the wrapper once; inspect the resulting evidence. If it progresses, address the actual next failing verification stage rather than repeating the same preflight.


## 2026-12-05 — Latest verification reached strict dependency audit

- Retrieved the developer's latest pushed run `20261205-111321-230` (tested commit `b839ce2f990d12c2bf604ae89282e5c2b95f47ee`). The repaired PowerShell wrapper ran successfully. Browser checks passed for six JavaScript modules; launcher checks passed (11 assertions); Node security/package tests passed 30/30; coverage-directory regression passed 1/1; NuGet restore completed.
- The strict licence audit then stopped the pipeline. It identified three resolved packages without SPDX expressions: `Microsoft.Data.SqlClient.SNI.runtime 6.0.3`, `Microsoft.Identity.Client.NativeInterop 0.20.6` and `xunit.abstractions 2.0.3`. No TRX/Cobertura files exist; .NET build and xUnit did not run.
- Reviewed the exact lock graph and upstream licensing evidence. The top-level `Microsoft.Data.SqlClient 6.1.8` is MIT, but its SNI runtime dependency has Microsoft .NET Library License terms explicitly included in the official SqlClient NOTICE. Those terms impose application-distribution conditions and an indemnity; they conflict with the repository's policy against restrictive EULAs. Do not add a false MIT exception. `Microsoft.Identity.Client.NativeInterop` arrives via `Microsoft.Identity.Client.Broker` and remains unresolved until its package-local notice is inspected. `xunit.abstractions` is test-only; its NuGet License Info links to the xUnit licence file (Apache-2.0 generally, with imported MIT-licensed code), so any exception must be exact-version/content-hash pinned.
- Corrected the third-party notices so the transitive SNI terms are no longer hidden by the parent's MIT label. Added a decision record retaining the fail-closed audit and requiring a commercially acceptable SQL Server provider path, plus explicit roadmap release gates. No packages were whitelisted and no application tests are claimed.
- Commits: notice correction `195328055cddaf97d00b19e7e8df5750df4aaecb`; decision `55019023060641ba4b0ef4625fc0bae1e8994483`; roadmap `40bbb1cf93a2191d1e06af031d2881297bef91f5`.
- Next: inspect the package-local NativeInterop notice and design/implement a SQL Server connectivity path that does not ship SNI/NativeInterop EULA-bound binaries. Preserve the existing parameterised read-only SQL, cancellation, bounded result and SQLite behavior. Then add a narrowly pinned xunit.abstractions licence record if the package's actual licence files confirm the upstream terms, and rerun on the Windows .NET 10 host.


## 2026-12-05 — Correct SQL Server licensing decision

- Owner clarified that Microsoft components are acceptable provided ZplStuff complies with Microsoft's applicable terms. The previous decision to replace SqlClient because SNI carries Microsoft's .NET Library License was therefore incorrect.
- Rechecked the official SqlClient NOTICE: SNI runtime is distributable as object code as part of an application subject to Microsoft's stated requirements, including downstream terms at least as protective and indemnity. Keep `Microsoft.Data.SqlClient`; SQL Server connectivity remains a core feature. Do not switch to ODBC solely to avoid Microsoft's terms.
- NuGet identifies Microsoft and AzureAD as owners of `Microsoft.Identity.Client.NativeInterop 0.20.6`. Treat it as a Microsoft component, preserve its package licence/notice, and record its exact version/hash in a Microsoft manual-review entry rather than removing it for absent SPDX metadata.
- `xunit.abstractions 2.0.3` remains a separate test-only third-party metadata review.
- Corrected `THIRD-PARTY-NOTICES.md`, `activity/DECISIONS.md`, `docs/ROADMAP.md` and this status/session record. These are documentation/policy corrections only; the licence audit code has not yet been changed and no tests were run in this documentation batch.
- Latest verified Windows run remains `20261205-111321-230`: restore and Node/browser/launcher checks passed; audit stopped on three missing-SPDX entries; no .NET build or xUnit results were produced.
- Next: add a strict version-and-content-hash-pinned manual-review path for the two Microsoft packages and the separately reviewed xUnit package, then rerun the full verification script on the Windows .NET 10 host.


## 2026-12-05 — Upgrade SqlClient core and enforce Microsoft redistribution terms

- Retrieved run `20261205-112650-264` from commit `79cfc7d59e7d6815f143479bea9da6cfe36c546b`, tested against `72a90c96206eaf77e0bc155905c7cf96443f718c`. Browser (6 modules), launcher (11 assertions), Node package/security tests (30/30), coverage-directory test (1/1) and restore passed. Licence audit failed on the three missing-SPDX packages; no .NET build, xUnit or coverage report ran.
- Inspected the exact Microsoft NativeInterop package licence page. Its Microsoft Software License Terms prohibit sharing, publishing or distributing the software. The prior suggestion to whitelist and ship it was incorrect. Microsoft's rule is followed by not redistributing that package.
- Reviewed SqlClient 7.1.2: the core package no longer depends on Azure.Identity/MSAL broker; Microsoft moved Entra authentication into the optional `Microsoft.Data.SqlClient.Extensions.Azure` package. That extension pulls in the broker/NativeInterop stack, so it is not included. The native core provider continues to support SQL login and Windows integrated connections without an external ODBC driver.
- Upgraded the central `Microsoft.Data.SqlClient` pin from 6.1.8 to 7.1.2. Preserved the accepted Microsoft SNI object-code terms and added a version-specific manual review. Added an exact content-hash-pinned xunit.abstractions 2.0.3 review.
- Reworked `scripts/verify-licenses.mjs` to load the review register, reject NativeInterop, enforce the xUnit lock/cache SHA-512 match and retain fail-closed handling for unknown packages. Updated publish-time licence manifest collection to use manually reviewed licence labels and reject NativeInterop. The PowerShell audit entry point now delegates to the same Node implementation.
- Added `tests/scripts/verify-licenses.test.mjs` for accepted Microsoft SNI terms, exact xUnit hash match, lock/cache hash mismatch, forbidden NativeInterop and unreviewed missing-SPDX packages. Added it to the normal verification run.
- Updated `docs/DATABASES.md`, `THIRD-PARTY-NOTICES.md`, roadmap, decisions and status. No ODBC dependency or GitHub Actions workflow was introduced.
- Source changes are committed to `main`; no Node or .NET tests have been run in the assistant environment. The new package graph needs Windows restore, followed by the full verification run. No test pass is claimed.
- Next: inspect the new Windows run, confirm NativeInterop/Broker are absent from both lock graphs, and resolve any actual build/test regressions before marking the migration complete.


## 2026-12-05 — Tighten manual-review implementation

- Updated the licence auditor so a reviewed Microsoft package's exact version-specific terms can be accepted even when the nuspec has a non-SPDX declaration; non-Microsoft manual reviews cannot override an explicitly non-approved SPDX expression.
- Tightened publish-time review-register validation and made the reviewed licence name take precedence in the generated notice manifest.
- Confirmed the SqlClient companion packages `Microsoft.Data.SqlClient.Extensions.Abstractions 7.1.2` and `Microsoft.Data.SqlClient.Internal.Logging 7.1.2` declare MIT; corrected their notice-table entries.
- Follow-up commits: auditor `f2e6bb48f1ec6de58751513f61c95c27398fd58c`; collector `e43d19f63f19a1cf6cc8e8dde58582384ef347a6`; notices `1d21852a6cbce32fd892503f22b62ab3179fb23e`.
- No local Node or .NET tests were run. The user-hosted verification run remains the next gate.


## 2026-12-05 — Correct the audit's nuspec expression matcher

- Final source read-back caught an over-escaped regular-expression literal in the rewritten Node auditor. Corrected it to match the XML `<license type="expression">` element and its contents.
- Fix commit: `d9c5d9710aca4af1774c9c8a204a0503ecd46bb3`.
- This was caught by source inspection; Node regression tests have not yet been executed locally. The new dedicated test suite exercises both SPDX and manual-review branches on the user's Windows run.


## 2026-12-05 — Preserve non-interactive Entra SQL authentication without broker redistribution

- Upgraded the core provider pin to Microsoft.Data.SqlClient 7.1.2 and added Azure.Identity 1.21.0 (MIT). NuGet's .NET 10 dependency group for Azure.Identity depends on Azure.Core only; it does not pull in the broker package.
- Added SqlServerEntraAuthentication and routed SQL Server connection creation through it. The core provider's AccessTokenCallback supports Active Directory Default, Managed Identity/MSI, Workload Identity and Service Principal modes without the optional SqlClient Azure extension.
- The callback obtains the SQL resource's /.default scope, observes cancellation, returns the access-token expiry, and disposes the credential immediately after token acquisition. Pooling remains disabled by the existing security decision.
- Workload identity reads the tenant, client ID (or profile User ID override) and federated token file from host environment. Service principal uses the encrypted profile's client ID/secret and a tenant-specific authority or AZURE_TENANT_ID.
- Hardened authority selection: profile connection strings cannot select the token authority host. Only server-level AZURE_AUTHORITY_HOST is used, validated as an HTTPS root with no credentials, nonstandard port, path, query or fragment. This supports sovereign/private authority hosts configured by the operator without allowing a saved profile to redirect token requests.
- Explicitly reject Entra Interactive, Device Code and Entra Integrated modes in this build; retain SQL login and Windows integrated SQL authentication. The optional Azure extension remains excluded because NativeInterop's own Microsoft terms prohibit redistribution.
- Added SqlServerEntraAuthenticationTests.cs for callback installation, SQL-login preservation, credential mapping, scope formatting, unsupported modes and authority-host validation.
- Updated database docs, third-party notices, commercial-release obligations, roadmap and decisions. The commercial release checklist now explicitly requires the Microsoft SNI downstream terms and indemnity in the product EULA.
- Commits: Azure.Identity package pin 0223aba8ebb04e75dd104ee301a3058f267c03dd; web package reference be6b17c9f3383fccb6104fdd017a3127db61d4aa; callback implementation 45637916d29c3ffe86d0c303e01261308ea6f1b8, then service wiring e8241d45d36d59960efdafd970eb378d85f441a5; Entra tests fa9fd733ae35b47b9a9def387c5a85a0e08bca1f; managed identity constructor fix 667a2223e364de893eba91ba918dc581f8cf1e61; authority validation da35d62d76a4e25613d2850cb7397e0830c7f996; workload identity environment mapping 0264feddf82371fa672dfc9f77bde6de8cc7378; authority parser tests 63d562e099f9c891200586662999992852377ed5; final parser/test refinements 6ace49b6a271820bcbbc919825dde13f8993e25e and b3f65f7e11cacc262561b62e181cf10b9e2ffe78.
- No Node or .NET tests have been executed in this environment. The latest Windows run predates these changes; restore must regenerate lock files, then the full audit/build/test/coverage/render/barcode suite must run. No pass is claimed.


## 2026-12-05 — Final Entra callback hardening

- Verified Azure.Identity API shape against Microsoft documentation and corrected credential disposal to dispose concrete credentials only when they implement IDisposable; TokenCredential itself is not assumed to implement IDisposable.
- Corrected managed identity construction to use ManagedIdentityId and ManagedIdentityCredentialOptions, and supplied all required workload identity options explicitly from AZURE_TENANT_ID, AZURE_CLIENT_ID/Azure profile User ID, and AZURE_FEDERATED_TOKEN_FILE.
- Normalized authority host URIs with a trailing slash and restricted server-level AZURE_AUTHORITY_HOST to an HTTPS authority root with no user info, nonstandard port, path, query or fragment. Connection-profile authority values only select a tenant; they cannot redirect token requests.
- Added early rejection for the invalid combination of Entra callback authentication and Integrated Security, plus a regression test.
- Added test fixture cleanup and a Microsoft manual-review case with an unapproved SPDX expression to prove that only the exact Microsoft review can accept its documented terms.
- Added the explicit Microsoft SNI downstream-EULA/indemnity release gate and clarified that the audit's accepted Microsoft review does not prove the product EULA is already complete.
- Follow-up commits: credential disposal 9c8a8e2d; test disposal 8e1d1e; fixture cleanup and valid test hashes 727b059; documentation refinements adb63c7; integrated-security guard fcb6d4c; regression test 505e3b1; authority wording 69a4877.
- No local Node or .NET execution has been claimed. The Windows run is still required to validate compilation and behavior.


## 2026-12-05 — Align package pins, audit precedence and cross-platform verification

- Added an explicit Microsoft.Data.SqlClient.Extensions.Abstractions 7.1.2 package reference because the custom callback directly uses SqlAuthenticationParameters and SqlAuthenticationToken. Its MIT licence is recorded; Internal.Logging remains transitive as Microsoft recommends.
- Confirmed the 7.1.2 SqlClient API surface exposes SqlConnectionStringBuilder.Authentication and SqlAuthenticationParameters Authority, Resource, UserId and Password. The custom callback removes the Authentication keyword before creating SqlConnection and then supplies AccessTokenCallback, so the optional Extensions.Azure provider is not needed.
- Changed the audit to prioritize the exact Microsoft SNI 7.1.2 terms review even if its nuspec advertises a permissive SPDX expression; a parent MIT label must not hide the SNI NOTICE terms. The regression fixture now tests that case.
- Added the new licence audit regression suite to verify.sh as well as verify.ps1, keeping Windows/Linux/macOS verification aligned.
- Clarified the commercial dependency policy: Microsoft components are accepted under Microsoft's terms; the stricter paid-use/restrictive-EULA prohibition applies to non-Microsoft dependencies unless explicitly approved. Commercial release remains blocked until SNI downstream terms and indemnity are included in the product EULA.
- Latest related commits: SqlClient abstractions pin 20a87cc010463537d2d0af141a7c97be3e557306; direct package reference 54f2a9b011d98d8416a4e271bfa3ea4164ef8771; Microsoft review precedence ac9cbedfbc708b5f270ce9a760d9ebdaa0284b4d; audit regression dd448aa1f31e0ed8dd8264c683bea98c72dd15bb; Linux/macOS runner a406d542b09665dcb3bcdfb883bbf31cb9021ad9; commercial policy 04be5d21ee2dd2dc4d42955ec7f5b66ad232e004.
- The Windows run 20261205-112650-264 still predates these changes. No .NET or Node test pass is claimed; the next developer run must regenerate lock files and validate the full dependency graph, audit, build, tests, coverage and rendering.


## 2026-12-05 — Package integrity checks and current verification evidence

- Re-read the repository working instructions, status, decisions, session history and latest committed test report. Continued only in fwjlh/ZplStuff on main; no workflows added.
- Current main package pins are Microsoft.Data.SqlClient 8.0.0 and Microsoft.Data.SqlClient.Extensions.Abstractions 8.0.0, with Azure.Identity 1.21.0. SQL Server remains on Microsoft's native provider; no ODBC driver prerequisite was introduced.
- Repository inspection found no committed verification run newer than 20261205-112650-264. That report tests 72a90c9, before the SqlClient 8.0.0 change. Both Web lock files still resolve SqlClient 6.1.8, SNI 6.0.3, Microsoft.Identity.Client.Broker and NativeInterop 0.20.6. The current package graph is therefore not yet proven, regardless of newer source commits.
- Strengthened scripts/verify-licenses.mjs: every resolved package now requires a syntactically valid lock-file SHA-512 and a matching global NuGet .nupkg.sha512 file. This is independent of the licence review type; third-party manual reviews must additionally match the lock hash.
- Strengthened scripts/collect-licenses.mjs independently: it checks the same package hash before copying notices, rejects conflicting lock hashes and validates the publisher/source/terms/hash fields in the manual-review register. This prevents direct publish-time collection from bypassing the audit's package-integrity checks.
- Added regression tests for missing/mismatched hashes, notice publication hash mismatch preserving the previous bundle, and invalid Microsoft publisher metadata. Wired notice collector tests into both scripts/verify.ps1 and scripts/verify.sh.
- Commits: audit 53d9499275511f89e0ca29731a0774223fa1e124; audit regressions 69f1d37ed52a17f3f750e29699fe7a1c35f6d4f1; collector  a043428687a9ea36bb61a30df655afaf9051f0c6, follow-up 2c623c319f358922a5fc8aa1b168561462c25320 and review validation a71437593e8c353ae4d33043b8e3f263c8bcc691; collector regressions 169e72880a6ef643188a101f8d95d0c6609b26da and 7ebff453dd08ea06d7b4d2d406ae00081fefc2fd; Windows runner fc4de04a779457b5da2c13e814fbcb95abba203e; Unix runner 80c18d0de25b7649629587ac846573a9e396f204.
- Verification limitation: the Node regression suites and .NET build/test/coverage were not executed in this environment. The container cannot resolve github.com, so a local clone was unavailable. These changes are source-reviewed only; no test pass is claimed.
- Next: inspect the next pushed Windows run evidence. It must regenerate all four lock files from the 8.0.0 package pins and show that Broker/NativeInterop are absent in both runtime and test graphs. Then pass browser/launcher/Node checks, full licence audit, notice collection, .NET build, xUnit, coverage and renderer/barcode checks. Do not request a duplicate run if newer committed evidence appears; retrieve and assess it first.


## 2026-12-05 — Enforce refreshed SQL Server lock graph

- Added scripts/verify-sqlclient-locks.mjs to compare the resolved Microsoft.Data.SqlClient, Microsoft.Data.SqlClient.Extensions.Abstractions and Azure.Identity versions in both the Web and Web.Tests lock files against Directory.Packages.props.
- The verifier fails closed if either lock file is missing, a required package is absent or stale, package versions conflict across target frameworks, or Microsoft.Identity.Client.Broker, Microsoft.Identity.Client.NativeInterop or Microsoft.Data.SqlClient.Extensions.Azure appears in either graph.
- Added tests for matching pins, stale SqlClient versions, forbidden broker/NativeInterop/Azure-extension packages and missing lock files.
- Wired the check into both Windows and Unix full verification scripts immediately after dotnet restore. This placement is deliberate: restore must first regenerate the lock files from the central pins; checking before restore would reject stale files without giving NuGet a chance to update them.
- Commits: verifier e80cb33f76664cd2f2015c98d8c0c3c23054fb42, regex correction 376f54dfd11677b5cc3d75e0c126147990306497, simplified XML matching e010ff0573e67383b5ad20541241d26244332656; tests 73f76e2988e30e73af2a8ca49a9c7826ec1b629c and a965c00336e3c3e8f5185c770154febef6d60cd3; runner wiring 542da95719712375804d9282d7b9823364fd0f5a and 60c54c2995f4257ff8c956aafbd22f912827bf6e; restore ordering fix 9b32399c7aca604d0bf79e134287125a0d7fd9b1 and e16daa0c4bc90db7654329e533490843c9dcaaad.
- Tests have not been executed here. The newest committed run report still predates SqlClient 8.0.0; do not report the new verifier or .NET pipeline as passing until the Windows run commits fresh evidence.
- Next: retrieve any newly pushed test-run folder before further changes. Once current lock files are regenerated, inspect the exact dependency graph and resolve any actual restore/audit/build/test failures.


## 2026-12-05 — Wire SQL Server lock verifier regressions

- Added the dedicated verify-sqlclient-locks.test.mjs suite to both scripts/verify.ps1 and scripts/verify.sh. The full verification now tests the lock verifier's pass, stale-version, forbidden-package and missing-lock cases before restore, then runs the verifier against freshly restored project lock files after restore.
- Commits: Windows runner 73057145b83f82cc9cfbb57694716974a6d1ede7; Unix runner 30ccfc102bd4fae58a0e3cf75853461c18c296dc.
- Node and .NET execution remains pending; no pass is claimed.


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


## 2026-12-05 — Fix SPDX-based NuGet notice collection

- Retrieved Windows run `20261205-122148-913`, tested commit `eeff82e598d4cd242670f1b6574687f88a3fa284`. Browser checks passed (6 modules), launcher checks passed (11 assertions), and Node suites passed: package-path/security 30/30, licence audit 7/7, notice collection 3/3, SQL lock verifier 4/4 and coverage-directory 1/1.
- NuGet restore completed; SQL Server package pins matched both lock graphs and the optional broker packages were absent. Strict licence metadata/content-hash validation passed for all 64 resolved package/version pairs. The audited package list contained neither SixLabors.ImageSharp nor BinaryKits.Zpl.Label.
- Notice collection then failed for 19 packages because they declared approved SPDX licences but did not include package-local LICENSE/NOTICE/COPYING files. This stopped the run before .NET build, xUnit and coverage; zero TRX and zero Cobertura reports were produced.
- Root cause: the collector treated a package-local licence file as mandatory even when the verified nuspec declared an approved SPDX expression. That requirement is not how NuGet license expressions are represented and caused a false packaging failure.
- Added canonical SPDX MIT and Apache-2.0 texts under `scripts/licences/`, with provenance recorded in `scripts/licences/README.md`. Added the official dotnet/SqlClient NOTICE containing the Microsoft .NET Library License applicable to the SNI runtime.
- Updated the collector to preserve package-provided notice files and, when absent, generate approved SPDX text plus a package-attribution record from nuspec authors/copyright/project metadata. The Microsoft notice fallback is restricted to the exact reviewed SNI package/version, publisher and source URL. The collector still rejects the non-redistributable NativeInterop package, mismatched NuGet content hashes, unsupported licence expressions and unreviewed Microsoft terms.
- Added isolated tests for MIT fallback, combined Apache-2.0 AND MIT fallback, exact SNI notice selection, and retained hash/publisher safeguards. The tests copy the vendored licence files and SPDX parser into their temporary fixture.
- Implementation commit: `9fe425b7bfb4caf7d30bb8dd6cf93aa69a30e938`; test commits: `b14da1801023deddc6daa5e2af5fbe87ae31fe67`, `8143c401b253dc62769f23453b6c9169fe481384`, `6ca8b8482fcdd9985ea44316b442873dfee540e6`; notice/provenance commits: `216a7fdeac483f692b8c3b8d06aa95ed62a31cc4`, `deb1160fda2e2e8552e02f57ca62bd5de5ef7e93`, `b47a01bd61eb23eea5a9de0b6bfa45f1a3585b66`, `8c99378bd63c6255ce2d09eec860023b06cd0f85`, `1b0d95441a6e0bd855cd8b04eb7d911a58772553`, `b8f1adc52985b41f8c12aae5556fd543f161d6b7`.
- These source changes and tests have not been executed on Windows. No test pass is claimed. Next: one fresh verification run against current main; if notice collection passes, continue automatically into .NET build, xUnit and coverage. Do not repeat a prior run without a new code change. If package validation itself becomes a blocker again, remove that redundant validation stage from the following run rather than sending the owner through another identical cycle; keep actual non-redistributable-package restrictions enforced.


- Follow-up review of the new notice collector added failure handling for package notice files that change or become unreadable during bounded reads. The collector now verifies third-party manual-review content hashes and the exact Microsoft SNI package/version/publisher/source even when package-local notice files exist. Commits: `1c8483554711f2693f39ebbddd16ea6dee0e76b7`, `32e4602e9e8ee152d2b10c929b352e56ee4cd4c2`; regression: `4ee8013c185bcbd6a5a6ea0bf444653f1199d312`. These changes remain unexecuted pending the next Windows run.

- The SPDX MIT fallback now replaces the canonical copyright placeholder with the exact nuspec `copyright` value when supplied; a regression asserts that attribution is present in the generated licence file. Commits: `dd03e1faf64f389d383eec101847b25a95c4c4b7` and `b8846877d5b726afe98bc5eaef0fe9af74ff1ec4`. Still awaiting Windows execution.


## 2026-12-05 — Continue beyond package validation and fix template compile error

- Read repository operating instructions, current status and session history. Retrieved the newest committed Windows run `20261205-123507-127`, tested commit `e675aa906e81ea2220fc09af022b03a36a7d923b`.
- Browser source checks passed (6 modules); launcher checks passed (11 assertions). Node suites passed: package-path/security 30/30, licence audit 7/7, notice collection 7/7, SQL lock verifier 4/4 and coverage-directory 1/1.
- Restore succeeded. SQL Server package pins matched both lock graphs; optional broker packages were absent. Strict licence/content-hash validation passed for 64 resolved package/version pairs. Neither ImageSharp nor BinaryKits.Zpl.Label appeared in the audited graph. Runtime notice collection completed for all 38 package/version pairs.
- The run then stopped at the first .NET build with CS0103 in `ZplTemplateRenderer.cs`: the private `Substitute` method used `nameof(values)`, although only `availableValues` is in scope. The intended exception parameter is the public `Render` API's `values` argument.
- Fixed the parameter name to the literal `"values"` and extended the existing custom-prefix-injection test to assert `ArgumentException.ParamName`. Implementation commit `c2b1a006b79ef668c49a34e3baa3f5bea6485f3a`; test commit `e357d8d9cc8e30734b02b0b61bf892866ce9867e`.
- The source/test correction has not been run on Windows. The failed run produced zero TRX and zero Cobertura reports; no xUnit or coverage result is claimed.
- Next: use the next Windows run to compile and run xUnit/coverage. Do not send the user through another package-validation loop; the preceding run proves the 64-package audit and 38-package notice collection succeeded. Keep actual dependency restrictions and lock consistency intact. Continue on `main`; no workflows.



## 2026-12-05 — Fix printer test-print tokenizer namespace compile error

- Retrieved the latest committed Windows run `20261205-123907-729`, which tested commit `0c7ee834b963e402818a4757c0bf03d5e37666f3`.
- Browser checks (6 modules), launcher checks (11 assertions), and Node suites all passed: package-path/security 30/30, licence audit 7/7, notice collection 7/7, SQL lock verifier 4/4, coverage-directory 1/1. NuGet restore, strict checks for 64 package/version pairs, and notice collection for 38 runtime package/version pairs succeeded. No ImageSharp or BinaryKits.Zpl.Label package was present in the audited graph.
- The previous `ZplTemplateRenderer` compiler error is gone. Core and Core.Tests both compiled. Web compilation then failed because `PrinterTestPrintSafety.cs` referenced the public `ZplTokenization` type without importing its `ZplStuff.Core` namespace.
- Added the missing `using ZplStuff.Core;` directive. The existing Web integration tests exercise the safety validator through confirmed test-print requests, including rejection of printer-control/persistent commands and allowing command-like text inside field payloads. Source commit: `cd14a9d54896c30c8983bf35d6e91841625a558f`.
- The namespace correction is source-reviewed but not yet executed. The run produced zero TRX and zero Cobertura reports; xUnit and coverage remain unverified. Package/licence validation has now passed on two successive runs; do not loop back through those checks as the focus. Continue from the Web build, then xUnit and coverage.
- Next: owner pulls the new source commit and runs the verification script once. Inspect the committed output and fix the next genuine compiler/test failure. Continue on `main`; no workflows.


## Latest Windows verification — Web tests compile error and xUnit analyzer cleanup — 2026-12-05

- Owner supplied the latest `scripts/verify.ps1` output. The run identifier and tested commit SHA were not included in the pasted output, so they are intentionally not inferred.
- Core and Core.Tests compiled. Web compiled successfully. Web.Tests failed at the first line of `LabelaryVerifierTests.cs`: the source contained the literal two-character sequence `\\n` after the first using directive rather than an actual newline, producing CS1056 and subsequent using-order errors.
- Corrected the first line break. Commit: `de9f7292dee088ff7d61e3adaa93a6a663d3e796`.
- Cleaned the reported xUnit analyzer warnings in the affected Core tests: replaced `Where(...)` followed by `Assert.Single` with the predicate overload (xUnit2031), and replaced collection-count equality against zero with `Assert.Empty` (xUnit2013). Commits: `60766bdbb2a09a3b97447c98402a5c3a23d888e4`, `27e2e44e686c66791979d46b522f2143cc37c8d8`, `dc0d2178187dc6aea994938a420440367113d28b`.
- GitHub readback confirms the Labelary test now has separate valid using lines and the reported analyzer patterns are removed from both affected Core test files. This is source inspection only; no .NET tests were run in this environment. No xUnit pass or coverage result is claimed.
- Next: one fresh Windows verification is justified because test source changed. Continue from Web.Tests compilation into xUnit and coverage. Do not repeat the already-passing package/licence validation loop. Keep all work on `main`; no workflows.



## Latest Windows verification — Excel reader test attribute compile error — 2026-12-05

- Owner supplied the latest `scripts/verify.ps1` compiler output: `ExcelWorkbookReaderTests.cs(106,17)` failed with CS0182. The `InlineData` attribute attempted to construct its long filename argument with `new string('x', 250)`; attribute arguments must be compile-time constants, so the test fixture itself prevented Web.Tests from compiling.
- Replaced the runtime string construction with a compile-time constant concatenation of two string literals. The resulting filename remains over the configured safe-name length, preserving the intended rejection case; no production validation was changed.
- Test-source commit: `4e2c71404aecde7f5b005f6822c56c419d9180ad`.
- This is a source correction only; it has not yet been compiled or executed. No xUnit or coverage pass is claimed. Next: pull current `main` and run the verification script once; continue into xUnit and coverage if compilation succeeds. Do not repeat the already-passing package/licence loop.


## Latest Windows verification — Web.Tests compile fixes — 2026-12-05

- Owner supplied the latest `scripts/verify.ps1` output. The run identifier and tested commit SHA were not included, so neither is inferred.
- Browser/launcher/Node stages are not detailed in the supplied excerpt. Strict licence metadata and exact manual-review checks passed for 64 resolved package/version pairs; runtime package notices and SPDX texts were collected for 38 pairs. Core, Core.Tests and Web compiled. Web.Tests failed with three compile errors: a `using JsonElement` declaration, direct access to nonexistent `WebApplication.DataSources`, and missing `Microsoft.Data.SqlClient` namespace for `ApplicationIntent`.
- Corrected those test compile errors. Also removed the reported xUnit2031 warning in `ZplFixtureTests` using the predicate overload of `Assert.Single`, and replaced the obsolete SkiaSharp bitmap draw overload in `BarcodeProofreaderTests` with the `SKSamplingOptions` overload.
- Commits: `683a963627421a02500dbb887642fad38fa2088c` (JsonElement), `da8b345e508efd63ba0814d4f7e941b22caa344d` (route data source), `ca331067e407a634f9a076562c35f5cb1ee5f9e3` (SqlClient namespace), `fb5c7c5af340f741f7361a900b11c31a81569e5d` (xUnit analyzer), `ecc7457a0f8eaa361dd96a425a9e5a897f36ff2b` (SkiaSharp obsolete API).
- No .NET build or xUnit execution was performed here. No test or coverage pass is claimed. Next: verify the current source once on Windows, then address actual test failures and coverage. The supplied output already proves the 64-package audit and 38-package notice collection pass; do not repeat licence investigation without new evidence.



## 2026-12-05 — Fix stale warehouse fixture command expectations

- Retrieved and inspected the latest harvested run `20261205-130104-595` (tested commit `2ee26aa8e99cb10c2b9517dc0a724e1b73f432e8`). Browser/launcher/Node checks, restore, lock verification, strict licence audit for 64 package/version pairs, notice collection for 38 runtime package/version pairs, and solution build all passed. Build: 0 warnings, 0 errors.
- xUnit failed in the representative-fixture theory for `warehouse-shipping-label.zpl`. The fixture contains 20 commands, not 16: its final `ROCHDALE DC` field contributes `FO`, `A0`, `FD`, and `FS`. The command-sequence expectation also omitted those four tokens.
- Corrected the expected command count and sequence. Test commit: `62763e21e0ac28cdf567dc4b7bc37f06e970ea0b`.
- The wrapper harvested the failure but no TRX or Cobertura report was produced. No xUnit pass or coverage is claimed. Next: one full Windows verification against the corrected test, then continue with remaining test failures and coverage. All changes on main; no workflows. Do not repeat package/licence investigation without new evidence.

## 2026-12-05 — Correct stale CI31 barcode expectation

- Retrieved harvested Windows run `20261205-130459-624`, tested commit `e8838ee6cfb38498a0469fb6fe88c1a8dd0258c3`.
- Browser/launcher/Node checks, restore, SQL lock validation, strict licence audit and runtime notice collection passed. The complete solution build had zero errors.
- xUnit stopped at the CI31 hexadecimal-field expectation. The test incorrectly classified `^CI31` as unsupported even though CI31 is implemented using Windows-1250 and covered by the supported code-page tests. Byte `E9` is valid Windows-1250 and decodes to `é`.
- Corrected the regression to assert `ABCé123` with no limitation. Commit: `f08fc4fb57ee1d3a7caba6f27c41b62d9f3b2c7b`.
- No TRX or Cobertura report was produced; xUnit and coverage are not yet verified. Next: inspect the next committed Windows run and continue from its actual result. Do not repeat the already-passing package/licence/notice investigation without new evidence.


## 2026-12-05 — Correct default CI0 extended-byte expectation

- Retrieved harvested run `20261205-130718-583`, tested commit `18bf5f3876c96593c8a2f75acafde2d34cee4cef`. Browser/launcher/Node checks, restore, SQL lock validation, strict licence audit and runtime notice collection passed; full solution build had zero warnings/errors.
- xUnit advanced past the corrected CI31 test, then failed the old test `NonAsciiByteRemainsInconclusive`. The test uses default `^CI0`, whose Zebra national-set decoder supports Code Page 850 extended bytes. Byte `E9` maps to `Ú`; expecting an inconclusive result was stale.
- Updated the test to assert `ABCÚ123` and a null limitation. Commit: `f01177458d26f9f9e3c31f27f970cbf83968194b`.
- No TRX or Cobertura report was produced; xUnit and coverage remain unverified. Next: inspect the next harvested Windows run and continue from the next actual failure or coverage result. Do not repeat the already-passing package/licence/notice investigations without new evidence.


## 2026-12-05 — Continue all test projects after failures

- Retrieved run `20261205-130718-583`, tested commit `18bf5f3876c96593c8a2f75acafde2d34cee4cef`. Browser/launcher/Node checks, restore, SQL lock verification, strict licence audit (64 package/version pairs), notice collection (38 runtime pairs), and full solution build passed; build had zero warnings and errors.
- The CI31 test correction passed. The next xUnit failure was an outdated default-`^CI0` test expectation: the implemented Zebra default character set uses Code Page 850 and byte `E9` maps to `Ú`. Corrected the expected value to `ABCÚ123` (commit `f01177458d26f9f9e3c31f27f970cbf83968194b`).
- The captured run stopped before producing TRX/Cobertura evidence. The solution-level test invocation did not give dependable evidence from both test projects after the first project failed.
- Updated `scripts/verify.ps1` to run Core.Tests and Web.Tests separately and sequentially, save distinct TRX/Coverlet results, continue after a failed project, run coverage reporting, then return an aggregate failure. Added a Node regression test for this orchestration and wired it into preflight.
- Commits: `c245787370ca576817fbc56243486b132c498afe`, `b52dde0d65c1986d1e78d5ee91f6e80c2ca540f3`, `7d08de2a9380f3694a4f53fc534bcd11767e9c51`.
- Next: run updated PowerShell verifier on Windows; use complete per-project TRX and coverage results to fix all remaining issues without stopping at the first failing suite. No PowerShell/.NET execution is claimed here. Package/licence/notice gates already passed; do not repeat them without new evidence.


- Follow-up PowerShell compatibility review parenthesized both `Join-Path` expressions used as hashtable values in the new test-project list. Commit: `11f3eb7e290e08b61d550a78812b2b52f2a8b943`. Native PowerShell parsing still awaits the Windows verification run.


## 2026-12-05 — Harvested run 20261205-131501-263; continue-on-failure and four fixes

- Build passed with 0 warnings/errors. Browser/launcher/Node checks, restore, SQL lock checks, strict licence audit (64 package/version pairs) and runtime notice collection (38 pairs) passed.
- Core.Tests TRX: 282 executed, 278 passed, 4 failed. Core-only Cobertura: 89.03% line coverage and 83.28% branch coverage. Web.Tests did not run because the initial native dotnet invocation interrupted PowerShell before the second loop iteration.
- Fixed CI33 Windows-1251 undefined byte 0x98; fixed CTE validation to require an outer SELECT after a closed CTE body; shortened the quoted-identifier token-limit fixture so it reaches the token guard rather than the 100,000-character guard; corrected the CT tokenizer test input so it tests command-prefix retention rather than the changed control prefix.
- Updated test orchestration to invoke dotnet through ProcessStartInfo, capture stdout/stderr as ordinary output, return the exit code, and continue to the next test project. Added assertions for the isolated process runner and continue-on-launch-failure path.
- Commits: `bfe05718deef0cb062e7b416c9232c9d240020a7`, `0ae798587dd65d63386f663d0c503c6bc4b07ed3`, `e03410bedac0f6e6a4dec5ced5fe0f391fc40e64`, `e9dc9ea70301e0a1c14b64a9e5befceccacf72f0`, `9830dc5870c5968513b89e44221c78276452f9fd`, `19c20fff13d2b13f0f5838b1d17d3a9210219be7`, `436a1649e292db9276859a3493c6ea6a362ad7e8`, `51f1602c67ec844809f242886c72bf5d5c923b67`, `c4734a5be25651fcd2ff2270da220fef008e3148`.
- Next: Windows run against current main. Inspect both TRX files and both coverage reports; continue through all xUnit and Web integration failures, then close line/branch coverage gaps without exclusions. Native PowerShell/.NET execution of these latest corrections has not been performed here.



## 2026-12-05 — Harvest complete Core/Web test run; correct shared failures and coverage aggregation

- Retrieved `20261205-132342-370`, tested commit `468acbb2287262b7f1e3350c80541f10202d2c0f`. Browser checks (6 modules), launcher checks (11 assertions), Node preflight/licence checks, 64-package strict metadata/manual-review checks and 38 runtime notices passed. Full solution build: 0 warnings, 0 errors.
- Both test projects ran: Core.Tests 281/282 passed; Web.Tests 416/462 passed. Both TRX and Cobertura evidence sets were committed. The Core failure was a stale CT expectation: after `^CT#`, `^HS` remains introduced by the command prefix `^`. Renamed and corrected that test.
- Fixed the Web test harness to model a loopback TestServer client and set GET on direct middleware contexts; disabled SQLite pooling in temporary fixture creation; registered IHttpClientFactory for endpoint route discovery; and moved SQL parameter-name/duplicate validation ahead of opening the database.
- Corrected test-print safety coverage to assert the confirmed payload is sent unchanged when command-like text occurs inside field data. Updated empty peer-close classification for Zebra identification and corrected the seven-field system-status fixture. Corrected the SqlClient Entra callback test to assert `SqlAuthenticationMethod.NotSpecified`. Malformed Excel worksheet XML is now surfaced as an invalid-workbook ArgumentException. The local renderer normalizes a tilde `^FH` marker to underscore and its regression compares the normalized equivalent.
- Barcode failures remain open: the text-only label was detected as readable, and a repeated-value image yielded one physical occurrence instead of two. Added diagnostic values and positions to the regression failures.
- Found the coverage reporter counted four Cobertura files although only two reports were distinct: both project reports were duplicated between TRX result output and copied evidence. It also summed Core and Web report totals, double-counting Core source lines. Reworked it to ignore identical report copies and merge unique source file/line and branch-condition records across test projects. Raw report union: 1,783/2,698 lines (66.09%), 1,148/2,193 branches (52.35%); 915 lines and 692 branch lines remain uncovered/partial. No exclusions.
- Commits:
  - Harness, SQLite fixture, route discovery and Core expectation: `c03dc6c478d7e4bd0d5897e8e24d0202cd3cacc7`, `d49a13a714e2dc9f800517596254096a843387da`, `f1755cf61b22accd8f0c106dce2d8d5c2bdef1ff`, `1379c737cb26fccadbeca157c4138fccff765593`, `467a1f0d213d307563b2ffe042b089586b832130`.
  - SQL, printer, Entra and Excel: `27554b61959ce76b8eaba8c25c8a0db64ca40a79`, `5586e389de70f006dfc68cb2cc41eeedaf0d5572`, `38b39ba6eee5cc47af56fad66639a10a6600f689`, `23c181c1605a13559e5a646422f3fd32a3133968`, `935b5a7ff9f44d00735b7305cd4551852075f6af`, `4898f174fc5ac00c3e39ceeb84d09f50d43b51f7`.
  - Renderer and barcode diagnostics: `e34d6e3ad2fa9a4008fbc862114c138d16be4b6f`, `7d8eceb3cf12c6d57fa1e30cdfeea432314fe633`, `72b5740860eced61998d1fa47374070317eac54e`.
  - Coverage reporter and regression: `cdfec242f4a92b30d51d49b77f48c006aed95788`, `4e1eca542567efbc13e66ceef5640976bd5873b8`, `f291174b88ee51952e1dad7c4aab1efa54938259`, `9197c1f46d108c01b2bbb6b6bfdd6b33af005120`, `a55563031f98808f913dabad51d9936086cc80aa`, `622158f48802d2e0552c6afe8eb8d334e4367893`.
- These corrections await Windows execution. Next: inspect the next harvested run; do not repeat the package/licence/notice investigation that passed. Continue through barcode correctness and line/branch coverage without excluding application code.



## 2026-12-05 — Fix self-closing Cobertura line parsing

- Inspected harvested run `20261205-134339-845`, tested commit `c5deb680c3999082815f85ea68f4ff5f4b735120`. The coverage regression expected three unique source lines but reporter returned two because the paired-line regex alternative consumed a self-closing `<line .../>` tag and then failed to find a closing tag.
- Reordered the alternatives so self-closing Cobertura line elements are parsed first, and adjusted capture-group selection. Existing test verifies the third line is included and mirrored reports are deduplicated.
- Commit: `70994bd05dc50e43bcb22b93050ea58d44cb38cc`. Status update: `2a1c217f0c745186cde0b6b18d4967581b9954a2`.
- No local Node/.NET execution was performed by this session. The fix awaits the next Windows verification. The previous run did not reach restore, build, xUnit or coverage collection. Next: pull `main`, run `scripts/verify.ps1`, inspect both TRX reports and unique-source coverage, then continue fixing failures.

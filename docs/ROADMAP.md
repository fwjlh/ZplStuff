# Roadmap

## Interface quality
- [x] Responsive studio shell with dedicated source and preview workspaces, refined label setup controls, keyboard guidance and accessible focus states.
- [x] High-contrast dark design system with reduced-motion support, responsive mobile layout and consistent component styling.

## Foundation
- [x] .NET 10 ASP.NET Core host and solution.
- [x] Split-pane ZPL editor and local PNG preview.
- [x] Export the selected rendered label as PNG or JPEG.
- [x] Add local ZXing.Net barcode proof-reading for the selected rendered image.
- [x] Compare decoded barcode contents with static ZPL field data and report pass/fail/inconclusive findings.
- [x] Scope comparison to the selected label in multi-label jobs and use substituted ZPL for template/database previews.
- [x] Automatically proof-read every local rendered label and every Labelary page in a multi-label job; aggregate findings by page.
- [x] Export aggregate barcode proof-read reports as versioned JSON and spreadsheet-safe CSV, including per-label findings and summary counts.
- [x] Overlay decoded barcode locations on the selected local preview, colour-coded by proof-read outcome and scoped to the correct page in multi-label jobs.
- [x] Decode static barcode field bytes using Zebra CP850 (`^CI13`), Windows-1252 (`^CI27`), strict UTF-8 (`^CI28`), strict UTF-16 BE/LE (`^CI29`/`^CI30`), Zebra code pages 1250/1251/1253/1254/1255 (`^CI31`, `^CI33`-`^CI36`), national replacement mappings (`^CI0`-`^CI12`) and documented custom source/destination remapping for `^CI0`-`^CI13` (firmware x.14+); ignore control-prefixed lookalike field commands.
- [x] Proof-read the exact generated JPEG bytes before downloading a JPEG export.
- [x] Width, height and DPI controls.
- [x] Open local ZPL and save .zpl.
- [x] Editor keyboard shortcuts for open, save and preview.
- [x] Debounced live preview with stale-request cancellation, duplicate-timer prevention and accessible status announcements.
- [x] Safe ZPL file loading with size limits, read-error handling and stale-reader cancellation; verification flushes a pending preview instead of cancelling itself.
- [x] Ignore stale saved-template, version-list, template-load, restore and delete responses when users change selections quickly.
- [x] Discard stale database query, first-row preview and batch results when the query, profile or label source changes.
- [x] Ignore stale database and printer profile-list responses after overlapping save, delete, unlock or refresh operations.
- [x] Health and local render endpoints with empty/null-source validation handled as client errors.
- [x] BinaryKits.Zpl.Viewer local renderer integration.
- [x] Initial renderer validation and PNG smoke tests written.
- [x] Add direct structural-analyzer regressions and endpoint-route registration coverage alongside service-level unit tests.
- [x] Add HTTP integration coverage for health, render, template lifecycle and processing, Labelary success/failure/timeout, database profile workflows and validation, printer profiles, Excel rejection and printer test-print validation.
- [x] Generate a Cobertura line/branch coverage summary after the full test run and list uncovered lines/partial branches without excluding application code.
- [ ] Run restore, build and all tests on .NET 10; measure line/branch coverage, close remaining uncovered paths and verify golden images, including the new barcode decoder.

## Core parser and batch resource boundaries
- [x] Cap tokenizer, structural and parameter diagnostics, including the final combined inspection report, at 2,000 entries with one source-positioned suppression diagnostic.
- [x] Stop each analyzer immediately when its diagnostic budget is exhausted to prevent adversarial malformed input from growing response memory without bound.
- [x] Reject ZPL tokenizer input above 1 MB before scanning or allocating command tokens.
- [x] Cap tokenized ZPL commands at 50,000 and emit a source diagnostic when exceeded.
- [x] Bound direct read-only SQL validation to 100,000 characters.
- [x] Cap SQL lexical tokens at 20,000.
- [x] Cap nested SQL block-comment depth at 256.
- [x] Count quoted SQL identifiers against the token budget and reject quoted execution, external-rowset, extension-loading and server-side file-reading call targets.
- [x] Disable SQL Server connection pooling and security-info persistence for profile-driven read-only queries.
- [x] Bound database result column names and reject unsupported provider-specific scalar types before unbounded formatting.
- [x] Use remaining-capacity arithmetic for template variable-data limits.
- [x] Use remaining-capacity arithmetic for substituted-template output limits.
- [x] Reject empty template batches instead of returning a successful empty export.
- [x] Reject null batch rows with the offending row number.
- [x] Use remaining-capacity arithmetic for aggregate batch output limits.

## ZPL correctness
- [x] Multi-label rendering and Previous/Next navigation.
- [x] Switch the main preview between the local renderer and Labelary online rendering, including remote multi-label navigation, timeout, bounded response and PNG integrity checks.
- [x] Explicit Labelary verification with timeout, bounded response, request/output pixel-area limits and PNG chunk, CRC, image-data and image-dimension validation, including malformed-image and cancellation regression tests.
- [x] Tokenise commands and report source-position diagnostics, including length-aware skipping of binary/compressed-binary `^GF` payloads and introducer-aware `^CC`/`^CT` prefix changes.
- [x] Count actual `^XA` commands for preview limits without mistaking field-data text for extra labels.
- [x] Validate `^FO` field-origin coordinate and justification syntax.
- [x] Show structured ZPL diagnostics beside the editor with clickable source locations.
- [x] Preserve diagnostics when source analysis succeeds but no renderable label image is returned.
- [x] Add fixture-driven coverage for text, custom delimiters, graphic fields, Code 128 and QR barcodes, graphic boxes and multiple labels.
- [x] Expand representative command/graphic compatibility fixtures for shipping-label command mixes; fixture provenance explicitly distinguishes hand-authored examples from physical-printer captures.
- [ ] Add printer-originated command/font/graphic compatibility fixtures with model, firmware and capture provenance.

## Labelary PNG structural validation
- [x] Require HTTP 200 from Labelary rather than accepting every 2xx status.
- [x] Disable automatic HTTP redirects for the Labelary client so an external redirect cannot silently change the request destination.
- [x] Reject null HttpClient and render-request arguments with explicit argument exceptions.
- [x] Validate the remote label-count header before consuming the response body.
- [x] Cap the reported job label count at 100, matching the supported zero-based page-index range.
- [x] Cap PNG chunk count at 4,096 to bound CPU spent on tiny ancillary chunks.
- [x] Treat every IDAT chunk, including zero-length chunks, as the start of the image-data ordering region.
- [x] Reject PLTE and tRNS chunks appearing after any IDAT chunk, including an empty one.
- [x] Reject indexed-colour images whose palette is missing before the first IDAT chunk, including an empty IDAT.
- [x] Reject non-contiguous IDAT sequences when an ancillary chunk follows an empty IDAT chunk.
- [x] Reject non-letter PNG chunk type bytes.
- [x] Reject chunk names with the reserved third-letter bit set.
- [x] Reject unknown critical PNG chunks while allowing valid ancillary chunks.
- [x] Reject duplicate palette chunks.
- [x] Require palette chunks to precede transparency and image data.
- [x] Validate palette length bounds and RGB-entry alignment.
- [x] Require indexed-colour images to provide a palette before image data.
- [x] Enforce indexed-colour palette entry counts against the declared bit depth.
- [x] Reject palettes for grayscale and grayscale-alpha colour types.
- [x] Validate transparency chunk uniqueness, colour-type-specific lengths, palette dependency and ordering.

## Barcode proof-reading resource and input boundaries
- [x] Reject non-canonical Base64 whitespace before allocating decoded image bytes.
- [x] Restrict barcode proof-reading inputs to the PNG/JPEG formats emitted by supported preview/export paths.
- [x] Bound each image dimension independently as well as total pixel area before bitmap allocation.
- [x] Preserve whitespace-only barcode payloads as valid data instead of silently dropping them.
- [x] Verify decoded bitmap dimensions against codec header metadata before barcode scanning.
- [x] Calculate barcode overlay bounds in one pass without temporary LINQ coordinate arrays.
- [x] Reject animated images instead of silently proof-reading only the first frame.
- [x] Bound decoded barcode detections to 2,000 per image.
- [x] Reject individual decoded barcode values above 4,096 characters.
- [x] Order detections by image position before stable format/value tie-breakers.
- [x] Omit point-only/non-finite decoder geometry while preserving one-pixel-thin linear barcode overlays.
- [x] Bound expected and detected comparison inputs to 2,000 entries.
- [x] Reject null expected/detected records and malformed detected format/value pairs.
- [x] Treat expectations without a usable static command/value as inconclusive.
- [x] Index detections by format/value and consume duplicate occurrences with queues for linear-time matching.
- [x] Reject negative label indexes and oversized ZPL before decoding image bytes.
- [x] Cap ZPL barcode expectation extraction at 2,000 fields per label.
- [x] Extract and validate expected ZPL barcodes before decoding the submitted image.

## Template persistence, validation and import boundaries
- [x] Read saved template JSON through one bounded stream, enforcing the 3 MB limit while bytes are consumed.
- [x] Make template storage accounting overflow-safe and reject unexpectedly large file counts before summing the data directory.
- [x] Enforce aggregate saved-template sample-data limits with remaining-capacity arithmetic.
- [x] Preflight template validation sample-data count and aggregate characters before running inspections.
- [x] Reject case-insensitive duplicate sample keys before validation work.
- [x] Build one case-insensitive sample lookup for missing-variable checks instead of repeatedly scanning the input dictionary.
- [x] Advance malformed-format diagnostic source positions in one forward pass rather than rescanning the source for each issue.
- [x] Bound SQL binary-to-Base64 output using the remaining response capacity before allocating the byte array.
- [x] Enforce Excel aggregate result limits with remaining-capacity arithmetic.
- [x] Limit trimmed Excel column headers to the same 128-character identifier boundary used by template variables.


## Excel package entry safety
- [x] Reject XLSX ZIP entry names that are empty or longer than 512 characters.
- [x] Reject rooted ZIP entry paths.
- [x] Reject backslash path separators in Open XML package parts.
- [x] Reject empty interior path segments and repeated separators.
- [x] Reject dot and parent-directory path segments.
- [x] Reject colon and control characters in package paths.
- [x] Reject duplicate package part names using case-insensitive comparison.
- [x] Limit each expanded ZIP entry to 20 MB, alongside the 50 MB aggregate cap.
- [x] Reject directory entries that contain file payload.
- [x] Reject Unix symbolic-link and unsupported special-file entries.

## Excel package metadata consistency
- [x] Limit each XLSX internal path segment to 255 characters.
- [x] Reject package path segments ending in a dot.
- [x] Reject package path segments ending in a space.
- [x] Require Unix directory/file mode metadata to agree with the ZIP entry path.
- [x] Reject DOS directory attributes on entries that are not directory paths.
- [x] Reject non-empty ZIP entries whose compressed-size metadata is zero.
- [x] Stream-decompress every XLSX package entry with a fixed 64 KB buffer before workbook parsing; enforce actual per-entry and aggregate expanded-byte limits and reject data that disagrees with declared ZIP lengths.

## Templates and data
- [x] `{{Variable}}` substitution with missing/unused diagnostics.
- [x] JSON sample data preview and batch generation.
- [x] Saved template definitions, version history, restore and deletion.
- [x] Reject symbolic links and filesystem reparse points in template storage paths before reading, writing or deleting template data.
- [x] Portable template JSON import/export.
- [x] Placeholder detection and variable catalogue with occurrence counts; auto-populate missing sample values.
- [x] Discard stale variable-detection results if the editor source changes while the request is running.
- [x] Typed variable catalogue with invariant text/number/date formatting rules and incompatible-type detection.
- [x] Full template validation report for malformed formatting rules, ZPL diagnostics, missing/unused data and typed-value errors.
- [x] SQL Server and SQLite read-only query adapters with parameterized values.
- [x] Preview database query rows before generating label batches.
- [x] Render the first database result in the main label preview before batch generation.
- [x] XLS and XLSX first-worksheet import.
- [x] Password-encrypted local database profile storage and lock/unlock.
- [x] Canonicalize encrypted-vault storage paths and reject symbolic links, dangling links and filesystem reparse points before status, read or atomic write operations.
- [x] Re-check unlocked vault state after acquiring the operation gate so concurrent unlock requests do not repeat PBKDF2 derivation and encrypted-store reads.
- [x] Restrict Unix encrypted-vault directories to owner-only access and encrypted profile/temp files to owner read/write permissions.
- [ ] Authentication and authorization before network-hosted use.

## Publish and launcher reliability
- [x] Validate .NET 10 SDK availability before Windows publish.
- [x] Validate Node.js availability before Windows publish-time licence collection.
- [x] Validate .NET 10 SDK availability before Linux/macOS publish.
- [x] Validate Node.js availability before Linux/macOS publish-time licence collection.
- [x] Refuse duplicate Windows launcher startup when the fixed loopback port is occupied, and verify the application identity at readiness.
- [x] Check curl and refuse duplicate ZplStuff startup in the Linux/macOS launcher; verify application identity and health before opening the browser.

## Browser and response security
- [x] Give image-based barcode proof-reading its own bounded 10-request-per-minute client bucket rather than the general API allowance.
- [x] Apply the 20-request-per-minute resource-intensive bucket to template-variable inspection and template validation as well as rendering and batch operations.
- [x] Apply bounded per-client API rate-limit partitions (256 address buckets per operation category), with dedicated budgets for rendering/data operations, printer sends and probes, database connection tests, profile mutations, template operations and vault unlock; reject queued overflow with HTTP 429 and Retry-After.
- [x] Enforce a same-origin Content Security Policy with scripts/connections restricted to self, objects disabled, and base/form/frame boundaries constrained.
- [x] Disable MIME sniffing and deny framing with both X-Content-Type-Options and X-Frame-Options.
- [x] Apply a no-referrer policy to prevent leaking local workspace URLs.
- [x] Restrict browser camera, microphone, geolocation, payment and USB capabilities.
- [x] Isolate browsing contexts with same-origin opener and resource policies.
- [x] Disable legacy cross-domain policy files.
- [x] Emit HSTS only for HTTPS requests, without changing local HTTP launch behaviour.
- [x] Mark API responses no-store to prevent sensitive query, profile and label data being cached.
- [x] Send legacy Pragma no-cache and Expires headers for API compatibility.
- [x] Require exact same-origin Origin headers for state-changing requests while preserving safe requests without Origin.
- [x] Keep static asset caching separate from private API response caching.

## API request and import boundaries
- [x] Reject explicit null JSON bodies on local rendering, template-variable inspection, template validation, template preview, template batch and Labelary verification routes.
- [x] Reject explicit null JSON bodies on database profile unlock/save/test, database query and database-to-template routes.
- [x] Reject explicit null JSON bodies on printer profile save, TCP connection test, Zebra identity, Zebra inspection and confirmed test-print routes.
- [x] Reject explicit null JSON bodies on saved-template creation before entering storage logic.
- [x] Reject missing, empty and over-10-MB Excel uploads before opening the uploaded stream.
- [x] Independently validate uploaded Excel filenames in the workbook reader.
- [x] Reject Excel filenames longer than 255 characters.
- [x] Reject Excel filenames containing path separators or control characters.
- [x] Exercise explicit JSON null across all 17 request-body routes in HTTP integration coverage.
- [x] Cover empty/oversized uploads and null, traversal, separator, control-character and oversized filename inputs with regression tests.

## Printing and packaging
- [x] Saved/configured network printer profiles and explicitly confirmed single-label test print, validated against parsed ZPL commands and structure (including custom command prefixes and command-like field data).
- [x] Add an explicit, read-only Zebra SGD `device.product_name` probe with bounded response parsing, conservative unsupported/no-response outcomes and UI/API regression coverage.
- [x] Add opt-in read-only Zebra model/firmware/resolution/memory/options discovery and raw system error/warning status query, with bounded responses and conservative unsupported outcomes.
- [x] Validate persisted and environment-configured printer hosts with one strict DNS/IDN/IP validator, including DNS label and encoded-name bounds.
- [x] Bound environment-configured printer profiles and parse configured ports as unsigned invariant decimal values.
- [x] Canonicalize saved-printer-profile storage paths and reject symbolic links, dangling links and filesystem reparse points before reads or atomic writes.
- [x] Restrict Unix saved-printer-profile directories to owner-only access and profile/temp files to owner read/write permissions.
- [x] Require complete, bounded LF-terminated ASCII Zebra SGD responses; reject truncated and binary/control-byte responses without inventing identity or status.
- [x] Permit carriage return only as the final byte before LF; reject embedded CR, control and non-ASCII bytes in both identity and inspection response paths.
- [x] Require quoted host-identification records with exactly five bounded fields; reject embedded quotes and malformed/unquoted records.
- [x] Validate printhead dots/mm against the supported 6, 8, 12 and 24 values before reporting a model/firmware inspection as identified.
- [x] Limit product names to 128 printable ASCII characters and reject embedded quotes or surrounding whitespace.
- [x] Expose raw system status only when it contains exactly seven quoted, non-empty alphanumeric fields of at most 32 characters; discard malformed values.
- [ ] USB and Windows spooler adapters, including device discovery, driver/spooler error reporting and cancellation.
- [x] Cross-platform self-contained publish instructions.
- [x] Add PowerShell/Bash self-contained publish scripts and browser-opening local launchers.
- [ ] Validate published output on Windows, Linux and macOS; native renderer and desktop shortcut polish.


## Private atomic persistence
- [x] Create temporary persistence files with exclusive `CreateNew` semantics so an existing path or planted symbolic link is never opened for overwrite.
- [x] Apply owner-read/write Unix permissions as part of temporary-file creation rather than after sensitive bytes have been written.
- [x] Deny concurrent readers/writers of the temporary file while it is being populated.
- [x] Use asynchronous writes with a fixed buffer instead of convenience APIs that create or overwrite an existing path.
- [x] Request write-through semantics for security-sensitive profile and template persistence.
- [x] Flush asynchronous writes before the temporary file is eligible for replacement.
- [x] Flush file contents to storage before replacing the live profile/template file.
- [x] Replace the destination only after the complete temporary payload has been written and flushed.
- [x] Clean up temporary files after successful replacement, cancellation or write failure.
- [x] Restrict template directories and definition/version files to owner-only Unix permissions, and re-check template destination paths immediately before replacement.


## Persisted template integrity and hostile-storage hardening
- [x] Bound template listing to 500 definitions and fail closed when storage exceeds the supported count.
- [x] Bound version listing to 100 snapshots and fail closed on overflow.
- [x] Bound save-time definition counting to 501 entries rather than enumerating an unbounded directory.
- [x] Reject non-GUID definition filenames before opening their contents.
- [x] Reject non-numeric or out-of-range version filenames before opening their contents.
- [x] Require each persisted definition ID to match its canonical filename.
- [x] Require each persisted version number to match its version filename.
- [x] Reject persisted version numbers outside the supported 1–100 range.
- [x] Reject persisted definitions with a default/unset update timestamp.
- [x] Reapply the write-time template contract when loading persisted definitions.
- [x] Reject persisted template names that are blank or exceed 100 characters.
- [x] Reject persisted ZPL that is blank or exceeds 1 MB.
- [x] Reject persisted non-finite or out-of-range label dimensions.
- [x] Reject persisted DPI values outside 203, 300 and 600.
- [x] Reject missing sample dictionaries and more than 500 persisted sample variables.
- [x] Reject invalid or case-insensitively duplicated persisted sample variable names.
- [x] Reject persisted sample values containing ZPL command introducers.
- [x] Enforce the aggregate 1 MB sample-data character budget on loaded definitions.
- [x] Convert malformed persisted JSON into a consistent invalid-data failure.
- [x] Reject linked, dangling-link and reparse-point paths during definition/version reads, storage accounting and recursive deletion; preflight deletion rejects nested directories and more than 100 entries.


## SQLite result handling and bounded template diagnostics
- [x] Detect the SQLite reader and avoid unsupported streaming reader APIs.
- [x] Materialise SQLite text values through the provider-supported GetValue path.
- [x] Materialise SQLite binary values through the provider-supported GetValue path.
- [x] Check SQLite text length against the remaining result budget.
- [x] Check SQLite binary size against the remaining Base64-expanded result budget before encoding.
- [x] Retain the scalar-type allowlist for SQLite materialised values.
- [x] Preserve bounded GetChars streaming for SQL Server text values.
- [x] Preserve bounded GetBytes streaming for SQL Server binary values.
- [x] Select the value-reading strategy by concrete provider reader type.
- [x] Add SQLite text-and-binary integration regression coverage.
- [x] Cap template-format diagnostics at 2,000 entries.
- [x] Reserve the final diagnostic slot for a suppression marker when more issues exist.
- [x] Emit TPL999 with the source position where further diagnostics were suppressed.
- [x] Stop format-diagnostic analysis immediately after the suppression marker.
- [x] Remove the unbounded set of all valid placeholder match positions.
- [x] Validate each formatting candidate locally instead of retaining every valid match.
- [x] Avoid allocating diagnostic objects for candidates after the cap.
- [x] Preserve monotonic one-pass line/column position tracking.
- [x] Update the 5,000-malformed-format regression to assert the bounded result.
- [x] Assert the suppression marker's exact line and column.


- [x] Observe request cancellation through XLS/XLSX ZIP validation, decompression and worksheet traversal; preserve abort semantics.


- [x] Block printer-control and persistent-storage commands in confirmed test prints; preserve command-like field payload text.

- [x] Propagate request cancellation through template substitution, batch generation and local rendering; preserve abort semantics in HTTP routes.


## Cancellable parser, template-analysis and barcode-proofreading jobs

- [x] Add optional cancellation tokens to ZPL tokenization, structure analysis, parameter analysis, inspection, template-variable inspection and template validation without breaking existing callers.
- [x] Check cancellation before parser, analyzer, validator and proof-reader input work begins.
- [x] Check cancellation at every outer ZPL tokenization iteration.
- [x] Replace the long field-payload terminator search with a cancellation-aware scan.
- [x] Search binary `^GF` header delimiters with cancellation-aware bounded character scans.
- [x] Check cancellation while validating each declared binary graphic payload byte.
- [x] Check cancellation while advancing over valid binary graphic payload bytes.
- [x] Check cancellation while advancing over malformed or unterminated source tails.
- [x] Check cancellation for every structure-analyzer command.
- [x] Check cancellation for every parameter-analyzer command.
- [x] Pass the same token from ZPL inspection into tokenization and both analyzers.
- [x] Check cancellation while determining format boundaries and aggregating diagnostics.
- [x] Check cancellation between template-placeholder matches.
- [x] Check cancellation during sample-data preflight and aggregate-size validation.
- [x] Check cancellation between malformed-format diagnostic candidates.
- [x] Pass cancellation into nested ZPL inspection from template validation.
- [x] Pass cancellation into variable-catalogue construction from template validation.
- [x] Pass cancellation into template substitution from template validation.
- [x] Check cancellation around image-byte decoding, codec inspection and bitmap decoding in barcode proof-reading.
- [x] Check cancellation immediately before/after synchronous ZXing decoding and for each decoded-result materialisation.
- [x] Check cancellation while validating, indexing, matching and reporting barcode comparison results.
- [x] Forward HTTP request-aborted tokens through render inspection, variable inspection, template validation and barcode proof-reading; preserve cancellation rather than returning a malformed-input or generic 422 response.



## Cancellable SQL validation and database result reads

- [x] Add an optional cancellation token to read-only SQL validation without breaking existing callers.
- [x] Check cancellation before validating SQL input or starting tokenization.
- [x] Pass cancellation through the SQL token scanner.
- [x] Check cancellation at each top-level SQL scan iteration.
- [x] Check cancellation while inspecting tokens for forbidden operations and callable identifiers.
- [x] Check cancellation while scanning line comments.
- [x] Check cancellation while scanning nested block comments.
- [x] Check cancellation while scanning quoted string values.
- [x] Check cancellation while scanning double-quoted/backtick identifiers.
- [x] Check cancellation while scanning bracket-quoted identifiers.
- [x] Check cancellation during long unquoted identifier scans.
- [x] Check cancellation while checking for trailing statements after a semicolon.
- [x] Check cancellation before database request preflight.
- [x] Pass the query token into read-only SQL validation before opening a connection.
- [x] Check cancellation while validating aggregate SQL parameter values.
- [x] Check cancellation while binding SQL parameters.
- [x] Check cancellation between database result rows.
- [x] Check cancellation between result columns and before value conversion.
- [x] Check cancellation before and after synchronous SQL Server GetChars/GetBytes reads.
- [x] Check cancellation before and after SQLite value materialisation.
- [x] Check cancellation before opening a connection and after execution of the harmless SELECT 1 test.
- [x] Check cancellation before returning completed query results.


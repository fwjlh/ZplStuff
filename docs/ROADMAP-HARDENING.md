# Completed cancellation hardening checklists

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


## Barcode image input validation and memory handling

- [x] Reject encoded image payloads above the Base64 character limit before scanning.
- [x] Check cancellation during long Base64 input scans at bounded 4,096-character intervals.
- [x] Reject whitespace in encoded image input with a precise diagnostic.
- [x] Reject characters outside the Base64 alphabet and padding marker.
- [x] Reject Base64 padding that appears before the final two positions.
- [x] Reject more than two Base64 padding characters.
- [x] Require encoded Base64 length to be a multiple of four.
- [x] Calculate decoded byte length before allocating the image buffer.
- [x] Reject empty decoded payloads.
- [x] Reject decoded payloads above the 7.5 MB image limit before allocation.
- [x] Allocate exactly the validated decoded byte count.
- [x] Decode with Convert.TryFromBase64String and verify the exact number of bytes written.
- [x] Reject non-canonical Base64 pad bits.
- [x] Zero partially decoded image buffers when Base64 validation fails.
- [x] Zero decoded image buffers after successful scans and all codec/decoder failures.
- [x] Check cancellation immediately after Base64 decoding and before codec construction.
- [x] Require the PNG eight-byte or JPEG start signature before invoking Skia codec detection.
- [x] Require the codec-reported format to match the preflight image signature.
- [x] Reject null barcode result entries rather than dereferencing malformed decoder output.
- [x] Preserve cancellation checkpoints while materialising every decoded barcode.
- [x] Add regression cases for malformed alphabet/padding, non-canonical pad bits and unsupported image signatures.
- [x] Verify existing JPEG export decoding and add rotated Code 128 and 203/300/600-DPI rendered barcode regressions.


## Localhost-only listener binding

- [x] Validate explicitly configured URL lists before host startup.
- [x] Allow localhost HTTP listeners.
- [x] Allow localhost HTTPS listeners.
- [x] Allow IPv4 loopback listener addresses.
- [x] Allow IPv6 loopback listener addresses.
- [x] Reject wildcard IPv4 listener addresses.
- [x] Reject wildcard host tokens.
- [x] Reject plus-sign wildcard host tokens.
- [x] Reject non-loopback IPv4 addresses.
- [x] Reject external DNS names and localhost lookalikes.
- [x] Reject trailing-dot localhost variants.
- [x] Reject unsupported URL schemes.
- [x] Reject URL user information.
- [x] Reject URL paths beyond the root.
- [x] Reject URL query strings.
- [x] Reject URL fragments.
- [x] Reject empty URL entries in a semicolon-separated list.
- [x] Validate each named Kestrel endpoint independently.
- [x] Reject Kestrel endpoints without an explicit URL.
- [x] Reject HTTP_PORTS and HTTPS_PORTS port-only settings that cannot prove loopback binding.


## Template substitution with custom command prefixes

- [x] Track the active command prefix as placeholder offsets advance through the template.
- [x] Track the active control prefix independently from the command prefix.
- [x] Reject substituted values containing the active command prefix.
- [x] Reject substituted values containing the active control prefix.
- [x] Honour command-prefix changes made by `^CC` and resets made by later `CC` commands.
- [x] Honour control-prefix changes made by `^CT`.
- [x] Reject a placeholder used as the command-prefix parameter rather than guessing its runtime value.
- [x] Validate the formatted output value after number/date/text formatting, not only the raw input.
- [x] Preserve existing rejection of the default `^` and `~` introducers.
- [x] Add regression cases for custom command-prefix injection, custom control-prefix injection, prefix reset compatibility and dynamic prefix-definition rejection.


## NuGet licence collection path hardening

- [x] Reject normalized package versions longer than 240 characters before regex validation or filesystem path construction.

- Validate package IDs and normalized versions from lock files before using them as filesystem path segments.
- Resolve package directories beneath the configured NuGet cache and reject symbolic links or non-directory path components.
- Refuse symbolic links and special filesystem entries anywhere in package licence traversal so a planted `LICENSE` link cannot copy an unrelated local file into publish output.
- Keep the same package-cache boundary checks in both Node.js and PowerShell licence auditors.


## NuGet licence traversal resource limits

- Traverse package directories iteratively, with a 50,000-entry cap and a 64-directory depth cap.
- Limit each licence/notice file to 5 MB and aggregate licence/notice content to 50 MB before any file copy occurs.
- Use streaming directory enumeration rather than materialising every directory's entries in one array.


## NuGet metadata and publish-bundle integrity

- Bound lock-file reads to 20 MB and nuspec reads to 2 MB before allocation.
- Read metadata and notice content from opened regular-file handles; compare file identity before/after opening and verify size/timestamps after bounded reads.
- Generate the complete licence bundle in a temporary sibling directory; preserve the previous complete bundle if validation or copying fails.
- Escape all untrusted package metadata and notice paths in Markdown table cells; retain only credential-free HTTP(S) project URLs.


## Repository licence audit bounds

- Traverse repository trees iteratively with a 100,000-entry cap and 64-directory depth cap; skip symbolic links rather than following them.
- Read project files with a 2 MB cap and NuGet lock files with a 20 MB cap through descriptor-verified regular-file reads.
- Validate every lock target/package metadata object and require resolved versions to be strings before package resolution.


## SPDX licence-expression validation

- [x] Parse SPDX licence expressions using a bounded grammar instead of extracting identifier-like tokens and ignoring malformed operators, punctuation or parentheses.
- [x] Allow only the reviewed SPDX identifiers and AND/OR operators; fail closed on unsupported WITH exceptions until exception identifiers receive an explicit review.
- [x] Bound expression length to 512 characters and parenthesis nesting to 16 levels.

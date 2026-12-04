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

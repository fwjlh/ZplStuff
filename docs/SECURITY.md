# Security and data handling

ZplStuff is designed as a local-first tool. It is not currently an authenticated multi-user web service.

## Run locally

- The development launch profile binds to loopback (`127.0.0.1`). A runtime middleware check also rejects requests whose Host is not `localhost`/a loopback IP, whose remote client IP is not loopback, whose browser Origin is not the exact request origin (scheme, host and port), or whose Fetch Metadata marks the request as cross-site or otherwise not same-origin. State-changing methods (POST, PUT, PATCH and DELETE) require an exact Origin header; safe GET, HEAD and OPTIONS requests may omit it for local navigation and non-browser reads. This blocks cross-site form submissions that target the loopback API while retaining local read-only clients. This is defence in depth if the process is accidentally bound to a LAN interface; it is not a substitute for authentication.
- Do not bind to `0.0.0.0`, expose the port to a LAN, or deploy to a public host until authentication, authorization, HTTPS and deployment hardening are implemented.
- Any local process or browser able to reach the loopback API can use the running application. The database vault protects credentials at rest; it is not an API login system.

## Database credentials

- Browser-managed connection strings are encrypted before being written to `App_Data/Connections/profiles.json`.
- Encryption uses AES-256-GCM. A key is derived from a user master password using PBKDF2-HMAC-SHA256 (600,000 iterations) and a random salt.
- The master password is not persisted. The vault is locked on application restart and can be locked manually.
- Connection strings are not included in profile-list responses or application logs.
- The encrypted file can be copied to another machine, but it cannot be opened without the master password.
- If the password is lost, the profiles cannot be recovered. Keep a secure backup of the password.

Environment-provided connection strings are outside the encrypted vault. Supply them through environment injection or an operating-system secret store; do not commit credentials to source control.

## SQL execution

- The query service accepts read-only SELECT/WITH statements and uses parameterized values.
- SQL Server connections request read-only application intent. SQLite connections are opened in read-only mode.
- Use a database account that has only the minimum required SELECT permissions. A lexical SQL guard is not a replacement for database permissions or a full SQL parser.
- Query time, row count, column count, parameter count, returned character volume and result-column names are bounded. Unsupported provider-specific scalar types are rejected instead of being materialised or stringified without a known size bound.
- SQL Server connections disable physical connection pooling so closing a query does not leave a pooled session holding the profile's credentials or server session state.
- Template substitution rejects `^` and `~` in data values, preventing values from introducing ZPL format/control commands. This applies equally to database, Excel and manually entered sample data.

## Labels and external services

- Live preview uses the local renderer and does not send label data to Labelary.
- The **Verify with Labelary** action deliberately transmits the current ZPL to Labelary's external API. Do not use it for confidential labels unless that transfer is approved. The client accepts only HTTP 200 responses and does not follow redirects. It validates the page-count header before reading the image, caps jobs at 100 labels, limits PNGs to 20 MB/12 million pixels/4,096 chunks, verifies chunk CRCs and ordering, and counts even zero-length IDAT chunks when enforcing palette/transparency and contiguous image-data ordering.
- Test printing sends ZPL over the configured TCP connection to a physical printer. It is a real print operation, not a dry run.
- The optional Zebra identity and inspection actions send read-only SGD `getvar` queries to the configured printer endpoint. Responses are limited to 512 bytes and must be complete printable-ASCII lines; carriage return is permitted only immediately before the line feed. Product names are limited to 128 characters and reject embedded quotes. Host-identification records must be quoted, contain exactly five bounded fields and report a supported 6/8/12/24 dots-per-millimetre printhead resolution. Raw system status is exposed only when it has exactly seven quoted, non-empty, alphanumeric fields of at most 32 characters; malformed status is discarded and reported as inconclusive detail. Inspection requests model/firmware/resolution/memory/options and raw system-status flags using two separate queries. They do not change settings or print, but they do send commands to that endpoint; use them only when you intend to query a Zebra-compatible device.
- Excel files are read locally and are not saved by the import endpoint. The first worksheet is used.

## Local files and logs

- Database profiles, printer host/port profiles and generated template data live under the configured data directory, which defaults to `App_Data`.
- Database connection strings are encrypted; printer profile host names and ports are plain JSON because they are connection destinations, not credentials.
- The encrypted database profile file is excluded from Git. Keep the entire data directory out of source control and include it in backups only according to your data-retention policy.
- Saved template definitions and sample data are JSON files and are **not encrypted**. Do not put passwords, connection strings, or confidential customer records in template sample data.
- Activity logs should record engineering actions and outcomes, never ZPL contents, connection strings, passwords, query parameters or customer data.
- Sensitive JSON stores write through exclusively created temporary files with owner-only Unix permissions set at creation, no sharing, write-through and disk flush before atomic replacement. Template directories and files are owner-only on Unix. This prevents an attacker from pre-planting a temporary-file symlink to receive overwritten secret data; concurrent replacement of parent directories by a privileged local attacker remains outside this application-level guarantee.

## Request and resource limits

The application applies limits to uploaded workbooks, ZPL source, rendered image size, database result rows/columns, template batches, printer send time and Labelary response size. API rate limiting uses bounded client buckets; image-based barcode proof-reading has a separate 10-request-per-minute budget, while template-variable inspection and template validation share the 20-request-per-minute resource-intensive budget. This reduces repeated CPU-heavy image decoding and adversarial analysis requests without relying on client-supplied forwarding headers. JSON request handlers reject explicit null bodies before dereferencing request properties. Excel uploads reject missing, empty and over-10-MB files before opening the stream; the workbook reader independently validates a bounded filename and rejects path separators and control characters. These limits reduce accidental resource exhaustion but are not a substitute for network isolation and operating-system controls.

## Browser response protections

- Every response receives a restrictive Content Security Policy: scripts and connections are same-origin; objects are disabled; base URLs, form actions and frame ancestors are restricted. Inline style attributes remain allowed because the current interface applies measured preview/overlay styles dynamically; inline scripts remain disallowed.
- Responses include MIME sniffing protection, clickjacking protection, a no-referrer policy, a restrictive browser Permissions Policy, same-origin opener/resource policies and the legacy cross-domain policy denial.
- HSTS is emitted only when the incoming request is HTTPS. The application does not silently upgrade its documented local HTTP launch.
- All `/api` responses are marked `no-store` with legacy no-cache headers because query results, profile metadata and generated label data can be sensitive. Static assets retain normal browser caching behaviour.
- These headers strengthen browser handling but do not add user authentication, per-user authorization or a safe network-hosting boundary.


## Loopback socket binding

The application validates its listener configuration before building the web host. Explicit URLs and named Kestrel endpoints must use localhost or a loopback IP address; wildcard, external, ambiguous, path-bearing and credential-bearing URLs fail startup. Port-only HTTP_PORTS/HTTPS_PORTS settings are rejected because they do not express a loopback host and can bind beyond the local interface. The request middleware remains a second independent loopback host/client/origin check. This is still a localhost-only application, not a supported remote-hosting configuration.


## Template substitution and custom ZPL prefixes

Template values are untrusted, including database and workbook results. The renderer rejects the active ZPL command and control prefix characters at each placeholder location, not only the default `^` and `~` characters. It follows `^CC` and `^CT` changes in source order, honours later prefix resets, and rejects placeholders used to define the prefix itself. This prevents a value from injecting an early field terminator followed by printer-control commands when a template changes the prefix. The test-print command denylist remains a separate defence; it does not replace safe template substitution.


## Build-time dependency metadata is untrusted

NuGet lock-file package IDs and resolved versions are treated as untrusted path input by the licence audit and publish-time notice collector. The scripts validate package ID/version syntax, keep resolved package paths inside the configured cache, reject reparse points/symbolic links in package path components, and refuse linked or special entries during licence-file traversal. This prevents crafted lock metadata or a planted package-cache link from redirecting licence collection to unrelated local files. A failed check blocks licence collection and publish rather than following the link.


## Bounded NuGet licence traversal

The publish-time licence collector traverses package contents iteratively and fails closed after 50,000 entries or 64 directory levels. Individual licence/notice files are capped at 5 MB and aggregate copied licence/notice content at 50 MB. These limits bound directory enumeration, recursion/stack use, retained path lists and file-copy volume when dependency packages are untrusted.


## NuGet metadata file reads and notice publication

- Read lock files, nuspec metadata and notice files through bounded regular-file reads. Opened file identity and metadata are checked against the path, and the file is rechecked after reading so a swapped link or concurrent size/content change fails closed.
- Licence collection writes a complete temporary notice bundle and only replaces the published bundle after every package has passed validation. A failed package audit preserves the last complete bundle.
- Untrusted package metadata and notice paths are escaped before insertion into the generated Markdown manifest; only HTTP(S) project links without embedded credentials are retained.


## Repository-wide licence audit traversal

The Node licence auditor uses iterative directory enumeration and fails closed above 100,000 entries or 64 directory levels. It skips symbolic links, reads project files through a 2 MB bounded regular-file reader and lock files through a 20 MB bounded reader, and validates lock metadata shapes before consuming package IDs and versions. This prevents hostile repository trees or oversized metadata from exhausting stack or memory during the pre-build audit.

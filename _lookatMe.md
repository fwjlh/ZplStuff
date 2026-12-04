# ZplStuff working instructions

Read this file, `activity/STATUS.md` and `activity/SESSION-LOG.md` before every session.

## Product
Portable .NET web application: ZPL editor and preview, dimensions/DPI, open/save ZPL, explicit Labelary verification, templates, database and Excel data, batch generation and printer profiles.

## Engineering
- Target .NET 10. Source files ideally 15–20 KB, hard limit 25 KB.
- Maximum two nesting levels; extract named functions from complex blocks.
- Small single-purpose named functions; explicit parameter and public return types.
- Maximum four parameters; use options types beyond that.
- Prefer immutable data and pure functions, early returns and clear names.
- Nullable reference types enabled. Avoid dead code and hidden constructor/getter side effects.
- Comments explain why, not what.
- Meaningful tests for logic changes; aim for full line/branch coverage without gaming.
- Record exact commands/results. Never claim unrun tests passed.

## Privacy
- Local preview by default; Labelary requires explicit user action.
- SQL must use provider parameters and read-only defaults; never interpolate values.
- Credentials stay out of templates, logs and source control.
- Maintain separate XLS and XLSX fixture tests.
- Keep browser JavaScript split into small ES modules; check imports and DOM IDs when changing the UI.
- Saved templates are plain JSON under App_Data; never store credentials or sensitive customer data there.
- Database connection strings belong only in the AES-GCM/PBKDF2 encrypted profile vault or server environment secrets. Never return connection strings to the browser or log them.
- The database vault must lock on request and zero its derived key; never persist the master password. Keep password/encryption lifecycle tests.
- Printer host/port profiles are stored as non-secret local JSON under `App_Data/Printers/`. Test-print requests must select a stored/configured profile by name; never accept an arbitrary host in the print request.
- Database, template and printer endpoints are for localhost use until authentication/authorization is implemented.
- Printing is a separate confirmed action; preview never prints.

## Git/activity
Commit coherent changes directly to `main` and push continuously. Do not add GitHub Actions/workflows. Keep unrelated projects out. Append each session's changes, tests, commit SHA and next step to `activity/SESSION-LOG.md`; keep decisions in `activity/DECISIONS.md`.
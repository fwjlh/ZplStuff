# Saved templates and version history

The **Saved templates** panel stores complete label definitions on the machine running ZplStuff. A definition contains its name, ZPL source, width, height, DPI and sample variable values.

## Variable discovery

Open **Template data** and choose **Detect variables** to scan the current ZPL for valid placeholders. The catalogue reports each variable once, preserves first-seen spelling, shows occurrence counts, inferred type and any formatting rules. Any variable not already present in the JSON sample data is added with an empty value; existing values are preserved. Placeholder names are matched case-insensitively, and optional whitespace inside the braces is supported. Names must be 1–128 characters, and a template may contain at most 500 unique variables; discovery and substitution enforce the same limits.

Formatting rules are written directly into the placeholder so they remain portable with saved templates:

- `{{Name|upper}}` and `{{Name|lower}}` transform text casing.
- `{{Total|number:N2}}` parses an invariant-culture decimal and applies a .NET numeric format string. Omitting the format uses general numeric formatting.
- `{{ShipDate|date:yyyy-MM-dd}}` parses a date/time value and applies a .NET date/time format string. Omitting the format uses yyyy-MM-dd.
- Date/time values are normalized to UTC; values without an explicit offset are interpreted as UTC.
- Detection labels variables as Text, Number, Date or Mixed when one name is used with incompatible formatting types. It also lists every distinct formatting rule.

A supplied value that does not match its declared number/date type stops preview and reports the variable name. A missing value remains as a visible placeholder and appears in the preview diagnostics.

Choose **Validate template** to produce a consolidated report without rendering or printing. It checks malformed formatting rules, ZPL tokenizer/structure/parameter diagnostics, missing variables, unused sample values and invalid typed data. Diagnostic entries include source positions where applicable.

## Storage

By default, templates are stored under:

```text
App_Data/Templates/
```

Set `ZplStuff__DataDirectory` to use another location. The application creates a `Templates` directory inside that location. Runtime template data is ignored by Git.

## Workflow

- **New** starts a separate unsaved definition.
- **Save template version** creates a new template or increments the current template's version.
- **Load** loads a saved definition into the editor and restores its dimensions and sample data.
- **Export template JSON** downloads a portable `.zpltemplate.json` file containing the current ZPL, dimensions, DPI and sample values.
- **Import template JSON** validates and saves an imported definition as a new template, preserving the source file and avoiding accidental overwrites.
- Select a previous version and choose **Restore version** to make that historical content the new current version. Existing versions remain available.

Every save writes a version snapshot and updates the current definition using temporary files followed by an atomic file move.

## Limits

- Maximum 500 templates.
- Maximum 100 versions per template.
- Maximum 500 MB total template storage across the data directory.
- Persisted JSON definition/version files are limited to 3 MB each and checked before deserialization.
- Template name: 1–100 characters.
- ZPL source: 1 MB.
- Substituted output: 5 MB per label/batch response.
- Sample variables: 500, with 1 MB combined key/value text.
- Variable names must use the same identifier syntax as `{{placeholders}}`.
- Substituted values cannot contain `^` or `~`, the ZPL command introducers. This prevents database, Excel or sample data from injecting control commands into the template. If those characters are required as printed content, encode them using an appropriate ZPL field-hex (`^FH`) strategy in a deliberately designed template rather than passing raw command characters.

Sample data is stored as readable JSON alongside the template. Do not store passwords, API keys or sensitive customer records in saved samples. Database credentials belong in the encrypted local profile vault or server-side secret configuration.

The store is intended for a local desktop-style instance. The template API has no user authentication or per-user access control; do not expose it to an untrusted network. Template JSON imports are limited to 3 MB.

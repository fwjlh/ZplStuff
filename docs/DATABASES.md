# Database data sources

The first database adapter supports SQL Server and SQLite. Connection details are configured on the server, never sent by the browser.

## Configure a profile

Each profile has a connection string and a provider name.

### SQL Server (PowerShell)

Use a dedicated SQL login or Windows identity with **SELECT permission only** on the required tables/views.

```powershell
$env:ConnectionStrings__Warehouse = "Server=YOURSERVER;Database=YOURDATABASE;Integrated Security=True;Encrypt=True;TrustServerCertificate=False"
$env:DatabaseProviders__Warehouse = "SqlServer"
dotnet run --project src/ZplStuff.Web
```

The application forces `ApplicationIntent=ReadOnly` for SQL Server connections. This is a read-intent routing hint, not an authorization boundary. The database identity must still be granted only the reads it needs. Avoid sysadmin, db_owner or write permissions.

### SQLite (PowerShell)

```powershell
$env:ConnectionStrings__LocalCatalog = "Data Source=C:\\Data\\labels.db"
$env:DatabaseProviders__LocalCatalog = "Sqlite"
dotnet run --project src/ZplStuff.Web
```

SQLite connections are forced to `Mode=ReadOnly` and connection pooling is disabled for the query.

Use your operating system's secret store or environment injection for credentials. Do not commit real connection strings to `appsettings.json`, templates, logs or Git. .NET user-secrets are convenient for development but are not encrypted and should not be treated as a production secret vault.

## Use a query

The browser loads profile names from `GET /api/data/profiles`; connection strings are never returned.

Example SQL:

```sql
SELECT OrderId, Customer, Sku
FROM dbo.Orders
WHERE OrderId = @OrderId
```

Example parameter JSON:

```json
{
  "OrderId": "100042"
}
```

The **Generate labels from database** action runs the query and substitutes each returned row into the current ZPL template. A column named `OrderId` supplies `{{OrderId}}`, and so on. Alias columns with spaces or punctuation to valid identifiers, for example `SELECT [Order ID] AS OrderId ...`. The generated multi-label file is downloaded as `database-label-batch.zpl`.

## API

- `GET /api/data/profiles` — configured profile names and provider types only.
- `POST /api/data/query` — execute a read-only query and return rows.
- `POST /api/templates/from-database` — execute a query, substitute each row into a template, and return a ZPL batch.

## Safety and limits

- Only one `SELECT` or `WITH ... SELECT` statement is accepted.
- DML, DDL, administrative commands, external-query functions, multiple statements and common side-effect functions are rejected by the SQL guard.
- **The SQL guard is defence in depth, not a SQL parser or a security boundary.** Always use a dedicated database identity with SELECT-only permissions. SQL functions and provider extensions vary; the application cannot prove that every possible SELECT expression is side-effect-free.
- SQL values are passed as database parameters; never concatenate parameter values into SQL.
- Maximum query length: 100,000 characters.
- Maximum parameters: 100.
- Maximum returned rows: 500.
- Maximum returned columns: 100.
- Maximum result payload: 5 MB.
- Command timeout: 30 seconds.
- Duplicate result column names are rejected; use unique aliases.
- Binary values are represented as Base64; date/time values use invariant round-trip format.
- SQL Server text and binary fields are read with bounded field reads. Microsoft.Data.Sqlite does not support streaming through `GetChars`/`GetBytes`; SQLite cells are materialized by its provider before the aggregate result limit is checked, so avoid selecting unbounded BLOB/TEXT columns.
- Connection strings and SQL parameter values are not written to application logs.

Run this application on localhost for desktop use. Do not expose database query endpoints to an untrusted network without adding authentication and authorization.

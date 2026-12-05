# Database data sources

The first database adapter supports SQL Server and SQLite. Profiles can be supplied through server environment variables or created in the browser's local profile manager. Browser-created connection strings are sent only to the local ZplStuff server, encrypted before being written to disk, and never returned to the browser.

## Configure a profile

Each profile has a connection string and a provider name.

### SQL Server (PowerShell)

Use a dedicated SQL login or Windows identity with **SELECT permission only** on the required tables/views.

```powershell
$env:ConnectionStrings__Warehouse = "Server=YOURSERVER;Database=YOURDATABASE;Integrated Security=True;Encrypt=True;TrustServerCertificate=False"
$env:DatabaseProviders__Warehouse = "SqlServer"
dotnet run --project src/ZplStuff.Web
```

ZplStuff uses Microsoft's `Microsoft.Data.SqlClient` 7.1.2 core provider directly; no ODBC driver installation is required. SQL Server authentication through SQL logins and Windows integrated security remains supported. Microsoft Entra token authentication is implemented with `Azure.Identity` and `SqlConnection.AccessTokenCallback`; the optional SqlClient Azure extension and its broker/NativeInterop dependency are not bundled. Supported Entra modes are `Active Directory Default`, `Active Directory Managed Identity`, `Active Directory Workload Identity` and `Active Directory Service Principal`. Default authentication can use the configured environment, managed identity, workload identity, Azure CLI or Visual Studio credential chain. Service principal profiles use the client ID in `User ID`, the client secret in `Password`, and the tenant in the authentication authority or `AZURE_TENANT_ID`. Managed Identity accepts an optional user-assigned client ID in `User ID`. Workload identity requires `AZURE_TENANT_ID`, `AZURE_CLIENT_ID` (overridden by `User ID` when supplied) and `AZURE_FEDERATED_TOKEN_FILE`. Set `AZURE_AUTHORITY_HOST` on the server for a sovereign Microsoft Entra cloud; connection-string authority values cannot redirect token requests to arbitrary hosts. Interactive, Device Code and Entra Integrated modes are not supported by this broker-free callback; Windows integrated SQL authentication remains available with `Integrated Security=True`. The application forces `ApplicationIntent=ReadOnly`, disables connection pooling and disables connection-string security-info persistence for SQL Server connections. Disabling pooling means disposing a query connection closes its physical session instead of retaining a pooled session after the encrypted vault is locked. Read-only application intent is a routing hint, not an authorization boundary. The database identity must still be granted only the reads it needs. Avoid sysadmin, db_owner or write permissions.

### SQLite (PowerShell)

```powershell
$env:ConnectionStrings__LocalCatalog = "Data Source=C:\\Data\\labels.db"
$env:DatabaseProviders__LocalCatalog = "Sqlite"
dotnet run --project src/ZplStuff.Web
```

SQLite connections are forced to `Mode=ReadOnly` and connection pooling is disabled for the query.

Use your operating system's secret store or environment injection for credentials. Do not commit real connection strings to `appsettings.json`, templates, logs or Git. .NET user-secrets are convenient for development but are not encrypted and should not be treated as a production secret vault.

## Encrypted local profile vault

Open **Database data source** and enter a strong master password (at least 12 characters), then select **Unlock / create vault**. The first unlock creates the encrypted vault. Add a profile name, provider and connection string, then save it. Use **Test selected connection** before running a query. Lock the vault when finished.

- Profiles are encrypted with AES-256-GCM.
- The encryption key is derived from the master password with PBKDF2-HMAC-SHA256 (600,000 iterations) and a random 16-byte salt.
- Every save uses a fresh 12-byte AES-GCM nonce and a 16-byte authentication tag.
- The master password is never stored. The vault must be unlocked again after the app restarts.
- Encrypted profiles are stored in `App_Data/Connections/profiles.json` (or under the configured `ZplStuff__DataDirectory`).
- The store supports up to 50 profiles and a 1 MB encrypted store.
- If the master password is lost, the profiles cannot be recovered. Delete the encrypted profile file and recreate the vault to start again.
- The vault is local to this running ZplStuff instance. Locking clears the in-memory profile collection and zeroes the derived key.

Server environment profiles remain supported for development and managed deployments. Browser-created profiles override a configured profile with the same name while the vault is unlocked.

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

Use **Preview query results** first to run the read-only query and inspect up to 20 sample rows without generating labels. **Preview first label** substitutes the first returned row into the current template and renders it in the main local preview pane. When the label looks right, **Generate labels from database** runs the query and substitutes every returned row into the current ZPL template. A column named `OrderId` supplies `{{OrderId}}`, and so on. Alias columns with spaces or punctuation to valid identifiers, for example `SELECT [Order ID] AS OrderId ...`. The generated multi-label file is downloaded as `database-label-batch.zpl`.

## API

- `GET /api/data/profiles` — profile names, provider types and an encrypted-profile flag; never connection strings.
- `GET /api/data/profiles/status` — whether the encrypted vault exists and is unlocked.
- `POST /api/data/profiles/unlock` and `POST /api/data/profiles/lock` — unlock/create or lock the vault.
- `POST /api/data/profiles` and `DELETE /api/data/profiles/{name}` — save or delete an encrypted profile.
- `POST /api/data/profiles/test` — run a harmless `SELECT 1` connection test.
- `POST /api/data/query` — execute a read-only query and return rows for the preview panel.
- `POST /api/templates/from-database` — execute a query, substitute each row into a template, and return a ZPL batch.

## Safety and limits

- Only one `SELECT` or `WITH ... SELECT` statement is accepted.
- DML, DDL, administrative commands, external-query functions, server-side file-reading functions, extension-loading functions, multiple statements and common side-effect functions are rejected by the SQL guard. Dangerous call targets are checked even when written as bracketed, double-quoted or backtick-quoted identifiers; quoted identifiers also count toward the lexical token ceiling.
- **The SQL guard is defence in depth, not a SQL parser or a security boundary.** Always use a dedicated database identity with SELECT-only permissions. SQL functions and provider extensions vary; the application cannot prove that every possible SELECT expression is side-effect-free.
- SQL values are passed as database parameters; never concatenate parameter values into SQL.
- Maximum query length: 100,000 characters.
- Maximum parameters: 100.
- Maximum returned rows: 500.
- Maximum returned columns: 100.
- Maximum result column-name length: 256 characters; blank and control-character names are rejected.
- Only known scalar result types are formatted; unsupported provider-specific values fail closed.
- Maximum result payload: 5 MB.
- Command timeout: 30 seconds.
- Duplicate result column names are rejected; use unique aliases.
- Binary values are represented as Base64; date/time values use invariant round-trip format.
- SQL Server text and binary fields are read with bounded field reads. Microsoft.Data.Sqlite does not support streaming through `GetChars`/`GetBytes`; SQLite cells are materialized by its provider before the aggregate result limit is checked, so avoid selecting unbounded BLOB/TEXT columns.
- Connection strings and SQL parameter values are not written to application logs.

Run this application on localhost for desktop use. Do not expose database query endpoints to an untrusted network without adding authentication and authorization.


## Cancellation and query execution

The request-aborted token is observed before SQL validation and database connection setup, throughout SQL token scanning (including comments, quoted values and identifiers), parameter preflight/binding, row/column traversal and final result publication. SQL Server's synchronous `GetChars`/`GetBytes` calls and SQLite's synchronous `GetValue` materialisation cannot be interrupted mid-call; cancellation is checked immediately before and after them. Provider network reads use the asynchronous APIs with the request token.

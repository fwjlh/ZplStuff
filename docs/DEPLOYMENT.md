# Portable deployment

ZplStuff is an ASP.NET Core web application. Run it locally and use a browser, or publish a self-contained folder for a machine without the .NET runtime installed.

## Run from source

Install the .NET 10 SDK, then:

```powershell
$env:ASPNETCORE_URLS = "http://127.0.0.1:5080"
dotnet run --project src/ZplStuff.Web
```

Open `http://127.0.0.1:5080`. Binding to loopback keeps the unauthenticated local API off the LAN.

## Publish a self-contained application

Run the publish command on a machine with the .NET 10 SDK. Publish separately for each operating system/architecture.

### Windows x64

```powershell
dotnet publish src/ZplStuff.Web -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

### Linux x64

```bash
dotnet publish src/ZplStuff.Web -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true
```

### macOS Apple Silicon

```bash
dotnet publish src/ZplStuff.Web -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true
```

The publish output is under `src/ZplStuff.Web/bin/Release/net10.0/<RID>/publish`. Static web assets and native renderer dependencies must remain available in the published output; validate each target on its actual OS before distributing it.

## Runtime data

By default, saved templates are written to `App_Data/Templates` under the content root. Set `ZplStuff__DataDirectory` to a writable, persistent folder outside the publish directory when upgrades should not replace user data.

Database connection strings and printer profiles are server-side environment configuration. Do not put credentials in the publish folder or source control.

## Hosting warning

The application currently has no authentication/authorization. Keep it bound to loopback. Do not expose it to a LAN, reverse proxy or public internet until authentication, authorization, TLS and per-user data access are implemented.

**Publish commands are documented but have not been executed in this environment.** Native rendering and raw printer networking must be tested on each target platform.

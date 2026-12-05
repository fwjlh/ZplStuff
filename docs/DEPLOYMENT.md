# Portable deployment

ZplStuff is an ASP.NET Core web application. Run it locally and use a browser, or publish a self-contained folder for a machine without the .NET runtime installed.

## Build a portable folder

From PowerShell on Windows, with the .NET 10 SDK installed:

```powershell
.\scripts\publish.ps1 -Runtime win-x64
```

Double-click `artifacts/publish/win-x64/Start-ZplStuff.cmd` to start the local server and open the browser. The launcher waits for `/health`, binds to `127.0.0.1:5080`, and stops the server when its PowerShell session exits.

On Linux, run `bash scripts/publish.sh linux-x64`; on macOS Apple Silicon, run `bash scripts/publish.sh osx-arm64`. Then start the published folder with `bash Start-ZplStuff.sh`. The launchers open the browser when a supported desktop opener is available. `curl` is required by the shell launcher.

The publish scripts create self-contained folders under `artifacts/publish/`. Each runtime must be published on a machine with the .NET 10 SDK; native rendering dependencies and printer networking still need platform-specific verification.

## Run from source

Install the .NET 10 SDK, then:

```powershell
$env:ASPNETCORE_URLS = "http://127.0.0.1:5080"
dotnet run --project src/ZplStuff.Web
```

Open `http://127.0.0.1:5080`. Binding to loopback keeps the unauthenticated local API off the LAN.

## Manual publish alternative

If you prefer not to use the scripts, publish a folder for the target runtime. Do not enable single-file publishing: the static web assets and native rendering dependencies must remain beside the app.

### Windows x64

```powershell
dotnet publish src/ZplStuff.Web -c Release -r win-x64 --self-contained true -o artifacts/publish/win-x64 -p:UseAppHost=true
```

### Linux x64

```bash
dotnet publish src/ZplStuff.Web -c Release -r linux-x64 --self-contained true -o artifacts/publish/linux-x64 -p:UseAppHost=true
```

The local SkiaSharp renderer uses system typefaces on Linux. Install fontconfig and at least one suitable font family before launching the published app. On Debian/Ubuntu:

```bash
sudo apt-get update
sudo apt-get install -y --no-install-recommends libfontconfig1 fontconfig fonts-dejavu-core fonts-roboto
```

The application includes `SkiaSharp.NativeAssets.Linux` and the renderer's HarfBuzz native library through NuGet. The operating-system fontconfig library and font files remain host prerequisites; they are not copied into the self-contained publish folder.

### macOS Apple Silicon

```bash
dotnet publish src/ZplStuff.Web -c Release -r osx-arm64 --self-contained true -o artifacts/publish/osx-arm64 -p:UseAppHost=true
```

## Runtime data

By default, runtime data is stored under `App_Data` in the content root:

- `Templates/` — saved template definitions and version history.
- `Connections/profiles.json` — password-encrypted SQL Server/SQLite connection profiles.
- `Printers/profiles.json` — local printer host/port profiles (not credentials; plain JSON).

Set `ZplStuff__DataDirectory` to a writable, persistent folder outside the publish directory when upgrades should not replace user data. Back up the encrypted database profile file together with a secure copy of its master password. Environment-based database and printer profiles remain supported for managed deployments. Do not put credentials in the publish folder or source control.

## Hosting warning

The application currently has no authentication/authorization. Keep it bound to loopback. Do not expose it to a LAN, reverse proxy or public internet until authentication, authorization, TLS and per-user data access are implemented.

**Publish commands are documented but have not been executed in this environment.** Native rendering and raw printer networking must be tested on each target platform.

## Publish and launcher preflight

- Both publish scripts require the .NET 10 SDK and Node.js. Node is needed by the MSBuild-time third-party licence collector; the scripts now fail before publishing when either prerequisite or the Web project file is missing.
- The Windows launcher refuses to start when port 5080 is already occupied and confirms that the health endpoint identifies this application before opening the browser.
- The Linux/macOS launcher checks for curl before starting, refuses to attach to an already-running ZplStuff instance, and verifies both the application and health status in the readiness response.
- Run the launcher from the published directory. If port 5080 is occupied by another process, stop that process or change the configured launch port deliberately; the launcher will not silently connect to another service.

# Build, test and coverage

Install the .NET 10 SDK, then run from the repository root:

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

Collect line and branch coverage with the VSTest runner:

```powershell
dotnet test ZplStuff.sln --collect:"XPlat Code Coverage" --results-directory TestResults
```

The generated `coverage.cobertura.xml` files are written under `TestResults`. Inspect both line and branch coverage. The engineering target is 100% line and branch coverage for deterministic application logic, with meaningful edge-case tests rather than exclusions or coverage-only tests.

Coverage collection is configured with Coverlet. The .NET 10 Microsoft Testing Platform v2 runner is not compatible with Coverlet's VSTest collector; keep these projects on the VSTest runner unless the coverage tooling is changed.

**Current validation status:** the source and tests have been committed, but restore/build/test/coverage have not been executed in the current development environment because it has no .NET SDK. No passing status is claimed.

The suite now includes ASP.NET Core TestServer integration tests for real HTTP status codes and response payloads across rendering, Labelary, template management/processing, database profiles, printer profiles, Excel import and test-print validation. These complement the route-registration test; they do not replace measured coverage.

The browser source verifier is mandatory in both convenience scripts and checks JavaScript syntax, imports, referenced HTML IDs, duplicate IDs, Local/Labelary mode wiring and the 25 KB source-file limit.

NuGet central package versions and lock-file generation are configured in `Directory.Packages.props`. After the first restore, commit every generated `packages.lock.json`. NuGet vulnerability auditing covers transitive dependencies. The convenience scripts also run the fail-closed SPDX licence audit and collect runtime package LICENSE/NOTICE/COPYING files so the Web publish output carries the third-party notices. See [the commercial release gate](COMMERCIAL-RELEASE.md).

The repository also includes convenience scripts:

- Windows PowerShell: `./scripts/verify.ps1`
- Linux/macOS: `bash ./scripts/verify.sh`

Each script checks for .NET 10 and Node.js, runs the browser source checks, restores, builds, runs the full test suite, collects Coverlet coverage and invokes `scripts/report-coverage.mjs`. The report prints aggregate line/branch percentages and lists uncovered source lines and partially covered branch lines; it deliberately does not claim 100% or hide uncovered code. Neither script uses GitHub Actions or another workflow.

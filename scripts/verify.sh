#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
sdk_version="$(dotnet --version)"
sdk_major="${sdk_version%%.*}"

if [[ "$sdk_major" -lt 10 ]]; then
  echo "ZplStuff requires the .NET 10 SDK. Found $sdk_version." >&2
  exit 1
fi

echo "Using .NET SDK $sdk_version"
if ! command -v node >/dev/null 2>&1; then
  echo "Node.js is required to run the browser source checks." >&2
  exit 1
fi
node "$root/scripts/verify-browser.mjs"
node "$root/scripts/verify-launchers.mjs"
node --test "$root/tests/scripts/nuget-package-paths.test.mjs"
node --test "$root/tests/scripts/verify-licenses.test.mjs"
node --test "$root/tests/scripts/collect-licenses.test.mjs"
node --test "$root/tests/scripts/verify-sqlclient-locks.test.mjs"
dotnet restore "$root/ZplStuff.sln"
node "$root/scripts/verify-sqlclient-locks.mjs" "$root"
node "$root/scripts/verify-licenses.mjs" "$root"
node "$root/scripts/collect-licenses.mjs" "$root"
dotnet build "$root/ZplStuff.sln" --no-restore
dotnet test "$root/ZplStuff.sln" --no-build --no-restore --collect:"XPlat Code Coverage" --results-directory "$root/TestResults" --logger "console;verbosity=normal"
node "$root/scripts/report-coverage.mjs"

echo "Build, tests and coverage reporting completed."

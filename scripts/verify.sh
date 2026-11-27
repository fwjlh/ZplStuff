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
if command -v node >/dev/null 2>&1; then
  node "$root/scripts/verify-browser.mjs"
else
  echo "Node.js is not installed; browser source checks skipped."
fi
dotnet restore "$root/ZplStuff.sln"
dotnet build "$root/ZplStuff.sln" --no-restore
dotnet test "$root/ZplStuff.sln" --no-build --no-restore --collect:"XPlat Code Coverage" --logger "console;verbosity=normal"

echo "Build and tests completed. Coverage files are under each test project's TestResults directory."

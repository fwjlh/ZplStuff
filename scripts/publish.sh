#!/usr/bin/env bash
set -euo pipefail

runtime="${1:-linux-x64}"
case "$runtime" in
    linux-x64|osx-arm64) ;;
    *)
        echo "Supported runtimes: linux-x64, osx-arm64" >&2
        exit 2
        ;;
esac

repository_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
project="$repository_root/src/ZplStuff.Web/ZplStuff.Web.csproj"
output="$repository_root/artifacts/publish/$runtime"

if ! command -v dotnet >/dev/null 2>&1; then
    echo ".NET 10 SDK is required to publish ZplStuff." >&2
    exit 1
fi
if ! command -v node >/dev/null 2>&1; then
    echo "Node.js is required by the publish-time third-party licence collector." >&2
    exit 1
fi
if [[ ! -f "$project" ]]; then
    echo "ZplStuff Web project was not found: $project" >&2
    exit 1
fi

sdk_version="$(dotnet --version)"
sdk_major="${sdk_version%%.*}"
if [[ ! "$sdk_major" =~ ^[0-9]+$ ]] || (( sdk_major < 10 )); then
    echo "ZplStuff requires the .NET 10 SDK. Found $sdk_version." >&2
    exit 1
fi

dotnet publish "$project" \
    --configuration Release \
    --runtime "$runtime" \
    --self-contained true \
    --output "$output" \
    -p:UseAppHost=true

cp "$repository_root/scripts/Start-ZplStuff.sh" "$output/Start-ZplStuff.sh"
chmod +x "$output/Start-ZplStuff.sh" "$output/ZplStuff.Web"
echo "Published ZplStuff to $output"
echo "Run: bash $output/Start-ZplStuff.sh"

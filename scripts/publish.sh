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

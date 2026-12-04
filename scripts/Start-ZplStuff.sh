#!/usr/bin/env bash
set -euo pipefail

base_address="http://127.0.0.1:5080"
application_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
application="$application_dir/ZplStuff.Web"

if [[ ! -x "$application" ]]; then
    echo "ZplStuff.Web was not found or is not executable. Run scripts/publish.sh for this runtime first." >&2
    exit 1
fi
if ! command -v curl >/dev/null 2>&1; then
    echo "curl is required to verify that the local ZplStuff server is ready." >&2
    exit 1
fi

existing_health="$(curl --silent --fail --max-time 1 "$base_address/health" 2>/dev/null || true)"
if [[ "$existing_health" == *'"application":"ZplStuff"'* ]]; then
    echo "A ZplStuff server is already responding at $base_address. Stop it before starting another instance." >&2
    exit 1
fi

export ASPNETCORE_URLS="$base_address"
"$application" &
application_pid=$!

stop_application() {
    if kill -0 "$application_pid" 2>/dev/null; then
        kill "$application_pid"
        wait "$application_pid" 2>/dev/null || true
    fi
}
trap stop_application EXIT INT TERM

ready=false
for ((attempt = 0; attempt < 30; attempt++)); do
    if ! kill -0 "$application_pid" 2>/dev/null; then
        echo "ZplStuff stopped before its web server became ready." >&2
        exit 1
    fi
    health_response="$(curl --silent --fail --max-time 1 "$base_address/health" 2>/dev/null || true)"
    if [[ "$health_response" == *'"application":"ZplStuff"'* && "$health_response" == *'"status":"ok"'* ]]; then
        ready=true
        break
    fi
    sleep 1
done

if [[ "$ready" != true ]]; then
    echo "ZplStuff did not become ready within 30 seconds." >&2
    exit 1
fi

case "$(uname -s)" in
    Darwin) open "$base_address" ;;
    Linux) if command -v xdg-open >/dev/null 2>&1; then xdg-open "$base_address" >/dev/null 2>&1 || true; fi ;;
esac

echo "ZplStuff is running at $base_address. Press Ctrl+C to stop it."
wait "$application_pid"

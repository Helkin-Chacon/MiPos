#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."
project=src/MiPos.Api/MiPos.Api.csproj
spec=src/MiPos.Api/obj/bruno/mipos-openapi.json

if [[ "${1:-}" == --rider-build && $# == 1 ]]; then
    exec dotnet build "$project" --configuration Debug -p:MiPosSyncBruno=true
fi

build=true
dry_run=()
for argument in "$@"; do
    case "$argument" in
        --no-build) build=false ;;
        --dry-run) dry_run=(--dry-run) ;;
        *) printf 'Usage: %s [--no-build] [--dry-run]\n' "$0" >&2; exit 2 ;;
    esac
done

if ! command -v bruno-openapi-sync >/dev/null; then
    printf 'Bruno sync requires Node.js 22+ and bruno-openapi-sync on PATH. Run npm install --global @brpaz/bruno-openapi-sync@1.0.5 once.\n' >&2
    exit 1
fi

lock=src/MiPos.Api/obj/bruno-sync.lock
mkdir -p "$(dirname "$lock")"
if ! mkdir "$lock" 2>/dev/null; then
    printf 'Bruno sync could not acquire %s. Check for another sync process.\n' "$lock" >&2
    exit 1
fi
trap 'rmdir "$lock"' EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

if "$build"; then
    dotnet build "$project" --configuration Debug -p:MiPosSyncBruno=false
fi

DOTNET_ENVIRONMENT=Development ASPNETCORE_ENVIRONMENT=Development \
    dotnet msbuild "$project" -nologo -target:GenerateOpenApiDocuments \
    -property:Configuration=Debug -property:MiPosSyncBruno=false

if [[ ! -s "$spec" ]]; then
    printf 'OpenAPI document was not generated at %s.\n' "$spec" >&2
    exit 1
fi

bruno-openapi-sync sync --spec "$spec" --output bruno ${dry_run[@]+"${dry_run[@]}"}

#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd -- "$SCRIPT_DIR/.." && pwd)"

printf 'About to run dotnet test backend/TicketSystem.sln --filter "Category=Concurrency" and forward extra arguments.\n'
cd "$REPO_ROOT/backend"
dotnet test "$REPO_ROOT/backend/TicketSystem.sln" --filter 'Category=Concurrency' "$@"

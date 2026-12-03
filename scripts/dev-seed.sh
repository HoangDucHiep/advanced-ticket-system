#!/usr/bin/env bash
# Creates the development accounts (one per role). Needs the dev database running (scripts/dev-up.sh) and the
# secret Seed:Password (Seed__Password in the .env at the root of the repository, or the environment; at least 10 characters).
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd -- "$SCRIPT_DIR/.." && pwd)"
cd "$REPO_ROOT"

API=backend/src/Host/TicketSystem.Api

printf 'About to run: dotnet run --project %s -- migrate\n' "$API"
dotnet run --project "$API" -- migrate
printf 'About to run: dotnet run --project %s -- seed\n' "$API"
dotnet run --project "$API" -- seed

#!/usr/bin/env bash
set -euo pipefail

force=false
for argument in "$@"; do
    case "$argument" in
        --force) force=true ;;
        *)
            printf 'Usage: %s [--force]\n' "${BASH_SOURCE[0]}" >&2
            exit 2
            ;;
    esac
done

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd -- "$SCRIPT_DIR/.." && pwd)"
cd "$REPO_ROOT"

printf 'About to drop and recreate the application database in the running postgres container.\n'
if [[ "$force" != true ]]; then
    printf 'This permanently deletes all data in that database. Type yes to continue: '
    IFS= read -r confirmation
    if [[ "${confirmation,,}" != yes ]]; then
        printf 'Cancelled; the database was not changed.\n'
        exit 0
    fi
fi

POSTGRES_USER="$(docker compose exec -T postgres printenv POSTGRES_USER)"
POSTGRES_DB="$(docker compose exec -T postgres printenv POSTGRES_DB)"
if [[ -z "$POSTGRES_USER" || -z "$POSTGRES_DB" ]]; then
    printf 'Could not read POSTGRES_USER and POSTGRES_DB from the running postgres container.\n' >&2
    exit 1
fi
case "$POSTGRES_DB" in
    postgres|template0|template1)
        printf 'Refusing to reset system database "%s". Set POSTGRES_DB to the application database.\n' "$POSTGRES_DB" >&2
        exit 1
        ;;
esac

printf 'About to terminate connections to "%s", then drop and recreate it.\n' "$POSTGRES_DB"
# psql does not expand :variables inside --command, only in text read from stdin, so the SQL goes through a pipe.
run_psql() {
    printf '%s\n' "$1" | docker compose exec -T postgres psql \
        --username "$POSTGRES_USER" \
        --dbname template1 \
        --set ON_ERROR_STOP=1 \
        --set "target_db=$POSTGRES_DB"
}

run_psql "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = :'target_db' AND pid <> pg_backend_pid();"
run_psql 'DROP DATABASE IF EXISTS :"target_db";'
run_psql 'CREATE DATABASE :"target_db";'

printf '\n== apply migrations ==\n'
printf 'About to run: dotnet run --project backend/src/Host/TicketSystem.Api -- migrate\n'
dotnet run --project backend/src/Host/TicketSystem.Api -- migrate

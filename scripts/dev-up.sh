#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd -- "$SCRIPT_DIR/.." && pwd)"
cd "$REPO_ROOT"

printf 'Preparing local development services from %s\n' "$REPO_ROOT"
if [[ ! -f .env ]]; then
    if [[ -f .env.example ]]; then
        printf 'About to copy .env.example to .env\n'
        cp .env.example .env
    else
        printf 'Cannot start Compose: .env is missing and .env.example is unavailable.\n' >&2
        printf 'Create .env with the required variables: POSTGRES_PASSWORD, PGADMIN_DEFAULT_EMAIL, PGADMIN_DEFAULT_PASSWORD.\n' >&2
        exit 1
    fi
fi

printf 'About to run: docker compose up -d --wait\n'
docker compose up -d --wait

services="$(docker compose config --services)"
printf '\nDevelopment service endpoints:\n'
printf '  Postgres:  localhost:5432\n'
printf '  Redis:     localhost:6379\n'
printf '  pgAdmin:   http://localhost:5050\n'
printf '  Mailpit SMTP: localhost:1025\n'
printf '  Mailpit UI:   http://localhost:8025\n'
if ! printf '%s\n' "$services" | grep -Fxq mailpit; then
    printf 'Note: mailpit is not defined in the current docker-compose.yml; its endpoints are not running.\n' >&2
fi

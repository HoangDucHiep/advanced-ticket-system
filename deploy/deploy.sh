#!/usr/bin/env bash
# Runs on the EC2 instance (via SSM Run Command) from /opt/ticketsystem.
# Usage: deploy.sh <image-tag>
#   1. Render .env (stack) and app.env (application) from SSM Parameter Store.
#   2. Pull the image, run migrations if the stack defines them, start the stack.
#   3. Wait for /health/ready through the internal network; on failure roll back to the last good tag.
set -euo pipefail

TAG="${1:?usage: deploy.sh <image-tag>}"
cd "$(dirname "$0")"

PARAM_ROOT="${PARAM_ROOT:-/ticketsystem/prod}"
COMPOSE=(docker compose -f compose.prod.yml)
LAST_GOOD_FILE=.last-good

log() { echo "[deploy $(date -u +%H:%M:%S)] $*"; }

# Writes every parameter under $1 as NAME=value into file $2 (mode 600).
render_env() {
    local path="$1" file="$2" tmp
    tmp="$(mktemp)"
    chmod 600 "$tmp"
    aws ssm get-parameters-by-path --path "$path" --recursive --with-decryption \
        --query "Parameters[].[Name,Value]" --output text |
        while IFS=$'\t' read -r name value; do
            printf '%s=%s\n' "${name##*/}" "$value"
        done >"$tmp"
    mv "$tmp" "$file"
}

set_tag() {
    sed -i '/^IMAGE_TAG=/d' .env
    echo "IMAGE_TAG=$1" >>.env
}

wait_healthy() {
    for _ in $(seq 1 45); do
        if "${COMPOSE[@]}" exec -T caddy wget -q -T 3 -O /dev/null http://api:8080/health/ready </dev/null >/dev/null 2>&1; then
            return 0
        fi
        sleep 2
    done
    return 1
}

run_migrations() {
    # "migrate" lives in the "tools" profile, which "config --services" hides unless the profile is named.
    if "${COMPOSE[@]}" --profile tools config --services | grep -qx migrate; then
        log "running migrations"
        "${COMPOSE[@]}" run --rm migrate
    else
        log "no migrate service defined, skipping migrations"
    fi
}

# Called inside "if", where set -e is suspended, so every step checks its own status.
start() {
    set_tag "$1" || return 1
    "${COMPOSE[@]}" pull --quiet api || return 1
    run_migrations || return 1
    "${COMPOSE[@]}" up -d --remove-orphans || return 1
}

log "rendering configuration from $PARAM_ROOT"
render_env "$PARAM_ROOT/stack" .env
render_env "$PARAM_ROOT/app" app.env

previous="$(cat "$LAST_GOOD_FILE" 2>/dev/null || true)"
log "deploying $TAG (last good: ${previous:-none})"

if start "$TAG" && wait_healthy; then
    echo "$TAG" >"$LAST_GOOD_FILE"
    docker image prune -f >/dev/null
    log "deployed $TAG"
    exit 0
fi

log "deploy of $TAG failed"
"${COMPOSE[@]}" logs --tail 50 api || true
if [[ -n "$previous" && "$previous" != "$TAG" ]]; then
    log "rolling back to $previous"
    start "$previous" && wait_healthy && log "rolled back to $previous" || log "rollback failed"
fi
exit 1

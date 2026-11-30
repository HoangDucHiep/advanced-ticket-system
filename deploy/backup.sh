#!/usr/bin/env bash
# Nightly logical backup of Postgres to S3 (run by ticketsystem-backup.timer).
# BACKUP_BUCKET comes from /etc/ticketsystem/backup.env, written by Terraform user data.
set -euo pipefail
cd "$(dirname "$0")"

: "${BACKUP_BUCKET:?BACKUP_BUCKET is not set}"
key="postgres/$(date -u +%Y-%m-%dT%H%MZ).dump"

docker compose -f compose.prod.yml exec -T postgres pg_dump -U ticket -d ticketsystem --format=custom |
    aws s3 cp - "s3://$BACKUP_BUCKET/$key"

echo "backup written to s3://$BACKUP_BUCKET/$key"

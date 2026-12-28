#!/bin/sh
# pnpm db <command>: runs Flyway (info, migrate, validate, repair...) on the local database, starting it if needed.
# DATABASE=<name> picks another database, and creates it first if it isn't there.
cd "$(dirname "$0")/.." || exit 1
[ $# -gt 0 ] || { echo "Usage: pnpm db <info|migrate|validate|repair>"; exit 1; }
export DATABASE="${DATABASE:-app}"

docker compose up -d --wait postgres || exit 1
psql() { docker compose exec -T postgres psql -U app -d app "$@"; }
if [ -z "$(psql -tAc "SELECT 1 FROM pg_database WHERE datname = '$DATABASE'")" ]; then
  psql -qc "CREATE DATABASE \"$DATABASE\"" || exit 1
fi
exec docker compose run --rm -T flyway "$@"

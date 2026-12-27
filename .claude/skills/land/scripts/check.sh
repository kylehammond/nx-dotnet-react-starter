#!/bin/sh
# Runs everything CI runs, stopping at the first failure. Prints only what's needed.
cd "$(git rev-parse --show-toplevel)" || exit 1
docker info >/dev/null 2>&1 || { echo "Docker isn't running. Start it first."; exit 1; }

log=$(mktemp)
was_running=$(docker compose ps -q --status running postgres)
trap '[ -n "$was_running" ] || docker compose stop >/dev/null 2>&1; rm -f "$log"' EXIT

step() {
  name=$1; shift
  if "$@" >"$log" 2>&1; then echo "ok      $name"; else
    echo "FAILED  $name"; grep -v '^[[:space:]]*$' "$log" | tail -60; exit 1
  fi
}

export NX_TUI=false
nx() { pnpm nx "$@" --skip-nx-cache --output-style=static; }
step install pnpm install --frozen-lockfile
step build nx run-many -t build
step lint nx run-many -t lint
step test nx run-many -t test
step migrations dotnet ef migrations has-pending-model-changes --project libs/api/connectors/postgres/src --startup-project apps/api/src
step e2e nx run web:e2e
step e2e-container nx run web:e2e-container

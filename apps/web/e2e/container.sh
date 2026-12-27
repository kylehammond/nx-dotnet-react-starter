#!/bin/sh
# Runs the browser tests against the production container, with a throwaway database.
set -e
cd "$(dirname "$0")/../../.."
export POSTGRES_PASSWORD=e2e GITHUB_CLIENT_ID=e2e-client GITHUB_CLIENT_SECRET=e2e-secret
export ALLOWED_HOSTS=localhost BEHIND_PROXY=false APP_PORT=5180

compose() { docker compose --env-file /dev/null -p starter-e2e -f compose.production.yml -f apps/web/e2e/compose.e2e.yml "$@"; }
trap 'status=$?; [ $status = 0 ] || compose logs --tail 50; compose down -v --remove-orphans' EXIT

# Image downloads sometimes drop, so try those a few times.
retry() { "$@" || { sleep 5; "$@"; } || { sleep 15; "$@"; }; }
retry compose pull --ignore-buildable
retry compose build
compose up -d
curl -sf --retry 30 --retry-delay 1 --retry-all-errors -o /dev/null http://localhost:5180/health/ready

export E2E_BASE_URL=http://localhost:5180 PLAYWRIGHT_BROWSERS_PATH="$PWD/../.playwright-browsers"
pnpm --filter @starter/web exec playwright test

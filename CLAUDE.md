# CLAUDE.md

## What this is
A proof-of-concept whose real purpose is to **learn Claude Code**: worktrees, parallel/agentic workflows, and trying things out. The app itself is secondary; keep the domain trivial.

Explain Claude-Code-specific concepts briefly when they come up; don't explain general agentic coding.

## Constraints
- **Watch tokens.** Prefer targeted reads over broad exploration, keep sessions short and focused, avoid spawning subagents unless asked, and don't run more than ~2 parallel sessions at once.
- Stay inside `~/code` (see `~/code/CLAUDE.md`).

## Stack
- **Monorepo:** Nx + pnpm, with .NET and TypeScript projects side by side in `apps/` and `libs/`
- **Backend:** .NET 10 Web API with FastEndpoints (`apps/api`), Postgres 17 via `compose.yml`
- **Data:** Postgres in Docker; Flyway (open-source edition) runs SQL files that own the tables, EF Core + Npgsql queries them
- **Frontend:** Vite + React + Mantine in `apps/web`; typed API client in `libs/web/api-client`
- **Testing:** xUnit v3 (+ Shouldly) for .NET; Vitest for web unit/component; Playwright for e2e
- **Architecture:** feature-sliced everywhere (backend `Features/<Name>/`, frontend `features/<name>/`); no layer-first folders.

## pnpm rules (already in `pnpm-workspace.yaml` / `.npmrc`)
- 3-day `minimumReleaseAge`, `trustPolicy: no-downgrade`, `blockExoticSubdeps`; build scripts allowlisted via `allowBuilds` (add deliberately).
- `save-exact=true`, `engine-strict=true`. Never use npm/yarn. Don't loosen these to get an install through; ask first.
- `storeDir: ../.pnpm-store` is shared by all worktrees, which must be siblings under `~/code`.

## .NET rules
- Central package management: versions only in `Directory.Packages.props`; `.csproj` files use `PackageReference` without versions.
- SDK pinned in `global.json`. Solution file: `Starter.slnx`.
- Endpoints are FastEndpoints classes, one per file, inside their feature folder.

## Names
- **Folders:** kebab-case, except inside a .NET project, where folders match namespaces (`Features/Auth`). The build checks that.
- **Where things go:** `apps/` holds what we run. `libs/` holds what one app uses, in a folder named after that app: `libs/api` is only for the API, `libs/web` only for the web app. The web app can only import packages from `libs/web`, by name; lint and pnpm see to that.
- **Every project** has `project.json` at its top and its code in `src`. Tests live inside what they test: .NET tests in `tests` next to `src`; in web code, `*.test.ts(x)` beside the file and browser tests in `apps/web/e2e`. `pnpm nx test <name>` runs them.
- **A project's name is its path** within its app's folder: `libs/api/connectors/postgres` is `connectors-postgres` in Nx and `Connectors.Postgres` in .NET. npm packages are `@starter/<nx name>`.
- **.NET test projects** end in `.Tests`, belong to the same Nx project as the code, and get their setup from `Directory.Build.props`. The API depends on `connectors-*` in `project.json`, which covers new connectors; list any other .NET library it uses there too. Nx doesn't cache .NET builds (`"cache": false`), because `dotnet` already skips what hasn't changed.
- **Anything else internal** is called `starter` (Docker Compose, user secrets, solution file).
- **API features:** `Features/<Feature>/<Action>Endpoint.cs`, with the request and response in the same file. Code says login and logout; the screen says sign in and sign out.
- **Settings:** `Connectors:<Name>:<Setting>`.
- **Database:** snake_case, applied automatically. Spell out a column name only when that reads badly (`github_id`).
- **Web files:** a file named after one component is PascalCase (`LoginPage.tsx`); everything else is camelCase.
- Shared settings live in one place at the root: `Directory.Build.props`, `tsconfig.base.json`, `eslint.config.js`, `.editorconfig`. Project files hold only what's different.

## Connectors
- One project per outside system in `libs/api/connectors/<name>` (`Connectors.Postgres`, `Connectors.GitHub`, `Connectors.OpenMeteo`). Each owns its library, settings and setup; the API is the only place they meet. The build fails if a connector references any other project.
- A connector hides its library from the API with `PrivateAssets="compile;..."`. EF Core is the exception: features query `AppDbContext` directly, so don't add repositories.
- Add a connector only for a real outside system. Shared code that isn't about one gets its own project in `libs/api`, once two projects need it.
- The API tests cover connectors, against a real Postgres and stand-ins for the rest. Give a connector its own `tests` once it has logic of its own, such as retries, paging or mapping data.
- **Database changes are SQL first:** add `V<next>__<what_it_does>.sql` to `libs/api/connectors/postgres/migrations` and update the EF Core classes to match, then `pnpm db migrate`. `apps/api/tests/SchemaTests.cs` fails if the two differ, down to constraint and index names. Never edit a file that is on `main`; add a new one. Views and functions go in `R__<name>.sql`, which runs again whenever it changes. Don't use `dotnet ef`.

## Parallel work
- Work in this one folder. Only add a worktree when two tasks really need to run at once: `git worktree add ../starter-<task> -b <task>`, then `pnpm install` in it. Remove it once merged.
- `pnpm-lock.yaml`, `Directory.Packages.props`, `nx.json` and `pnpm-workspace.yaml` are conflict hotspots: change them minimally.

## Workflow
- Small commits. No PRs for now: `/land` checks finished work, pushes it straight to `main`, waits for CI and updates its card.
- While working, run just the checks that matter, e.g. `pnpm nx test web` or `pnpm nx test api`. `/land` runs them all.
- `apps/api/tests/SafetyRulesTests.cs` guards rules that new code must follow: what works without signing in, and what goes when an account is deleted. `apps/web/e2e/quality.spec.ts` checks accessibility; add new pages to it.
- To look for untested code: `pnpm nx run-many -t coverage` (results in `dist/coverage`). There's no target number; cover what would hurt if it broke.
- To move a card: `sh .claude/skills/land/scripts/board.sh <issue> "In Progress"`.

## API client
- Generated from the committed `libs/web/api-client/openapi.json`. After an API change run `pnpm nx run api-client:update-spec` (needs Docker), then `pnpm nx run api-client:generate`. The API tests and the `api-client` build fail if either is stale.

## Running it
- `pnpm dev`, or `/start` in Claude Code, starts the database, runs the migrations, and starts the API (port 5031) and the web app (port 5173, proxies `/api` to the API), and opens the browser. Ctrl+C stops what it started. The parts also run alone: `docker compose up -d`, `pnpm db migrate`, `pnpm nx serve api`, `pnpm nx serve web`.
- `pnpm nx run web:e2e` starts everything it needs on ports 5032 and 5174 with its own `app_e2e` database (needs Docker).

## Production
- `Dockerfile` builds one image: the API, serving the web app from `wwwroot`. `compose.production.yml` runs it locally with settings from `.env` (see `.env.example`). `pnpm nx run web:e2e-container` runs the browser tests against it.
- The API never changes tables. In production, the `migrations` image (Flyway with our SQL files, from the same `Dockerfile`) runs once before the new version starts, so keep migrations compatible with the version still running.
- The Content Security Policy in `apps/api/src/Hosting/SecurityHeaders.cs` allows only our own scripts and images. Loosen it only for something specific. Vite doesn't send it, so check new front-end libraries with `web:e2e-container`.
- `.dockerignore` lets files in by name: add new projects the image needs there and in the `Dockerfile`.

## Errors, logs and telemetry
- Every API error is a standard problem with a `traceId` (`Hosting/ErrorResponses.cs`). Let unexpected exceptions through: they're logged and become a 500 without details.
- In the web app, show failed calls with `ErrorAlert`. The router shows `PageError` when a page crashes; `ErrorBoundary` is the last resort. Browser errors are sent to `/api/browser-errors`, which logs them.
- Log with `[LoggerMessage]`. Never log query strings, tokens, or personal details beyond our own user ID.
- OpenTelemetry (`Hosting/Telemetry.cs`) is off unless `OTEL_EXPORTER_OTLP_ENDPOINT` is set. To look at it locally: `pnpm dev --telemetry`, then open http://localhost:18888.

## GitHub login
- The API runs the whole sign-in (`apps/api/src/Features/Auth/GitHubLogin.cs`) and sets an HttpOnly session cookie. The web app never sees a token; it asks `/api/auth/me` who is signed in.
- Sessions are rows in Postgres (`SessionStore.cs`): the cookie holds only a random key, stored as a hash. Deleting a row signs that browser out.
- Local setup, once: create an OAuth app at https://github.com/settings/developers with homepage `http://localhost:5173` and callback `http://localhost:5173/api/auth/github/callback`. Then, in `apps/api/src`: `dotnet user-secrets set "Connectors:GitHub:ClientId" "<id>"` and `dotnet user-secrets set "Connectors:GitHub:ClientSecret" "<secret>"`. Never put the secret in the repo.
- On a Mac the keys can live in Keychain instead (see `README.md`); `apps/api/serve.sh` looks there first.
- Tests use stand-ins for outside services: `apps/api/tests/Fake*.cs` and `apps/web/e2e/stand-ins.mjs`.

- `Connectors:GitHub:AllowedUserIds` limits who can sign in (`AllowedUsers.cs`). Empty means anyone with a GitHub account.
- After the sign-in, `next` takes people to the page they wanted. Only our own pages are allowed.

## Accounts and audit
- Record what happens to an account as an `AuditEvent`, saved together with the change itself. Only add events, and never put names or other personal details in them: they outlive the account.
- Anything that belongs to a user has a foreign key to `users` with cascade delete, so deleting the account removes it, and every query filters on `SessionStore.UserId(User)`. Answer 404 for someone else's things, and test it.

## Web conventions
- Call the API with the `$api` hooks from `apps/web/src/shared/api/client.ts`. Routes are defined in code in `apps/web/src/app/router.tsx`; features own their pages.
- Don't give a page the same address as an API endpoint (`/items`). In production the API also answers without `/api`, so it would reply instead of the page. Only `web:e2e-container` shows this.

## Good to know
- TypeScript is 6.0.3 in `apps/web` (typescript-eslint doesn't support 7 yet) and 5.9 in `libs/web/api-client` (`openapi-typescript` doesn't support 6 yet).
- `pnpm add` has ignored `save-exact` before: check that new versions have no `^`.
- API integration tests need Docker running.
- Playwright browsers live in `~/code/.playwright-browsers` (set by the `e2e` target). After a Playwright update, run `PLAYWRIGHT_BROWSERS_PATH=~/code/.playwright-browsers pnpm --filter @starter/web exec playwright install chromium`.

## Tracking work
- Tasks, ideas and status live in this repo's GitHub issues and on the "Work board" project. Don't add plan or to-do files to the repo.

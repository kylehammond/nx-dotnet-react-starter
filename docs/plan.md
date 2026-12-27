# Plan

Goal: see how fast Claude Code can take a pre-architected scaffold to a working, tested, feature-sliced full stack. The domain is incidental; order of work doesn't matter.

Status legend: [ ] todo, [~] in progress, [x] done

## Done
- [x] Nx + pnpm monorepo with supply-chain guardrails
- [x] .NET 10 API baseline (FastEndpoints, `/health`), `libs/dotnet/building-blocks`
- [x] xUnit v3 + Shouldly + NSubstitute test project (smoke test)
- [x] Postgres 17 in `docker-compose.yml`
- [x] Web shell (`feat/web-shell`): Vite + React + Mantine, feature-sliced skeleton, Vitest, Playwright smoke. Notes: TypeScript pinned to 6.0.3 (typescript-eslint doesn't support 7 yet); Playwright browsers live in `~/code/.playwright-browsers` (set in the `e2e` target); `pnpm add` ignored `save-exact`, so versions were un-caret'd by hand

- [x] `feat/api-auth`: EF Core + Npgsql + `InitialAuth` migration (`apps/api/Migrations`, applied on startup in Development; `dotnet ef` is a local tool), auth slice in `apps/api/Features/Auth` (`POST /auth/register`, `POST /auth/login` returning a JWT, `GET /auth/me` bearer-protected), integration tests in `libs/dotnet/api.tests` (Testcontainers Postgres 17, needs Docker), pg healthcheck in compose
- [x] `feat/api-openapi`: OpenAPI document served by `FastEndpoints.Swagger` at `/swagger/v1/swagger.json` (`SwaggerDocument` + `UseOpenApi` in `Program.cs`); integration test in `libs/dotnet/api.tests/OpenApiTests.cs` checks the auth paths and the bearer scheme on `/auth/me`
- [x] `feat/api-client`: typed client in `libs/web/api-client` (`@app/api-client`, `openapi-typescript` + `openapi-fetch`), generated from the committed `openapi.json`. After an API change run `pnpm nx run api-client:update-spec` (needs Docker), then `pnpm nx run api-client:generate`; the API tests and the `api-client` build fail if either is stale. The package uses TypeScript 5.9 because `openapi-typescript` doesn't support 6

## Target scaffold
- **API:** feature-sliced `apps/api/Features/<Name>/`; EF Core + Npgsql against the compose Postgres; migrations; integration tests (xUnit v3, real Postgres, e.g. Testcontainers or the compose DB)
- **Web:** `apps/web` Vite + React + TS + Mantine; feature-sliced (`app/`, `features/`, `shared/`); Vitest (+ Testing Library) for unit/component tests; Playwright for e2e
- **Docker:** compose for local dev (Postgres now; API container optional later)
- **Nx:** build/test/lint targets for every project so `nx affected` works

## Worktrees (already created, both clean at the scaffold commit)
Run `git merge main` in each first to pick up `CLAUDE.md` and this plan.

| Worktree | Branch | Scope (owns these paths) |
|---|---|---|
| `~/code/cct-api` | `feat/api-auth` | `apps/api/**`, `libs/dotnet/**`, `Directory.Packages.props`, `docker-compose.yml`: EF Core + Npgsql + migrations, a first feature slice (auth as the placeholder feature), xUnit v3 integration tests |
| `~/code/cct-web` | `feat/web-shell` | `apps/web/**`, `libs/web/**`, `playwright` config, minimal root `package.json` / `pnpm-workspace.yaml` edits: Vite + React + Mantine app shell, feature-sliced skeleton, Vitest, Playwright smoke test |

Only the lockfile and package manifests overlap; keep those edits minimal.

## After both merge
- [ ] Wire the web shell to a real API feature; Playwright e2e against the running stack
- [ ] CI running Nx affected build/test (and Playwright)
- [ ] Try a custom slash command / hook / skill in `.claude/` once a repeated workflow shows up

## Claude Code things to try
- One session per worktree; plan mode (Shift+Tab) before each big task
- `/context` and `/cost` to see where tokens go
- `/code-review` on a branch before merging

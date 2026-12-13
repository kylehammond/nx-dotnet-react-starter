# Plan

Status legend: [ ] todo, [~] in progress, [x] done

## Done
- [x] Nx + pnpm monorepo scaffold with supply-chain guardrails
- [x] .NET 10 API baseline (FastEndpoints, `/health`), building-blocks lib + smoke tests
- [x] Postgres via docker-compose

## Toy domain (assumption, change freely)
"Tasks": a to-do list. Trivial on purpose; the learning is in the workflow, not the domain.

## First parallel round (2 worktrees, disjoint paths)

| Task | Branch / worktree | Owns | Done when |
|---|---|---|---|
| **web-scaffold** | `web-scaffold` / `../cct-web` | `apps/web/**`, `libs/web/**`, root `package.json`/`pnpm-workspace.yaml` (minimal) | Vite + React + TS + Mantine app builds via `pnpm nx build web`; feature-sliced skeleton (`features/`, `shared/`, `app/`); a placeholder page rendering a Mantine component |
| **api-tasks-slice** | `api-tasks` / `../cct-api` | `apps/api/Features/Tasks/**`, `libs/dotnet/**`, `Directory.Packages.props` (minimal), tests | FastEndpoints CRUD for Tasks backed by Postgres (EF Core), integration tests passing, OpenAPI exposed |

Why these two: no shared source files, so merges are clean. The only overlap is lockfile / package props, which are append-only edits.

## Second round (after round 1 merges)
- [ ] Generate a typed TS client from the API's OpenAPI doc (`libs/web/api-client`)
- [ ] `web-tasks-feature`: Tasks feature slice in the frontend using the client
- [ ] CI (GitHub Actions) running Nx affected build/test
- [ ] Optional: try a custom slash command / hook / skill in `.claude/` once a repeated workflow shows up

## Claude Code things to try along the way
- Worktrees: one session per worktree; compare how `/clear` vs. fresh sessions affect token use
- Plan mode (Shift+Tab) before the first big task in each worktree
- `/context` and `/cost` checks to see where tokens go
- `/code-review` on a branch before merging

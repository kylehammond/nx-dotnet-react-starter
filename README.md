# nx-dotnet-react-starter

A small full-stack starter: a .NET API and a React web app in one Nx monorepo, with types shared from the API to the browser.

**This is an experiment.** It was built with [Claude Code](https://claude.com/claude-code) to see how quickly it could turn a planned architecture into a working, tested app. The app itself is deliberately tiny: sign in with GitHub, save places, and see their live weather forecast. It isn't production-ready or maintained as a template.

## What's inside

| Area | Tools |
|---|---|
| API | .NET 10, FastEndpoints, EF Core, Postgres 17 |
| Web | React 19, TypeScript, Vite, Mantine, TanStack Router and Query |
| Sign-in | GitHub OAuth handled by the API, with an HttpOnly session cookie |
| Tests | xUnit with Testcontainers, Vitest, Playwright |
| Monorepo | Nx, pnpm |

A few things worth a look:

- **Typed from end to end.** The web client is generated from the API's OpenAPI document. If the two drift apart, the API tests or the client build fail.
- **No tokens in the browser.** The API runs the whole sign-in, so page scripts never see one. Sessions live in Postgres, so signing out really ends them. See [`GitHubLogin.cs`](apps/api/src/Features/Auth/GitHubLogin.cs).
- **One connector per outside system.** Postgres, GitHub and [Open-Meteo](https://open-meteo.com/) each have their own project in [`libs/api/connectors`](libs/api/connectors), and the build fails if they reach into each other or the API.
- **Organized by feature,** not by layer, in both the API and the web app.
- **Cautious dependencies.** New npm versions must be at least three days old, and install scripts are blocked unless allowed.

## Run it

You need the .NET 10 SDK, Node 24 or later, pnpm and Docker.

```sh
pnpm install
docker compose up -d
pnpm nx serve api   # http://localhost:5031
pnpm nx serve web   # http://localhost:5173, in a second terminal
```

To sign in, create a [GitHub OAuth app](https://github.com/settings/developers) with homepage `http://localhost:5173` and callback `http://localhost:5173/api/auth/github/callback`, then save its keys outside the repo:

```sh
cd apps/api/src
dotnet user-secrets set "Connectors:GitHub:ClientId" "<id>"
dotnet user-secrets set "Connectors:GitHub:ClientSecret" "<secret>"
```

On a Mac you can keep the keys in Keychain instead. Each command asks for the value:

```sh
security add-generic-password -U -s nx-starter-github -a ClientId -w
security add-generic-password -U -s nx-starter-github -a ClientSecret -w
pnpm nx run api:serve-keychain   # instead of: pnpm nx serve api
```

To see logs, traces and metrics while you work:

```sh
docker compose --profile telemetry up -d
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 pnpm nx serve api   # then open http://localhost:18888
```

## Run it like production

One container serves the API and the web app. It runs as a non-root user on a read-only file system, and the database is updated by a separate step before the app starts.

```sh
cp .env.example .env   # then fill it in
docker compose -f compose.production.yml up --build   # http://localhost:8080
```

Sign-in needs a GitHub OAuth app whose callback is `http://localhost:8080/api/auth/github/callback`.

Before putting it on the internet, you still need:

- **HTTPS** from a proxy or host in front. Set `BEHIND_PROXY=true` so the app sees the real address, and `ALLOWED_HOSTS` to your domain.
- **A secret store** for the keys in `.env`.
- **A list of who can sign in,** in `ALLOWED_GITHUB_USER_IDS`. Without one, anyone with a GitHub account can.
- **Database backups.** Set `KEY_CERTIFICATE_FILE` too, so the keys that protect sessions are encrypted in the database and its backups.
- **Health checks** pointed at `/health` (running) and `/health/ready` (running, with its database). They must send your domain as the host name, or be added to `ALLOWED_HOSTS`.

## Test it

```sh
pnpm nx run-many -t build lint test
pnpm --filter @starter/web exec playwright install chromium   # once
pnpm --filter @starter/web exec playwright test
sh apps/web/e2e/container.sh   # the same browser tests against the production container
```

The API and browser tests need Docker. They use stand-ins for GitHub and the weather service, so no keys are needed.

## License

[MIT](LICENSE). The weather data comes from [Open-Meteo](https://open-meteo.com/) under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), so keep the credit on the weather page. Its free service is for non-commercial use.

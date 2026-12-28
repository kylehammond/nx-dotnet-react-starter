# nx-dotnet-react-starter

A small full-stack starter: a .NET API and a React web app in one Nx monorepo, with types shared from the API to the browser.

**This is an experiment.** It was built with [Claude Code](https://claude.com/claude-code) to see how quickly it could turn a planned architecture into a working, tested app. The app itself is deliberately tiny: sign in with GitHub, save places and see their live weather forecast, and keep a shopping list with links that search the shops. It isn't production-ready or maintained as a template.

## What's inside

| Area | Tools |
|---|---|
| API | .NET 10, FastEndpoints, EF Core |
| Database | Postgres 17, with SQL migrations run by Flyway |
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

You need the .NET 10 SDK, Node 24 or later, pnpm and Docker. On Windows, use WSL, because some of the scripts need a Unix shell. A weekly [check](.github/workflows/onboarding.yml) follows these steps on a clean Linux machine.

```sh
pnpm dev
```

That installs packages, starts the database, creates its tables, starts the API and web app, and opens http://localhost:5173. Ctrl+C stops it all. Postgres and Flyway run in Docker, so there's nothing else to install. Without the keys below you'll only see the sign-in page.

To sign in, create a [GitHub OAuth app](https://github.com/settings/developers) with homepage `http://localhost:5173` and callback `http://localhost:5173/api/auth/github/callback`, then save its keys outside the repo:

```sh
cd apps/api/src
dotnet user-secrets set "Connectors:GitHub:ClientId" "<id>"
dotnet user-secrets set "Connectors:GitHub:ClientSecret" "<secret>"
```

On a Mac you can keep the keys in Keychain instead, and the API finds them there. Each command asks for the value:

```sh
security add-generic-password -U -s nx-starter-github -a ClientId -w
security add-generic-password -U -s nx-starter-github -a ClientSecret -w
```

To see logs, traces and metrics while you work:

```sh
pnpm dev --telemetry   # also opens http://localhost:18888
```

## Change the database

The tables are defined by numbered SQL files in [`libs/api/connectors/postgres/migrations`](libs/api/connectors/postgres/migrations). [Flyway](https://documentation.red-gate.com/fd) runs the ones a database hasn't had yet, in order, and remembers them in a table called `flyway_schema_history`. This uses its open-source edition, which needs no license key.

1. Add the next file, such as `V3__add_note_to_saved_places.sql` (two underscores).
2. Update the matching C# class in `libs/api/connectors/postgres/src`. A test fails if the two differ.
3. Run it. `pnpm dev` does this too, each time it starts.

```sh
pnpm db info       # what has run, and what is waiting
pnpm db migrate    # run what is waiting
pnpm db validate   # check that nobody edited a file after it ran
```

Never edit a file that others may have run: add a new one instead. If you edited one by mistake, put it back. `pnpm db repair` only corrects Flyway's records, not the tables.

## Run it like production

One container serves the API and the web app. It runs as a non-root user on a read-only file system, and Flyway updates the database in a separate step before the app starts.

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

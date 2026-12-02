# Development

Wisp is a .NET app built on [NetCord](https://netcord.dev), with Postgres through Entity Framework Core, Redis, and [Aspire](https://aspire.dev) for running it locally. The optional [dashboard](./guide/dashboard) is a SvelteKit app served by an ASP.NET Core API.

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Aspire CLI](https://aspire.dev)
- Docker
- A Discord bot for testing, set up like in [Getting started](./guide/getting-started#_1-create-the-bot). Use a separate one from your real bot.
- For the dashboard: [Node.js](https://nodejs.org) 26 and [pnpm](https://pnpm.io/installation), as for the [docs](#docs). In your test application's **OAuth2** settings, add `http://localhost:8080/api/v1/auth/callback` and `https://localhost:8443/api/v1/auth/callback` as redirects.

## Running it

```sh
aspire run
```

This starts:

- Postgres, with [pgweb](https://github.com/sosedoff/pgweb)
- Redis, with [Redis Insight](https://redis.io/insight/)
- the [REST proxy](./guide/scaling#share-rate-limits)
- the bot
- the API and the dashboard, together at `http://localhost:8080` and `https://localhost:8443`, with the API's reference under `/api/reference`
- these docs

It also opens the Aspire dashboard with logs, traces and metrics for all of them. The first time, Aspire asks for the bot token and the test application's client ID and secret.

::: tip
Logging in to the dashboard uses Secure cookies. Chrome and Firefox accept them on `http://localhost:8080`; Safari doesn't, so use `https://localhost:8443` there
:::

## Tests

```sh
dotnet test
```

Tests run against a real Postgres and Redis, which Aspire starts in Docker, so Docker has to be running. The API's tests replace Discord with a fake, so they don't need a bot or a login.

The dashboard has its own tests, which fake the API in the browser:

```sh
cd src/Wisp.Dashboard
pnpm install
pnpm check            # types, including the e2e mocks against the generated API client
pnpm test:unit --run  # Vitest
pnpm test:e2e         # Playwright; downloads Chromium the first time
```

## Project layout

| Path                        | What's in it                                                                                             |
| --------------------------- | -------------------------------------------------------------------------------------------------------- |
| `src/Wisp.Gateway`          | The bot itself. Each feature lives in `Features/`, with its commands, gateway events and services.       |
| `src/Wisp.API`              | The dashboard's API: Discord login, and serving the built dashboard. Endpoints live in `Endpoints/`.     |
| `src/Wisp.Dashboard`        | The dashboard, a SvelteKit app. `pnpm gen:api` regenerates its API client from the running API.          |
| `src/libs/Wisp.Discord`     | NetCord setup shared by features: interaction handling, settings cards, REST helpers and the REST proxy. |
| `src/libs/Wisp.Persistence` | The database: entities, configuration and migrations.                                                    |
| `src/libs/Wisp.Redis`       | Redis setup shared by the bot and the API, including the cache.                                          |
| `aspire/`                   | The Aspire app host for local runs, and shared service defaults like telemetry and health checks.        |
| `tests/`                    | Tests.                                                                                                   |
| `docs/`                     | This site.                                                                                               |

## Docs

The docs are a [VitePress](https://vitepress.dev) site in `docs/`. They need two more tools:

- [Node.js](https://nodejs.org)
- [pnpm](https://pnpm.io/installation)

Then:

```sh
cd docs
pnpm install
pnpm dev
```

## Releases

Pushing a `v*.*.*` tag runs the tests, then builds the container images (`wisp` for the bot, `wisp-dashboard` for the dashboard) and creates a GitHub release. The version tags and `latest` are only added once both images are built, so a version always has both or neither. Stable versions also publish these docs, once the image is out, since they show its tag. Versions with a suffix, like `v1.0.0-beta.1`, are prereleases: they get an image and a release, but don't update `latest` or the docs.

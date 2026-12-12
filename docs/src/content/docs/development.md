---
title: Development
description: Running Wisp locally, testing it and making a release.
---

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Aspire CLI](https://aspire.dev)
- Docker
- Node.js 26 and pnpm 12, for the dashboard and these docs

## Running locally

Wisp needs its own Discord application for development. Create one as in
[Getting started](/guide/getting-started/#1-create-the-discord-application), with this
redirect URL:

```
http://localhost:8080/api/v1/auth/callback
```

Give Aspire the application's details. It keeps them as user secrets of the AppHost project:

```sh
dotnet user-secrets --project src/Wisp.AppHost set Parameters:discord-token <bot token>
dotnet user-secrets --project src/Wisp.AppHost set Parameters:discord-client-id <client id>
dotnet user-secrets --project src/Wisp.AppHost set Parameters:discord-client-secret <client secret>
```

Then start everything:

```sh
aspire run
```

This starts Postgres, Redis, the bot and the dashboard, with the API and dashboard both
served at [localhost:8080](http://localhost:8080). The Aspire dashboard, with logs and
traces of everything, is at [localhost:10000](http://localhost:10000).

## Project layout

| Path                        | What's in it                                       |
| --------------------------- | -------------------------------------------------- |
| `src/Wisp`                  | The app: one process running the bot and the API   |
| `src/Wisp.API`              | The HTTP API, built with FastEndpoints             |
| `src/Wisp.Gateway`          | Handling Discord gateway events and scheduled jobs |
| `src/libs/Wisp.Features`    | The features themselves: Temp Voice, member counts |
| `src/libs/Wisp.Persistence` | The database: EF Core entities and migrations      |
| `src/libs/Wisp.Redis`       | Redis setup and locks                              |
| `src/Wisp.Dashboard`        | The dashboard, a SvelteKit app                     |
| `src/Wisp.AppHost`          | The Aspire setup for local development             |
| `tests`                     | Tests for the API and for `Wisp.Features`          |
| `docs`                      | This site, built with Starlight                    |

## Tests

```sh
dotnet test
```

The .NET tests start their own Postgres and Redis in Docker, so Docker has to be running. They
don't talk to Discord: the API tests replace the Discord-facing services with mocks, and the
`Wisp.Features` tests use an in-memory stand-in for Discord's API.

The dashboard has unit tests and browser tests against a mocked API:

```sh
cd src/Wisp.Dashboard
pnpm exec vitest run       # unit tests
pnpm exec playwright test  # browser tests
```

## Changing the API

The dashboard's API client is generated from the API's OpenAPI document. With the app
running, regenerate it after changing an endpoint:

```sh
cd src/Wisp.Dashboard
pnpm gen:api
```

## Changing the database

After changing an entity, add a migration:

```sh
dotnet ef migrations add <Name> --project src/libs/Wisp.Persistence --startup-project src/Wisp
```

Wisp applies migrations when it starts.

## These docs

```sh
cd docs
pnpm install
pnpm dev
```

Pushing changes under `docs/` to `main` publishes the site.

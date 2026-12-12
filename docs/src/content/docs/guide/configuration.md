---
title: Configuration
description: Every setting Wisp reads, in one table.
---

Wisp is configured with environment variables. A double underscore (`__`) separates the parts
of a setting's name, so `Discord__Token` is the setting `Discord:Token`.

## Settings

| Environment variable          | Required | Description                                                                                                  |
| ----------------------------- | -------- | ------------------------------------------------------------------------------------------------------------ |
| `Discord__Token`              | Yes      | The bot token, from the **Bot** page of your Discord application.                                            |
| `Discord__ClientId`           | Yes      | The client ID, from the **OAuth2** page. Used to log in and to build the "add to server" link.               |
| `Discord__ClientSecret`       | Yes      | The client secret, from the **OAuth2** page.                                                                 |
| `ConnectionStrings__database` | Yes      | The Postgres connection string, for example `Host=postgres;Database=wisp;Username=wisp;Password=...`.        |
| `ConnectionStrings__redis`    | Yes      | The Redis connection string, for example `redis:6379`, or `redis:6379,password=...` if Redis has a password. |
| `ASPNETCORE_HTTP_PORTS`       | No       | The port Wisp listens on inside the container. Defaults to `8080`.                                           |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | No       | An OpenTelemetry collector to send logs, traces and metrics to, for example `http://otel-collector:4317`.    |
| `Logging__LogLevel__Default`  | No       | How much Wisp logs: `Debug`, `Information` (the default), `Warning` or `Error`.                              |
| `Updates__Check`              | No       | `false` stops Wisp from checking GitHub for new releases. See [Updating](/guide/operations/#updating).       |
| `Discord__MessageContent`     | No       | `true` lets [workflows](/features/workflows/) read what messages say. Turn on **Message Content Intent** first. |

Wisp stops at startup if a required setting is missing.

## The Discord application

The setup is in [Getting started](/guide/getting-started/#1-create-the-discord-application).
To recap what Wisp needs from it:

- **Server Members Intent** turned on, on the **Bot** page
- **Message Content Intent** too, only if you set `Discord__MessageContent` to `true`
- a redirect URL on the **OAuth2** page: your domain followed by `/api/v1/auth/callback`
- **Administrator** permission in each server, which the invite link asks for. Wisp creates,
  moves and deletes channels and moves members between them.

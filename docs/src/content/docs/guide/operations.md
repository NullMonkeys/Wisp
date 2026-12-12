---
title: Running Wisp
description: Updating, backups, health checks and removing Wisp from a server.
---

## Updating

Each release is published as an image tagged with its version (`1.4.2`), its minor version
(`1.4`) and `latest`. The [releases page](https://github.com/NullMonkeys/Wisp/releases) lists
what changed.

```sh
docker compose pull wisp
docker compose up -d wisp
```

Wisp updates its database tables itself when it starts. To stay on a minor version and only
get its fixes, use a tag like `ghcr.io/nullmonkeys/wisp:1.4` instead of `latest`.

:::caution
Since workflows were added, Wisp needs **Message Content Intent** as well as **Server Members
Intent**. Turn it on in the [Discord Developer Portal](https://discord.com/developers/applications),
on your application's **Bot** page, before you update. Without it, Discord refuses the
connection and Wisp stops at startup.
:::

The footer of the landing page shows which version is running, and links to the newer release
when there is one. To find out, Wisp asks GitHub for the latest release at most every 30 minutes.
Pre-releases don't count. Set `Updates__Check=false` to turn this off; the footer then only shows
the running version.

## Backups

Everything worth keeping is in Postgres. Back it up with `pg_dump`:

```sh
docker compose exec postgres pg_dump --username wisp wisp > wisp.sql
```

This includes the keys Wisp encrypts your users' Discord logins with, so keep backups as safe as
the database itself. Restoring a backup without them logs everyone out and stops their API keys
until they log in again.

Redis only holds login sessions and caches, so it doesn't need a backup.

## Health checks

The image checks itself every 30 seconds by calling `/readyz`, and `docker compose ps` shows
the result. Wisp counts as healthy when it can reach Postgres and Redis, is connected to
Discord, and its background jobs are running. It gets 30 seconds to start before failed checks
count.

| Endpoint   | Answers `200 Healthy` when                                   |
| ---------- | ------------------------------------------------------------ |
| `/healthz` | the process is running                                       |
| `/readyz`  | Postgres, Redis, the Discord connection and jobs are all fine |

Otherwise they answer `503 Unhealthy`.

Docker on its own doesn't restart an unhealthy container. Keep `restart: unless-stopped`: if
Discord can't be reached when Wisp starts, Wisp exits, and the restart policy brings it back.

## Removing Wisp from a server

Kick the bot from the server. Wisp then forgets the server: its settings, the temp channels it
was tracking and its member counts are deleted. The channels Wisp made in Discord stay, so
turn [Temp Voice](/features/temp-voice/) off first if you want them gone.

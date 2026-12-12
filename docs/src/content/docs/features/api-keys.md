---
title: API keys
description: Using Wisp's API from your own scripts and tools.
---

An API key lets your own code use Wisp's API as you. It can read your servers and change their
settings, like you can in the dashboard.

## Creating a key

Open **Settings** from the menu under your name, and click **Create key** under **API keys**.

- **Name**: so you can tell your keys apart.
- **Expires**: after 30 days, 90 days, 1 year, or never.

Wisp shows the key once, right after you create it. Copy it then; Wisp only keeps a hash of
it and can't show it again. The table only shows how each key starts, like `wisp_3f9a1c7e…`.

You can have up to 10 keys. Expired keys don't count, so delete them when you're done with them.

## Using a key

Send the key in the `Authorization` header:

```sh
curl https://wisp.example.com/api/v1/users/@me \
  --header "Authorization: Bearer wisp_…"
```

The API reference at `/api/reference` on your Wisp lists every endpoint. Keys only work with the
ones marked **ApiKey**:

- `GET /api/v1/users/@me`
- `GET /api/v1/users/@me/guilds`
- `GET /api/v1/guilds/{id}` and its channels, roles, emojis and stickers
- `GET` and `PUT /api/v1/guilds/{id}/join-roles`
- `GET` and `PUT /api/v1/guilds/{id}/temp-voice`, and `GET /api/v1/guilds/{id}/temp-voice/events`

A key can only reach the servers you can manage. It can't create, list or delete keys; do that
in the dashboard.

## Using a key with an AI assistant

Wisp has an [MCP](https://modelcontextprotocol.io) server at `/api/mcp`, so assistants like
Claude can read your servers and change their settings. It only accepts API keys; your dashboard
login doesn't work there. For example, with Claude Code:

```sh
claude mcp add --transport http wisp https://wisp.example.com/api/mcp \
  --header "Authorization: Bearer wisp_…"
```

| Tool                  | Does                                                   |
| --------------------- | ------------------------------------------------------ |
| `get_current_user`    | Who the key belongs to                                 |
| `list_guilds`         | Your servers, and which ones Wisp can manage           |
| `get_guild`           | A server's details and member counts for the last week |
| `list_guild_channels` | A server's channels                                    |
| `list_guild_roles`    | A server's roles                                       |
| `list_guild_emojis`   | A server's emojis                                      |
| `list_guild_stickers` | A server's stickers                                    |
| `get_join_roles`      | Join Roles settings                                    |
| `update_join_roles`   | Turn Join Roles on or off and pick the roles           |
| `get_temp_voice`      | Temp Voice settings                                    |
| `toggle_temp_voice`   | Turn Temp Voice on or off                              |
| `list_workflows`      | A server's workflows, their status and last run        |
| `get_workflow`        | One workflow with its nodes and wires                  |
| `toggle_workflow`     | Turn a published workflow on or off                    |
| `list_workflow_runs`  | A workflow's recent runs and what each step did        |

The live temp voice events are only in the API, not over MCP. Workflows are edited and
published in the dashboard.

## When a key stops working

Wisp answers `401 Unauthorized` and says why in `detail`:

- **The key was deleted, or is wrong.** Check you copied all of it.
- **The key expired.** Create a new one.
- **Wisp can no longer reach your Discord account.** This happens when you remove Wisp from
  **Authorized Apps** in Discord. Log in to the dashboard again and your keys work again.

Logging out of the dashboard doesn't affect your keys. To stop a key, delete it; it stops
working right away.

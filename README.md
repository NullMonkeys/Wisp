<p align="center">
  <img src="docs/public/wisp-logo-rounded.png" alt="Wisp" width="128" height="128">
</p>

<h1 align="center">Wisp</h1>

<p align="center">
  A small, self-hosted Discord bot
  <br>
  <a href="https://wisp.docs.nullmonkeys.com">Docs</a> · <a href="https://wisp.docs.nullmonkeys.com/guide/getting-started">Getting started</a> · <a href="https://github.com/NullMonkeys/Wisp/releases">Releases</a>
</p>

It started because we needed temporary voice channels and didn't want to rely on a third-party bot for that, so we built our own. More small features will follow.

## Running

Wisp runs as one container next to Postgres and Redis. Setup, configuration and how each feature works are in the **[docs](https://wisp.docs.nullmonkeys.com)**:

- [Getting started](https://wisp.docs.nullmonkeys.com/guide/getting-started): create the bot, run it with Docker Compose, invite it
- [Configuration](https://wisp.docs.nullmonkeys.com/guide/configuration): every setting in one table

## Development

Requires the [.NET 11 SDK](https://dotnet.microsoft.com/download), the [Aspire CLI](https://aspire.dev) and Docker.

```sh
aspire run    # starts Postgres, Redis, bot
dotnet test
```

More in [Development](https://wisp.docs.nullmonkeys.com/development).

## License

[MIT](LICENSE)

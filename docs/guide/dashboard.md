# Dashboard

The dashboard is an optional website for Wisp. You log in with Discord, see the servers you manage, and add Wisp to them. It runs as a second container next to the bot and shares its Postgres, Redis and bot token. The bot works the same without it.

You need:

- Wisp running as in [Getting started](./getting-started).
- A domain with HTTPS and a reverse proxy in front of the dashboard, like [Caddy](https://caddyserver.com), nginx or Traefik. Logins only work over HTTPS.

The examples below use `wisp.example.com`; use your own domain instead.

## 1. Set up login with Discord

The dashboard logs people in through the same Discord application as your bot.

1. In the [Discord Developer Portal](https://discord.com/developers/applications), open your bot's application and go to **OAuth2**.
2. Copy the **Client ID**, then click **Reset Secret** and copy the **Client Secret**. Like the bot token, anyone with the secret can act as your application.
3. Under **Redirects**, add `https://wisp.example.com/api/v1/auth/callback` and save.

Add both to your `.env`:

```sh
# .env
DISCORD_CLIENT_ID=your-client-id
DISCORD_CLIENT_SECRET=your-client-secret
```

## 2. Run it

The bot and the dashboard both call Discord with your bot token. Discord limits how fast a token can call its API, and each container only counts its own calls, so together they can go over the limit and get the bot blocked for a while. A [rate limiting proxy](./scaling#share-rate-limits) keeps one count for both.

Add the proxy and the dashboard to the `services:` in your `docker-compose.yaml`:

```yaml-vue
  rest-proxy:
    image: ghcr.io/twilight-rs/http-proxy:latest
    restart: unless-stopped
    environment:
      DISCORD_TOKEN: ${DISCORD_TOKEN}

  dashboard:
    image: ghcr.io/nullmonkeys/wisp-dashboard:{{ $theme.imageTag }}
    restart: unless-stopped
    environment:
      Discord__Token: ${DISCORD_TOKEN}
      Discord__ClientId: ${DISCORD_CLIENT_ID}
      Discord__ClientSecret: ${DISCORD_CLIENT_SECRET}
      ConnectionStrings__database: Host=postgres;Database=wisp;Username=wisp;Password=${POSTGRES_PASSWORD}
      ConnectionStrings__redis: redis:6379
      Discord__RestProxy: http://rest-proxy
      ASPNETCORE_FORWARDEDHEADERS_ENABLED: "true"
    ports:
      - "127.0.0.1:8080:8080"
    depends_on:
      wisp:
        condition: service_healthy
      rest-proxy:
        condition: service_started
```

And point the bot at the same proxy, in the `wisp` service you already have:

```yaml
  wisp:
    environment:
      # ...as before, plus:
      Discord__RestProxy: http://rest-proxy
    depends_on:
      # ...as before, plus:
      rest-proxy:
        condition: service_started
```

If you already run a proxy for [several instances](./scaling), use that one instead: there must be exactly one per bot token.

Then start it:

```sh
docker compose up -d
```

It waits for the bot to be healthy, so the bot sets up the database first.

## 3. Put it behind HTTPS

Point your reverse proxy at port `8080`. With Caddy, which gets the HTTPS certificate on its own, that's all of your `Caddyfile`:

```
wisp.example.com {
	reverse_proxy 127.0.0.1:8080
}
```

Open `https://wisp.example.com` and log in. Discord asks you once to let Wisp see your username, avatar and server list.

::: warning
`ASPNETCORE_FORWARDEDHEADERS_ENABLED` makes the dashboard trust the `X-Forwarded-Proto` header from your proxy, so it knows the site is on HTTPS. Without it, logging in fails because Discord rejects the `http://` address. Anyone who can reach port `8080` directly could send that header too, which is why the example only opens the port on `127.0.0.1`. If your proxy runs in the same compose file, leave out `ports:` and point the proxy at `dashboard:8080`.
:::

## Using it

The servers page lists the servers you own or are an administrator of, split by whether Wisp is in them yet. **Add** opens Discord's page for inviting Wisp, with the same permissions as the [invite link](./getting-started#_3-invite-it), and the server moves up once you come back.

Logins last 7 days, then you log in again. Logins are kept in Redis, along with the keys that protect them, which is why the Redis in [Getting started](./getting-started) has a volume: without it, everyone is logged out whenever Redis restarts.

## Settings

The dashboard is configured with environment variables, like [the bot](./configuration).

| Variable                              | Default       | Description                                                                                                                          |
| ------------------------------------- | ------------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| `Discord__ClientId`                   | **required**  | Your application's client ID, from **OAuth2** in the developer portal.                                                               |
| `Discord__ClientSecret`               | **required**  | Your application's client secret.                                                                                                    |
| `Discord__Token`                      | **required**  | Your bot's token, the same one the bot uses.                                                                                         |
| `ConnectionStrings__database`         | **required**  | The same Postgres connection string as the bot.                                                                                      |
| `ConnectionStrings__redis`            | **required**  | The same Redis address as the bot.                                                                                                   |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `false`       | Set to `true` behind a reverse proxy. See [step 3](#_3-put-it-behind-https).                                                         |
| `Discord__RestProxy`                  | **required**  | URL of the [rate limiting proxy](./scaling#share-rate-limits) the bot also uses, like `http://rest-proxy`. See [step 2](#_2-run-it). |
| `Logging__LogLevel__Default`          | `Information` | How much the dashboard logs: `Debug`, `Information`, `Warning` or `Error`.                                                           |
| `OTEL_EXPORTER_OTLP_ENDPOINT`         | none          | Sends logs, traces and metrics to an [OpenTelemetry](https://opentelemetry.io/) collector at this address.                           |

The dashboard serves the website and its API (under `/api`) on port `8080`, with the same `/healthz` and `/readyz` [health checks](./configuration#health-checks) as the bot. `/readyz` checks Postgres and Redis, and the image checks it on its own, so `docker compose ps` shows whether the dashboard is healthy.

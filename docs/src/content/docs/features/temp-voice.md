---
title: Temp Voice
description: Voice channels that show up when members need them, and go away when they're empty.
---

Temp Voice gives every member a voice channel of their own, whenever they want one, without
empty channels piling up.

## How it works

1. Wisp adds a **Temp Voice** category with a `[+] Create channel` voice channel, the hub.
2. A member joins the hub. Wisp creates a voice channel named after them, like
   **Alex's room**, and moves them into it. They own it.
3. Others join it like any other voice channel.
4. When the last person leaves, Wisp deletes the channel.

Channels are named after the member's server nickname, or their display name if they have
none.

Each member has at most one channel. If they join the hub while their channel still exists,
Wisp moves them back into it instead of making another.

## Turning it on and off

Open your server in the dashboard, go to **Temp Voice** and use the switch.

- **On** creates the category and the hub.
- **Off** deletes every temp channel, then the hub and the category.

## Permissions

Wisp needs to manage channels and move members, which the **Administrator** permission it's
invited with covers. If a member leaves voice before Wisp can move them into their new
channel, Wisp deletes the channel again.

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

## Owning a channel

The member who gets a channel runs it. On their own channel they can:

- rename it, and change its bitrate and user limit
- change its permissions, for example to lock it or let only certain roles or people in
- move, mute and deafen the people in it

Wisp remembers what changed on a member's channel and starts their next one the same way,
even after the old one was deleted. Settings nobody changed keep following the defaults: a
member who never renamed their channel still gets one named after them, and changes you
make to the **Temp Voice** category's permissions still reach their next channel.

If the server has lost boosts since, Wisp lowers a remembered bitrate to what the server
allows. Overwrites for roles that were deleted are skipped. If Discord still rejects the
remembered settings, Wisp makes a channel with the defaults instead.

## Turning it on and off

Open your server in the dashboard, go to **Temp Voice** and use the switch.

- **On** creates the category and the hub.
- **Off** deletes every temp channel, then the hub and the category.

## Permissions

Wisp needs to manage channels and move members, which the **Administrator** permission it's
invited with covers. If a member leaves voice before Wisp can move them into their new
channel, Wisp deletes the channel again.

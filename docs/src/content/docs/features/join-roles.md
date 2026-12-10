---
title: Join Roles
description: Give new members roles automatically when they join.
---

Join Roles gives every new member the roles you pick, so nobody has to hand them out.

## How it works

1. Open your server in the dashboard, go to **Join Roles** and click **Enable**.
2. Pick up to 25 roles and click **Save**.
3. A member joins. Wisp gives them every role you picked.

If your server uses **rules screening**, Wisp waits until the member accepts the rules before
giving them anything. Giving roles earlier would let them skip the screening.

Bots that join don't get join roles.

:::caution
Wisp gives all join roles in one request that sets the member's whole role list. If another
bot also gives roles to new members, one of you can overwrite what the other gave. Don't use
another bot for join roles alongside Wisp.
:::

## Which roles Wisp can give

Discord only lets Wisp give roles that are **below its own highest role**. Wisp won't save a
role it can't give:

- roles at or above Wisp's highest role
- roles managed by an integration or another bot, like a booster role
- `@everyone`

If you move a role above Wisp later, Wisp skips it for new members and gives the rest. If you
delete a role, Wisp removes it from the list.

## Permissions

Wisp needs to manage roles, which the **Administrator** permission it's invited with covers.
To give a role, drag Wisp's role above it in **Server Settings → Roles**.

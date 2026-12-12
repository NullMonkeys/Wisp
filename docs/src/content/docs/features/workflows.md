---
title: Workflows
description: Build your own automations by connecting triggers, conditions and actions.
---

Workflows let you build small automations yourself. Put a trigger, conditions and actions on a
canvas and connect them, and Wisp runs the steps in order every time the trigger fires.

## How it works

1. Open your server in the dashboard, go to **Workflows** and click **New workflow**.
2. Name it and pick what starts it.
3. Add nodes from **Add node**, or right-click the canvas. Drag from a pin to another pin to
   connect them.
4. Click **Test run** to try it, then **Publish** to turn it on.

## Nodes

Every workflow has one **trigger**:

- **Member joins server**: runs for every new member. If your server uses rules screening, it
  runs once they accept the rules.
- **Voice activity**: runs when someone joins, leaves or moves between voice channels. You can
  limit it to one channel.
- **Schedule**: runs on a cron schedule in the time zone you pick. `30 19 * * 5` is every Friday
  at 19:30.

**Conditions** ask a yes or no question and take one of two paths:

- **Account age**: is the member's Discord account older than a number of days?
- **Has role**: does the member have a role?

**Actions** do something in Discord:

- **Send message** in a channel
- **Create channel**, text or voice, optionally private
- **Add role** and **Remove role**

Bots that trigger a workflow are skipped unless you turn **Skip bots** off.

## Pins and wires

Solid wires set the order steps run in. Dashed wires hand a value from one step to a later one,
like the member who joined or the channel a step created. Pins only connect to pins of the same
shape.

Text fields can use placeholders. Writing `{member}` in a message adds a `{member}` input to the
node; connect a member to it and Wisp mentions them. `{member.name}` writes their name instead,
and `{channel}` links a channel. When an earlier step already gives a value with that name, Wisp
connects it for you.

## Drafts and publishing

A new workflow is a **draft**. Drafts never run, and the editor saves them as you go.

**Publish** checks the workflow and makes it live. The first publish also turns it on. After
that, your edits go into a draft again and members keep getting the published version until
you publish the changes, or discard them. Moving nodes around doesn't count as a change.

The switch next to a published workflow turns it off without unpublishing it.

**Test run** runs the draft once with you as the example member. It's a dry run: conditions
are checked, but actions only say what they would have done.

## Runs

**Runs** lists each workflow's last 50 runs. Pick one to see the path it took on the canvas and
what each step did. When a step fails, the run stops there and says why.

## Limits

- 25 workflows per server
- 50 nodes per workflow
- A run stops after 30 seconds

## Permissions

Actions use the **Administrator** permission Wisp is invited with. To give or take a role,
Wisp's role must be above it in **Server Settings → Roles**.

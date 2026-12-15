---
title: Workflows
description: Build your own automations by connecting triggers, conditions and actions.
---

Workflows let you build small automations yourself. Put a trigger, conditions and actions on a
canvas and connect them, and Wisp runs the steps in order every time the trigger fires.

## How it works

1. Open your server in the dashboard, go to **Workflows** and click **New workflow**.
2. Name it. The editor opens empty.
3. Click **Add trigger** to pick what starts it. Add more nodes from **Add node**, or
   right-click the canvas. Drag from a pin to another pin to connect them.
4. Click **Test run** to try it, then **Publish** to turn it on.

## Nodes

Every workflow has one **trigger**:

| Trigger | Runs when | Gives |
| --- | --- | --- |
| Member joins server | someone joins, after rules screening if your server uses it | member, member count |
| Member leaves server | someone leaves, is kicked or banned | member, member count |
| Member joins voice | someone joins a voice channel, or moves into it | member, channel, people in it |
| Member leaves voice | someone leaves a voice channel, or moves out of it | member, channel, people in it |
| Message sent | someone sends a message | member, channel, message, text |
| Message deleted | a message is deleted | channel |
| Reaction added | someone reacts to a message | member, channel, message, emoji |
| Reaction removed | someone takes their reaction off | member, channel, message, emoji |
| Role created, Role deleted | a role is created or deleted | name, and the role when it's created |
| Channel created, Channel deleted | a channel or category is created or deleted | name, and the channel when it's created |
| Cron schedule | a cron expression matches, like `30 19 * * 5` for Fridays at 19:30 | time |
| Repeat | every few minutes, hours or days after you publish; 5 minutes at the shortest | time |

Most triggers can be limited to one channel, and the reaction triggers to one message and one
emoji. A message link works as well as its ID. Bots are skipped unless you turn **Skip bots**
off, and Wisp never reacts to its own messages.

**Conditions** ask a yes or no question and take one of two paths:

| Condition | Asks |
| --- | --- |
| Has role | does the member have a role? |
| User is | is the member one of the users you list by ID? |
| Is a bot | is the member a bot? |
| Time in server | did the member join more than a number of days ago? |
| Account age | is the member's Discord account older than a number of days? |
| Channel type | is the channel a text, voice, stage, announcement, forum, thread or category channel? |
| People in voice | are at least, exactly or at most a number of people in a voice channel? |
| Is in voice channel | is the member in a voice channel right now? |
| Compare text | does the text contain, equal or start with a value? Case doesn't matter. |
| Compare numbers | is one number bigger, smaller or equal to another, like the member count or the people in a voice channel? |
| Random chance | Yes some percent of the time |
| Cooldown | has the cooldown run out? Says Yes once, then No until the time is up. Connect a member to give each member their own cooldown. |

**Actions** do something in Discord:

- **Send message** in a channel
- **Create channel**, text or voice, optionally private
- **Add roles**, one or more at once, and **Remove role**
- **Add reaction** to a message, with an emoji you type or one from a reaction trigger
- **Remove all reactions** from a message

Member joins with Add roles gives new members their roles. Reaction added with Add roles, and
Reaction removed with Remove role, make reaction roles.

## Pins and wires

Solid wires set the order steps run in. Dashed wires hand a value from one step to a later one,
like the member who joined or the channel a step created. Pins only connect to pins of the same
shape.

Text fields can use placeholders. Writing `{member}` in a message adds a `{member}` input to the
node; connect a member to it and Wisp mentions them. `{member.name}` writes their name instead,
`{channel}` links a channel, and `{emoji}` shows an emoji. When an earlier step already gives a value with that name, Wisp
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

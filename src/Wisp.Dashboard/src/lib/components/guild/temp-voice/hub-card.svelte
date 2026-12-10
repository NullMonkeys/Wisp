<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import type {
		GetGuildChannelsResponse,
		GetTempVoiceConfigResponse
	} from '#lib/api/v1/types.gen.ts';

	import { fade } from 'svelte/transition';
	import { ms } from './motion.ts';
	import {
		IconAlertTriangle,
		IconExternalLink,
		IconFolder,
		IconVolume
	} from '@tabler/icons-svelte';

	let {
		guildId,
		config,
		channels,
		recreating,
		onrecreate,
		onrefresh
	}: {
		guildId: string;
		config: GetTempVoiceConfigResponse;
		channels: GetGuildChannelsResponse | null;
		recreating: boolean;
		onrecreate: () => void;
		/** reload the channel list */
		onrefresh: () => void;
	} = $props();

	// the API caches the guild's channel list for this long (GuildDataService)
	const CHANNEL_CACHE_MS = 2 * 60_000;

	const updatedFormat = new Intl.DateTimeFormat(undefined, { month: 'short', day: 'numeric' });

	// names come from Discord by id, so renames made in Discord show up here.
	// `undefined` = we couldn't load the channel list, `null` = the channel isn't in it
	let hub = $derived(
		channels ? (channels.voice.find((c) => c.id === config.channelId) ?? null) : undefined
	);
	let category = $derived(
		channels ? (channels.categories.find((c) => c.id === config.categoryId) ?? null) : undefined
	);
	let missing = $derived(hub === null || category === null);

	// right after a change the cached list may not have the new channels yet, so a missing
	// channel only counts as gone once any list cached before the change has expired
	let settledAt = $derived(config.updatedAt ? Date.parse(config.updatedAt) + CHANNEL_CACHE_MS : 0);
	let now = $state(Date.now());
	let syncing = $derived(missing && now < settledAt);

	$effect(() => {
		const wait = settledAt - Date.now();
		if (wait <= 0) return;
		const timer = setTimeout(() => {
			now = Date.now();
			if (missing) onrefresh();
		}, wait + 1_000);
		return () => clearTimeout(timer);
	});
</script>

{#snippet row(label: string, Icon: typeof IconVolume, name: string | null | undefined)}
	<div class="flex items-center justify-between gap-2">
		<dt class="text-muted-foreground">{label}</dt>
		{#if name === null && syncing}
			<dd
				in:fade={{ duration: ms(200) }}
				class="inline-flex h-6 items-center gap-1.5 rounded-md bg-muted px-2 font-medium text-muted-foreground"
			>
				<Spinner class="size-3.5" />
				Syncing…
			</dd>
		{:else if name === null}
			<dd
				in:fade={{ duration: ms(200) }}
				class="inline-flex h-6 items-center gap-1.5 rounded-md bg-amber-400/15 px-2 font-medium text-amber-700 dark:text-amber-300"
			>
				<IconAlertTriangle class="size-3.5" />
				Not found
			</dd>
		{:else}
			<dd
				in:fade={{ duration: ms(200) }}
				class="inline-flex h-6 min-w-0 items-center gap-1.5 rounded-md bg-muted px-2 font-medium"
			>
				<Icon class="size-3.5 shrink-0 text-muted-foreground" />
				<span class="truncate">{name ?? 'Unknown channel'}</span>
			</dd>
		{/if}
	</div>
{/snippet}

<Card.Root size="sm">
	<Card.Header>
		<Card.Title>Hub</Card.Title>
		<Card.Description>Members join this to get a channel</Card.Description>
	</Card.Header>
	<Card.Content class="flex flex-col gap-2">
		<dl class="flex flex-col gap-2">
			{@render row('Join to create', IconVolume, hub === null ? null : hub?.name)}
			{@render row('Category', IconFolder, category === null ? null : category?.name)}
		</dl>
		{#if syncing}
			<p class="text-muted-foreground">
				Discord’s channel list is cached for up to 2 minutes, so new channels can take a moment to
				show up.
			</p>
		{:else if missing}
			<p class="text-muted-foreground">
				Wisp can’t find this in Discord’s channel list, which can lag up to 2 minutes behind. If it
				was deleted, recreate the hub.
			</p>
		{/if}
	</Card.Content>
	<Card.Footer class="mt-auto justify-between gap-2">
		{#if missing && !syncing}
			<span class="inline-flex" in:fade={{ duration: ms(200) }}>
				<Button size="sm" disabled={recreating} onclick={onrecreate}>
					{#if recreating}<Spinner data-icon="inline-start" />{/if}
					Recreate hub
				</Button>
			</span>
		{:else}
			<span class="inline-flex" in:fade={{ duration: ms(200) }}>
				<Button
					variant="outline"
					size="sm"
					href="https://discord.com/channels/{guildId}/{config.channelId}"
					target="_blank"
					rel="noopener noreferrer"
				>
					Open in Discord
					<IconExternalLink data-icon="inline-end" />
				</Button>
			</span>
		{/if}
		{#if config.updatedAt}
			<span class="text-muted-foreground">
				Updated {updatedFormat.format(new Date(config.updatedAt))}
			</span>
		{/if}
	</Card.Footer>
</Card.Root>

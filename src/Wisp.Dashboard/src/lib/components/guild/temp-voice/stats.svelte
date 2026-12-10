<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Avatar from '#lib/components/ui/avatar/index.ts';
	import { Skeleton } from '#lib/components/ui/skeleton/index.ts';

	import type { TempChannelInfo } from '#lib/api/v1/types.gen.ts';

	import { fade } from 'svelte/transition';
	import { flip } from 'svelte/animate';
	import { ms, pop, popOut } from './motion.ts';
	import RollingNumber from './rolling-number.svelte';

	let {
		channels,
		loading
	}: {
		// `null` until the first snapshot arrives
		channels: TempChannelInfo[] | null;
		// `false` once we've given up connecting, so the placeholders stop pulsing
		loading: boolean;
	} = $props();

	const MAX_AVATARS = 6;

	let members = $derived(channels?.flatMap((c) => c.members) ?? []);
	let busiest = $derived(
		channels?.reduce<TempChannelInfo | null>(
			(top, c) => (!top || c.members.length > top.members.length ? c : top),
			null
		) ?? null
	);

	let busiestText = $derived(
		busiest ? `Busiest: ${busiest.name} (${busiest.members.length})` : 'None open'
	);
	let extra = $derived(members.length - MAX_AVATARS);
</script>

{#snippet value(n: number)}
	{#if channels}
		<p class="text-3xl leading-tight font-semibold" in:fade={{ duration: ms(200) }}>
			<RollingNumber value={n} />
		</p>
	{:else if !loading}
		<p
			class="text-3xl leading-tight font-semibold text-muted-foreground"
			in:fade={{ duration: ms(200) }}
		>
			–
		</p>
	{:else}
		<Skeleton class="h-9 w-12" />
	{/if}
{/snippet}

<Card.Root size="sm">
	<Card.Header>
		<Card.Title>Channels in use</Card.Title>
		<Card.Description>Right now</Card.Description>
	</Card.Header>
	<Card.Content class="flex flex-1 flex-col gap-3">
		{@render value(channels?.length ?? 0)}
		<p class="mt-auto truncate text-muted-foreground">
			{#if !channels}
				&nbsp;
			{:else}
				{#key busiestText}
					<span in:fade={{ duration: ms(200) }}>{busiestText}</span>
				{/key}
			{/if}
		</p>
	</Card.Content>
</Card.Root>

<Card.Root size="sm">
	<Card.Header>
		<Card.Title>Members talking</Card.Title>
		<Card.Description>Across all temp channels</Card.Description>
	</Card.Header>
	<Card.Content class="flex flex-1 flex-col gap-3">
		{@render value(members.length)}
		<div class="mt-auto flex min-h-6 items-center gap-2">
			{#if !channels}
				&nbsp;
			{:else if members.length}
				<Avatar.Group class="relative">
					{#each members.slice(0, MAX_AVATARS) as member (member.id)}
						<!-- a wrapper, since transitions can't go on a component -->
						<span
							class="flex rounded-full ring-2 ring-card"
							in:pop
							out:popOut
							animate:flip={{ duration: ms(250) }}
						>
							<Avatar.Root size="sm" title={member.name}>
								<Avatar.Image src={member.avatarUrl} alt={member.name} />
								<Avatar.Fallback>{member.name[0]?.toUpperCase()}</Avatar.Fallback>
							</Avatar.Root>
						</span>
					{/each}
				</Avatar.Group>
				{#if extra > 0}
					{#key extra}
						<span class="text-muted-foreground" in:fade={{ duration: ms(200) }}>+{extra} more</span>
					{/key}
				{/if}
			{:else}
				<span class="text-muted-foreground" in:fade={{ duration: ms(200) }}>Nobody yet</span>
			{/if}
		</div>
	</Card.Content>
</Card.Root>

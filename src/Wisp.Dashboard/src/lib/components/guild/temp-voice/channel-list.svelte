<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Avatar from '#lib/components/ui/avatar/index.ts';
	import * as Empty from '#lib/components/ui/empty/index.ts';
	import { Badge } from '#lib/components/ui/badge/index.ts';
	import { Skeleton } from '#lib/components/ui/skeleton/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import type { TempChannelInfo } from '#lib/api/v1/types.gen.ts';
	import type { TempVoiceStreamStatus } from '#lib/temp-voice.svelte.ts';

	import { fade, slide } from 'svelte/transition';
	import { flip } from 'svelte/animate';
	import { flash, memberIn, memberOut, ms } from './motion.ts';
	import { IconClock, IconCrown, IconPlugConnectedX, IconVolume } from '@tabler/icons-svelte';

	let {
		channels,
		status
	}: {
		// `null` until the first snapshot arrives
		channels: TempChannelInfo[] | null;
		status: TempVoiceStreamStatus;
	} = $props();

	const badges: Record<TempVoiceStreamStatus, { label: string; dot?: string; spinner?: string }> = {
		live: { label: 'Live', dot: 'bg-green-500' },
		connecting: { label: 'Connecting…', spinner: 'text-muted-foreground' },
		reconnecting: { label: 'Reconnecting…', spinner: 'text-amber-500' },
		offline: { label: 'Offline', dot: 'bg-destructive' }
	};
	let badge = $derived(badges[status]);

	// oldest first, the way Discord lists them
	let sorted = $derived(
		channels?.toSorted((a, b) => Date.parse(a.createdAt) - Date.parse(b.createdAt)) ?? []
	);

	// keep channel ages fresh without a re-render from the server
	let now = $state(Date.now());
	$effect(() => {
		const timer = setInterval(() => (now = Date.now()), 30_000);
		return () => clearInterval(timer);
	});

	function age(createdAt: string) {
		const minutes = Math.floor((now - Date.parse(createdAt)) / 60_000);
		if (minutes < 1) return 'Just now';
		if (minutes < 60) return `${minutes} min`;
		const hours = Math.floor(minutes / 60);
		return minutes % 60 ? `${hours} h ${minutes % 60} min` : `${hours} h`;
	}
</script>

<Card.Root size="sm" class="pb-1">
	<Card.Header>
		<Card.Title>Temp channels</Card.Title>
		<Card.Description>Channels members made from the hub, with who’s in them</Card.Description>
		<Card.Action>
			<Badge variant="outline" class="text-muted-foreground">
				{#if badge.spinner}
					<Spinner role="presentation" aria-hidden="true" class="size-3 {badge.spinner}" />
				{:else}
					<span class="size-1.5 {badge.dot}" class:live={status === 'live'}></span>
				{/if}
				{#key badge.label}
					<span in:fade={{ duration: ms(200) }}>{badge.label}</span>
				{/key}
			</Badge>
		</Card.Action>
	</Card.Header>

	{#if !channels && status === 'offline'}
		<Empty.Root class="border-t py-10">
			<Empty.Header>
				<Empty.Media variant="icon" class="rounded-full">
					<IconPlugConnectedX class="text-muted-foreground" />
				</Empty.Media>
				<Empty.Title>Couldn’t load live channels</Empty.Title>
				<Empty.Description>Reload the page to try again.</Empty.Description>
			</Empty.Header>
		</Empty.Root>
	{:else if !channels}
		<ul class="flex flex-col" aria-busy="true" aria-label="Loading channels">
			{#each { length: 3 }, i (i)}
				<li class="flex flex-col gap-2 border-t px-3 py-2.5">
					<div class="flex items-center gap-2">
						<Skeleton class="size-4" />
						<Skeleton class="h-4 w-40" />
						<Skeleton class="ml-auto h-4 w-14" />
					</div>
					<div class="flex gap-1.5 pl-6">
						<Skeleton class="h-6 w-20 rounded-full" />
						<Skeleton class="h-6 w-16 rounded-full" />
					</div>
				</li>
			{/each}
		</ul>
	{:else}
		<div in:fade={{ duration: ms(200) }}>
			<ul class="flex flex-col">
				{#each sorted as channel (channel.id)}
					<li class="border-t" transition:slide={{ duration: ms(250) }}>
						<div class="flex flex-col gap-2 px-3 py-2.5" in:flash>
							<div class="flex min-w-0 items-center gap-2">
								<IconVolume class="size-4 shrink-0 text-muted-foreground" />
								<span class="min-w-0 flex-1 truncate text-sm font-medium">
									{#key channel.name}
										<span in:fade={{ duration: ms(300) }}>{channel.name}</span>
									{/key}
								</span>
								<span class="inline-flex items-center gap-1 text-muted-foreground tabular-nums">
									<IconClock class="size-3.5" />
									{age(channel.createdAt)}
								</span>
							</div>
							<ul aria-label="Members" class="relative flex flex-wrap gap-1.5 pl-6">
								{#each channel.members as member (member.id)}
									<li
										class="inline-flex h-6 items-center gap-1.5 rounded-full bg-muted/50 pr-2 pl-0.5 ring-1 ring-foreground/5"
										in:memberIn={{ key: member.id }}
										out:memberOut={{ key: member.id }}
										animate:flip={{ duration: ms(250) }}
									>
										<Avatar.Root class="size-5">
											<Avatar.Image src={member.avatarUrl} alt="" />
											<Avatar.Fallback class="text-[0.625rem]">
												{member.name[0]?.toUpperCase()}
											</Avatar.Fallback>
										</Avatar.Root>
										{member.name}
										{#if member.id === channel.ownerId}
											<IconCrown class="size-3.5 text-amber-500" aria-label="Owner" />
										{/if}
									</li>
								{/each}
							</ul>
						</div>
					</li>
				{/each}
			</ul>

			<!-- waits for the last channel to start collapsing so the card doesn't jump -->
			{#if sorted.length === 0}
				<div in:slide={{ duration: ms(250), delay: ms(150) }} out:slide={{ duration: ms(200) }}>
					<Empty.Root class="border-t py-10">
						<Empty.Header>
							<Empty.Media variant="icon" class="rounded-full">
								<IconVolume class="text-muted-foreground" />
							</Empty.Media>
							<Empty.Title>No temp channels right now</Empty.Title>
						</Empty.Header>
					</Empty.Root>
				</div>
			{/if}
		</div>
	{/if}
</Card.Root>

<style>
	.live {
		animation: blink 2s steps(1, end) infinite;
	}

	@keyframes blink {
		80% {
			opacity: 0.25;
		}
	}

	@media (prefers-reduced-motion: reduce) {
		.live {
			animation: none;
		}
	}
</style>

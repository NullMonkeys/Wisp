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
	import {
		IconCrown,
		IconHeadphonesOff,
		IconMicrophoneOff,
		IconPlugConnectedX,
		IconScreenShare,
		IconVolume
	} from '@tabler/icons-svelte';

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

<Card.Root size="sm" class="pb-0">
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
		<ul class="flex flex-col gap-1 border-t p-2" aria-busy="true" aria-label="Loading channels">
			{#each { length: 2 }, i (i)}
				<li class="flex flex-col">
					<div class="flex h-8 items-center gap-2 px-2">
						<Skeleton class="size-4" />
						<Skeleton class="h-4 w-36" />
						<Skeleton class="ml-auto h-3 w-10" />
					</div>
					<div class="ml-4 flex flex-col border-l pl-3.75">
						{#each { length: 2 - i }, j (j)}
							<div class="flex h-7 items-center gap-2">
								<Skeleton class="size-5 rounded-full" />
								<Skeleton class="h-3.5 w-24" />
							</div>
						{/each}
					</div>
				</li>
			{/each}
		</ul>
	{:else}
		<div in:fade={{ duration: ms(200) }}>
			<ul class="flex flex-col">
				{#each sorted as channel (channel.id)}
					<li
						class="px-2 pt-1 first:border-t first:pt-2 last:pb-2"
						transition:slide={{ duration: ms(250) }}
					>
						<div class="flex flex-col rounded-md pb-1" in:flash>
							<div class="flex h-8 min-w-0 items-center gap-2 px-2">
								<IconVolume class="size-4 shrink-0 text-muted-foreground" />
								<span class="min-w-0 flex-1 truncate text-sm font-medium">
									{#key channel.name}
										<span in:fade={{ duration: ms(300) }}>{channel.name}</span>
									{/key}
								</span>
								<span class="shrink-0 text-xs text-muted-foreground tabular-nums">
									{age(channel.createdAt)}
								</span>
							</div>
							<ul aria-label="Members" class="relative ml-4 flex flex-col border-l pl-3.75">
								{#each channel.members as member (member.id)}
									<li
										class="flex h-7 min-w-0 items-center gap-2"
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
										<span class="truncate text-sm text-muted-foreground">{member.name}</span>
										{#if member.id === channel.ownerId}
											<IconCrown
												class="size-3.5 shrink-0 text-muted-foreground"
												aria-label="Owner"
											/>
										{/if}
										{#if member.streaming || member.deafened || member.muted}
											<span
												class="ml-auto flex shrink-0 items-center gap-1 pr-2 text-muted-foreground"
											>
												{#if member.streaming}
													<IconScreenShare class="size-3.5" aria-label="Streaming" />
												{/if}
												{#if member.deafened}
													<IconHeadphonesOff class="size-3.5" aria-label="Deafened" />
												{:else if member.muted}
													<IconMicrophoneOff class="size-3.5" aria-label="Muted" />
												{/if}
											</span>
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

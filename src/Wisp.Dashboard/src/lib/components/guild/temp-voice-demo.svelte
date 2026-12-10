<script lang="ts">
	import { IconCrown, IconVolume } from '@tabler/icons-svelte';
	import { crossfade, fade, slide } from 'svelte/transition';
	import { flip } from 'svelte/animate';
	import { prefersReducedMotion } from 'svelte/motion';

	type Member = { name: string; color: string };
	type Channel = { owner: Member; members: Member[] };
	type Step = { create: Member[]; channels: Channel[]; ms: number };

	const alex: Member = { name: 'Alex', color: 'oklch(0.7 0.09 250)' };
	const mia: Member = { name: 'Mia', color: 'oklch(0.75 0.09 20)' };
	const sam: Member = { name: 'Sam', color: 'oklch(0.72 0.09 150)' };
	const leo: Member = { name: 'Leo', color: 'oklch(0.78 0.09 80)' };

	const own = (owner: Member, ...others: Member[]): Channel => ({
		owner,
		members: [owner, ...others]
	});

	const steps: Step[] = [
		{ create: [], channels: [], ms: 1200 },
		{ create: [alex], channels: [], ms: 1200 },
		{ create: [], channels: [own(alex)], ms: 1600 },
		{ create: [], channels: [own(alex, mia)], ms: 1400 },
		{ create: [sam], channels: [own(alex, mia)], ms: 1200 },
		{ create: [], channels: [own(alex, mia), own(sam)], ms: 1600 },
		{ create: [], channels: [own(alex, mia), own(sam, leo)], ms: 2000 },
		{ create: [], channels: [own(alex), own(sam, leo)], ms: 1400 },
		{ create: [], channels: [own(sam, leo)], ms: 1600 },
		{ create: [], channels: [], ms: 1400 }
	];

	// with reduced motion, hold the busiest frame instead of looping
	const still = 6;

	let index = $state(0);
	let reduced = $derived(prefersReducedMotion.current);
	let step = $derived(reduced ? steps[still] : steps[index]);

	$effect(() => {
		if (reduced) return;
		const timer = setTimeout(() => (index = (index + 1) % steps.length), steps[index].ms);
		return () => clearTimeout(timer);
	});

	const [send, receive] = crossfade({
		duration: 400,
		fallback: (node) => fade(node, { duration: 200 })
	});

	// take a leaving member out of the flow so the list doesn't jump while they fly away
	function leave(node: HTMLElement, params: { key: string }) {
		const transition = send(node, params);
		node.style.position = 'absolute';
		return transition;
	}
</script>

{#snippet avatar(member: Member)}
	<span
		class="grid size-5 shrink-0 place-items-center rounded-full text-[10px] font-semibold text-black/70"
		style:background-color={member.color}
	>
		{member.name[0]}
	</span>
{/snippet}

{#snippet voice(name: string, members: Member[], owner?: Member)}
	<div class="flex h-6 items-center gap-1.5 px-2 text-muted-foreground">
		<IconVolume class="size-4 shrink-0" />
		<span class="truncate">{name}</span>
	</div>
	<ul class="relative flex flex-col pl-8">
		{#each members as member (member.name)}
			<li
				class="flex h-6 items-center gap-2"
				in:receive|global={{ key: member.name }}
				out:leave|global={{ key: member.name }}
				animate:flip={{ duration: 300 }}
			>
				{@render avatar(member)}
				{member.name}
				{#if member === owner}
					<IconCrown class="size-3.5 text-muted-foreground" />
				{/if}
			</li>
		{/each}
	</ul>
{/snippet}

<div
	class="-mx-2 h-44 overflow-hidden select-none"
	role="img"
	aria-label="Members join [+] Create channel and Wisp gives each of them a voice channel of their own. Friends join those channels, and Wisp deletes each one once it's empty"
>
	<div class="flex flex-col" aria-hidden="true">
		{@render voice('[+] Create channel', step.create)}
		{#each step.channels as channel (channel.owner.name)}
			<div transition:slide={{ duration: 250 }}>
				<div class="flash rounded-md">
					{@render voice(`${channel.owner.name}'s channel`, channel.members, channel.owner)}
				</div>
			</div>
		{/each}
	</div>
</div>

<style>
	/* a new channel lights up briefly, like Discord does */
	.flash {
		animation: flash 1.2s ease-out;
	}

	@keyframes flash {
		from {
			background-color: color-mix(in oklch, var(--foreground) 10%, transparent);
		}
		to {
			background-color: transparent;
		}
	}
</style>

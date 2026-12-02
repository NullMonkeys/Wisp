<script lang="ts">
	import { IconCrown, IconVolume } from '@tabler/icons-svelte';
	import { crossfade, fade } from 'svelte/transition';
	import { flip } from 'svelte/animate';
	import { prefersReducedMotion } from 'svelte/motion';

	type Member = { name: string; color: string };
	type Step = { create: Member[]; temp: Member[] | null; caption: string };

	const alex: Member = { name: 'Alex', color: 'oklch(0.7 0.09 250)' };
	const sam: Member = { name: 'Sam', color: 'oklch(0.72 0.09 150)' };
	const general: Member[] = [
		{ name: 'Robin', color: 'oklch(0.72 0.08 30)' },
		{ name: 'Kai', color: 'oklch(0.74 0.08 90)' }
	];

	const steps: Step[] = [
		{ create: [], temp: null, caption: 'Join [+] Create channel to get your own' },
		{ create: [alex], temp: null, caption: 'Alex joins [+] Create channel' },
		{ create: [], temp: [alex], caption: "Wisp creates Alex's channel and moves Alex into it" },
		{
			create: [],
			temp: [alex, sam],
			caption: 'Alex owns it, and can rename it, lock it or hand it over'
		},
		{ create: [], temp: [sam], caption: 'Alex leaves, Sam stays' },
		{ create: [], temp: null, caption: 'Once the last person leaves, the channel is deleted' }
	];

	let index = $state(0);
	let step = $derived(prefersReducedMotion.current ? steps[3] : steps[index]);

	$effect(() => {
		if (prefersReducedMotion.current) return;
		const timer = setInterval(() => (index = (index + 1) % steps.length), 2200);
		return () => clearInterval(timer);
	});

	const [send, receive] = crossfade({
		duration: 400,
		fallback: (node) => fade(node, { duration: 200 })
	});

	function leave(node: HTMLElement, params: { key: string }) {
		const transition = send(node, params);
		node.style.position = 'absolute';
		return transition;
	}
</script>

{#snippet channel(name: string, members: Member[], owner?: Member)}
	<div class="flex items-center gap-1.5 rounded-md px-2 py-1 text-muted-foreground">
		<IconVolume class="size-4 shrink-0" />
		<span class="truncate">{name}</span>
	</div>
	<ul class="relative flex flex-col gap-0.5 pb-1 pl-8">
		{#each members as member (member.name)}
			<li
				class="flex h-6 items-center gap-2"
				in:receive|global={{ key: member.name }}
				out:leave|global={{ key: member.name }}
				animate:flip={{ duration: 300 }}
			>
				<span
					class="grid size-5 place-items-center rounded-full text-[10px] font-semibold text-black/70"
					style:background-color={member.color}
				>
					{member.name[0]}
				</span>
				<span>{member.name}</span>
				{#if member === owner}
					<IconCrown class="size-3.5 text-muted-foreground" aria-label="Owner" />
				{/if}
			</li>
		{/each}
	</ul>
{/snippet}

<figure class="flex w-full max-w-80 flex-col gap-3 select-none md:w-80">
	<div
		class="h-64 rounded-lg bg-card p-3 text-sm ring-1 ring-foreground/10"
		role="img"
		aria-label="A Discord channel list where a member joins Create channel and gets their own voice channel"
	>
		<div aria-hidden="true">
			{@render channel('General', general)}

			<p class="mt-3 mb-1 px-2 text-xs text-muted-foreground">Temporary Voice</p>
			{@render channel('[+] Create channel', step.create)}
			{#if step.temp}
				<div transition:fade={{ duration: 200 }}>
					{@render channel("Alex's channel", step.temp, alex)}
				</div>
			{/if}
		</div>
	</div>

	<figcaption class="grid h-10 text-sm text-muted-foreground" aria-hidden="true">
		{#key step.caption}
			<span
				class="[grid-area:1/1]"
				in:fade={{ duration: 200, delay: 150 }}
				out:fade={{ duration: 150 }}
			>
				{step.caption}
			</span>
		{/key}
	</figcaption>
</figure>

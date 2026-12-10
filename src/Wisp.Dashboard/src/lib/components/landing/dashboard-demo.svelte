<script lang="ts">
	import {
		IconChevronDown,
		IconCrown,
		IconHash,
		IconLayoutDashboard,
		IconSelector,
		IconSettings,
		IconVolume
	} from '@tabler/icons-svelte';
	import { crossfade, fade, fly, slide } from 'svelte/transition';
	import { flip } from 'svelte/animate';
	import { prefersReducedMotion } from 'svelte/motion';

	type Member = { name: string; color: string };
	type Step = {
		target: 'rest' | 'switch';
		click?: boolean;
		enabled: boolean;
		create: Member[];
		temp: Member[] | null;
		caption: string;
		ms: number;
	};

	const alex: Member = { name: 'Alex', color: 'oklch(0.7 0.09 250)' };
	const sam: Member = { name: 'Sam', color: 'oklch(0.72 0.09 150)' };

	const off = { enabled: false, create: [], temp: null };
	const on = { enabled: true, create: [], temp: null };

	const steps: Step[] = [
		{ target: 'rest', ...off, caption: 'Every feature has its own page', ms: 1600 },
		{ target: 'switch', ...off, caption: 'Turn on Temp Voice', ms: 1000 },
		{
			target: 'switch',
			click: true,
			...on,
			caption: 'Wisp adds [+] Create channel to your server',
			ms: 2400
		},
		{ target: 'rest', ...on, create: [alex], caption: 'Alex joins [+] Create channel', ms: 1600 },
		{
			target: 'rest',
			...on,
			temp: [alex],
			caption: "Alex's channel shows up in the dashboard live",
			ms: 2400
		},
		{
			target: 'rest',
			...on,
			temp: [alex, sam],
			caption: 'So does everyone who joins it',
			ms: 2200
		},
		{
			target: 'rest',
			...on,
			caption: 'Once the last person leaves, the channel is deleted',
			ms: 2400
		},
		{ target: 'switch', ...on, caption: 'Turn it off any time', ms: 1000 },
		{
			target: 'switch',
			click: true,
			...off,
			caption: 'and Wisp removes what it added',
			ms: 2400
		}
	];

	let index = $state(0);
	let reduced = $derived(prefersReducedMotion.current);
	let step = $derived(reduced ? steps[5] : steps[index]);

	$effect(() => {
		if (reduced) return;
		const timer = setTimeout(() => (index = (index + 1) % steps.length), steps[index].ms);
		return () => clearTimeout(timer);
	});

	let channels = $derived(
		step.temp ? [{ name: "Alex's channel", owner: alex, members: step.temp }] : []
	);
	let inChannels = $derived(channels.reduce((n, c) => n + c.members.length, 0));

	const [send, receive] = crossfade({
		duration: 400,
		fallback: (node) => fade(node, { duration: 200 })
	});

	function leave(node: HTMLElement, params: { key: string }) {
		const transition = send(node, params);
		node.style.position = 'absolute';
		return transition;
	}

	// the cursor follows whichever control the current step points at
	const arrow = 'M3 3v16.6l3.9-3.7 2.6 6 1.8-.8-2.5-5.9h5.6z';

	let frame = $state<HTMLElement>();
	let rest = $state<HTMLElement>();
	let toggle = $state<HTMLElement>();

	let cursor = $state<{ x: number; y: number }>();
	let placed = $state(false);
	let resized = $state(0);

	$effect(() => {
		if (!frame) return;
		const observer = new ResizeObserver(() => resized++);
		observer.observe(frame);
		return () => observer.disconnect();
	});

	$effect(() => {
		void resized;
		const target = step.target === 'switch' ? toggle : rest;
		if (!frame || !target) return;

		const f = frame.getBoundingClientRect();
		const t = target.getBoundingClientRect();
		cursor = { x: t.left - f.left + t.width / 2, y: t.top - f.top + t.height / 2 };

		if (!placed) requestAnimationFrame(() => (placed = true));
	});
</script>

{#snippet avatar(member: Member, ring = false)}
	<span
		class={[
			'grid size-5 shrink-0 place-items-center rounded-full text-[10px] font-semibold text-black/70',
			ring && 'ring-2 ring-card'
		]}
		style:background-color={member.color}
	>
		{member.name[0]}
	</span>
{/snippet}

{#snippet stat(label: string, value: number)}
	<div class="flex flex-col gap-1 rounded-lg p-3 ring-1 ring-foreground/10">
		<span class="truncate text-xs text-muted-foreground">{label}</span>
		<span class="grid text-xl font-semibold tabular-nums">
			{#key value}
				<span
					class="[grid-area:1/1]"
					in:fly={{ y: -8, duration: 250 }}
					out:fly={{ y: 8, duration: 250 }}
				>
					{value}
				</span>
			{/key}
		</span>
	</div>
{/snippet}

{#snippet voice(name: string, members: Member[], owner?: Member)}
	<div class="flex items-center gap-1.5 px-2 py-1">
		<IconVolume class="size-4 shrink-0" />
		<span class="truncate">{name}</span>
	</div>
	<ul class="relative flex flex-col gap-0.5 pl-8 text-foreground">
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

<figure class="flex w-full flex-col gap-3 select-none">
	<div
		class="grid gap-3 text-sm lg:grid-cols-[minmax(0,1fr)_15rem] lg:items-start lg:gap-0"
		role="img"
		aria-label="The Temp Voice page in the Wisp dashboard. An admin turns it on, and channels members create in Discord show up on the page as they happen"
	>
		<!-- dashboard -->
		<div
			bind:this={frame}
			class="relative flex h-72 flex-col overflow-hidden rounded-lg bg-card ring-1 ring-foreground/10"
			aria-hidden="true"
		>
			<div class="flex h-8 shrink-0 items-center gap-1.5 border-b px-3">
				<span class="size-2 rounded-full bg-foreground/15"></span>
				<span class="size-2 rounded-full bg-foreground/15"></span>
				<span class="size-2 rounded-full bg-foreground/15"></span>
			</div>

			<div class="flex min-h-0 flex-1">
				<aside class="flex w-12 shrink-0 flex-col gap-4 border-r bg-sidebar p-2 sm:w-48">
					<div class="flex items-center gap-2 rounded-md sm:p-1">
						<span
							class="grid size-8 shrink-0 place-items-center rounded-lg bg-[oklch(0.7_0.09_300)] text-xs font-semibold text-black/70"
						>
							CC
						</span>
						<span class="hidden min-w-0 flex-1 flex-col sm:flex">
							<span class="truncate font-medium">Cozy Corner</span>
							<span class="text-xs text-muted-foreground">24 members</span>
						</span>
						<IconSelector class="hidden size-4 shrink-0 text-muted-foreground sm:block" />
					</div>

					<nav class="flex flex-col gap-0.5">
						<span class="flex h-8 items-center gap-2 rounded-md px-2 text-muted-foreground">
							<IconLayoutDashboard class="size-4 shrink-0" />
							<span class="hidden sm:inline">Overview</span>
						</span>
						<span class="flex h-8 items-center gap-2 rounded-md bg-sidebar-accent px-2 font-medium">
							<IconVolume class="size-4 shrink-0" />
							<span class="hidden sm:inline">Temp Voice</span>
						</span>
					</nav>

					<span class="mt-auto flex h-8 items-center gap-2 rounded-md px-2 text-muted-foreground">
						<IconSettings class="size-4 shrink-0" />
						<span class="hidden sm:inline">Settings</span>
					</span>
				</aside>

				<div class="flex min-w-0 flex-1 flex-col gap-4 p-4 lg:pr-20">
					<div class="flex items-start justify-between gap-4">
						<div class="flex min-w-0 flex-col gap-0.5">
							<span class="text-base font-semibold">Temp Voice</span>
							<span class="text-xs text-pretty text-muted-foreground">
								Members join [+] Create channel to get their own voice channel
							</span>
						</div>
						<span
							bind:this={toggle}
							class={[
								'relative mt-1 inline-flex h-[16.6px] w-7 shrink-0 items-center rounded-full transition-colors duration-200',
								step.enabled ? 'bg-primary' : 'bg-input dark:bg-input/80'
							]}
						>
							<span
								class={[
									'block size-3.5 rounded-full transition-transform duration-200',
									step.enabled
										? 'translate-x-[calc(100%-2px)] bg-background dark:bg-primary-foreground'
										: 'translate-x-px bg-background dark:bg-foreground'
								]}
							></span>
						</span>
					</div>

					<div
						class={[
							'flex min-h-0 flex-1 flex-col gap-4 transition-opacity duration-300',
							!step.enabled && 'opacity-40'
						]}
					>
						<div class="grid grid-cols-2 gap-3">
							{@render stat('Active channels', channels.length)}
							{@render stat('Members in them', inChannels)}
						</div>

						<div class="flex flex-col gap-1">
							<span class="text-xs text-muted-foreground">Active channels</span>
							<div class="grid h-10">
								{#each channels as channel (channel.name)}
									<div
										class="flash flex items-center gap-2 rounded-md px-2 [grid-area:1/1]"
										transition:fade={{ duration: 250 }}
									>
										<IconVolume class="size-4 shrink-0 text-muted-foreground" />
										<span class="flex-1 truncate">{channel.name}</span>
										<span class="flex -space-x-1.5">
											{#each channel.members as member (member.name)}
												<span in:fly={{ x: 6, duration: 250 }} out:fade={{ duration: 150 }}>
													{@render avatar(member, true)}
												</span>
											{/each}
										</span>
									</div>
								{:else}
									<span
										class="flex items-center px-2 text-muted-foreground [grid-area:1/1]"
										in:fade={{ duration: 200, delay: 200 }}
										out:fade={{ duration: 150 }}
									>
										{step.enabled ? 'Nobody is in one right now' : 'Temp Voice is off'}
									</span>
								{/each}
							</div>
						</div>
					</div>
				</div>
			</div>

			<span bind:this={rest} class="absolute right-[45%] bottom-8 size-px"></span>

			{#if cursor && !reduced}
				<span
					class={[
						'pointer-events-none absolute top-0 left-0 z-10',
						placed && 'transition-transform duration-700 ease-in-out'
					]}
					style:transform="translate({cursor.x - 3}px, {cursor.y - 3}px)"
				>
					{#key index}
						{#if step.click}
							<span
								class="ripple absolute -top-[11px] -left-[11px] size-7 rounded-full bg-foreground/25"
							></span>
						{/if}
						<!-- macOS 26 style pointer: the classic arrow with rounded corners, its hotspot sits at (3, 3) -->
						<svg
							viewBox="0 0 18 25"
							class={['pointer relative block h-[25px] w-[18px]', step.click && 'press']}
						>
							<g stroke-linejoin="round">
								<path d={arrow} fill="white" stroke="white" stroke-width="3.2" />
								<path d={arrow} fill="black" stroke="black" stroke-width="0.8" />
							</g>
						</svg>
					{/key}
				</span>
			{/if}
		</div>

		<!-- discord -->
		<div
			class="flex flex-col overflow-hidden rounded-lg bg-card ring-1 ring-foreground/10 lg:relative lg:z-10 lg:mt-14 lg:-ml-16 lg:h-72 lg:shadow-2xl"
			aria-hidden="true"
		>
			<div class="flex h-8 shrink-0 items-center justify-between border-b px-3 font-medium">
				Cozy Corner
				<IconChevronDown class="size-4 text-muted-foreground" />
			</div>

			<div class="flex flex-col gap-0.5 p-2 text-muted-foreground">
				<div class="flex items-center gap-1.5 px-2 py-1">
					<IconHash class="size-4 shrink-0" />
					general
				</div>
				<div class="flex items-center gap-1.5 px-2 py-1">
					<IconVolume class="size-4 shrink-0" />
					Lounge
				</div>

				{#if step.enabled}
					<div class="flash flex flex-col rounded-md pb-1" transition:slide={{ duration: 250 }}>
						<p class="mt-2 px-2 pb-1 text-xs">Temp Voice</p>
						{@render voice('[+] Create channel', step.create)}
						{#if step.temp}
							<div transition:fade={{ duration: 200 }}>
								{@render voice("Alex's channel", step.temp, alex)}
							</div>
						{/if}
					</div>
				{/if}
			</div>
		</div>
	</div>

	<figcaption class="grid h-6 text-sm text-muted-foreground" aria-hidden="true">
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

<style>
	.pointer {
		filter: drop-shadow(0 1px 1.5px rgb(0 0 0 / 0.35));
		transform-origin: 3px 3px;
	}

	.press {
		animation: press 250ms ease-out;
	}

	.ripple {
		animation: ripple 500ms ease-out forwards;
	}

	.flash {
		animation: flash 1.8s ease-out;
	}

	@keyframes press {
		40% {
			transform: scale(0.85);
		}
	}

	@keyframes ripple {
		from {
			transform: scale(0.3);
			opacity: 1;
		}
		to {
			transform: scale(1.4);
			opacity: 0;
		}
	}

	@keyframes flash {
		from {
			background-color: oklch(0.62 0.15 150 / 0.2);
		}
	}

	@media (prefers-reduced-motion: reduce) {
		.flash {
			animation: none;
		}
	}
</style>
